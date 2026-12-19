using MusicWorker.Core.Analysis;
using MusicWorker.Core.Audio;
using MusicWorker.Core.Dsp;
using MusicWorker.Core.Editing;

namespace MusicWorker.Core.Tests;

public class ComfortTests
{
    private const int Rate = 44100;

    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4, 5];

    private static AudioTags SampleTags => new()
    {
        Title = "Sommerlied", Artist = "Die Ämter", Album = "Live 2026", Year = "2026",
        Genre = "Pop", Track = "3", Comment = "Mit MusicWorker gemischt", Cover = Png,
    };

    private static AudioBuffer Tone(double seconds, double amplitude = 0.3, int channels = 2)
    {
        int frames = (int)(seconds * Rate);
        var data = new float[frames * channels];
        for (int f = 0; f < frames; f++)
        {
            for (int c = 0; c < channels; c++)
            {
                data[(f * channels) + c] = (float)(amplitude * Math.Sin(2 * Math.PI * 440 * f / Rate));
            }
        }

        return new AudioBuffer(data, Rate, channels);
    }

    private static string TempFile(string extension) => Path.Combine(Path.GetTempPath(), $"mwtag-{Guid.NewGuid():N}{extension}");

    private static void AssertText(AudioTags expected, AudioTags actual)
    {
        Assert.Equal(expected.Title, actual.Title);
        Assert.Equal(expected.Artist, actual.Artist);
        Assert.Equal(expected.Album, actual.Album);
        Assert.Equal(expected.Year, actual.Year);
        Assert.Equal(expected.Genre, actual.Genre);
        Assert.Equal(expected.Track, actual.Track);
        Assert.Equal(expected.Comment, actual.Comment);
    }

    [Fact]
    public void Flac_tags_and_cover_round_trip_and_audio_stays_readable()
    {
        string path = TempFile(".flac");
        try
        {
            var tone = Tone(0.5);
            FlacFile.Write(tone, path, 16);
            Assert.True(AudioTagFiles.Write(path, SampleTags));
            var read = AudioTagFiles.Read(path);
            AssertText(SampleTags, read);
            Assert.Equal(Png, read.Cover);
            Assert.Equal(tone.FrameCount, FlacFile.Read(path).FrameCount);

            // Erneut schreiben ersetzt die alten Tags statt sie zu verdoppeln
            Assert.True(AudioTagFiles.Write(path, new AudioTags { Title = "Neu" }));
            var again = AudioTagFiles.Read(path);
            Assert.Equal("Neu", again.Title);
            Assert.Equal("", again.Artist);
            Assert.Null(again.Cover);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Wav_info_round_trips_and_keeps_markers()
    {
        string path = TempFile(".wav");
        try
        {
            var tone = Tone(0.3, channels: 1);
            using (var stream = File.Create(path))
            {
                WriteWav16(tone, stream);
            }

            WavMarkers.Append(path, [new Marker("Strophe", 1000)]);
            Assert.True(AudioTagFiles.Write(path, SampleTags));
            AssertText(SampleTags, AudioTagFiles.Read(path));
            Assert.Null(AudioTagFiles.Read(path).Cover); // WAV kennt kein Cover
            var markers = WavMarkers.Read(path);
            Assert.Single(markers);
            Assert.Equal("Strophe", markers[0].Name);
            Assert.Equal(new FileInfo(path).Length - 8, BitConverter.ToUInt32(File.ReadAllBytes(path), 4));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Mp3_id3_tag_is_prepended_and_replaced()
    {
        string path = TempFile(".mp3");
        try
        {
            byte[] audio = [0xFF, 0xFB, 0x90, 0x64, 1, 2, 3, 4, 5, 6, 7, 8];
            File.WriteAllBytes(path, audio);
            Assert.True(AudioTagFiles.Write(path, SampleTags));
            var read = AudioTagFiles.Read(path);
            AssertText(SampleTags, read);
            Assert.Equal(Png, read.Cover);
            Assert.True(AudioTagFiles.Write(path, new AudioTags { Artist = "B" }));
            var bytes = File.ReadAllBytes(path);
            Assert.Equal(audio, bytes[^audio.Length..]); // MP3-Daten unverändert, alter Tag ersetzt
            Assert.Equal("B", AudioTagFiles.Read(path).Artist);
            Assert.Equal("", AudioTagFiles.Read(path).Title);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Ogg_gets_tags_while_encoding()
    {
        string path = TempFile(".ogg");
        try
        {
            OggVorbisFile.Write(Tone(0.5), path, SampleTags);
            var read = AudioTagFiles.Read(path);
            AssertText(SampleTags, read);
            Assert.Equal(Png, read.Cover);
            Assert.False(AudioTagFiles.CanWrite(path));
            Assert.True(AudioTagFiles.SupportsCover(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Empty_tags_or_unknown_format_write_nothing()
    {
        Assert.False(AudioTagFiles.Write("egal.mp3", AudioTags.Empty));
        Assert.False(AudioTagFiles.Write("egal.m4a", SampleTags));
        Assert.Equal("Die Ämter – Sommerlied", SampleTags.Summary);
        Assert.Equal("image/png", SampleTags.CoverMime);
    }

    private static void WriteWav16(AudioBuffer buffer, Stream stream)
    {
        using var w = new BinaryWriter(stream, System.Text.Encoding.ASCII, leaveOpen: true);
        int dataBytes = buffer.Samples.Length * 2;
        w.Write("RIFF"u8);
        w.Write(36 + dataBytes);
        w.Write("WAVEfmt "u8);
        w.Write(16);
        w.Write((short)1);
        w.Write((short)buffer.Channels);
        w.Write(buffer.SampleRate);
        w.Write(buffer.SampleRate * buffer.Channels * 2);
        w.Write((short)(buffer.Channels * 2));
        w.Write((short)16);
        w.Write("data"u8);
        w.Write(dataBytes);
        foreach (float s in buffer.Samples)
        {
            w.Write((short)(s * 32767));
        }
    }

    [Fact]
    public void Batch_chain_trims_levels_and_fades()
    {
        var silence = new float[Rate * 2]; // 1 s Stille in Stereo
        var tone = Tone(2);
        var input = new AudioBuffer([.. silence, .. tone.Samples.ToArray(), .. silence], Rate, 2);
        var options = new BatchOptions(TrimSilence: true, LevelMode: BatchLevelMode.Peak, LevelTarget: -1, FadeInSeconds: 0.5, FadeOutSeconds: 0.5);
        var result = BatchProcessor.Process(input, options);
        Assert.InRange(result.FrameCount, tone.FrameCount, tone.FrameCount + (Rate / 10) + 2);
        float peak = result.Samples.ToArray().Max(Math.Abs);
        Assert.InRange(Decibels.FromGain(peak), -1.1, -0.9);
        Assert.True(Math.Abs(result.GetSample(0, 0)) < 0.001f);
        Assert.True(Math.Abs(result.GetSample(result.FrameCount - 1, 0)) < 0.001f);
        Assert.Equal("Stille abschneiden → Spitze -1 dB → Einblenden 0.5 s → Ausblenden 0.5 s", options.Describe().Replace(',', '.'));
    }

    [Fact]
    public void Batch_loudness_target_and_output_path()
    {
        var result = BatchProcessor.Process(Tone(3, 0.05), new BatchOptions(LevelMode: BatchLevelMode.Loudness, LevelTarget: -16));
        Assert.InRange(Loudness.Measure(result).IntegratedLufs, -16.6, -15.4);
        string dir = Path.GetTempPath();
        Assert.Equal(Path.Combine(dir, "Lied.mp3"), BatchProcessor.OutputPath(Path.Combine(dir, "Lied.wav"), dir, ".mp3"));
        Assert.Equal(Path.Combine(dir, "Lied (bearbeitet).wav"), BatchProcessor.OutputPath(Path.Combine(dir, "Lied.wav"), dir, ".wav"));
        Assert.Equal("nur umwandeln", new BatchOptions().Describe());
    }

    private static AudioBuffer Noise(int seed, double tilt)
    {
        // Rosa-ähnliches Rauschen; tilt > 0 hebt die Höhen mit einem einfachen Hochpass-Anteil an
        var random = new Random(seed);
        int frames = Rate * 6;
        var data = new float[frames];
        double low = 0, previous = 0;
        for (int i = 0; i < frames; i++)
        {
            double white = (random.NextDouble() * 2) - 1;
            low = (0.98 * low) + (0.02 * white);
            double high = white - previous;
            previous = white;
            data[i] = (float)((low * 2) + (high * 0.1 * tilt) + (white * 0.05));
        }

        return new AudioBuffer(data, Rate, 1);
    }

    [Fact]
    public void Reference_comparison_suggests_more_highs_for_dull_mix()
    {
        var dull = Noise(1, 0.2);
        var bright = Noise(2, 3);
        var result = ReferenceComparison.Compare(dull, bright);
        int last = EqualizerSettings.BandFrequencies.Count - 1;
        Assert.True(result.SuggestedGainsDb[last - 1] > 2, string.Join(" ", result.SuggestedGainsDb));
        Assert.True(Math.Abs(result.SuggestedGainsDb[3]) < 1.5, string.Join(" ", result.SuggestedGainsDb));
        Assert.All(result.SuggestedGainsDb, g => Assert.InRange(g, -6, 6));
        Assert.Contains("anheben", result.Describe());
    }

    [Fact]
    public void Reference_comparison_of_same_material_needs_no_eq_but_matches_loudness()
    {
        var a = Noise(3, 1);
        var quieter = new AudioBuffer(a.Samples.ToArray().Select(s => s * 0.5f).ToArray(), Rate, 1);
        var result = ReferenceComparison.Compare(quieter, a);
        Assert.All(result.SuggestedGainsDb, g => Assert.InRange(g, -0.5, 0.5));
        Assert.InRange(result.ReferenceMatchGainDb, -6.3, -5.7);
        Assert.Contains("lauter", result.Describe());
    }
}
