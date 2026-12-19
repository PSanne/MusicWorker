using MusicWorker.Core.Audio;
using MusicWorker.Core.Effects;

namespace MusicWorker.Core.Dsp;

/// <summary>Die drei Anteile, in die <see cref="InstrumentSplitter"/> eine Aufnahme zerlegt.</summary>
/// <param name="Drums">Schlagzeug und andere kurze, perkussive Klänge (Anschläge, Klatschen).</param>
/// <param name="Bass">Gehaltene tiefe Töne unterhalb der Bass-Grenze (Bass, tiefe Keyboards).</param>
/// <param name="Rest">Gehaltene Töne darüber: Gitarren, Keyboards, Bläser – und auch der Gesang.</param>
public sealed record InstrumentParts(AudioBuffer Drums, AudioBuffer Bass, AudioBuffer Rest);

/// <summary>
/// Zerlegt eine fertige Mischung ohne KI in Schlagzeug, Bass und den Rest (Gitarren &amp; Co.).
/// Verfahren: Harmonisch-perkussive Trennung mit Medianfiltern (FitzGerald 2010) im Spektrogramm –
/// gehaltene Töne bilden waagrechte Linien (über die Zeit gleich), Schläge senkrechte (über alle Frequenzen
/// gleichzeitig). Der gehaltene Anteil wird zusätzlich an der Bass-Grenze in Bass und Rest geteilt.
/// Die Masken werden aus der Summe aller Kanäle berechnet und für jeden Kanal gleich angewendet, damit das
/// Stereobild stabil bleibt. Die drei Anteile ergeben zusammen wieder exakt das Original.
/// </summary>
public static class InstrumentSplitter
{
    public const double DefaultBassCrossoverHz = 180;

    private const int Size = 2048;
    private const int Hop = Size / 4;
    private const int Bins = (Size / 2) + 1;
    private const int TimeRadius = 8;      // 17 Fenster ≈ 0,2 s: so lange muss ein Ton „stehen“
    private const int FrequencyRadius = 8; // 17 Bänder: so breit muss ein Schlag sein
    private const int Chunks = 8;

    /// <summary>Zerlegt die Aufnahme in drei gleich lange Puffer (Schlagzeug, Bass, Rest).</summary>
    public static InstrumentParts Split(AudioBuffer input, double bassCrossoverHz = DefaultBassCrossoverHz, IProgress<double>? progress = null)
    {
        var parts = Run(input, bassCrossoverHz, [(1, 0, 0), (0, 1, 0), (0, 0, 1)], progress);
        return new InstrumentParts(parts[0], parts[1], parts[2]);
    }

    /// <summary>Mischt die drei Anteile direkt mit den angegebenen Verstärkungen (linear) neu zusammen.</summary>
    public static AudioBuffer Rebalance(AudioBuffer input, double drumsGain, double bassGain, double restGain,
        double bassCrossoverHz = DefaultBassCrossoverHz, IProgress<double>? progress = null) =>
        Run(input, bassCrossoverHz, [(drumsGain, bassGain, restGain)], progress)[0];

