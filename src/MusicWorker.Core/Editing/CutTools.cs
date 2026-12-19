using MusicWorker.Core.Audio;
using MusicWorker.Core.Effects;

namespace MusicWorker.Core.Editing;

/// <summary>
/// Werkzeuge für saubere Schnitte: kurze Überblendungen an Schnittstellen (gegen Knackser),
/// Pausen kürzen und das Aufteilen einer Aufnahme an Markern.
/// </summary>
public static class CutTools
{
    /// <summary>Länge der Mikro-Überblendung an Schnittstellen.</summary>
    public const double JoinFadeSeconds = 0.004;

    /// <summary>Frames der Mikro-Überblendung für eine Abtastrate.</summary>
    public static int JoinFrames(int sampleRate) => Math.Max(8, (int)(sampleRate * JoinFadeSeconds));

    /// <summary>Gleichmäßige Überblendkurve (0 → 1) mit gleicher Leistung an der Nahtstelle.</summary>
    public static float Fade(int index, int length) => (float)(0.5 - (0.5 * Math.Cos(Math.PI * (index + 0.5) / length)));

    /// <summary>
    /// Löschen mit Überblendung: Statt hart von <paramref name="start"/> nach <paramref name="end"/> zu springen,
    /// werden die Frames rund um die Naht weich von „davor“ nach „danach“ übergeblendet. Die Länge ist dieselbe wie
    /// beim harten Löschen. Liefert den zu ersetzenden Bereich und den Ersatz.
    /// </summary>
    public static (int Start, int Length, AudioBuffer Replacement) SmoothDelete(AudioBuffer buffer, int start, int end)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        int n = JoinFrames(buffer.SampleRate);
        int before = Math.Min(n, start);
        int after = Math.Min(n, buffer.FrameCount - end);
        int channels = buffer.Channels;
        int length = before + after;
        var source = buffer.Samples;
        var output = new float[length * channels];
        for (int j = 0; j < length; j++)
        {
            int a = start - before + j; // „davor“ läuft weiter (in den gelöschten Bereich hinein)
            int b = end - before + j;   // „danach“ beginnt schon etwas früher
            float w = Fade(j, length);
            for (int c = 0; c < channels; c++)
            {
                float va = a < buffer.FrameCount ? source[(a * channels) + c] : 0;
                float vb = b >= 0 ? source[(b * channels) + c] : 0;
                output[(j * channels) + c] = (va * (1 - w)) + (vb * w);
            }
        }

