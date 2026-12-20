using MusicWorker.Core.Analysis;
using MusicWorker.Core.Audio;
using MusicWorker.Core.Dsp;
using MusicWorker.Core.Editing;
using MusicWorker.Core.Notes;

namespace MusicWorker.Core.Tests;

public class UnderstandTests
{
    private const int Rate = 22050;

    [Fact]
    public void Speed_trainer_steps_up_and_stops_at_target()
    {
        var trainer = new SpeedTrainer(70, 5, 90, 2);
        Assert.Equal(70, trainer.TempoAfter(0));
        Assert.Equal(70, trainer.TempoAfter(1));
        Assert.Equal(75, trainer.TempoAfter(2));
        Assert.Equal(90, trainer.TempoAfter(100));
        Assert.True(trainer.IsFinished(8));
        Assert.False(trainer.IsFinished(7));
        Assert.Equal(80, new SpeedTrainer(100, 10, 80).TempoAfter(2)); // auch abwärts möglich
    }

    [Fact]
    public void Lyrics_are_assigned_to_markers_in_order()
    {
        var markers = new[] { new Marker("M2", 2000), new Marker("M1", 1000) };
        var (named, assigned) = LyricsTools.Assign(markers, LyricsTools.Lines("Erste Zeile\n\n Zweite \nDritte\r\n"));
        Assert.Equal(2, assigned);
        Assert.Equal("Erste Zeile", named[0].Name);
        Assert.Equal(1000, named[0].Frame);
        Assert.Equal("Zweite / Dritte", named[1].Name);
        Assert.Equal(-1, LyricsTools.CurrentIndex(named, 500));
        Assert.Equal(0, LyricsTools.CurrentIndex(named, 1500));
        Assert.Equal(1, LyricsTools.CurrentIndex(named, 9999));
    }

    [Fact]
    public void Melody_is_transcribed_to_notes()
    {
        // C4 – E4 – G4 – C5, je eine halbe Sekunde (bei 120 BPM = eine Achtel? nein: 0,5 s = eine Viertel)
        int[] pitches = [60, 64, 67, 72];
        int per = Rate / 2;
        var data = new float[per * pitches.Length];
        for (int n = 0; n < pitches.Length; n++)
        {
            double hz = 440 * Math.Pow(2, (pitches[n] - 69) / 12.0);
            for (int i = 0; i < per; i++)
            {
                double env = Math.Min(1, Math.Min(i, per - i) / (0.01 * Rate));
                data[(n * per) + i] = (float)(0.4 * env * Math.Sin(2 * Math.PI * hz * i / Rate));
            }
        }

        var notes = MelodyTranscriber.Transcribe(new AudioBuffer(data, Rate, 1), 120);
        Assert.Equal(pitches, notes.Select(n => n.Pitch).ToArray());
        for (int n = 0; n < notes.Count; n++)
        {
            Assert.InRange(notes[n].Start, (n * 480) - 120, (n * 480) + 120);
            Assert.InRange(notes[n].Length, 240, 600);
        }
    }

    private static float[] Chords(double seconds, double amplitude, params int[][] chords)
    {
        // Akkordwechsel alle 2 Sekunden, wie in echten Liedern
        int frames = (int)(seconds * Rate);
        var data = new float[frames];
        int per = 2 * Rate;
        for (int block = 0; block * per < frames; block++)
        {
            foreach (int midi in chords[block % chords.Length])
            {
                double hz = 440 * Math.Pow(2, (midi - 69) / 12.0);
                for (int i = 0; i < per && (block * per) + i < frames; i++)
                {
                    data[(block * per) + i] += (float)(amplitude / 3 * Math.Sin(2 * Math.PI * hz * i / Rate));
                }
            }
        }

        return data;
    }

    [Fact]
    public void Song_sections_are_found_and_named()
    {
        int[] am = [57, 60, 64], f = [53, 57, 60], c = [48, 52, 55], g = [55, 59, 62], e = [52, 56, 59], d = [50, 54, 57];
        var intro = Chords(8, 0.15, e, d);
        var verse = Chords(16, 0.2, am, f);
        var chorus = Chords(16, 0.6, c, g);
        float[] song = [.. intro, .. verse, .. chorus, .. verse, .. chorus, .. intro];
        var sections = SongStructure.Detect(new AudioBuffer(song, Rate, 1));
        var text = SongStructure.Describe(sections) + " @ " + string.Join(",", sections.Select(x => (x.StartFrame / (double)Rate).ToString("0")));
        Assert.True(text.StartsWith("Intro · Strophe 1 · Refrain 1 · Strophe 2 · Refrain 2 · Outro @"), text);
        Assert.True(true, text);
        double[] expected = [0, 8, 24, 40, 56, 72];
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.InRange(sections[i].StartFrame / (double)Rate, expected[i] - 1.5, expected[i] + 1.5);
        }
    }
}
