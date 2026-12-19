using MusicWorker.Core.Audio;
using MusicWorker.Core.Effects;

namespace MusicWorker.Core.Dsp;

/// <summary>
/// Übersteuerung reparieren (Declipper): Wo eine zu laut aufgenommene Welle oben „abgeschnitten“ wurde (mehrere
/// Samples hintereinander flach am Höchstwert), wird die fehlende Spitze aus dem Verlauf davor und danach nachgebildet
/// (kubische Hermite-Kurve). Weil die neuen Spitzen höher sind als vorher, wird das Ergebnis auf Wunsch so weit
/// leiser gemacht, dass nichts mehr übersteuert.
/// </summary>
/// <param name="threshold">Ab welchem Anteil des Höchstwerts ein Sample als „abgeschnitten“ gilt (0,9 – 1).</param>
/// <param name="preventClipping">Danach leiser machen, damit die rekonstruierten Spitzen nicht übersteuern.</param>
public sealed class DeclipEffect(double threshold = 0.98, bool preventClipping = true) : IAudioEffect
{
    public double Threshold { get; } = Math.Clamp(threshold, 0.8, 0.999);

    public string Name => "Übersteuerung reparieren";

    /// <summary>Anzahl reparierter Stellen beim letzten Anwenden.</summary>
    public int RepairedRuns { get; private set; }

    /// <summary>Um wie viel dB das Ergebnis beim letzten Anwenden leiser gemacht wurde (0 = gar nicht).</summary>
    public double GainReductionDb { get; private set; }

    public AudioBuffer Apply(AudioBuffer input)
    {
        ArgumentNullException.ThrowIfNull(input);
        int channels = input.Channels;
        int frames = input.FrameCount;
        var output = input.Samples.ToArray();
        int repaired = 0;
        for (int c = 0; c < channels; c++)
        {
            float level = 0;
            for (int f = 0; f < frames; f++)
            {
                level = Math.Max(level, Math.Abs(output[(f * channels) + c]));
            }

            if (level < 1e-4f)
            {
                continue;
            }

            float limit = (float)(level * Threshold);
            int f2 = 1;
            while (f2 < frames - 1)
            {
                float v = output[(f2 * channels) + c];
                if (Math.Abs(v) < limit)
                {
                    f2++;
                    continue;
                }

                // Lauf gleichen Vorzeichens am Anschlag suchen
                int sign = Math.Sign(v);
                int start = f2;
                int end = f2;
                // Abgeschnittene Stellen sind (fast) flach – eine echte Wellenspitze ändert sich von Sample zu Sample
                float flat = level * 0.001f;
                float low = v, high = v;
                while (end + 1 < frames)
                {
                    float next = output[((end + 1) * channels) + c];
                    if (Math.Abs(next) < limit || Math.Sign(next) != sign || Math.Max(high, next) - Math.Min(low, next) > flat)
                    {
                        break;
                    }

                    low = Math.Min(low, next);
                    high = Math.Max(high, next);
                    end++;
                }

                if (end - start >= 2 && start >= 2 && end + 2 < frames)
                {
                    Reconstruct(output, channels, c, start, end, sign, limit);
                    repaired++;
                }

                f2 = end + 1;
            }
        }

        RepairedRuns = repaired;
        GainReductionDb = 0;
        if (preventClipping && repaired > 0)
        {
            float peak = 0;
            foreach (float s in output)
            {
                peak = Math.Max(peak, Math.Abs(s));
            }

            if (peak > 0.989f)
            {
                float gain = 0.989f / peak;
                for (int i = 0; i < output.Length; i++)
                {
                    output[i] *= gain;
                }

                GainReductionDb = -Decibels.FromGain(gain);
            }
        }

        return new AudioBuffer(output, input.SampleRate, channels);
    }

    /// <summary>Ersetzt [start, end] durch eine Hermite-Kurve, die Wert und Steigung an beiden Rändern fortsetzt.</summary>
    private static void Reconstruct(float[] data, int channels, int c, int start, int end, int sign, float limit)
    {
        double Get(int f) => data[(f * channels) + c];
        int a = start - 1;
        int b = end + 1;
        double p0 = Get(a);
        double p1 = Get(b);
        double length = b - a;
        double m0 = (Get(a) - Get(a - 1)) * length; // Steigungen auf die Lauflänge skaliert
        double m1 = (Get(b + 1) - Get(b)) * length;
        for (int f = start; f <= end; f++)
        {
            double t = (f - a) / length;
            double t2 = t * t;
            double t3 = t2 * t;
            double y = (((2 * t3) - (3 * t2) + 1) * p0) + ((t3 - (2 * t2) + t) * m0) + (((-2 * t3) + (3 * t2)) * p1) + ((t3 - t2) * m1);
            // Die echte Welle war hier mindestens so hoch wie der abgeschnittene Wert
            if (Math.Abs(y) < limit || Math.Sign(y) != sign)
            {
                y = sign * limit;
            }

            data[(f * channels) + c] = (float)y;
        }
    }

