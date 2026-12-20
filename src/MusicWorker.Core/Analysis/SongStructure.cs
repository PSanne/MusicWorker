using MusicWorker.Core.Audio;
using MusicWorker.Core.Dsp;

namespace MusicWorker.Core.Analysis;

/// <summary>Ein erkannter Songteil, z. B. „Refrain 2“.</summary>
public sealed record SongSection(long StartFrame, long EndFrame, string Name, char Label);

/// <summary>
/// Songteile erkennen (Intro, Strophe, Refrain, Bridge, Outro): Das Stück wird in halbe Sekunden zerlegt, für jede wird die
/// Tonhöhenverteilung (Chroma) und die Lautstärke gemessen. Wo sich das Klangmuster deutlich ändert, beginnt ein neuer Teil;
/// Teile mit ähnlichem Muster sind Wiederholungen. Der lauteste wiederholte Teil gilt als Refrain.
/// </summary>
public static class SongStructure
{
    private const double HopSeconds = 0.5;
    private const int FftSize = 8192;

    public static IReadOnlyList<SongSection> Detect(AudioBuffer buffer, double minSectionSeconds = 8)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        var mono = NoiseProfile.Mono(buffer);
        int hop = (int)(HopSeconds * buffer.SampleRate);
        int frames = mono.Length / hop;
        if (frames < 8)
        {
            return [new SongSection(0, buffer.FrameCount, "Ganzes Stück", 'A')];
        }

        var chroma = new double[frames][];
        var energy = new double[frames];
        var re = new double[FftSize];
        var im = new double[FftSize];
        for (int f = 0; f < frames; f++)
        {
            int center = (f * hop) + (hop / 2);
            int start = Math.Clamp(center - (FftSize / 2), 0, Math.Max(0, mono.Length - FftSize));
            double sum = 0;
            for (int i = 0; i < FftSize; i++)
            {
                double s = start + i < mono.Length ? mono[start + i] : 0;
                sum += s * s;
                re[i] = s * (0.5 - (0.5 * Math.Cos(2 * Math.PI * i / FftSize)));
                im[i] = 0;
            }

            energy[f] = 10 * Math.Log10((sum / FftSize) + 1e-12);
            Fft.Transform(re, im);
            var c = new double[12];
            for (int k = 1; k < FftSize / 2; k++)
            {
                double hz = (double)k * buffer.SampleRate / FftSize;
                if (hz < 55 || hz > 4000)
                {
                    continue;
                }

                int pc = ((int)Math.Round(12 * Math.Log2(hz / 440)) % 12 + 12 + 9) % 12;
                c[pc] += Math.Sqrt((re[k] * re[k]) + (im[k] * im[k]));
            }

            double norm = Math.Sqrt(c.Sum(v => v * v)) + 1e-12;
            chroma[f] = c.Select(v => v / norm).ToArray();
        }

        // Lautstärke als 13. Merkmal (0 … 1, gleich gewichtet mit dem Chroma), damit auch leise/laute Teile auffallen
        double eMax = energy.Max(), eMin = Math.Max(energy.Min(), eMax - 40);
        var features = new double[frames][];
        for (int f = 0; f < frames; f++)
        {
            double e = Math.Clamp((energy[f] - eMin) / (eMax - eMin + 1e-9), 0, 1);
            features[f] = [.. chroma[f].Select(v => v * 0.8), e * 0.6];
        }

        // Neuheitskurve: wie stark unterscheiden sich die letzten 6 s von den nächsten 6 s?
        int half = 12;
        var novelty = new double[frames];
        for (int f = half; f < frames - half; f++)
        {
            double cross = 0, within = 0;
            for (int a = f - half; a < f; a++)
            {
                for (int b = f; b < f + half; b++)
                {
                    cross += Similarity(features[a], features[b]);
                }

                for (int b = a + 1; b < f; b++)
                {
                    within += Similarity(features[a], features[b]);
                }
            }

            for (int a = f; a < f + half; a++)
            {
                for (int b = a + 1; b < f + half; b++)
                {
                    within += Similarity(features[a], features[b]);
                }
            }

            double pairs = half * (half - 1) / 2.0;
            novelty[f] = (within / (2 * pairs)) - (cross / (half * half));
        }

