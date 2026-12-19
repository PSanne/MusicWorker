using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicWorker.App.Services;
using MusicWorker.Core.Analysis;
using MusicWorker.Core.Audio;
using MusicWorker.Core.Editing;
using NAudio.Wave;

namespace MusicWorker.App.ViewModels;

/// <summary>Üben im Editor: Übungsmodus (live Tempo/Tonhöhe), Akkorde erkennen, Taktraster.</summary>
public partial class MainViewModel
{
    private static readonly int[] BeatsPerBarChoices = [2, 3, 4, 5, 6, 7, 12];

    /// <summary>Wiedergabe-Tempo im Übungsmodus in Prozent (25 – 200, 100 = Original).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PracticeTempoText), nameof(IsPracticeActive), nameof(PracticeText))]
    private double _practiceTempo = 100;

    /// <summary>Tonhöhe im Übungsmodus in Halbtönen (-12 … +12).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PracticeSemitonesText), nameof(IsPracticeActive), nameof(PracticeText))]
    private double _practiceSemitones;

    /// <summary>Erkannte Akkorde der geöffneten Datei (null = nicht erkannt).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasChords))]
    [NotifyCanExecuteChangedFor(nameof(ChordsToMarkersCommand))]
    private IReadOnlyList<ChordSegment>? _chords;

