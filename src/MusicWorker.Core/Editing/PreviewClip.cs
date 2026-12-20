using MusicWorker.Core.Analysis;
using MusicWorker.Core.Audio;
using MusicWorker.Core.Dsp;

namespace MusicWorker.Core.Editing;

/// <summary>Kurzer Vorschau-Ausschnitt (z. B. 30 Sekunden fürs Handy oder als Hörprobe) mit Ein- und Ausblenden.</summary>
public static class PreviewClip
{
    /// <summary>
    /// Sucht einen guten Startpunkt: den Beginn des ersten Refrains (wenn Songteile bekannt sind), sonst die lauteste Stelle
    /// (Fenster mit der höchsten mittleren Energie). Der Ausschnitt passt immer ganz in die Aufnahme.
    /// </summary>
    public static long FindStart(AudioBuffer buffer, double seconds, IReadOnlyList<SongSection>? sections = null)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        long length = (long)(seconds * buffer.SampleRate);
        long latest = Math.Max(0, buffer.FrameCount - length);
        if (sections?.FirstOrDefault(s => s.Name.StartsWith("Refrain", StringComparison.Ordinal)) is { } chorus)
        {
            return Math.Min(chorus.StartFrame, latest);
        }

        // Energie je Sekunde, dann gleitendes Fenster
        var mono = NoiseProfile.Mono(buffer);
        int second = buffer.SampleRate;
        int blocks = mono.Length / second;
        int window = Math.Max(1, (int)Math.Round(seconds));
        if (blocks <= window)
        {
            return 0;
        }

        var energy = new double[blocks];
        for (int b = 0; b < blocks; b++)
        {
            double sum = 0;
            for (int i = b * second; i < (b + 1) * second; i++)
            {
                sum += mono[i] * mono[i];
            }

            energy[b] = sum;
        }

        double current = energy.Take(window).Sum(), best = current;
        int bestStart = 0;
        for (int b = 1; b + window <= blocks; b++)
        {
            current += energy[b + window - 1] - energy[b - 1];
            if (current > best * 1.0001)
            {
                best = current;
                bestStart = b;
            }
        }

        return Math.Min((long)bestStart * second, latest);
    }

    /// <summary>Schneidet den Ausschnitt aus und blendet ein und aus.</summary>
    public static AudioBuffer Make(AudioBuffer buffer, long start, double seconds, double fadeIn = 0.5, double fadeOut = 2)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        int s = (int)Math.Clamp(start, 0, Math.Max(0, buffer.FrameCount - 1));
        int length = (int)Math.Min(buffer.FrameCount - s, (long)(seconds * buffer.SampleRate));
        return BatchProcessor.FadeEnds(buffer.Slice(s, length), fadeIn, fadeOut);
    }
}
