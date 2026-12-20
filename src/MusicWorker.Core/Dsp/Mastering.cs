using MusicWorker.Core.Audio;
using MusicWorker.Core.Effects;

namespace MusicWorker.Core.Dsp;

/// <summary>Wie kräftig der Mastering-Assistent verdichtet.</summary>
public enum MasteringStyle
{
    /// <summary>Kaum hörbar – für Klassik, Akustik, Jazz.</summary>
    Gentle,

    /// <summary>Ausgewogen – für Pop, Singer-Songwriter, Podcasts.</summary>
    Balanced,

    /// <summary>Kräftig und dicht – für Rock, Elektro, Hip-Hop.</summary>
    Punchy,
}

/// <summary>
/// Mastering-Assistent: Klangfarbe (optional EQ, z. B. aus dem Referenz-Vergleich) → sanfter Kompressor → Lautheit auf ein
/// LUFS-Ziel mit Obergrenze für echte Spitzen. Eine kurze, bewährte Kette statt vieler Regler.
/// </summary>
public sealed class MasteringEffect(MasteringStyle style, double targetLufs, IReadOnlyList<double>? eqGainsDb = null, double ceilingDbtp = -1) : IAudioEffect
{
    public MasteringStyle Style { get; } = style;
    public double TargetLufs { get; } = Math.Clamp(targetLufs, -30, -6);

    public string Name => $"Mastering ({StyleName(Style)}, {TargetLufs:0.#} LUFS{(eqGainsDb is null ? "" : ", mit EQ")})";

    /// <summary>Lautheit vorher/nachher beim letzten Anwenden.</summary>
    public (double Before, double After) LastLoudness { get; private set; }

    public static string StyleName(MasteringStyle style) => style switch
    {
        MasteringStyle.Gentle => "sanft",
        MasteringStyle.Punchy => "kräftig",
        _ => "ausgewogen",
    };

    public static (double ThresholdDb, double Ratio, double AttackMs, double ReleaseMs) CompressorFor(MasteringStyle style) => style switch
    {
        MasteringStyle.Gentle => (-14, 1.5, 30, 250),
        MasteringStyle.Punchy => (-22, 3, 10, 120),
        _ => (-18, 2, 20, 180),
    };

    public AudioBuffer Apply(AudioBuffer input)
    {
        ArgumentNullException.ThrowIfNull(input);
        double before = Loudness.Measure(input).IntegratedLufs;
        var buffer = input;
        if (eqGainsDb is { Count: > 0 } gains && gains.Any(g => Math.Abs(g) > 0.01))
        {
            buffer = new EqualizerEffect(new EqualizerSettings(gains)).Apply(buffer);
        }

        // Kompressor arbeitet auf einem einheitlichen Pegel, damit die Schwelle bei jeder Aufnahme gleich greift.
        buffer = new LoudnessNormalizeEffect(-16, 0).Apply(buffer);
        var (threshold, ratio, attack, release) = CompressorFor(Style);
        var mix = Enumerable.Repeat(100.0, buffer.Channels).ToArray();
        buffer = new CompressorEffect(new CompressorSettings(mix, threshold, ratio, attack, release)).Apply(buffer);
        buffer = new LoudnessNormalizeEffect(TargetLufs, ceilingDbtp).Apply(buffer);
        LastLoudness = (before, Loudness.Measure(buffer).IntegratedLufs);
        return buffer;
    }
}

/// <summary>
/// Atemgeräusche leiser: Atmer sind leise, rauschartige Stellen (viele Nulldurchgänge, kein Grundton) zwischen Gesang oder
/// Sprache. Sie werden gefunden und um einige dB abgesenkt – nicht entfernt, damit es natürlich bleibt.
/// </summary>
public sealed class BreathReductionEffect(double reductionDb = 10, double sensitivity = 5) : IAudioEffect
{
    private const double FrameSeconds = 0.01;

    public double ReductionDb { get; } = Math.Clamp(reductionDb, 3, 40);

    public string Name => $"Atemgeräusche leiser (-{ReductionDb:0} dB)";

    public int LastCount { get; private set; }

    public AudioBuffer Apply(AudioBuffer input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var mono = NoiseProfile.Mono(input);
        int hop = Math.Max(1, (int)(FrameSeconds * input.SampleRate));
        int frames = mono.Length / hop;
        if (frames < 10)
        {
            LastCount = 0;
            return input;
        }

        var rms = new double[frames];
        var zcr = new double[frames];
        for (int f = 0; f < frames; f++)
        {
            double sum = 0;
            int crossings = 0;
            for (int i = f * hop; i < (f + 1) * hop; i++)
            {
                sum += mono[i] * mono[i];
                if (i > f * hop && (mono[i] >= 0) != (mono[i - 1] >= 0))
                {
                    crossings++;
                }
            }

            rms[f] = 10 * Math.Log10((sum / hop) + 1e-12);
            zcr[f] = (double)crossings / hop;
        }

        // Bezugspegel = typische Lautstärke von Gesang/Sprache (90. Perzentil)
        double reference = rms.Order().ElementAt((int)(frames * 0.9));
        double s = Math.Clamp(sensitivity, 1, 10);
        double upper = reference - 14 + s;          // Atmer liegen deutlich unter der Stimme …
        double lower = reference - 50;             // … aber über der Stille
        double zcrMin = 0.32 - (s * 0.015);        // rauschartig
        var isBreath = new bool[frames];
        for (int f = 0; f < frames; f++)
        {
            isBreath[f] = rms[f] < upper && rms[f] > lower && zcr[f] > zcrMin;
        }

        var gain = Enumerable.Repeat(1.0, frames).ToArray();
        double reduced = Decibels.ToGain(-ReductionDb);
        int count = 0;
        int minFrames = (int)(0.08 / FrameSeconds), maxFrames = (int)(1.2 / FrameSeconds);
        for (int f = 0; f < frames;)
        {
            if (!isBreath[f])
            {
                f++;
                continue;
            }

            int end = f;
            while (end + 1 < frames && isBreath[end + 1])
            {
                end++;
            }

            int length = end - f + 1;
            if (length >= minFrames && length <= maxFrames)
            {
                for (int k = f; k <= end; k++)
                {
                    gain[k] = reduced;
                }

                count++;
            }

            f = end + 1;
        }

        LastCount = count;
        if (count == 0)
        {
            return input;
        }

        // Sanfte Übergänge (Verstärkung je Sample linear zwischen den Rahmenmitten, zusätzlich 3 Rahmen geglättet)
        var smooth = new double[frames];
        for (int f = 0; f < frames; f++)
        {
            double sum = 0;
            int n = 0;
            for (int k = Math.Max(0, f - 2); k <= Math.Min(frames - 1, f + 2); k++)
            {
                sum += gain[k];
                n++;
            }

            smooth[f] = sum / n;
        }

        int channels = input.Channels;
        var output = input.Samples.ToArray();
        for (int i = 0; i < input.FrameCount; i++)
        {
            double pos = Math.Clamp(((double)i / hop) - 0.5, 0, frames - 1);
            int a = (int)pos;
            int b = Math.Min(frames - 1, a + 1);
            float g = (float)(smooth[a] + ((smooth[b] - smooth[a]) * (pos - a)));
            for (int c = 0; c < channels; c++)
            {
                output[(i * channels) + c] *= g;
            }
        }

        return new AudioBuffer(output, input.SampleRate, channels);
    }
}
