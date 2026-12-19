using MusicWorker.Core.Audio;
using MusicWorker.Core.Dsp;

namespace MusicWorker.Core.Tests;

public class InstrumentSeparationTests
{
    private const int Rate = 44100;

    /// <summary>Kleiner „Song“: gehaltener Bass (82 Hz), gehaltener Gitarrenakkord (330/440 Hz mit Obertönen), Schlagzeug-Klicks.</summary>
    private static (AudioBuffer Mix, float[] Bass, float[] Guitar, float[] Drums) Song(double seconds = 3, int channels = 2)
    {
        int frames = (int)(seconds * Rate);
        var bass = new float[frames];
        var guitar = new float[frames];
        var drums = new float[frames];
        var random = new Random(7);
        for (int i = 0; i < frames; i++)
        {
            double t = i / (double)Rate;
            bass[i] = (float)(0.3 * Math.Sin(2 * Math.PI * 82 * t));
            guitar[i] = (float)((0.12 * Math.Sin(2 * Math.PI * 330 * t)) + (0.12 * Math.Sin(2 * Math.PI * 440 * t)) + (0.05 * Math.Sin(2 * Math.PI * 1320 * t)));
        }

        // Schläge alle 0,25 s: kurzes, breitbandiges Rauschen mit schnellem Abklingen
        for (int beat = (int)(0.1 * Rate); beat < frames; beat += Rate / 4)
        {
            for (int i = 0; i < 1500 && beat + i < frames; i++)
            {
                drums[beat + i] = (float)((random.NextDouble() * 2 - 1) * 0.6 * Math.Exp(-i / 250.0));
            }
        }

        var data = new float[frames * channels];
        for (int i = 0; i < frames; i++)
        {
            for (int c = 0; c < channels; c++)
            {
                data[(i * channels) + c] = bass[i] + guitar[i] + drums[i];
            }
        }

        return (new AudioBuffer(data, Rate, channels), bass, guitar, drums);
    }

    private static double Energy(ReadOnlySpan<float> samples)
    {
        double sum = 0;
        foreach (float s in samples)
        {
            sum += s * (double)s;
        }

        return sum;
    }

    /// <summary>Wie viel Energie eines Puffers auf eine Frequenz fällt (Projektion auf Sinus und Kosinus, Kanal 0).</summary>
    private static double ToneEnergy(AudioBuffer buffer, double frequency)
    {
        double sin = 0, cos = 0;
        for (int i = 0; i < buffer.FrameCount; i++)
        {
            double x = buffer.Samples[i * buffer.Channels];
            double phase = 2 * Math.PI * frequency * i / buffer.SampleRate;
            sin += x * Math.Sin(phase);
            cos += x * Math.Cos(phase);
        }

        return ((sin * sin) + (cos * cos)) / buffer.FrameCount;
    }

    [Fact]
    public void Parts_add_up_to_the_original()
    {
        var (mix, _, _, _) = Song();
        var parts = InstrumentSplitter.Split(mix);
        double maxError = 0;
        for (int i = 0; i < mix.Samples.Length; i++)
        {
            double sum = parts.Drums.Samples[i] + parts.Bass.Samples[i] + parts.Rest.Samples[i];
            maxError = Math.Max(maxError, Math.Abs(sum - mix.Samples[i]));
        }

        Assert.True(maxError < 1e-4, $"Abweichung {maxError}");
        Assert.Equal(mix.FrameCount, parts.Drums.FrameCount);
        Assert.Equal(2, parts.Bass.Channels);
    }

    [Fact]
    public void Neutral_rebalance_leaves_audio_unchanged()
    {
        var (mix, _, _, _) = Song(1.5, channels: 1);
        var output = InstrumentSplitter.Rebalance(mix, 1, 1, 1);
        for (int i = 0; i < mix.Samples.Length; i++)
        {
            Assert.True(Math.Abs(output.Samples[i] - mix.Samples[i]) < 1e-4);
        }
    }

