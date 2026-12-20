using MusicWorker.Core.Analysis;
using MusicWorker.Core.Audio;
using MusicWorker.Core.Dsp;
using MusicWorker.Core.Editing;

namespace MusicWorker.Core.Tests;

public class FinishTests
{
    private const int Rate = 44100;

    private static float[] Tone(double seconds, double amplitude, double hz = 200) =>
        Enumerable.Range(0, (int)(seconds * Rate)).Select(i => (float)(amplitude * Math.Sin(2 * Math.PI * hz * i / Rate))).ToArray();

    private static float[] Noise(double seconds, double amplitude, int seed)
    {
        var random = new Random(seed);
        return Enumerable.Range(0, (int)(seconds * Rate)).Select(_ => (float)(amplitude * ((random.NextDouble() * 2) - 1))).ToArray();
    }

    private static double Rms(float[] x, int from, int to)
    {
        double sum = 0;
        for (int i = from; i < to; i++)
        {
            sum += x[i] * x[i];
        }

        return Math.Sqrt(sum / (to - from));
    }

    [Fact]
    public void Mastering_reaches_target_loudness_and_keeps_peaks_below_ceiling()
    {
        // leise, schwankende Aufnahme: laute und leise Abschnitte
        float[] data = [.. Tone(2, 0.01), .. Tone(2, 0.06), .. Tone(2, 0.016), .. Tone(2, 0.08)];
        var input = new AudioBuffer(data, Rate, 1);
        var effect = new MasteringEffect(MasteringStyle.Punchy, -14);
        var output = effect.Apply(input);
        var loudness = Loudness.Measure(output);
        Assert.InRange(loudness.IntegratedLufs, -14.8, -13.2);
        Assert.True(loudness.TruePeakDb <= -0.8, $"Spitze {loudness.TruePeakDb:0.0}");
        Assert.True(effect.LastLoudness.Before < -20);
        // verdichtet: Unterschied zwischen leisem und lautem Teil kleiner als vorher (vorher 18 dB)
        var o = output.Samples.ToArray();
        double diff = 20 * Math.Log10(Rms(o, 7 * Rate, 8 * Rate) / Rms(o, Rate / 2, Rate));
        Assert.True(diff < 16, $"Unterschied {diff:0.0} dB");
        Assert.Equal(output.FrameCount, input.FrameCount);
    }

    [Fact]
    public void Breaths_between_phrases_get_quieter_voice_stays()
    {
        float[] data = [.. Tone(1, 0.5), .. Noise(0.3, 0.06, 1), .. Tone(1, 0.5), .. Noise(0.3, 0.06, 2), .. Tone(1, 0.5)];
        var effect = new BreathReductionEffect(12);
        var output = effect.Apply(new AudioBuffer(data, Rate, 1)).Samples.ToArray();
        Assert.Equal(2, effect.LastCount);
        int b1 = Rate + (int)(0.1 * Rate), b2 = Rate + (int)(0.2 * Rate);
        double reduction = 20 * Math.Log10(Rms(output, b1, b2) / Rms(data, b1, b2));
        Assert.InRange(reduction, -13, -9);
        Assert.InRange(Rms(output, Rate / 4, Rate * 3 / 4) / Rms(data, Rate / 4, Rate * 3 / 4), 0.99, 1.01);
    }

    [Fact]
    public void Preview_prefers_chorus_then_loudest_part()
    {
        float[] data = [.. Tone(20, 0.1), .. Tone(10, 0.6), .. Tone(20, 0.1)];
        var buffer = new AudioBuffer(data, Rate, 1);
        Assert.Equal(20L * Rate, PreviewClip.FindStart(buffer, 10));
        var sections = new[] { new SongSection(0, 5 * Rate, "Intro", 'A'), new SongSection(5 * Rate, 30 * Rate, "Refrain 1", 'B') };
        Assert.Equal(5L * Rate, PreviewClip.FindStart(buffer, 10, sections));
        Assert.Equal(40L * Rate, PreviewClip.FindStart(buffer, 10, [new SongSection(45 * Rate, 50 * Rate, "Refrain 1", 'B')])); // passt ganz hinein
        var clip = PreviewClip.Make(buffer, 20L * Rate, 10);
        Assert.Equal(10 * Rate, clip.FrameCount);
        Assert.True(Math.Abs(clip.GetSample(clip.FrameCount - 1, 0)) < 0.001f);
    }

    [Fact]
    public void Editor_history_lists_steps()
    {
        var editor = new AudioEditor();
        editor.Load(new AudioBuffer(Tone(1, 0.5), Rate, 1));
        editor.Selection = new SelectionRange(0, 1000);
        editor.Delete();
        editor.Selection = new SelectionRange(0, 1000);
        editor.Delete();
        Assert.Equal(2, editor.UndoSteps.Count);
        editor.Undo();
        Assert.Single(editor.UndoSteps);
        Assert.Single(editor.RedoSteps);
    }
}