    private static AudioBuffer[] Run(AudioBuffer input, double bassCrossoverHz,
        (double Drums, double Bass, double Others)[] outputs, IProgress<double>? progress)
    {
        ArgumentNullException.ThrowIfNull(input);
        int channels = input.Channels;
        int length = input.FrameCount;
        var source = input.Samples;
        var results = new float[outputs.Length][];
        for (int o = 0; o < outputs.Length; o++)
        {
            results[o] = new float[source.Length];
        }

        if (length == 0)
        {
            return results.Select(r => new AudioBuffer(r, input.SampleRate, channels)).ToArray();
        }

        // Anteil „tief“ je Frequenzband: weicher Übergang (wie ein Filter 8. Ordnung) an der Bass-Grenze
        double crossover = Math.Clamp(bassCrossoverHz, 40, input.SampleRate * 0.25);
        var low = new double[Bins];
        for (int k = 0; k < Bins; k++)
        {
            double f = (double)k * input.SampleRate / Size;
            low[k] = 1 / (1 + Math.Pow(f / crossover, 8));
        }

        // Kanäle mit Rand (wie Stft.Process), damit auch Anfang und Ende voll überlappt werden
        int padded = length + (Size * 2);
        int frameCount = ((padded - Size) / Hop) + 1;
        var lanes = new float[channels][];
        for (int c = 0; c < channels; c++)
        {
            lanes[c] = new float[padded];
            for (int i = 0; i < length; i++)
            {
                lanes[c][i + Size] = source[(i * channels) + c];
            }
        }

        var accumulators = new double[outputs.Length, channels][];
        for (int o = 0; o < outputs.Length; o++)
        {
            for (int c = 0; c < channels; c++)
            {
                accumulators[o, c] = new double[padded];
            }
        }

        // Ringspeicher: Spektren (je Kanal) und Beträge der Kanalsumme der letzten 2·TimeRadius+1 Fenster
        int ring = (2 * TimeRadius) + 1;
        var spectraRe = new double[ring][][];
        var spectraIm = new double[ring][][];
        var magnitudes = new double[ring][];
        for (int r = 0; r < ring; r++)
        {
            spectraRe[r] = Enumerable.Range(0, channels).Select(_ => new double[Size]).ToArray();
            spectraIm[r] = Enumerable.Range(0, channels).Select(_ => new double[Size]).ToArray();
            magnitudes[r] = new double[Bins];
        }

        var window = Stft.Window;
        void Analyze(int frame)
        {
            int slot = frame % ring;
            var mag = magnitudes[slot];
            Array.Clear(mag);
            if (frame >= frameCount)
            {
                return; // hinter dem Ende: Stille
            }

            int start = frame * Hop;
            var sumRe = new double[Bins];
            var sumIm = new double[Bins];
            for (int c = 0; c < channels; c++)
            {
                var re = spectraRe[slot][c];
                var im = spectraIm[slot][c];
                var lane = lanes[c];
                for (int i = 0; i < Size; i++)
                {
                    re[i] = lane[start + i] * window[i];
                    im[i] = 0;
                }

                Fft.Transform(re, im);
                for (int k = 0; k < Bins; k++)
                {
                    sumRe[k] += re[k];
                    sumIm[k] += im[k];
                }
            }

            for (int k = 0; k < Bins; k++)
            {
                mag[k] = Math.Sqrt((sumRe[k] * sumRe[k]) + (sumIm[k] * sumIm[k]));
            }
        }

        for (int f = 0; f < TimeRadius && f < frameCount; f++)
        {
            Analyze(f);
        }

        var harmonic = new double[Bins];
        var percussive = new double[Bins];
        int reported = -1;
        for (int t = 0; t < frameCount; t++)
        {
            Analyze(t + TimeRadius);
            int slot = t % ring;
            var current = magnitudes[slot];

            // Waagrechter Median (über die Zeit) = gehaltene Töne, senkrechter (über die Frequenzen) = Schläge.
            // Die Bänder werden auf alle Prozessorkerne verteilt.
            int t0 = t;
            Parallel.For(0, Chunks, chunk =>
            {
                var values = new double[Math.Max(ring, (2 * FrequencyRadius) + 1)];
                int from = chunk * Bins / Chunks;
                int to = (chunk + 1) * Bins / Chunks;
                for (int k = from; k < to; k++)
                {
                    int n = 0;
                    for (int d = -TimeRadius; d <= TimeRadius; d++)
                    {
                        int frame = t0 + d;
                        values[n++] = frame < 0 ? 0 : magnitudes[frame % ring][k];
                    }

                    harmonic[k] = Median(values, n);

                    n = 0;
                    for (int d = -FrequencyRadius; d <= FrequencyRadius; d++)
                    {
                        int bin = k + d;
                        if (bin >= 0 && bin < Bins)
                        {
                            values[n++] = current[bin];
                        }
                    }

                    percussive[k] = Median(values, n);
                }
            });

            // Rücksynthese: jede Kombination aus Ergebnis und Kanal unabhängig (parallel)
            int slotNow = slot;
            Parallel.For(0, outputs.Length * channels, job =>
            {
                int o = job / channels;
                int c = job % channels;
                var (gDrums, gBass, gOthers) = outputs[o];
                var re = spectraRe[slotNow][c];
                var im = spectraIm[slotNow][c];
                var re2 = new double[Size];
                var im2 = new double[Size];
                for (int k = 0; k < Bins; k++)
                {
                    // Weiche Masken (Wiener, Potenz 2): Anteile summieren sich zu 1
                    double h2 = harmonic[k] * harmonic[k];
                    double p2 = percussive[k] * percussive[k];
                    double maskP = h2 + p2 > 1e-30 ? p2 / (h2 + p2) : 0.5;
                    double maskH = 1 - maskP;
                    double gain = (maskP * gDrums) + (maskH * ((low[k] * gBass) + ((1 - low[k]) * gOthers)));
                    re2[k] = re[k] * gain;
                    im2[k] = -im[k] * gain; // konjugiert für die Rücktransformation
                    if (k > 0 && k < Size / 2)
                    {
                        re2[Size - k] = re[Size - k] * gain;
                        im2[Size - k] = -im[Size - k] * gain;
                    }
                }

                Fft.Transform(re2, im2);
                var acc = accumulators[o, c];
                int start = t0 * Hop;
                for (int i = 0; i < Size; i++)
                {
                    acc[start + i] += re2[i] / Size * window[i] / 1.5; // Hann² bei 75 % Überlappung = 1,5
                }
            });

            int percent = (int)(100.0 * (t + 1) / frameCount);
            if (progress is not null && percent != reported)
            {
                reported = percent;
                progress.Report(percent / 100.0);
            }
        }

        for (int o = 0; o < outputs.Length; o++)
        {
            for (int c = 0; c < channels; c++)
            {
                var acc = accumulators[o, c];
                for (int i = 0; i < length; i++)
                {
                    results[o][(i * channels) + c] = (float)acc[i + Size];
                }
            }
        }

        return results.Select(r => new AudioBuffer(r, input.SampleRate, channels)).ToArray();
    }

