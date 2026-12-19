using MusicWorker.Core.Audio;
using MusicWorker.Core.Dsp;

namespace MusicWorker.Core.Tests;

public class RepairTests
{
    private const int Rate = 44100;

    private static float[] Sine(double hz, double amplitude, int frames) =>
        Enumerable.Range(0, frames).Select(i => (float)(amplitude * Math.Sin(2 * Math.PI * hz * i / Rate))).ToArray();

    private static double Error(float[] a, float[] b, double scale = 1)
    {
        double sum = 0;
        for (int i = 0; i < a.Length; i++)
        {
            sum += Math.Pow(a[i] - (b[i] * scale), 2);
        }

        return Math.Sqrt(sum / a.Length);
    }

    /// <summary>Pegel einer Frequenz (Goertzel-ähnlich über Korrelation).</summary>
    private static double Level(float[] x, double hz)
    {
        double re = 0, im = 0;
        int start = x.Length / 4; // Einschwingen auslassen
        for (int i = start; i < x.Length; i++)
        {
            re += x[i] * Math.Cos(2 * Math.PI * hz * i / Rate);
            im += x[i] * Math.Sin(2 * Math.PI * hz * i / Rate);
        }

        return 2 * Math.Sqrt((re * re) + (im * im)) / (x.Length - start);
    }

    [Fact]
    public void Declip_reconstructs_clipped_peaks_closer_to_original()
    {
        var original = Sine(220, 1.4, Rate);
        var clipped = original.Select(v => Math.Clamp(v, -1f, 1f)).ToArray();
        var effect = new DeclipEffect(0.98, preventClipping: false);
        var repaired = effect.Apply(new AudioBuffer(clipped, Rate, 1)).Samples.ToArray();
        Assert.True(effect.RepairedRuns > 300, $"Läufe: {effect.RepairedRuns}");
        double before = Error(original, clipped);
        double after = Error(original, repaired);
        Assert.True(after < before * 0.5, $"vorher {before:F4}, nachher {after:F4}");
        Assert.True(repaired.Max() > 1.2f);
    }

    [Fact]
    public void Declip_prevents_new_clipping_and_reports_gain()
    {
        var clipped = Sine(220, 1.4, Rate / 2).Select(v => Math.Clamp(v, -0.9f, 0.9f)).ToArray();
        var effect = new DeclipEffect();
        var repaired = effect.Apply(new AudioBuffer(clipped, Rate, 1)).Samples.ToArray();
        Assert.True(repaired.Max(Math.Abs) <= 0.99f);
        Assert.True(effect.GainReductionDb > 0.5);
    }

    [Fact]
    public void Declip_leaves_clean_audio_alone()
    {
        var clean = Sine(440, 0.5, Rate / 2);
        var effect = new DeclipEffect();
        var result = effect.Apply(new AudioBuffer(clean, Rate, 1)).Samples.ToArray();
        Assert.Equal(0, effect.RepairedRuns);
        Assert.Equal(clean, result);
        Assert.True(DeclipEffect.ClippedShare(new AudioBuffer(clean, Rate, 1)) < 0.001);
    }

    private static float[] Hum(double f0, int frames)
    {
        var music = Sine(440, 0.3, frames);
        for (int k = 1; k <= 4; k++)
        {
            var h = Sine(f0 * k, 0.08 / k, frames);
            for (int i = 0; i < frames; i++)
            {
                music[i] += h[i];
            }
        }

        return music;
    }

    [Fact]
    public void Hum_removal_cuts_50hz_and_harmonics_but_keeps_music()
    {
        var input = Hum(50, Rate * 2);
        var effect = new HumRemovalEffect(HumFrequency.Hz50, 6);
        var output = effect.Apply(new AudioBuffer(input, Rate, 1)).Samples.ToArray();
        Assert.True(Level(output, 50) < Level(input, 50) * 0.1, $"50 Hz: {Level(output, 50):F4}");
        Assert.True(Level(output, 150) < Level(input, 150) * 0.1);
        Assert.InRange(Level(output, 440) / Level(input, 440), 0.95, 1.05);
    }

    [Theory]
    [InlineData(50)]
    [InlineData(60)]
    public void Hum_frequency_is_detected(double f0)
    {
        var input = new AudioBuffer(Hum(f0, Rate * 2), Rate, 1);
        Assert.Equal(f0, HumRemovalEffect.Detect(input));
        var effect = new HumRemovalEffect();
        effect.Apply(input);
        Assert.Equal(f0, effect.UsedFrequency);
    }
}
