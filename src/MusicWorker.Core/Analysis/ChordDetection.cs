using MusicWorker.Core.Audio;
using MusicWorker.Core.Dsp;

namespace MusicWorker.Core.Analysis;

/// <summary>Ein erkannter Akkord von <see cref="StartFrame"/> bis <see cref="EndFrame"/> (Root -1 = kein Akkord).</summary>
public sealed record ChordSegment(long StartFrame, long EndFrame, int Root, bool Minor)
{
    // Akkordnamen wie in deutschen Liederbüchern: B = Bb, H = B
    private static readonly string[] RootNames = ["C", "C#", "D", "Eb", "E", "F", "F#", "G", "Ab", "A", "B", "H"];

    public bool IsChord => Root >= 0;

    /// <summary>z. B. „Am“, „F“, „C#m“ – ohne Akkord „–“.</summary>
    public string Name => Root < 0 ? "–" : RootNames[Root] + (Minor ? "m" : string.Empty);
}

/// <summary>
/// Erkennt Akkorde (Dur und Moll) in Audio – ohne KI: Je Abschnitt (ein Schlag bzw. eine halbe Sekunde) wird die
/// Verteilung der zwölf Tonstufen gemessen („Chroma“) und mit Dreiklang-Schablonen verglichen; der tiefste Ton
/// (Basston) hilft beim Grundton. Eine Glättung (Viterbi mit Wechsel-Strafe) verhindert flackernde Wechsel.
/// </summary>
public static class ChordDetector
{
    private const int Size = 8192; // feine Auflösung im Bass (≈ 5 Hz bei 44,1 kHz)
    private const double ChangePenalty = 0.12;

    /// <summary>Erkennt die Akkordfolge. Mit Tempo werden die Abschnitte an den Schlägen ausgerichtet.</summary>
    public static IReadOnlyList<ChordSegment> Detect(AudioBuffer buffer, TempoResult? tempo = null, IProgress<double>? progress = null)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        var mono = NoiseProfile.Mono(buffer);
        int rate = buffer.SampleRate;
        if (mono.Length < rate / 4)
        {
            return [];
        }

        // Abschnittsgrenzen: Schläge (wenn Tempo sinnvoll), sonst alle 0,5 s
        var bounds = new List<long>();
        double step = tempo is { Bpm: >= 40 and <= 240 } ? 60.0 / tempo.Bpm * rate : rate * 0.5;
        double first = tempo is { Bpm: >= 40 and <= 240 } ? tempo.FirstBeatSeconds * rate % step : 0;
        bounds.Add(0);
        for (double b = first; b < mono.Length; b += step)
        {
            if (b > step * 0.25)
            {
                bounds.Add((long)b);
            }
        }

        bounds.Add(mono.Length);

