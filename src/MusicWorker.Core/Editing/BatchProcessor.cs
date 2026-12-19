using MusicWorker.Core.Audio;
using MusicWorker.Core.Dsp;
using MusicWorker.Core.Effects;

namespace MusicWorker.Core.Editing;

/// <summary>Wie die Lautstärke in der Stapelverarbeitung angeglichen wird.</summary>
public enum BatchLevelMode
{
    /// <summary>Nicht verändern.</summary>
    None,

    /// <summary>Auf eine Spitze in dB normalisieren.</summary>
    Peak,

    /// <summary>Auf eine Lautheit in LUFS bringen (mit Obergrenze -1 dBTP).</summary>
    Loudness,
}

/// <summary>Bearbeitungskette, die die Stapelverarbeitung auf jede Datei anwendet – in dieser Reihenfolge.</summary>
/// <param name="TrimSilence">Stille am Anfang und Ende abschneiden.</param>
/// <param name="TrimThresholdDb">Was leiser ist, gilt als Stille.</param>
/// <param name="LevelMode">Lautstärke angleichen.</param>
/// <param name="LevelTarget">Ziel in dB (Spitze) bzw. LUFS.</param>
/// <param name="FadeInSeconds">Einblenden am Anfang (0 = aus).</param>
/// <param name="FadeOutSeconds">Ausblenden am Ende (0 = aus).</param>
public sealed record BatchOptions(
    bool TrimSilence = false,
    double TrimThresholdDb = -50,
    BatchLevelMode LevelMode = BatchLevelMode.None,
    double LevelTarget = -14,
    double FadeInSeconds = 0,
    double FadeOutSeconds = 0)
{
    /// <summary>Kurzbeschreibung der Kette, z. B. „Stille abschneiden → -14 LUFS → Ausblenden 2 s“.</summary>
    public string Describe()
    {
        var steps = new List<string>();
        if (TrimSilence)
        {
            steps.Add("Stille abschneiden");
        }

        if (LevelMode == BatchLevelMode.Peak)
        {
            steps.Add($"Spitze {LevelTarget:0.#} dB");
        }
        else if (LevelMode == BatchLevelMode.Loudness)
        {
            steps.Add($"{LevelTarget:0.#} LUFS");
        }

        if (FadeInSeconds > 0)
        {
            steps.Add($"Einblenden {FadeInSeconds:0.#} s");
        }

        if (FadeOutSeconds > 0)
        {
            steps.Add($"Ausblenden {FadeOutSeconds:0.#} s");
        }

        return steps.Count == 0 ? "nur umwandeln" : string.Join(" → ", steps);
    }
}

/// <summary>Wendet eine <see cref="BatchOptions"/>-Kette auf einen Puffer an (die Dateiarbeit erledigt die App).</summary>
public static class BatchProcessor
{
    public static AudioBuffer Process(AudioBuffer input, BatchOptions options)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(options);
        var buffer = input;
        if (options.TrimSilence)
        {
            buffer = TrimSilence(buffer, options.TrimThresholdDb);
        }

        buffer = options.LevelMode switch
        {
            BatchLevelMode.Peak => new NormalizeEffect(options.LevelTarget).Apply(buffer),
            BatchLevelMode.Loudness => new LoudnessNormalizeEffect(options.LevelTarget).Apply(buffer),
            _ => buffer,
        };
        return FadeEnds(buffer, options.FadeInSeconds, options.FadeOutSeconds);
    }

    /// <summary>Schneidet Stille am Anfang und Ende ab (lässt 50 ms Luft, damit nichts abrupt beginnt).</summary>
    public static AudioBuffer TrimSilence(AudioBuffer buffer, double thresholdDb = -50)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        float threshold = (float)Decibels.ToGain(thresholdDb);
        int channels = buffer.Channels;
        var samples = buffer.Samples;
        int first = -1, last = -1;
        for (int f = 0; f < buffer.FrameCount; f++)
        {
            for (int c = 0; c < channels; c++)
            {
                if (Math.Abs(samples[(f * channels) + c]) > threshold)
                {
                    if (first < 0)
                    {
                        first = f;
                    }

                    last = f;
                    break;
                }
            }
        }

        if (first < 0)
        {
            return buffer; // nur Stille – lieber nichts wegwerfen
        }

        int margin = buffer.SampleRate / 20;
        int start = Math.Max(0, first - margin);
        int end = Math.Min(buffer.FrameCount, last + 1 + margin);
        return start == 0 && end == buffer.FrameCount ? buffer : buffer.Slice(start, end - start);
    }

    /// <summary>Blendet am Anfang ein und am Ende aus (Kosinus-Kurve).</summary>
    public static AudioBuffer FadeEnds(AudioBuffer buffer, double fadeInSeconds, double fadeOutSeconds)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        int frames = buffer.FrameCount;
        int fadeIn = Math.Min(frames, (int)(Math.Max(0, fadeInSeconds) * buffer.SampleRate));
        int fadeOut = Math.Min(frames, (int)(Math.Max(0, fadeOutSeconds) * buffer.SampleRate));
        if (fadeIn == 0 && fadeOut == 0)
        {
            return buffer;
        }

        int channels = buffer.Channels;
        var output = buffer.Samples.ToArray();
        for (int f = 0; f < fadeIn; f++)
        {
            float gain = CutTools.Fade(f, fadeIn);
            for (int c = 0; c < channels; c++)
            {
                output[(f * channels) + c] *= gain;
            }
        }

        for (int k = 0; k < fadeOut; k++)
        {
            int f = frames - 1 - k;
            float gain = CutTools.Fade(k, fadeOut);
            for (int c = 0; c < channels; c++)
            {
                output[(f * channels) + c] *= gain;
            }
        }

        return new AudioBuffer(output, buffer.SampleRate, channels);
    }

    /// <summary>Zielpfad: gleicher Name im Zielordner mit neuer Endung; „(bearbeitet)“, falls er die Quelle überschriebe.</summary>
    public static string OutputPath(string source, string folder, string extension)
    {
        string name = Path.GetFileNameWithoutExtension(source);
        string path = Path.Combine(folder, name + extension);
        if (string.Equals(Path.GetFullPath(path), Path.GetFullPath(source), StringComparison.OrdinalIgnoreCase))
        {
            path = Path.Combine(folder, $"{name} (bearbeitet){extension}");
        }

        return path;
    }
}