        // Grenzen: deutliche Spitzen, mindestens minSectionSeconds auseinander (stärkste zuerst)
        int minGap = (int)(minSectionSeconds / HopSeconds);
        double mean = novelty.Average();
        double std = Math.Sqrt(novelty.Select(v => (v - mean) * (v - mean)).Average());
        var candidates = Enumerable.Range(1, frames - 2)
            .Where(f => novelty[f] >= novelty[f - 1] && novelty[f] >= novelty[f + 1] && novelty[f] > mean + (0.5 * std) && novelty[f] > 0.02)
            .OrderByDescending(f => novelty[f]);
        var bounds = new List<int>();
        foreach (int f in candidates)
        {
            if (f >= minGap / 2 && frames - f >= minGap / 2 && bounds.All(b => Math.Abs(b - f) >= minGap))
            {
                bounds.Add(f);
            }
        }

        bounds.Add(0);
        bounds.Add(frames);
        bounds = bounds.Distinct().Order().ToList();

        // Teile mit ähnlichem mittlerem Merkmal bekommen denselben Buchstaben
        var segments = new List<(int Start, int End, double[] Mean, double Energy)>();
        for (int i = 0; i < bounds.Count - 1; i++)
        {
            int s = bounds[i], e = bounds[i + 1];
            var m = new double[13];
            for (int f = s; f < e; f++)
            {
                for (int k = 0; k < 13; k++)
                {
                    m[k] += features[f][k];
                }
            }

            segments.Add((s, e, m.Select(v => v / (e - s)).ToArray(), energy[s..e].Average()));
        }

        var labels = new int[segments.Count];
        var prototypes = new List<double[]>();
        for (int i = 0; i < segments.Count; i++)
        {
            int match = prototypes.FindIndex(p => Similarity(p, segments[i].Mean) > 0.97);
            if (match < 0)
            {
                prototypes.Add(segments[i].Mean);
                match = prototypes.Count - 1;
            }

            labels[i] = match;
        }

        // Namen vergeben
        // Ein Muster nur am Anfang und Ende (gleiches Intro und Outro) ist keine Strophe und kein Refrain.
        int last = segments.Count - 1;
        bool EdgeOnly(int l) => segments.Count > 2 && Enumerable.Range(0, segments.Count).Where(i => labels[i] == l).All(i => i == 0 || i == last);
        var repeated = labels.GroupBy(l => l).Where(g => g.Count() > 1 && !EdgeOnly(g.Key)).Select(g => g.Key).ToList();
        int? chorus = repeated.Count == 0 ? null
            : repeated.OrderByDescending(l => Enumerable.Range(0, segments.Count).Where(i => labels[i] == l).Average(i => segments[i].Energy)).First();
        int? verse = repeated.Where(l => l != chorus)
            .OrderBy(l => Array.IndexOf(labels, l)).Cast<int?>().FirstOrDefault();
        var counters = new Dictionary<string, int>();
        var result = new List<SongSection>();
        for (int i = 0; i < segments.Count; i++)
        {
            int label = labels[i];
            double seconds = (segments[i].End - segments[i].Start) * HopSeconds;
            string baseName = label == chorus ? "Refrain"
                : label == verse ? "Strophe"
                : i == 0 && seconds <= 30 && segments.Count > 2 ? "Intro"
                : i == last && seconds <= 30 && segments.Count > 2 ? "Outro"
                : repeated.Contains(label) ? $"Teil {(char)('C' + repeated.Where(l => l != chorus && l != verse).ToList().IndexOf(label))}"
                : "Bridge";
            counters[baseName] = counters.GetValueOrDefault(baseName) + 1;
            bool numbered = repeated.Contains(label) || (baseName == "Bridge" && labels.Count(l => !repeated.Contains(l)) > 3);
            string name = numbered ? $"{baseName} {counters[baseName]}" : baseName;
            long startFrame = (long)segments[i].Start * hop;
            long endFrame = i == segments.Count - 1 ? buffer.FrameCount : (long)segments[i].End * hop;
            result.Add(new SongSection(startFrame, endFrame, name, (char)('A' + label)));
        }

        return result;
    }

    /// <summary>Kurzbeschreibung, z. B. „Intro · Strophe 1 · Refrain 1 · Strophe 2 · Refrain 2 · Outro“.</summary>
    public static string Describe(IReadOnlyList<SongSection> sections) => string.Join(" · ", sections.Select(s => s.Name));

    private static double Similarity(double[] a, double[] b)
    {
        double dot = 0, na = 0, nb = 0;
        for (int i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            na += a[i] * a[i];
            nb += b[i] * b[i];
        }

        return dot / (Math.Sqrt(na * nb) + 1e-12);
    }
}