        // Chroma je Abschnitt
        int segments = bounds.Count - 1;
        var chromas = new double[segments][];
        var bass = new double[segments][];
        var energies = new double[segments];
        var re = new double[Size];
        var im = new double[Size];
        var window = Enumerable.Range(0, Size).Select(i => 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / Size)).ToArray();
        double binHz = rate / (double)Size;
        int firstBin = Math.Max(1, (int)Math.Ceiling(50 / binHz));
        int lastBin = Math.Min(Size / 2, (int)(2500 / binHz));
        var pitchClass = new int[lastBin + 1];
        for (int k = firstBin; k <= lastBin; k++)
        {
            double pitch = 69 + (12 * Math.Log2(k * binHz / 440));
            pitchClass[k] = (((int)Math.Round(pitch) % 12) + 12) % 12;
        }

        for (int s = 0; s < segments; s++)
        {
            var chroma = new double[12];
            var low = new double[12];
            long from = bounds[s];
            long to = bounds[s + 1];
            long center = (from + to) / 2;
            // Ein bis drei Fenster je Abschnitt (zentriert)
            int windows = Math.Max(1, (int)Math.Min(3, (to - from) / (Size / 2)));
            double energy = 0;
            for (int w = 0; w < windows; w++)
            {
                long start = center - (Size / 2) + (long)((w - ((windows - 1) / 2.0)) * Size / 2);
                for (int i = 0; i < Size; i++)
                {
                    long index = start + i;
                    re[i] = index >= 0 && index < mono.Length ? mono[index] * window[i] : 0;
                    im[i] = 0;
                    energy += re[i] * re[i];
                }

                Fft.Transform(re, im);
                for (int k = firstBin; k <= lastBin; k++)
                {
                    double magnitude = Math.Sqrt((re[k] * re[k]) + (im[k] * im[k]));
                    double value = Math.Log(1 + (magnitude * 10));
                    chroma[pitchClass[k]] += value;
                    if (k * binHz < 260)
                    {
                        low[pitchClass[k]] += magnitude;
                    }
                }
            }

            chromas[s] = chroma;
            bass[s] = low;
            energies[s] = energy / (windows * Size);
        }

        progress?.Report(0.5);

        // Bewertungen je Abschnitt und Akkord (24 Akkorde + „kein Akkord“)
        const int states = 25;
        double loudest = energies.Max();
        var scores = new double[segments, states];
        for (int s = 0; s < segments; s++)
        {
            var chroma = chromas[s];
            double mean = chroma.Average();
            var centered = chroma.Select(c => c - mean).ToArray();
            double norm = Math.Sqrt(centered.Sum(c => c * c)) + 1e-12;
            double bassTotal = bass[s].Sum() + 1e-12;
            for (int chord = 0; chord < 24; chord++)
            {
                int root = chord % 12;
                bool minor = chord >= 12;
                int third = (root + (minor ? 3 : 4)) % 12;
                int fifth = (root + 7) % 12;
                // Schablone: Grundton, Terz, Quinte (zentriert, damit „alles gleich laut“ 0 ergibt)
                double dot = 0;
                for (int pc = 0; pc < 12; pc++)
                {
                    double t = pc == root ? 1 : pc == fifth ? 0.8 : pc == third ? 0.9 : 0;
                    dot += (t - (2.7 / 12)) * centered[pc];
                }

                double templateNorm = Math.Sqrt((1 * 1) + (0.8 * 0.8) + (0.9 * 0.9) - (2.7 * 2.7 / 12));
                double score = dot / (norm * templateNorm);
                score += 0.15 * (bass[s][root] / bassTotal); // Basston = Grundton → wahrscheinlicher
                scores[s, chord] = score;
            }

            // „Kein Akkord“: bei Stille oder ganz flacher Verteilung
            bool quiet = energies[s] < loudest * 0.003;
            scores[s, 24] = quiet ? 2 : 0.35;
        }

        // Viterbi: bester Pfad mit Strafe für jeden Wechsel
        var best = new double[states];
        var back = new int[segments, states];
        for (int c = 0; c < states; c++)
        {
            best[c] = scores[0, c];
        }

        for (int s = 1; s < segments; s++)
        {
            int top = Array.IndexOf(best, best.Max());
            var next = new double[states];
            for (int c = 0; c < states; c++)
            {
                double stay = best[c];
                double change = best[top] - ChangePenalty;
                if (stay >= change || top == c)
                {
                    next[c] = stay + scores[s, c];
                    back[s, c] = c;
                }
                else
                {
                    next[c] = change + scores[s, c];
                    back[s, c] = top;
                }
            }

            best = next;
        }

        var path = new int[segments];
        path[^1] = Array.IndexOf(best, best.Max());
        for (int s = segments - 1; s > 0; s--)
        {
            path[s - 1] = back[s, path[s]];
        }

        // Gleiche Nachbarn zusammenfassen
        var result = new List<ChordSegment>();
        for (int s = 0; s < segments; s++)
        {
            int state = path[s];
            int root = state == 24 ? -1 : state % 12;
            bool minor = state is >= 12 and < 24;
            if (result.Count > 0 && result[^1].Root == root && result[^1].Minor == minor)
            {
                result[^1] = result[^1] with { EndFrame = bounds[s + 1] };
            }
            else
            {
                result.Add(new ChordSegment(bounds[s], bounds[s + 1], root, minor));
            }
        }

        progress?.Report(1);
        return result;
    }

    /// <summary>Akkordfolge als Text, z. B. „Am | F | C | G“ (ohne direkte Wiederholungen).</summary>
    public static string Describe(IEnumerable<ChordSegment> chords)
    {
        var names = new List<string>();
        foreach (var chord in chords.Where(c => c.IsChord))
        {
            if (names.Count == 0 || names[^1] != chord.Name)
            {
                names.Add(chord.Name);
            }
        }

        return string.Join(" | ", names);
    }
}
