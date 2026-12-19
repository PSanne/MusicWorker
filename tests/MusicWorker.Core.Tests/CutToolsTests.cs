using MusicWorker.Core.Audio;
using MusicWorker.Core.Editing;

namespace MusicWorker.Core.Tests;

public class CutToolsTests
{
    private const int Rate = 44100;

    private static AudioBuffer Constant(float value, int frames, int channels = 1) =>
        new(Enumerable.Repeat(value, frames * channels).ToArray(), Rate, channels);

    private static AudioBuffer Concat(params AudioBuffer[] parts) =>
        new(parts.SelectMany(p => p.Samples.ToArray()).ToArray(), Rate, parts[0].Channels);

    /// <summary>Größter Sprung zwischen zwei benachbarten Samples (Kanal 0) – ein Maß für Knackser.</summary>
    private static float MaxJump(AudioBuffer b)
    {
        float max = 0;
        for (int i = 1; i < b.FrameCount; i++)
        {
            max = Math.Max(max, Math.Abs(b.GetSample(i, 0) - b.GetSample(i - 1, 0)));
        }

        return max;
    }

    [Fact]
    public void Smooth_delete_removes_click_and_keeps_length()
    {
        // 100-Hz-Sinus; gelöscht wird ein Stück, das nicht in ganzen Schwingungen aufgeht → harter Sprung
        var audio = new AudioBuffer(Enumerable.Range(0, 25000).Select(i => (float)(0.8 * Math.Sin(2 * Math.PI * 100 * i / Rate))).ToArray(), Rate, 1);
        var hard = new AudioEditor();
        hard.Load(audio);
        hard.Selection = new SelectionRange(10000, 15000);
        hard.Delete();
        var smooth = new AudioEditor { SmoothEdits = true };
        smooth.Load(audio);
        smooth.Selection = new SelectionRange(10000, 15000);
        smooth.Delete();

        Assert.Equal(hard.Buffer.FrameCount, smooth.Buffer.FrameCount);
        Assert.True(MaxJump(hard.Buffer) > 0.5f, $"harter Sprung {MaxJump(hard.Buffer)}");
        Assert.True(MaxJump(smooth.Buffer) < 0.05f, $"Sprung {MaxJump(smooth.Buffer)}");
        // Weit weg von der Naht unverändert
        Assert.Equal(audio.GetSample(5000, 0), smooth.Buffer.GetSample(5000, 0));
        Assert.Equal(audio.GetSample(20000, 0), smooth.Buffer.GetSample(15000, 0));
        Assert.Equal(new SelectionRange(10000, 10000), smooth.Selection);

        smooth.Undo();
        Assert.Equal(audio.Samples.ToArray(), smooth.Buffer.Samples.ToArray());
    }

    [Fact]
    public void Smooth_paste_blends_both_seams()
    {
        var editor = new AudioEditor { SmoothEdits = true };
        editor.Load(Concat(Constant(-0.5f, 8000, 2)));
        editor.SetClipboard(Constant(0.9f, 4000, 2));
        editor.Selection = SelectionRange.Caret(3000);
        editor.Paste();
        Assert.Equal(12000, editor.Buffer.FrameCount);
        Assert.True(MaxJump(editor.Buffer) < 0.05f, $"Sprung {MaxJump(editor.Buffer)}");
        Assert.Equal(0.9f, editor.Buffer.GetSample(5000, 1), 3);
        Assert.Equal(new SelectionRange(3000, 7000), editor.Selection);
    }

    [Fact]
    public void Smooth_delete_at_file_edges_works()
    {
        var editor = new AudioEditor { SmoothEdits = true };
        editor.Load(Concat(Constant(0.3f, 1000), Constant(0.6f, 1000)));
        editor.Selection = new SelectionRange(0, 500);
        editor.Delete();
        Assert.Equal(1500, editor.Buffer.FrameCount);
        editor.Selection = new SelectionRange(1200, 1500);
        editor.Delete();
        Assert.Equal(1200, editor.Buffer.FrameCount);
        editor.Selection = new SelectionRange(0, 1200);
        editor.Delete();
        Assert.Equal(0, editor.Buffer.FrameCount);
    }

    [Fact]
    public void Finds_and_shortens_pauses()
    {
        var tone = Constant(0.5f, Rate);
        var pause = Constant(0.0005f, Rate * 3); // -66 dB
        var shortPause = Constant(0f, Rate / 2);
        var audio = Concat(tone, pause, tone, shortPause, tone);
        var pauses = CutTools.FindPauses(audio);
        Assert.Single(pauses);
        Assert.InRange(pauses[0].Start, Rate - 441, Rate + 441);

        var (result, count, removed) = CutTools.ShortenPauses(audio, keepSeconds: 0.5);
        Assert.Equal(1, count);
        Assert.InRange(removed, (int)(Rate * 2.45), (int)(Rate * 2.55));
        Assert.Equal(audio.FrameCount - removed, result.FrameCount);
        Assert.Equal(0.5f, result.GetSample(Rate / 2, 0));
        Assert.Equal(0.5f, result.GetSample(result.FrameCount - 100, 0));
    }

    [Fact]
    public void Shorten_pauses_effect_reports_counts()
    {
        var audio = Concat(Constant(0.5f, Rate), Constant(0f, Rate * 2), Constant(0.5f, Rate), Constant(0f, Rate * 2), Constant(0.5f, Rate));
        var effect = new ShortenPausesEffect(-45, 1, 0.25);
        var result = effect.Apply(audio);
        Assert.Equal(2, effect.LastCount);
        Assert.Equal(audio.FrameCount - effect.LastRemovedFrames, result.FrameCount);
        Assert.Contains("Pausen kürzen", effect.Name);
        Assert.Equal(0, CutTools.ShortenPauses(Constant(0.5f, Rate)).Count);
    }

    [Fact]
    public void Splits_at_markers()
    {
        var audio = Constant(0.1f, Rate * 10);
        var parts = CutTools.SplitAtMarkers(audio, [new Marker("Refrain", Rate * 6), new Marker("Strophe 1", Rate * 2), new Marker("", Rate * 8)]);
        Assert.Equal(4, parts.Count);
        Assert.Equal((0, Rate * 2, "Anfang"), parts[0]);
        Assert.Equal((Rate * 2, Rate * 6, "Strophe 1"), parts[1]);
        Assert.Equal("Refrain", parts[2].Name);
        Assert.Equal((Rate * 8, Rate * 10, "Teil 3"), parts[3]);

        // Ganz kurzer Anfang wird weggelassen
        var parts2 = CutTools.SplitAtMarkers(audio, [new Marker("A", 100)]);
        Assert.Single(parts2);
        Assert.Equal("Ganze Aufnahme", CutTools.SplitAtMarkers(audio, []).Single().Name);
        Assert.Equal("AC_DC_ Live_", CutTools.SafeFileName("AC/DC: Live?"));
    }
}
