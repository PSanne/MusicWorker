using MusicWorker.Core.Audio;
using MusicWorker.Core.Dsp;

namespace MusicWorker.Core.Notes;

/// <summary>
/// Melodie in Noten umwandeln: verfolgt die Tonhöhe einer einstimmigen Aufnahme (Gesang, Pfeifen, eine Gitarrenlinie)
/// und macht aus gleichbleibenden Abschnitten Noten. Für Akkorde oder volle Mischungen ist das nicht gedacht.
/// </summary>
public static class MelodyTranscriber
{
    private const double HopSeconds = 0.01;

    /// <param name="bpm">Tempo, in dem die Noten notiert werden.</param>
    /// <param name="quantizeTicks">Raster zum Einrasten (0 = nicht einrasten; 120 = Sechzehntel).</param>
    /// <param name="minNoteSeconds">Kürzere Abschnitte gelten als Gleiten zwischen zwei Tönen.</param>
    public static IReadOnlyList<Note> Transcribe(AudioBuffer buffer, double bpm, int quantizeTicks = 120, double minNoteSeconds = 0.07)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        var track = PitchDetector.Track(buffer, 70, 1100, HopSeconds);
        int count = track.Frames.Count;
        var midi = new int[count];
        for (int i = 0; i < count; i++)
        {
            var frame = track.Frames[i];
            midi[i] = frame.IsVoiced ? (int)Math.Round(frame.Midi) : -1;
        }

        // Ausreißer glätten: Median über 5 Werte (stimmlose Stellen bleiben stimmlos)
        var smooth = new int[count];
        for (int i = 0; i < count; i++)
        {
            if (midi[i] < 0)
            {
                smooth[i] = -1;
                continue;
            }

            var window = new List<int>();
            for (int k = Math.Max(0, i - 2); k <= Math.Min(count - 1, i + 2); k++)
            {
                if (midi[k] >= 0)
                {
                    window.Add(midi[k]);
                }
            }

            window.Sort();
            smooth[i] = window[window.Count / 2];
        }

        double hop = (double)track.HopFrames / buffer.SampleRate;
        double ticksPerSecond = bpm / 60 * MusicalTime.TicksPerQuarter;
        int minFrames = Math.Max(1, (int)Math.Round(minNoteSeconds / hop));
        var notes = new List<Note>();
        int start = 0;
        while (start < count)
        {
            int pitch = smooth[start];
            int end = start;
            while (end + 1 < count && smooth[end + 1] == pitch)
            {
                end++;
            }

            if (pitch is >= 0 and <= 127 && end - start + 1 >= minFrames)
            {
                long tick = (long)Math.Round(start * hop * ticksPerSecond);
                long endTick = (long)Math.Round((end + 1) * hop * ticksPerSecond);
                if (quantizeTicks > 0)
                {
                    tick = (long)Math.Round((double)tick / quantizeTicks) * quantizeTicks;
                    endTick = Math.Max(tick + quantizeTicks, (long)Math.Round((double)endTick / quantizeTicks) * quantizeTicks);
                }

                // Gleiche Tonhöhe direkt dahinter (nur kurz unterbrochen) → eine Note
                if (notes.Count > 0 && notes[^1].Pitch == pitch && tick - notes[^1].End <= Math.Max(quantizeTicks, 30))
                {
                    notes[^1] = notes[^1] with { Length = endTick - notes[^1].Start };
                }
                else if (notes.Count == 0 || tick >= notes[^1].End)
                {
                    notes.Add(new Note(pitch, tick, Math.Max(1, endTick - tick)));
                }
            }

            start = end + 1;
        }

        return notes;
    }
}