    private static double Median(double[] values, int count)
    {
        // Einfügesortierung: für höchstens 17 Werte schneller als Array.Sort
        for (int i = 1; i < count; i++)
        {
            double v = values[i];
            int j = i - 1;
            while (j >= 0 && values[j] > v)
            {
                values[j + 1] = values[j];
                j--;
            }

            values[j + 1] = v;
        }

        return (count & 1) == 1 ? values[count / 2] : 0.5 * (values[(count / 2) - 1] + values[count / 2]);
    }
}

/// <summary>Regelt Schlagzeug, Bass und Gitarren &amp; Rest einer fertigen Aufnahme getrennt (ohne KI).</summary>
public sealed class InstrumentBalanceEffect(double drumsDb, double bassDb, double restDb,
    double bassCrossoverHz = InstrumentSplitter.DefaultBassCrossoverHz, IProgress<double>? progress = null) : IAudioEffect
{
    /// <summary>Ab diesem Wert (oder darunter) gilt ein Anteil als ganz ausgeschaltet.</summary>
    public const double OffDb = -40;

    public double DrumsDb { get; } = Math.Clamp(drumsDb, OffDb, 12);
    public double BassDb { get; } = Math.Clamp(bassDb, OffDb, 12);
    public double RestDb { get; } = Math.Clamp(restDb, OffDb, 12);
    public double BassCrossoverHz { get; } = bassCrossoverHz;

    public string Name => $"Instrumente regeln (Schlagzeug {Describe(DrumsDb)}, Bass {Describe(BassDb)}, Gitarren & Rest {Describe(RestDb)})";

    public static double ToGain(double db) => db <= OffDb ? 0 : Math.Pow(10, db / 20);

    public AudioBuffer Apply(AudioBuffer input) =>
        InstrumentSplitter.Rebalance(input, ToGain(DrumsDb), ToGain(BassDb), ToGain(RestDb), BassCrossoverHz, progress);

    private static string Describe(double db) => db <= OffDb ? "aus" : db.ToString("+0;-0;0", System.Globalization.CultureInfo.CurrentCulture) + " dB";
}
