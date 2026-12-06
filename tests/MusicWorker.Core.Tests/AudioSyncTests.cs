using MusicWorker.Core.Analysis;
using MusicWorker.Core.Audio;
using MusicWorker.Core.Dsp;

namespace MusicWorker.Core.Tests;

public class AudioSyncTests
{
    private const int Rate = 44100;

    /// <summary>Musikähnliches Testsignal: Töne mit Obertönen und Ausklang, dazu Schlagzeug-Rauschen.</summary>
    private static float[] Music(double seconds, int seed, int rate = Rate)
    {
        var random = new Random(seed);
        int frames = (int)(seconds * rate);
        var data = new float[frames];
        double t = 0;
        while (t < seconds)
        {
            double length = 0.15 + (random.NextDouble() * 0.45);
            double frequency = 110 * Math.Pow(2, random.Next(0, 36) / 12.0);
            int start = (int)(t * rate);
            int count = Math.Min(frames - start, (int)(length * 1.5 * rate));
            for (int i = 0; i < count; i++)
            {
                double time = i / (double)rate;
                double envelope = Math.Exp(-time * 4);
                double value = 0;
                for (int h = 1; h <= 4; h++)
                {
                    value += Math.Sin(2 * Math.PI * frequency * h * time) / h;
                }

                data[start + i] += (float)(0.2 * envelope * value);
            }

            if (random.NextDouble() < 0.4)
            {
                int hit = Math.Min(frames - start, rate / 20);
                for (int i = 0; i < hit; i++)
                {
                    data[start + i] += (float)(0.3 * Math.Exp(-i / (rate * 0.01)) * ((random.NextDouble() * 2) - 1));
                }
            }

            t += length;
        }

        return data;
    }

    private static AudioBuffer Part(float[] source, double from, double seconds, int rate = Rate)
    {
        int start = (int)Math.Round(from * rate);
        int count = Math.Min(source.Length - start, (int)(seconds * rate));
        return new AudioBuffer(source.AsSpan(start, count).ToArray(), rate, 1);
    }

    /// <summary>Andere Aufnahme derselben Musik: leiser, dumpfer, mit Raumecho und Rauschen, in Stereo.</summary>
    private static AudioBuffer OtherMicrophone(AudioBuffer input, int seed)
    {
        var random = new Random(seed);
        int rate = input.SampleRate;
        int echo = rate * 23 / 1000;
        var output = new float[input.FrameCount * 2];
        double low = 0;
        for (int f = 0; f < input.FrameCount; f++)
        {
            double x = input.GetSample(f, 0) + (f >= echo ? 0.4 * input.GetSample(f - echo, 0) : 0);
            low += 0.3 * (x - low);
            double noise = 0.01 * ((random.NextDouble() * 2) - 1);
            output[f * 2] = (float)((0.3 * low) + noise);
            output[(f * 2) + 1] = (float)((0.25 * low) - noise);
        }

        return new AudioBuffer(output, rate, 2);
    }

    [Fact]
    public void FindsLaterStartDespiteDifferentMicrophone()
    {
        var music = Music(40, seed: 1);
        var reference = Part(music, 0, 40);
        var other = OtherMicrophone(Part(music, 3.217, 30), seed: 2);

        var result = AudioSync.Analyze(reference, other);

        Assert.InRange(result.Offset.TotalSeconds, 3.217 - 0.001, 3.217 + 0.001);
        Assert.True(result.IsReliable, $"Sicherheit {result.Confidence:0.00}");
        Assert.False(result.HasDrift);
    }

    [Fact]
    public void FindsEarlierStartAsNegativeOffset()
    {
        var music = Music(40, seed: 3);
        var reference = Part(music, 5.5, 30);
        var other = OtherMicrophone(Part(music, 0, 25), seed: 4);

        var result = AudioSync.Analyze(reference, other);

        Assert.InRange(result.Offset.TotalSeconds, -5.5 - 0.001, -5.5 + 0.001);
        Assert.True(result.IsReliable);
    }

    [Fact]
    public void WorksAcrossSampleRates()
    {
        var music = Music(30, seed: 5);
        var reference = Part(music, 0, 30);
        var other = AudioConversion.Resample(Part(music, 1.25, 25), 48000);

        var result = AudioSync.Analyze(reference, other);

        Assert.InRange(result.Offset.TotalSeconds, 1.25 - 0.001, 1.25 + 0.001);
    }

    [Fact]
    public void DetectsAndCorrectsDrift()
    {
        var music = Music(130, seed: 7);
        var reference = Part(music, 0, 130);
        // Das zweite Gerät läuft 200 ppm schneller: Seine Aufnahme ist entsprechend kürzer.
        var other = Resampler.ChangeSpeed(Part(music, 2, 120), 1.0002);

        var result = AudioSync.Analyze(reference, other);

        Assert.True(result.HasDrift);
        Assert.InRange(result.DriftPpm, 190, 210);
        Assert.InRange(result.Offset.TotalSeconds, 2 - 0.002, 2 + 0.002);

        // Nach dem Ausgleich liegt auch das Ende genau: kein Versatz mehr messbar.
        var corrected = AudioSync.CorrectDrift(other, result);
        int start = (int)Math.Round(result.Offset.TotalSeconds * Rate);
        var aligned = Part(music, 0, 130);
        var shifted = new float[aligned.FrameCount];
        for (int f = 0; f < corrected.FrameCount && f + start < shifted.Length; f++)
        {
            shifted[f + start] = corrected.GetSample(f, 0);
        }

        var check = AudioSync.Analyze(aligned, new AudioBuffer(shifted, Rate, 1), detectDrift: true);
        Assert.InRange(check.Offset.TotalSeconds, -0.002, 0.002);
        Assert.False(check.HasDrift, $"Restdrift {check.DriftPpm:0.0} ppm");
    }

    [Fact]
    public void UnrelatedRecordingsAreNotReliable()
    {
        var reference = Part(Music(30, seed: 11), 0, 30);
        var other = Part(Music(30, seed: 12), 0, 20);

        var result = AudioSync.Analyze(reference, other);

        Assert.False(result.IsReliable, $"Sicherheit {result.Confidence:0.00}");
    }

    [Fact]
    public void TooShortGivesNoResult()
    {
        var reference = Part(Music(5, seed: 13), 0, 5);
        var other = new AudioBuffer(new float[100], Rate, 1);

        Assert.Equal(0, AudioSync.Analyze(reference, other).Confidence);
    }
}
