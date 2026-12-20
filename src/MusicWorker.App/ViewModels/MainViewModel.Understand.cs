using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicWorker.App.Services;
using MusicWorker.Core.Analysis;
using MusicWorker.Core.Dsp;
using MusicWorker.Core.Editing;
using MusicWorker.Core.Notes;

namespace MusicWorker.App.ViewModels;

/// <summary>Üben &amp; Verstehen: Tempo-Trainer, Songteile erkennen, Melodie in Noten umwandeln, Liedtext mitlaufen lassen.</summary>
public sealed partial class MainViewModel
{
    // ───────────── Tempo-Trainer ─────────────

    /// <summary>Laufender Tempo-Trainer (null = aus).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSpeedTrainerActive))]
    [NotifyCanExecuteChangedFor(nameof(StopSpeedTrainerCommand))]
    private SpeedTrainer? _speedTrainer;

    private int _trainerLoops;

    public bool IsSpeedTrainerActive => SpeedTrainer is not null;

    [RelayCommand(CanExecute = nameof(CanUseAudio))]
    private void SetupSpeedTrainer()
    {
        var answer = _dialogs.AskParameters(new ParameterRequest(
            "Tempo-Trainer",
            "Die Schleife beginnt langsam und wird nach jedem Durchlauf ein Stück schneller – bis zum Ziel. " +
            "Markiere vorher die schwierige Stelle (am besten ganze Takte, z. B. mit „Takte markieren“). Ohne Auswahl läuft die ganze Datei.",
            [
                new SliderParameter("Start", 25, 150, 70, 5, "%"),
                new SliderParameter("Schritt", 1, 10, 2, 1, "%", "So viel schneller wird es pro Stufe."),
                new SliderParameter("Ziel", 50, 200, 100, 5, "%"),
                new SliderParameter("Durchläufe je Stufe", 1, 8, 1, 1, "", "Wie oft jedes Tempo gespielt wird, bevor es schneller wird."),
            ]));
        if (answer is null)
        {
            return;
        }

        StopPlayback();
        SpeedTrainer = new SpeedTrainer(answer[0], answer[1], answer[2], (int)Math.Round(answer[3]));
        _trainerLoops = 0;
        IsLooping = true;
        PracticeTempo = SpeedTrainer.Start;
        if (PlayCommand.CanExecute(null))
        {
            PlayCommand.Execute(null);
        }

        StatusText = $"Tempo-Trainer läuft: {SpeedTrainer.Describe()}.";
    }

    [RelayCommand(CanExecute = nameof(IsSpeedTrainerActive))]
    private void StopSpeedTrainer()
    {
        SpeedTrainer = null;
        StatusText = $"Tempo-Trainer beendet bei {PracticeTempoText}.";
    }

    /// <summary>Die Schleife hat einen Durchlauf beendet (wird von der Abspielanzeige erkannt).</summary>
    public void OnLoopCompleted()
    {
        if (SpeedTrainer is not { } trainer)
        {
            return;
        }

        _trainerLoops++;
        double tempo = trainer.TempoAfter(_trainerLoops);
        if (Math.Abs(tempo - PracticeTempo) > 0.01)
        {
            PracticeTempo = tempo;
        }

        StatusText = trainer.IsFinished(_trainerLoops)
            ? $"Tempo-Trainer: Ziel {tempo:0} % erreicht – super! 🎉"
            : $"Tempo-Trainer: {tempo:0} % (Durchlauf {_trainerLoops + 1})";
    }

    /// <summary>Erkennt in der Abspielanzeige, dass die Schleife an den Anfang zurückgesprungen ist.</summary>
    private void CheckLoopWrap(int previousFrame, int currentFrame)
    {
        if (IsLooping && previousFrame - currentFrame > Buffer.SampleRate / 4)
        {
            OnLoopCompleted();
        }

        if (IsLyricsVisible)
        {
            UpdateLyrics(currentFrame);
        }
    }

    // ───────────── Songteile ─────────────