    /// <summary>Taktraster der geöffneten Datei (null = noch keins).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VisibleBeatGrid))]
    private BeatGrid? _beatGrid;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VisibleBeatGrid))]
    private bool _isBeatGridVisible;

    /// <summary>Beim Markieren auf Schläge einrasten.</summary>
    [ObservableProperty]
    private bool _snapToBeats;

    private AudioBuffer? _chordsBuffer;
    private string? _gridFile;

    public string PracticeTempoText => string.Format(CultureInfo.CurrentCulture, "{0:0} %", PracticeTempo);

    public string PracticeSemitonesText => PracticeSemitones == 0
        ? "±0"
        : PracticeSemitones.ToString("+0.#;-0.#", CultureInfo.CurrentCulture);

    public bool IsPracticeActive => Math.Abs(PracticeTempo - 100) > 0.01 || Math.Abs(PracticeSemitones) > 0.01;

    /// <summary>Kurzbeschreibung für die Statuszeile, z. B. „Üben: 75 %, -2 Halbtöne“.</summary>
    public string PracticeText => !IsPracticeActive
        ? string.Empty
        : string.Format(CultureInfo.CurrentCulture, "Üben: {0}{1}", PracticeTempoText,
            Math.Abs(PracticeSemitones) > 0.01 ? $", {PracticeSemitonesText} Halbtöne" : string.Empty);

    public bool HasChords => Chords is { Count: > 0 };

    /// <summary>Das Raster, das die Wellenform zeichnet (nur wenn eingeblendet).</summary>
    public BeatGrid? VisibleBeatGrid => IsBeatGridVisible ? BeatGrid : null;

    private double PlaybackTempo => Math.Clamp(PracticeTempo, 25, 200) / 100;

    partial void OnPracticeTempoChanged(double value) => RestartPracticePlayback();

    partial void OnPracticeSemitonesChanged(double value) => RestartPracticePlayback();

    /// <summary>Tempo und Tonhöhe ändern sich während der Wiedergabe: an derselben Stelle neu starten.</summary>
    private void RestartPracticePlayback()
    {
        if (!HasAudio || _playback.State == PlaybackState.Stopped)
        {
            return;
        }

        bool paused = _playback.State == PlaybackState.Paused;
        int frame = _playback.CurrentFrame;
        var selection = Selection;
        int end = selection.IsEmpty ? Buffer.FrameCount : selection.End;
        int loopStart = selection.IsEmpty ? 0 : selection.Start;
        if (frame >= end || frame < (selection.IsEmpty ? 0 : selection.Start))
        {
            frame = loopStart;
        }

        try
        {
            _playback.Play(Buffer, frame, end, IsLooping, AttachLiveEqualizer, loopStart, PlaybackTempo, PracticeSemitones);
            if (paused)
            {
                _playback.Pause();
            }
        }
        catch (Exception ex)
        {
            _dialogs.ShowError($"Die Wiedergabe konnte nicht gestartet werden.\n\n{ex.Message}");
        }
    }

    [RelayCommand]
    private void PracticeSlower() => PracticeTempo = Math.Max(25, Math.Round((PracticeTempo - 5) / 5) * 5);

    [RelayCommand]
    private void PracticeFaster() => PracticeTempo = Math.Min(200, Math.Round((PracticeTempo + 5) / 5) * 5);

    [RelayCommand]
    private void PracticeLower() => PracticeSemitones = Math.Max(-12, PracticeSemitones - 1);

    [RelayCommand]
    private void PracticeHigher() => PracticeSemitones = Math.Min(12, PracticeSemitones + 1);

    /// <summary>Übungsmodus zurücksetzen: Originaltempo und -tonhöhe.</summary>
    [RelayCommand]
    private void ResetPractice()
    {
        PracticeTempo = 100;
        PracticeSemitones = 0;
    }

    /// <summary>Übungsmodus einstellen (Dialog) – Tempo, Tonhöhe und Schleife.</summary>
    [RelayCommand(CanExecute = nameof(CanUseAudio))]
    private void SetupPractice()
    {
        var values = _dialogs.AskParameters(new ParameterRequest(
            "Übungsmodus",
            "Spielt beim Üben langsamer oder schneller und auf Wunsch in einer anderen Tonart – live, die Datei bleibt unverändert. " +
            "Tipp: Eine schwierige Stelle markieren und die Schleife (Strg+L) einschalten – sie wird dann endlos wiederholt.",
            [
                new SliderParameter("Tempo", 25, 200, PracticeTempo, 5, "%", "100 % = Original. 75 % ist ein guter Anfang für schwierige Stellen."),
                new SliderParameter("Tonhöhe", -12, 12, PracticeSemitones, 1, "Halbtöne", "Zum Beispiel -1 für Gitarren, die einen Halbton tiefer gestimmt sind."),
                new ChoiceParameter("Schleife", ["Aus", "Ein – Auswahl endlos wiederholen"], IsLooping ? 1 : 0),
            ]));
        if (values is null)
        {
            return;
        }

        PracticeTempo = values[0];
        PracticeSemitones = values[1];
        IsLooping = values[2] > 0.5;
        StatusText = IsPracticeActive ? $"{PracticeText} – gilt für jede Wiedergabe im Editor." : "Übungsmodus aus: Originaltempo und -tonhöhe.";
    }

    // ───────────── Akkorde ─────────────

    /// <summary>Akkorde der ganzen Datei erkennen und über der Wellenform anzeigen.</summary>
    [RelayCommand(CanExecute = nameof(CanUseAudio))]
    private async Task DetectChordsAsync()
    {
        var buffer = Buffer;
        IsBusy = true;
        StatusText = "Akkorde werden erkannt …";
        try
        {
            var grid = BeatGrid;
            var tempo = grid is null ? null : new TempoResult(grid.Bpm, grid.FirstBeatFrame / buffer.SampleRate, 1);
            var chords = await Task.Run(() => ChordDetector.Detect(buffer, tempo ?? MusicAnalysis.DetectTempo(buffer)));
            _chordsBuffer = buffer;
            Chords = chords;
            string progression = ChordDetector.Describe(chords);
            StatusText = string.IsNullOrEmpty(progression)
                ? "Keine Akkorde erkannt (zu leise oder keine Harmonien)."
                : $"Akkorde: {Shorten(progression)}";
        }
        catch (Exception ex)
        {
            StatusText = "Die Akkorderkennung ist fehlgeschlagen.";
            _dialogs.ShowError($"Die Akkorde konnten nicht erkannt werden.\n\n{ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void HideChords()
    {
        Chords = null;
        _chordsBuffer = null;
    }

    /// <summary>Setzt an jedem Akkordwechsel einen Marker mit dem Akkordnamen.</summary>
    [RelayCommand(CanExecute = nameof(HasChords))]
    private void ChordsToMarkers()
    {
        if (Chords is null)
        {
            return;
        }

        int count = 0;
        foreach (var chord in Chords.Where(c => c.IsChord))
        {
            _editor.AddMarker(chord.StartFrame, chord.Name);
            count++;
        }

        StatusText = $"{count} Akkord-Marker gesetzt.";
    }

    private static string Shorten(string text) => text.Length <= 160 ? text : text[..157] + " …";

    // ───────────── Taktraster ─────────────

    partial void OnIsBeatGridVisibleChanged(bool value)
    {
        if (value && BeatGrid is null && HasAudio)
        {
            _ = DetectBeatGridAsync();
        }
    }

    partial void OnBeatGridChanged(BeatGrid? value) => _gridFile = FileName;

    private async Task DetectBeatGridAsync()
    {
        var buffer = Buffer;
        IsBusy = true;
        StatusText = "Tempo wird für das Taktraster erkannt …";
        try
        {
            var tempo = await Task.Run(() => MusicAnalysis.DetectTempo(buffer));
            BeatGrid = tempo is null
                ? new BeatGrid(120, 0, 4, buffer.SampleRate)
                : BeatGrid.FromTempo(tempo, buffer.SampleRate);
            StatusText = tempo is null
                ? "Kein gleichmäßiger Rhythmus erkannt – das Raster steht auf 120 BPM. Unter „Taktraster einstellen …“ lässt es sich anpassen."
                : string.Format(CultureInfo.CurrentCulture, "Taktraster: {0:0.#} BPM, {1}/4-Takt. Passt etwas nicht? „Taktraster einstellen …“", BeatGrid.Bpm, BeatGrid.BeatsPerBar);
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Tempo, Taktart und Lage des ersten Schlags von Hand einstellen.</summary>
    [RelayCommand(CanExecute = nameof(CanUseAudio))]
    private async Task SetupBeatGridAsync()
    {
        if (BeatGrid is null)
        {
            await DetectBeatGridAsync();
        }

        var grid = BeatGrid ?? new BeatGrid(120, 0, 4, Buffer.SampleRate);
        double firstMs = grid.FirstBeatFrame / grid.SampleRate * 1000 % (grid.BeatFrames / grid.SampleRate * 1000);
        int barIndex = Math.Max(0, Array.IndexOf(BeatsPerBarChoices, grid.BeatsPerBar));
        var values = _dialogs.AskParameters(new ParameterRequest(
            "Taktraster einstellen",
            "Das Raster zeigt Takte und Schläge über der Wellenform. Mit „Am Raster einrasten“ springen Auswahl-Ränder auf die Schläge (Alt gedrückt halten = frei markieren).",
            [
                new SliderParameter("Tempo", 40, 240, Math.Round(grid.Bpm, 1), 0.1, "BPM", "Schläge pro Minute. Tipp: Halbes/doppeltes Tempo, wenn die Linien zu dicht oder zu weit sind."),
                new ChoiceParameter("Taktart", BeatsPerBarChoices.Select(b => $"{b}/4").ToList(), barIndex, "Schläge pro Takt."),
                new SliderParameter("Erster Schlag bei", 0, Math.Round(grid.BeatFrames / grid.SampleRate * 1000), Math.Round(firstMs), 1, "ms",
                    "Verschiebt das ganze Raster, bis die Linien auf den Schlägen liegen."),
                new ChoiceParameter("Taktanfang", ["Wie erkannt", "Einen Schlag später", "Zwei Schläge später", "Drei Schläge später"], 0,
                    "Liegt die „1“ falsch, hier verschieben."),
            ]));
        if (values is null)
        {
            return;
        }

        double bpm = values[0];
        int beatsPerBar = BeatsPerBarChoices[(int)values[1]];
        double beatFrames = 60.0 / bpm * grid.SampleRate;
        double first = (values[2] / 1000 * grid.SampleRate) + ((int)values[3] * beatFrames);
        BeatGrid = new BeatGrid(bpm, first, beatsPerBar, grid.SampleRate);
        IsBeatGridVisible = true;
        StatusText = string.Format(CultureInfo.CurrentCulture, "Taktraster: {0:0.#} BPM, {1}/4-Takt.", bpm, beatsPerBar);
    }

    /// <summary>Markiert ganze Takte ab dem Takt, in dem der Cursor steht (Parameter: Anzahl Takte).</summary>
    [RelayCommand(CanExecute = nameof(CanUseAudio))]
    private async Task SelectBarsAsync(string? bars)
    {
        if (BeatGrid is null)
        {
            await DetectBeatGridAsync();
        }

        if (BeatGrid is null)
        {
            return;
        }

        int count = int.TryParse(bars, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? Math.Clamp(n, 1, 64) : 4;
        int from = Selection.Start;
        var (start, end) = BeatGrid.Bars(from, count, Buffer.FrameCount);
        if (end <= start)
        {
            return;
        }

        IsBeatGridVisible = true;
        _editor.Selection = new SelectionRange(start, end);
        long bar = BeatGrid.BarOfBeat(BeatGrid.NearestBeat(start));
        StatusText = count == 1 ? $"Takt {bar} markiert." : $"Takte {bar} – {bar + count - 1} markiert. Mit der Schleife (Strg+L) wiederholst du sie endlos.";
    }

    /// <summary>Nach Änderungen an der Datei: Akkorde passen nicht mehr, ein neues Stück braucht ein neues Raster.</summary>
    private void RefreshPracticeAnalysis()
    {
        if (Chords is not null && !ReferenceEquals(_chordsBuffer, Buffer))
        {
            Chords = null;
            _chordsBuffer = null;
        }

        if (BeatGrid is not null && (_gridFile != FileName || BeatGrid.SampleRate != Buffer.SampleRate))
        {
            BeatGrid = null;
            if (IsBeatGridVisible && HasAudio)
            {
                _ = DetectBeatGridAsync();
            }
        }
    }
}