    [Fact]
    public void Bass_tone_lands_in_bass_part_and_guitar_in_rest()
    {
        var (mix, _, _, _) = Song();
        var parts = InstrumentSplitter.Split(mix);
        double bassIn = ToneEnergy(mix, 82);
        double guitarIn = ToneEnergy(mix, 440);

        Assert.True(ToneEnergy(parts.Bass, 82) > 0.8 * bassIn, "Bass sollte fast ganz im Bass-Anteil sein");
        Assert.True(ToneEnergy(parts.Rest, 82) < 0.05 * bassIn, "Bass sollte kaum im Rest sein");
        Assert.True(ToneEnergy(parts.Rest, 440) > 0.8 * guitarIn, "Gitarre sollte fast ganz im Rest sein");
        Assert.True(ToneEnergy(parts.Bass, 440) < 0.05 * guitarIn, "Gitarre sollte kaum im Bass sein");
    }

    [Fact]
    public void Drum_hits_land_mostly_in_drum_part()
    {
        var (mix, _, _, drums) = Song();
        var parts = InstrumentSplitter.Split(mix);

        // Energie oberhalb der Töne (über 2 kHz) stammt nur vom Schlagzeug: Hochpass grob über Differenz
        static double HighEnergy(ReadOnlySpan<float> s, int channels)
        {
            double sum = 0;
            for (int i = channels * 2; i < s.Length; i += channels)
            {
                double d = s[i] - (2 * s[i - channels]) + s[i - (2 * channels)];
                sum += d * d;
            }

            return sum;
        }

        double inDrums = HighEnergy(parts.Drums.Samples, 2);
        double inRest = HighEnergy(parts.Rest.Samples, 2) + HighEnergy(parts.Bass.Samples, 2);
        Assert.True(inDrums > 4 * inRest, $"Schlagzeug {inDrums}, Rest {inRest}");

        // Und die Gesamtenergie des Schlagzeug-Anteils liegt in der Nähe der echten Schläge
        double truth = Energy(drums) * 2;
        double got = Energy(parts.Drums.Samples);
        Assert.InRange(got / truth, 0.4, 1.6);
    }

    [Fact]
    public void Turning_drums_off_removes_most_of_the_hits()
    {
        var (mix, _, _, _) = Song();
        var effect = new InstrumentBalanceEffect(InstrumentBalanceEffect.OffDb, 0, 0);
        var output = effect.Apply(mix);
        var (clean, _, _, _) = Song();
        var parts = InstrumentSplitter.Split(clean);

        // Ergebnis = Bass + Rest
        for (int i = 0; i < output.Samples.Length; i += 997)
        {
            Assert.True(Math.Abs(output.Samples[i] - (parts.Bass.Samples[i] + parts.Rest.Samples[i])) < 1e-4);
        }

        Assert.Contains("Schlagzeug aus", effect.Name);
        Assert.True(ToneEnergy(output, 440) > 0.8 * ToneEnergy(mix, 440), "Gitarre bleibt erhalten");
    }

    [Fact]
    public void Bass_louder_raises_only_the_bass()
    {
        var (mix, _, _, _) = Song(2, channels: 1);
        var output = new InstrumentBalanceEffect(0, 6, 0).Apply(mix);
        double bassRatio = ToneEnergy(output, 82) / ToneEnergy(mix, 82);
        double guitarRatio = ToneEnergy(output, 440) / ToneEnergy(mix, 440);
        Assert.InRange(bassRatio, 3.0, 4.5); // +6 dB ≈ 4-fache Energie
        Assert.InRange(guitarRatio, 0.8, 1.25);
    }

    [Fact]
    public void Empty_and_tiny_buffers_work()
    {
        var empty = new AudioBuffer([], Rate, 2);
        Assert.Equal(0, InstrumentSplitter.Split(empty).Rest.FrameCount);
        var tiny = new AudioBuffer([0.1f, 0.2f, -0.1f], Rate, 1);
        var output = InstrumentSplitter.Rebalance(tiny, 1, 1, 1);
        Assert.Equal(3, output.FrameCount);
        Assert.True(Math.Abs(output.Samples[1] - 0.2f) < 1e-4);
    }
}
