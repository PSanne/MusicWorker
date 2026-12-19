using MusicWorker.Core.Audio;
using MusicWorker.Core.Dsp;

namespace MusicWorker.Core.Analysis;

/// <summary>Ergebnis eines Vergleichs der eigenen Aufnahme mit einem Referenzstück.</summary>
/// <param name="OwnLufs">Lautheit der eigenen Aufnahme.</param>
/// <param name="ReferenceLufs">Lautheit der Referenz.</param>
/// <param name="BandDifferencesDb">Je EQ-Band: wie viel dB die Referenz (bei gleicher Lautheit) mehr hat als die eigene Aufnahme.</param>
/// <param name="SuggestedGainsDb">Vorschlag für den 15-Band-Equalizer (geglättet, auf ±6 dB begrenzt).</param>
public sealed record ReferenceComparisonResult(
    double OwnLufs,
    double ReferenceLufs,
    IReadOnlyList<double> BandDifferencesDb,
    IReadOnlyList<double> SuggestedGainsDb)
{
    /// <summary>Lautstärkeänderung (dB), mit der die Referenz so laut klingt wie die eigene Aufnahme.</summary>
    public double ReferenceMatchGainDb =>
        double.IsFinite(OwnLufs) && double.IsFinite(ReferenceLufs) ? Math.Clamp(OwnLufs - ReferenceLufs, -30, 30) : 0;

    /// <summary>Verständliche Zusammenfassung der größten Unterschiede.</summary>
    public string Describe()
    {
        var lines = new List<string>();
        if (double.IsFinite(OwnLufs) && double.IsFinite(ReferenceLufs))
        {
            double diff = ReferenceLufs - OwnLufs;
            lines.Add(Math.Abs(diff) < 1
                ? $"Lautheit: etwa gleich ({OwnLufs:0.0} LUFS)."
                : $"Lautheit: deine Aufnahme {OwnLufs:0.0} LUFS, Referenz {ReferenceLufs:0.0} LUFS – die Referenz ist {Math.Abs(diff):0.0} dB {(diff > 0 ? "lauter" : "leiser")}.");
        }

        string Region(int band) => EqualizerSettings.BandFrequencies[band] switch
        {
            < 80 => "Tiefbass",
            < 300 => "Bass",
            < 1200 => "Grundtöne/Mitten",
            < 5000 => "Präsenz",
            _ => "Höhen/Brillanz",
        };

        var notable = SuggestedGainsDb
            .Select((g, i) => (Gain: g, Index: i))
            .Where(p => Math.Abs(p.Gain) >= 1.5)
            .OrderByDescending(p => Math.Abs(p.Gain))
            .Take(4)
            .OrderBy(p => p.Index);
        foreach (var (gain, index) in notable)
        {
            double hz = EqualizerSettings.BandFrequencies[index];
            string f = hz >= 1000 ? $"{hz / 1000:0.#} kHz" : $"{hz:0} Hz";
            lines.Add($"{Region(index)} ({f}): {(gain > 0 ? "anheben" : "absenken")} um {Math.Abs(gain):0.0} dB.");
        }

        if (lines.Count < 2)
        {
            lines.Add("Die Klangfarbe ist der Referenz schon sehr ähnlich.");
        }

        return string.Join("\n", lines);
    }
}

/// <summary>
/// Referenz-Vergleich: misst Lautheit und die Klangbalance (mittleres Spektrum in den 15 Equalizer-Bändern) der eigenen
/// Aufnahme und eines Referenzstücks und schlägt EQ-Einstellungen vor, die die eigene Aufnahme der Referenz annähern.
/// </summary>
public static class ReferenceComparison
{
    private const int FftSize = 8192;

    /// <summary>Höchstens so viele Sekunden werden je Stück ausgewertet (gleichmäßig über das Stück verteilt).</summary>
    public const double MaxAnalysisSeconds = 90;

    public const double MaxSuggestionDb = 6;