        return (start - before, (end - start) + length, new AudioBuffer(output, buffer.SampleRate, channels));
    }

    /// <summary>
    /// Einfügen mit Überblendung: Anfang und Ende des eingefügten Stücks werden kurz mit dem umgebenden Audio
    /// übergeblendet (<paramref name="start"/>/<paramref name="replacedLength"/> wie beim Einfügen). Die Länge bleibt gleich.
    /// </summary>
    public static AudioBuffer SmoothInsert(AudioBuffer buffer, int start, int replacedLength, AudioBuffer clip)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        ArgumentNullException.ThrowIfNull(clip);
        int channels = buffer.Channels;
        int n = Math.Min(JoinFrames(buffer.SampleRate), clip.FrameCount / 2);
        if (n < 2)
        {
            return clip;
        }

        var output = clip.Samples.ToArray();
        var source = buffer.Samples;
        int end = start + replacedLength;
        for (int j = 0; j < n; j++)
        {
            // Anfang: vom bisherigen Audio (das an der Einfügestelle weitergelaufen wäre) in das Stück
            int a = start + j;
            if (start > 0 && a < buffer.FrameCount)
            {
                float w = Fade(j, n);
                for (int c = 0; c < channels; c++)
                {
                    int i = (j * channels) + c;
                    output[i] = (source[(a * channels) + c] * (1 - w)) + (output[i] * w);
                }
            }

            // Ende: vom Stück in das Audio danach (das schon etwas früher beginnt)
            int b = end - n + j;
            if (end < buffer.FrameCount && b >= 0)
            {
                float w = Fade(j, n);
                int o = clip.FrameCount - n + j;
                for (int c = 0; c < channels; c++)
                {
                    int i = (o * channels) + c;
                    output[i] = (output[i] * (1 - w)) + (source[(b * channels) + c] * w);
                }
            }
        }

        return new AudioBuffer(output, buffer.SampleRate, channels);
    }

    /// <summary>Findet Pausen (leiser als <paramref name="thresholdDb"/>, mindestens <paramref name="minPauseSeconds"/> lang).</summary>
    public static IReadOnlyList<(int Start, int End)> FindPauses(AudioBuffer buffer, double thresholdDb = -45, double minPauseSeconds = 1)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        int window = Math.Max(1, buffer.SampleRate / 100); // 10 ms
        int channels = buffer.Channels;
        double limit = Decibels.ToGain(thresholdDb);
        limit *= limit;
        var source = buffer.Samples;
        var pauses = new List<(int, int)>();
        int pauseStart = -1;
        int minFrames = (int)(minPauseSeconds * buffer.SampleRate);
        for (int start = 0; start < buffer.FrameCount; start += window)
        {
            int frames = Math.Min(window, buffer.FrameCount - start);
            double sum = 0;
            for (int i = start * channels; i < (start + frames) * channels; i++)
            {
                sum += source[i] * (double)source[i];
            }

            bool quiet = sum / (frames * channels) < limit;
            if (quiet && pauseStart < 0)
            {
                pauseStart = start;
            }
            else if (!quiet && pauseStart >= 0)
            {
                if (start - pauseStart >= minFrames)
                {
                    pauses.Add((pauseStart, start));
                }

                pauseStart = -1;
            }
        }

        if (pauseStart >= 0 && buffer.FrameCount - pauseStart >= minFrames)
        {
            pauses.Add((pauseStart, buffer.FrameCount));
        }

        return pauses;
    }

    /// <summary>
    /// Kürzt alle Pausen auf <paramref name="keepSeconds"/>: Von jeder gefundenen Pause bleiben Anfang und Ende je zur
    /// Hälfte stehen, die Mitte fällt weg (weich übergeblendet). Pausen am Anfang und Ende der Datei werden auch gekürzt.
    /// </summary>
    public static (AudioBuffer Result, int Count, int RemovedFrames) ShortenPauses(AudioBuffer buffer, double thresholdDb = -45,
        double minPauseSeconds = 1, double keepSeconds = 0.5)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        int keep = (int)(Math.Max(0, Math.Min(keepSeconds, minPauseSeconds)) * buffer.SampleRate);
        var cuts = FindPauses(buffer, thresholdDb, minPauseSeconds)
            .Select(p => (Start: p.Start + (keep / 2), End: p.End - (keep - (keep / 2))))
            .Where(c => c.End > c.Start)
            .ToList();
        if (cuts.Count == 0)
        {
            return (buffer, 0, 0);
        }

        int channels = buffer.Channels;
        int removed = cuts.Sum(c => c.End - c.Start);
        var output = new float[(buffer.FrameCount - removed) * channels];
        var source = buffer.Samples;
        int write = 0;
        int read = 0;
        int n = JoinFrames(buffer.SampleRate);
        foreach (var (start, end) in cuts)
        {
            source.Slice(read * channels, (start - read) * channels).CopyTo(output.AsSpan(write * channels));
            write += start - read;
            // Naht: die letzten n Frames vor dem Schnitt mit den n Frames vor dem Ende überblenden
            int fade = Math.Min(n, Math.Min(start - read, write));
            for (int j = 0; j < fade; j++)
            {
                int o = write - fade + j;
                int b = end - fade + j;
                float w = Fade(j, fade);
                for (int c = 0; c < channels; c++)
                {
                    output[(o * channels) + c] = (output[(o * channels) + c] * (1 - w)) + (source[(b * channels) + c] * w);
                }
            }

            read = end;
        }

        source[(read * channels)..].CopyTo(output.AsSpan(write * channels));
        return (new AudioBuffer(output, buffer.SampleRate, channels), cuts.Count, removed);
    }

    /// <summary>
    /// Abschnitte zwischen Markern: vom Anfang bis zum ersten Marker („Anfang“, nur wenn länger als
    /// <paramref name="minIntroSeconds"/>), dann je von Marker zu Marker, zuletzt bis zum Ende.
    /// </summary>
    public static IReadOnlyList<(int Start, int End, string Name)> SplitAtMarkers(AudioBuffer buffer, IReadOnlyList<Marker> markers,
        double minIntroSeconds = 1)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        ArgumentNullException.ThrowIfNull(markers);
        var sorted = markers.Where(m => m.Frame > 0 && m.Frame < buffer.FrameCount).OrderBy(m => m.Frame).ToList();
        var parts = new List<(int, int, string)>();
        int first = sorted.Count > 0 ? (int)sorted[0].Frame : buffer.FrameCount;
        if (first >= minIntroSeconds * buffer.SampleRate || sorted.Count == 0)
        {
            parts.Add((0, first, sorted.Count == 0 ? "Ganze Aufnahme" : "Anfang"));
        }

        for (int i = 0; i < sorted.Count; i++)
        {
            int start = (int)sorted[i].Frame;
            int end = i + 1 < sorted.Count ? (int)sorted[i + 1].Frame : buffer.FrameCount;
            if (end > start)
            {
                parts.Add((start, end, string.IsNullOrWhiteSpace(sorted[i].Name) ? $"Teil {i + 1}" : sorted[i].Name.Trim()));
            }
        }

        return parts;
    }

    /// <summary>Macht einen Text zum gültigen Dateinamen (verbotene Zeichen werden ersetzt).</summary>
    public static string SafeFileName(string name)
    {
        var invalid = new HashSet<char>(System.IO.Path.GetInvalidFileNameChars().Concat(['<', '>', ':', '"', '/', '\\', '|', '?', '*']));
        var chars = name.Select(ch => invalid.Contains(ch) || char.IsControl(ch) ? '_' : ch).ToArray();
        string result = new string(chars).Trim().TrimEnd('.');
        return string.IsNullOrEmpty(result) ? "Teil" : result;
    }
}

/// <summary>Pausen kürzen als Effekt (wirkt auf Auswahl oder ganze Datei, ändert die Länge).</summary>
public sealed class ShortenPausesEffect(double thresholdDb = -45, double minPauseSeconds = 1, double keepSeconds = 0.5) : IAudioEffect
{
    public string Name => $"Pausen kürzen (über {minPauseSeconds:0.#} s auf {keepSeconds:0.##} s)";

    /// <summary>Wie viele Pausen beim letzten Anwenden gekürzt wurden.</summary>
    public int LastCount { get; private set; }

    /// <summary>Wie viele Frames beim letzten Anwenden entfernt wurden.</summary>
    public int LastRemovedFrames { get; private set; }

    public AudioBuffer Apply(AudioBuffer input)
    {
        var (result, count, removed) = CutTools.ShortenPauses(input, thresholdDb, minPauseSeconds, keepSeconds);
        LastCount = count;
        LastRemovedFrames = removed;
        return result;
    }
}