    [RelayCommand(CanExecute = nameof(CanUseAudio))]
    private async Task DetectSongStructureAsync()
    {
        StopPlayback();
        IsBusy = true;
        StatusText = "Songteile werden gesucht …";
        try
        {
            var buffer = Buffer;
            var sections = await Task.Run(() => SongStructure.Detect(buffer));
            if (_editor.Markers.Count > 0 && _dialogs.Confirm(
                    $"Gefunden: {SongStructure.Describe(sections)}\n\nDie Datei hat schon {_editor.Markers.Count} Marker. Sollen sie durch die Songteile ersetzt werden?\n\n" +
                    "Ja = ersetzen · Nein = Songteile zusätzlich setzen", "Songteile erkennen"))
            {
                for (int i = _editor.Markers.Count - 1; i >= 0; i--)
                {
                    _editor.RemoveMarker(i);
                }
            }

            foreach (var section in sections)
            {
                _editor.AddMarker(section.StartFrame, section.Name);
            }

            StatusText = $"Songteile: {SongStructure.Describe(sections)} – als Marker gesetzt (Bild↑/Bild↓ springt).";
        }
        catch (Exception ex)
        {
            StatusText = "Songteile konnten nicht erkannt werden.";
            _dialogs.ShowError(ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    // ───────────── Melodie in Noten ─────────────

    [RelayCommand(CanExecute = nameof(CanUseAudio))]
    private async Task TranscribeMelodyAsync()
    {
        var answer = _dialogs.AskParameters(new ParameterRequest(
            "Melodie in Noten umwandeln",
            "Für einstimmige Aufnahmen: Gesang, Pfeifen, eine einzelne Gitarren- oder Flötenlinie. Bei Akkorden oder einer " +
            "ganzen Band wird das Ergebnis unbrauchbar – dann vorher die Stimme abtrennen (Tonhöhe & Spektrum → Stimme trennen). " +
            "Wirkt auf die Auswahl, ohne Auswahl auf die ganze Datei.",
            [
                new ChoiceParameter("Einrasten", ["Sechzehntel", "Achtel", "Nicht einrasten"], 0),
                new ChoiceParameter("Ergebnis", ["Als Notenspur ins Mischpult", "Als MIDI-Datei speichern"], 0),
            ]));
        if (answer is null)
        {
            return;
        }

        string? midiPath = null;
        if (answer[1] >= 0.5)
        {
            midiPath = _dialogs.ShowSaveFileDialog("MIDI-Datei (*.mid)|*.mid", Path.GetFileNameWithoutExtension(FileName) + " – Melodie.mid", "Melodie als MIDI speichern");
            if (midiPath is null)
            {
                return;
            }
        }

        int quantize = (int)Math.Round(answer[0]) switch { 0 => 120, 1 => 240, _ => 0 };
        StopPlayback();
        IsBusy = true;
        StatusText = "Melodie wird in Noten umgewandelt …";
        try
        {
            var input = HasSelection ? Buffer.Slice(Selection.Start, Selection.Length) : Buffer;
            double? gridBpm = BeatGrid?.Bpm;
            var (notes, bpm) = await Task.Run(() =>
            {
                double tempo = gridBpm ?? MusicAnalysis.DetectTempo(input)?.Bpm ?? 120;
                return (MelodyTranscriber.Transcribe(input, tempo, quantize), tempo);
            });
            if (notes.Count == 0)
            {
                StatusText = "Keine Melodie gefunden – ist die Aufnahme einstimmig und laut genug?";
                return;
            }

            string name = Path.GetFileNameWithoutExtension(FileName) + " – Melodie";
            if (midiPath is not null)
            {
                MidiFile.Write(midiPath, new MidiSong(bpm, 4, [new MidiTrackData(name, 0, 0, notes)]));
                StatusText = $"{notes.Count} Noten als MIDI gespeichert ({bpm:0} BPM).";
            }
            else
            {
                Mixer.AddNoteTrack(name, notes, bpm);
                StatusText = $"{notes.Count} Noten als Notenspur „{name}“ ins Mischpult gelegt ({bpm:0} BPM) – Doppelklick öffnet sie im Noten-Editor.";
            }
        }
        catch (Exception ex)
        {
            StatusText = "Umwandeln fehlgeschlagen.";
            _dialogs.ShowError(ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    // ───────────── Liedtext ─────────────

    /// <summary>Liedtext groß über der Wellenform mitlaufen lassen.</summary>
    [ObservableProperty]
    private bool _isLyricsVisible;

    [ObservableProperty]
    private string _currentLyric = "";

    [ObservableProperty]
    private string _nextLyric = "";

    partial void OnIsLyricsVisibleChanged(bool value) => UpdateLyrics(IsPlaying ? _playback.CurrentFrame : Selection.Start);

    private void UpdateLyrics(int frame)
    {
        var markers = _editor.Markers;
        int index = LyricsTools.CurrentIndex(markers, frame);
        string current = index >= 0 ? markers[index].Name : "";
        string next = index + 1 < markers.Count ? markers[index + 1].Name : "";
        if (current != CurrentLyric)
        {
            CurrentLyric = current;
        }

        if (next != NextLyric)
        {
            NextLyric = next;
        }
    }

    [RelayCommand(CanExecute = nameof(CanUseAudio))]
    private void AssignLyrics()
    {
        if (_editor.Markers.Count == 0)
        {
            _dialogs.ShowInfo(
                "Setze zuerst an jeder Zeile einen Marker: Abspielen und bei jedem Zeilenanfang die Taste M drücken. " +
                "Danach diesen Befehl wieder aufrufen und den Text einfügen – Zeile 1 kommt an Marker 1 usw.",
                "Liedtext an Marker verteilen");
            return;
        }

        string current = string.Join("\n", _editor.Markers.Select(m => m.Name).Where(n => !n.StartsWith("Marker ", StringComparison.Ordinal)));
        if (_dialogs.AskLongText("Liedtext an Marker verteilen",
                $"Füge den Liedtext ein – eine Zeile pro Marker ({_editor.Markers.Count} Marker). Leere Zeilen werden übersprungen.",
                current) is not { } text)
        {
            return;
        }

        var lines = LyricsTools.Lines(text);
        var (named, assigned) = LyricsTools.Assign(_editor.Markers, lines);
        for (int i = 0; i < named.Count; i++)
        {
            _editor.RenameMarker(i, named[i].Name);
        }

        IsLyricsVisible = assigned > 0;
        StatusText = lines.Count > _editor.Markers.Count
            ? $"{assigned} Zeilen verteilt – {(lines.Count - _editor.Markers.Count == 1 ? "1 übrige Zeile hängt" : $"{lines.Count - _editor.Markers.Count} übrige Zeilen hängen")} am letzten Marker."
            : $"{assigned} Zeilen an Marker verteilt – der Text läuft beim Abspielen mit.";
    }
}