    public static ReferenceComparisonResult Compare(AudioBuffer own, AudioBuffer reference)
    {
        ArgumentNullException.ThrowIfNull(own);
        ArgumentNullException.ThrowIfNull(reference);
        var ownBands = BandLevels(own);
        var refBands = BandLevels(reference);

        // Gesamtpegel herausrechnen: nur die Balance zählt (Lautheit wird getrennt angeglichen).
        int count = ownBands.Length;
        var diff = new double[count];
        for (int b = 0; b < count; b++)
        {
            diff[b] = refBands[b] - ownBands[b];
        }

        double offset = Median(diff.Where(double.IsFinite).ToArray());
        for (int b = 0; b < count; b++)
        {
            diff[b] = double.IsFinite(diff[b]) ? diff[b] - offset : 0;
        }

        // Glätten (Nachbarbänder) und begrenzen: lieber sanfte, breite Korrekturen.
        var suggestion = new double[count];
        for (int b = 0; b < count; b++)
        {
            double sum = diff[b] * 2;
            double weight = 2;
            if (b > 0)
            {
                sum += diff[b - 1];
                weight++;
            }

            if (b < count - 1)
            {
                sum += diff[b + 1];
                weight++;
            }

            double value = sum / weight * 0.7; // nur einen Teil des Unterschieds ausgleichen
            suggestion[b] = Math.Round(Math.Clamp(value, -MaxSuggestionDb, MaxSuggestionDb) * 2) / 2;
        }

        return new ReferenceComparisonResult(
            Loudness.Measure(own).IntegratedLufs,
            Loudness.Measure(reference).IntegratedLufs,
            diff,
            suggestion);
    }

    /// <summary>Mittlere Leistung (dB) je Equalizer-Band, Bänder 2/3 Oktave breit.</summary>
    public static double[] BandLevels(AudioBuffer buffer)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        var mono = NoiseProfile.Mono(buffer);
        var power = new double[(FftSize / 2) + 1];
        var window = new double[FftSize];
        for (int i = 0; i < FftSize; i++)
        {
            window[i] = 0.5 - (0.5 * Math.Cos(2 * Math.PI * i / FftSize));
        }

        int totalBlocks = Math.Max(1, (mono.Length - FftSize) / FftSize);
        int maxBlocks = (int)(MaxAnalysisSeconds * buffer.SampleRate / FftSize);
        int step = Math.Max(1, totalBlocks / Math.Max(1, maxBlocks));
        var re = new double[FftSize];
        var im = new double[FftSize];
        int used = 0;
        for (int block = 0; block < totalBlocks; block += step)
        {
            int start = block * FftSize;
            if (start + FftSize > mono.Length)
            {
                break;
            }

            for (int i = 0; i < FftSize; i++)
            {
                re[i] = mono[start + i] * window[i];
                im[i] = 0;
            }

            Fft.Transform(re, im);
            for (int k = 0; k < power.Length; k++)
            {
                power[k] += (re[k] * re[k]) + (im[k] * im[k]);
            }

            used++;
        }

        var bands = EqualizerSettings.BandFrequencies;
        var levels = new double[bands.Count];
        double binHz = (double)buffer.SampleRate / FftSize;
        double halfWidth = Math.Pow(2, 1.0 / 3); // ± 1/3 Oktave
        for (int b = 0; b < bands.Count; b++)
        {
            int lo = Math.Max(1, (int)Math.Floor(bands[b] / halfWidth / binHz));
            int hi = Math.Min(power.Length - 1, (int)Math.Ceiling(bands[b] * halfWidth / binHz));
            double sum = 0;
            for (int k = lo; k <= hi; k++)
            {
                sum += power[k];
            }

            double mean = used == 0 || hi < lo ? 0 : sum / (hi - lo + 1) / used;
            levels[b] = mean > 1e-20 ? 10 * Math.Log10(mean) : double.NegativeInfinity;
        }

        return levels;
    }

    private static double Median(double[] values)
    {
        if (values.Length == 0)
        {
            return 0;
        }

        Array.Sort(values);
        return values.Length % 2 == 1 ? values[values.Length / 2] : (values[(values.Length / 2) - 1] + values[values.Length / 2]) / 2;
    }
}
