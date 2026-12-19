using MusicWorker.Core.Analysis;
using MusicWorker.Core.Audio;
using MusicWorker.Core.Dsp;

namespace MusicWorker.Core.Tests;

public class PracticeTests
{
    private const int Rate = 44100;

    private static AudioBuffer Sine(double frequency, double seconds, int channels = 2, double amplitude = 0.5)
    {
        int frames = (int)(seconds * Rate);
        var data = new float[frames * channels];
        for (int i = 0; i < frames; i++)
        {
            float v = (float)(amplitude * Math.Sin(2 * Math.PI * frequency * i / Rate));
            for (int c = 0; c < channels; c++)
            {
                data[(i * channels) + c] = v;
            }
        }

        return new AudioBuffer(data, Rate, channels);
    }

    private static float[] ReadAll(PracticeReader reader, int channels, int max = Rate * 30)
    {
        var all = new List<float>();
        var block = new float[1024 * channels];
        while (all.Count < max * channels)
        {
            int n = reader.Read(block);
            if (n == 0)
            {
                break;
            }

            all.AddRange(block.AsSpan(0, n).ToArray());
        }

        return [.. all];
    }

    /// <summary>Frequenz über Nulldurchgänge (Kanal 0), ohne Rand.</summary>
    private static double Frequency(float[] samples, int channels)
    {
        int frames = samples.Length / channels;
        int from = frames / 5, to = frames * 4 / 5, crossings = 0;
        for (int i = from + 1; i < to; i++)
        {
            if (samples[(i - 1) * channels] < 0 && samples[i * channels] >= 0)
            {
                crossings++;
            }
        }

        return crossings * (double)Rate / (to - from);
    }

    [Fact]
    public void Half_tempo_doubles_length_and_keeps_pitch()
    {
        var input = Sine(440, 1);
        var output = ReadAll(new PracticeReader(input, 0, input.FrameCount, 0.5, 0), 2);
        Assert.InRange(output.Length / 2, Rate * 1.95, Rate * 2.05);
        Assert.InRange(Frequency(output, 2), 430, 450);
    }

    [Fact]
    public void Faster_tempo_shortens_and_keeps_pitch()
    {
        var input = Sine(330, 2, channels: 1);
        var output = ReadAll(new PracticeReader(input, 0, input.FrameCount, 1.5, 0), 1);
        Assert.InRange(output.Length, Rate * 2 / 1.5 * 0.97, Rate * 2 / 1.5 * 1.05);
        Assert.InRange(Frequency(output, 1), 322, 338);
    }

    [Fact]
    public void Pitch_up_an_octave_keeps_length()
    {
        var input = Sine(220, 1.5, channels: 1);
        var output = ReadAll(new PracticeReader(input, 0, input.FrameCount, 1, 12), 1);
        Assert.InRange(output.Length, Rate * 1.5 * 0.97, Rate * 1.5 * 1.03);
        Assert.InRange(Frequency(output, 1), 430, 450);
    }

    [Fact]
    public void Slower_and_lower_together()
    {
        var input = Sine(440, 1, channels: 1);
        var output = ReadAll(new PracticeReader(input, 0, input.FrameCount, 0.75, -2), 1);
        Assert.InRange(output.Length, Rate / 0.75 * 0.97, Rate / 0.75 * 1.05);
        Assert.InRange(Frequency(output, 1), 440 * Math.Pow(2, -2 / 12.0) - 8, 440 * Math.Pow(2, -2 / 12.0) + 8);
    }

    [Fact]
    public void Output_keeps_level_without_dropouts()
    {
        var input = Sine(440, 1, channels: 1, amplitude: 0.5);
        var output = ReadAll(new PracticeReader(input, 0, input.FrameCount, 0.7, 0), 1);
        // In jedem 10-ms-Block (ohne Rand) muss der Pegel ungefähr stimmen – keine Löcher, keine Verdopplung
        for (int start = 2205; start + 441 < output.Length - 4410; start += 441)
        {
            float peak = 0;
            for (int i = start; i < start + 441; i++)
            {
                peak = Math.Max(peak, Math.Abs(output[i]));
            }

            Assert.InRange(peak, 0.35f, 0.65f);
        }
    }