    /// <summary>Anteil der Samples (alle Kanäle), die flach an der Aussteuerungsgrenze kleben – zur Erkennung.</summary>
    public static double ClippedShare(AudioBuffer input, double threshold = 0.98)
    {
        ArgumentNullException.ThrowIfNull(input);
        var samples = input.Samples;
        float peak = 0;
        foreach (float s in samples)
        {
            peak = Math.Max(peak, Math.Abs(s));
        }

        if (peak <= 0)
        {
            return 0;
        }

        float limit = (float)(peak * threshold);
        int count = 0;
        int channels = input.Channels;
        float flat = peak * 0.001f;
        for (int i = 2 * channels; i < samples.Length; i++)
        {
            float a = samples[i], b = samples[i - channels], d = samples[i - (2 * channels)];
            if (Math.Abs(a) >= limit && Math.Max(a, Math.Max(b, d)) - Math.Min(a, Math.Min(b, d)) <= flat)
            {
                count++;
            }
        }

        return count / (double)samples.Length;
    }
}

/// <summary>Grundfrequenz des Netzbrummens.</summary>
public enum HumFrequency
{
    /// <summary>Automatisch erkennen (50 oder 60 Hz).</summary>
    Auto,

    /// <summary>50 Hz – Europa, Asien, Afrika, Australien.</summary>
    Hz50,

    /// <summary>60 Hz – Nord- und Mittelamerika, Teile Südamerikas, Japan (West).</summary>
    Hz60,
}

/// <summary>
/// Brumm-Entferner: entfernt Netzbrummen (50 oder 60 Hz) samt Obertönen mit sehr schmalen Kerbfiltern.
/// Vorwärts und rückwärts gefiltert – so verschiebt sich nichts zeitlich, und die Musik daneben bleibt unberührt.
/// </summary>
public sealed class HumRemovalEffect(HumFrequency frequency = HumFrequency.Auto, int harmonics = 6) : IAudioEffect
{
    public int Harmonics { get; } = Math.Clamp(harmonics, 1, 12);

    /// <summary>Beim letzten Anwenden benutzte Grundfrequenz in Hz.</summary>
    public double UsedFrequency { get; private set; }

    public string Name => $"Brummen entfernen ({(frequency == HumFrequency.Hz60 ? "60" : frequency == HumFrequency.Hz50 ? "50" : "automatisch")} Hz, {Harmonics} Obertöne)";

    public AudioBuffer Apply(AudioBuffer input)
    {
        ArgumentNullException.ThrowIfNull(input);
        double f0 = frequency switch
        {
            HumFrequency.Hz50 => 50,
            HumFrequency.Hz60 => 60,
            _ => Detect(input),
        };
        UsedFrequency = f0;
        int channels = input.Channels;
        int frames = input.FrameCount;
        var output = input.Samples.ToArray();
        var notches = new List<BiquadCoefficients>();
        for (int k = 1; k <= Harmonics; k++)
        {
            double f = f0 * k;
            if (f >= input.SampleRate * 0.45)
            {
                break;
            }

            notches.Add(Notch(input.SampleRate, f, f / 2.5)); // Bandbreite ≈ 2,5 Hz je Oberton
        }

        var lane = new double[frames];
        for (int c = 0; c < channels; c++)
        {
            for (int f = 0; f < frames; f++)
            {
                lane[f] = output[(f * channels) + c];
            }

            foreach (var notch in notches)
            {
                // vorwärts …
                var filter = new BiquadFilter(notch);
                for (int f = 0; f < frames; f++)
                {
                    lane[f] = filter.Process(lane[f]);
                }

                // … und rückwärts (phasenneutral)
                filter.Reset();
                for (int f = frames - 1; f >= 0; f--)
                {
                    lane[f] = filter.Process(lane[f]);
                }
            }

            for (int f = 0; f < frames; f++)
            {
                output[(f * channels) + c] = (float)lane[f];
            }
        }

        return new AudioBuffer(output, input.SampleRate, channels);
    }

    /// <summary>Kerbfilter (Notch) nach dem Audio EQ Cookbook.</summary>
    public static BiquadCoefficients Notch(double sampleRate, double frequency, double q)
    {
        double w0 = 2 * Math.PI * frequency / sampleRate;
        double alpha = Math.Sin(w0) / (2 * q);
        double cos = Math.Cos(w0);
        double a0 = 1 + alpha;
        return new BiquadCoefficients(1 / a0, -2 * cos / a0, 1 / a0, -2 * cos / a0, (1 - alpha) / a0);
    }

    /// <summary>Erkennt, ob 50- oder 60-Hz-Brummen stärker ist (Goertzel über Grundton und zwei Obertöne).</summary>
    public static double Detect(AudioBuffer input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var mono = NoiseProfile.Mono(input);
        int length = Math.Min(mono.Length, input.SampleRate * 20);
        double Score(double f0)
        {
            double sum = 0;
            for (int k = 1; k <= 3; k++)
            {
                // Brummen = schmale Spitze: Energie genau dort im Verhältnis zur Umgebung
                double peak = Goertzel(mono, length, input.SampleRate, f0 * k);
                double around = (Goertzel(mono, length, input.SampleRate, (f0 * k) - 4) + Goertzel(mono, length, input.SampleRate, (f0 * k) + 4)) / 2;
                sum += peak / (around + 1e-12);
            }

            return sum;
        }

        return Score(60) > Score(50) ? 60 : 50;
    }

    private static double Goertzel(float[] x, int length, int rate, double frequency)
    {
        double w = 2 * Math.PI * frequency / rate;
        double coefficient = 2 * Math.Cos(w);
        double s1 = 0, s2 = 0;
        for (int i = 0; i < length; i++)
        {
            double s0 = x[i] + (coefficient * s1) - s2;
            s2 = s1;
            s1 = s0;
        }

        return (s1 * s1) + (s2 * s2) - (coefficient * s1 * s2);
    }
}
