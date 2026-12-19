namespace MusicWorker.Core.Analysis;

/// <summary>
/// Taktraster einer Aufnahme: Tempo, Lage des ersten Schlags und Taktart. Liefert Schlag- und Taktpositionen
/// und rastet Positionen auf den nächsten Schlag ein.
/// </summary>
public sealed record BeatGrid(double Bpm, double FirstBeatFrame, int BeatsPerBar, int SampleRate)
{
    /// <summary>Frames pro Schlag.</summary>
    public double BeatFrames => 60.0 / Math.Clamp(Bpm, 20, 400) * SampleRate;

    /// <summary>Raster aus einer Tempo-Erkennung (der erste erkannte Schlag gilt als Taktanfang).</summary>
    public static BeatGrid FromTempo(TempoResult tempo, int sampleRate, int beatsPerBar = 4)
    {
        ArgumentNullException.ThrowIfNull(tempo);
        return new BeatGrid(tempo.Bpm, tempo.FirstBeatSeconds * sampleRate, Math.Clamp(beatsPerBar, 1, 16), sampleRate);
    }

    /// <summary>Nummer des Schlags an <paramref name="frame"/> (0 = erster Schlag, negativ davor), gerundet.</summary>
    public long NearestBeat(double frame) => (long)Math.Round((frame - FirstBeatFrame) / BeatFrames);

    /// <summary>Frame des Schlags Nummer <paramref name="beat"/>.</summary>
    public double FrameOfBeat(long beat) => FirstBeatFrame + (beat * BeatFrames);

    /// <summary>Rastet auf den nächsten Schlag ein (nie vor 0 und nie hinter <paramref name="maxFrame"/>).</summary>
    public int Snap(int frame, int maxFrame)
    {
        double snapped = FrameOfBeat(NearestBeat(frame));
        return (int)Math.Clamp(Math.Round(snapped), 0, maxFrame);
    }

    /// <summary>Taktnummer (ab 1) eines Schlags; Schläge vor dem ersten Takt gehören zu Takt 0 oder kleiner.</summary>
    public long BarOfBeat(long beat) => (long)Math.Floor(beat / (double)BeatsPerBar) + 1;

    /// <summary>Ist der Schlag der erste eines Takts?</summary>
    public bool IsDownbeat(long beat) => ((beat % BeatsPerBar) + BeatsPerBar) % BeatsPerBar == 0;

    /// <summary>Alle Schläge (Nummer, Frame) im Bereich.</summary>
    public IEnumerable<(long Beat, double Frame)> BeatsBetween(double fromFrame, double toFrame)
    {
        long first = (long)Math.Ceiling((fromFrame - FirstBeatFrame) / BeatFrames);
        for (long beat = first; ; beat++)
        {
            double frame = FrameOfBeat(beat);
            if (frame > toFrame)
            {
                yield break;
            }

            yield return (beat, frame);
        }
    }

    /// <summary>Bereich von <paramref name="bars"/> ganzen Takten ab dem Takt, in dem <paramref name="frame"/> liegt.</summary>
    public (int Start, int End) Bars(int frame, int bars, int maxFrame)
    {
        long beat = (long)Math.Floor((frame - FirstBeatFrame) / BeatFrames);
        long barStart = (long)Math.Floor(beat / (double)BeatsPerBar) * BeatsPerBar;
        int start = (int)Math.Clamp(Math.Round(FrameOfBeat(barStart)), 0, maxFrame);
        int end = (int)Math.Clamp(Math.Round(FrameOfBeat(barStart + ((long)bars * BeatsPerBar))), start, maxFrame);
        return (start, end);
    }
}