    [Fact]
    public void Loop_repeats_region_and_seek_jumps()
    {
        var input = Sine(440, 2, channels: 1);
        var reader = new PracticeReader(input, 22050, 44100, 0.8, 0, loop: true);
        var output = ReadAll(reader, 1, max: Rate * 3);
        Assert.True(output.Length >= Rate * 3); // läuft in der Schleife weiter
        Assert.True(reader.Loop);
        reader.Loop = false;
        var rest = ReadAll(reader, 1);
        Assert.True(rest.Length < Rate, "ohne Schleife endet die Wiedergabe am Bereichsende");

        reader.Seek(60000); // außerhalb des Bereichs → bis zum Dateiende
        Assert.Equal(input.FrameCount, reader.EndFrame);
        var tail = ReadAll(reader, 1);
        Assert.InRange(tail.Length, (input.FrameCount - 60000) / 0.8 * 0.95, (input.FrameCount - 60000) / 0.8 * 1.05);
    }

    // ── Akkorde ──

    private static AudioBuffer Chords(params (int Root, bool Minor)[] chords)
    {
        const double seconds = 1.0;
        int per = (int)(seconds * Rate);
        var data = new float[per * chords.Length];
        for (int n = 0; n < chords.Length; n++)
        {
            var (root, minor) = chords[n];
            int[] pitches = [36 + root, 48 + root, 48 + root + (minor ? 3 : 4), 48 + root + 7, 60 + root];
            for (int i = 0; i < per; i++)
            {
                double t = i / (double)Rate;
                double env = Math.Min(1, t * 50) * Math.Exp(-t * 1.5);
                double v = 0;
                foreach (int p in pitches)
                {
                    double f = 440 * Math.Pow(2, (p - 69) / 12.0);
                    v += Math.Sin(2 * Math.PI * f * t) + (0.4 * Math.Sin(4 * Math.PI * f * t)) + (0.2 * Math.Sin(6 * Math.PI * f * t));
                }

                data[(n * per) + i] = (float)(v * env * 0.08);
            }
        }

        return new AudioBuffer(data, Rate, 1);
    }

    [Fact]
    public void Detects_a_simple_progression()
    {
        // Am – F – C – G
        var audio = Chords((9, true), (5, false), (0, false), (7, false));
        var chords = ChordDetector.Detect(audio);
        Assert.Equal("Am | F | C | G", ChordDetector.Describe(chords));
        // Wechsel ungefähr an den Sekundengrenzen
        var f = chords.First(c => c.Name == "F");
        Assert.InRange(f.StartFrame, Rate * 0.75, Rate * 1.25);
    }

    [Fact]
    public void Detects_minor_and_sharp_chords_with_beat_grid()
    {
        var audio = Chords((1, true), (11, true), (4, false), (4, false));
        var chords = ChordDetector.Detect(audio, new TempoResult(120, 0, 1));
        Assert.Equal("C#m | Hm | E", ChordDetector.Describe(chords));
        Assert.All(chords, c => Assert.Equal(0, c.StartFrame % (Rate / 2)));
    }

    [Fact]
    public void Silence_has_no_chord()
    {
        var silence = new AudioBuffer(new float[Rate * 2], Rate, 1);
        var chords = ChordDetector.Detect(silence);
        Assert.All(chords, c => Assert.False(c.IsChord));
        Assert.Equal(string.Empty, ChordDetector.Describe(chords));
    }

    // ── Taktraster ──

    [Fact]
    public void Beat_grid_snaps_and_counts_bars()
    {
        var grid = new BeatGrid(120, 1000, 4, Rate); // ein Schlag = 22050 Frames
        Assert.Equal(22050, grid.BeatFrames, 3);
        Assert.Equal(1000 + 22050, grid.Snap(20000, 10_000_000));
        Assert.Equal(1000, grid.Snap(5000, 10_000_000));
        Assert.Equal(0, grid.Snap(-30000, 10_000_000));
        Assert.True(grid.IsDownbeat(4));
        Assert.False(grid.IsDownbeat(5));
        Assert.Equal(2, grid.BarOfBeat(4));
        Assert.Equal(0, grid.BarOfBeat(-1));
        var beats = grid.BeatsBetween(0, 100000).ToList();
        Assert.Equal(5, beats.Count);
        Assert.Equal(1000, beats[0].Frame);

        var (start, end) = grid.Bars(100000, 2, 10_000_000); // Schlag 4 → Takt 2 beginnt bei Schlag 4
        Assert.Equal(1000 + (4 * 22050), start);
        Assert.Equal(1000 + (12 * 22050), end);
    }
}
