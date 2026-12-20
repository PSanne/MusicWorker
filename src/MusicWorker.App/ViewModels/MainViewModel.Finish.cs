using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicWorker.App.Audio;
using MusicWorker.App.Helpers;
using MusicWorker.App.Services;
using MusicWorker.Core.Analysis;
using MusicWorker.Core.Audio;
using MusicWorker.Core.Dsp;
using MusicWorker.Core.Editing;

namespace MusicWorker.App.ViewModels;

/// <summary>Klang &amp; Bedienung: Mastering-Assistent, Atemgeräusche, Vorher/Nachher, Vorschau-Ausschnitt, Verlauf, eigene Tastenkürzel.</summary>
public sealed partial class MainViewModel
{
    /// <summary>EQ-Vorschlag des letzten Referenz-Vergleichs (für das Mastering).</summary>
    private IReadOnlyList<double>? _lastReferenceGains;

    /// <summary>Die Datei, wie sie geöffnet wurde – für den Vorher/Nachher-Vergleich.</summary>
    private AudioBuffer? _originalBuffer;

    /// <summary>Lautheitsangeglichene Fassung von <see cref="_originalBuffer"/> und der Stand, für den sie berechnet wurde.</summary>
    private AudioBuffer? _originalPlayback;
    private AudioBuffer? _originalMatchedTo;

    /// <summary>Vorher/Nachher: true = die Wiedergabe spielt die Datei so, wie sie geöffnet wurde (gleich laut).</summary>
    [ObservableProperty]
    private bool _isOriginalActive;

    public bool HasOriginal => _originalBuffer is not null;

    /// <summary>Wird ausgelöst, wenn sich die eigenen Tastenkürzel geändert haben.</summary>
    public event EventHandler? ShortcutsChanged;

    /// <summary>Eigene Tastenkürzel (Befehlsname ohne „Command“ → Kombination).</summary>
    public IReadOnlyDictionary<string, string> CustomShortcuts => _settings.Settings.CustomShortcuts;

    /// <summary>Befehle, die ein eigenes Tastenkürzel bekommen können: Name, Anzeigetext, festes Kürzel.</summary>
    public static IReadOnlyList<(string Command, string Label, string BuiltIn)> ShortcutCommands { get; } =
    [
        ("Open", "Datei öffnen", "Strg+O"),
        ("Export", "Exportieren", "Strg+E"),
        ("SaveKey", "Speichern", "Strg+S"),
        ("Undo", "Rückgängig", "Strg+Z"),
        ("Redo", "Wiederholen", "Strg+Y"),
        ("ShowHistory", "Verlauf …", ""),
        ("Play", "Abspielen", "Leertaste"),
        ("TransportStop", "Stopp", ""),
        ("Delete", "Auswahl löschen", "Entf"),
        ("Trim", "Auf Auswahl zuschneiden", "Strg+T"),
        ("InsertSilence", "Stille einfügen", ""),
        ("FadeIn", "Einblenden", ""),
        ("FadeOut", "Ausblenden", ""),
        ("Normalize", "Normalisieren", ""),
        ("Reverse", "Umkehren", ""),
        ("MeasureLoudness", "Lautheit messen", ""),
        ("NormalizeLoudness", "Auf Lautheit bringen", ""),
        ("Master", "Mastering-Assistent", ""),
        ("ReduceBreaths", "Atemgeräusche leiser", ""),
        ("RemoveNoise", "Rauschen entfernen", ""),
        ("Declick", "Knackser entfernen", ""),
        ("ToggleOriginal", "Vorher/Nachher umschalten", "V"),
        ("ToggleReference", "Referenz hören (A/B)", "B"),
        ("CompareReference", "Mit Referenz vergleichen", ""),
        ("SavePreviewClip", "Vorschau-Ausschnitt speichern", ""),
        ("EditTags", "Titelinformationen", ""),
        ("BatchProcess", "Stapelverarbeitung", ""),
        ("DetectSongStructure", "Songteile erkennen", ""),
        ("SetupSpeedTrainer", "Tempo-Trainer", ""),
        ("AddMarkerKey", "Marker setzen", "M"),
    ];

    // ───────────── Mastering-Assistent ─────────────

    [RelayCommand(CanExecute = nameof(CanUseAudio))]
    private async Task MasterAsync()
    {
        string[] styles = [.. Enum.GetValues<MasteringStyle>().Select(MasteringEffect.StyleName)];
        var parameters = new List<DialogParameter>
        {
            new ChoiceParameter("Stil", styles, 1, "Sanft: kaum hörbar verdichtet · Ausgewogen: für die meisten Lieder · Druckvoll: dichter, für Pop und Rock."),
            new ChoiceParameter("Ziel", [.. Loudness.Targets.Select(t => t.Name)], 0, "Wohin das Stück soll – die Lautheit wird genau dorthin gebracht, Spitzen bleiben unter -1 dBTP."),
        };
        if (_lastReferenceGains is not null)
        {
            parameters.Add(new ChoiceParameter("Klangfarbe der Referenz", ["Nicht verwenden", "EQ-Vorschlag aus dem Referenz-Vergleich verwenden"], 1));
        }

        var answer = _dialogs.AskParameters(new ParameterRequest("Mastering-Assistent",
            "Macht aus deiner Mischung in einem Schritt eine fertige Fassung: (Klangfarbe →) Kompressor → Lautheit und Spitzenbegrenzung. " +
            "Mit Rückgängig (Strg+Z) und Vorher/Nachher (Taste V) kannst du das Ergebnis vergleichen.", parameters));
        if (answer is null)
        {
            return;
        }

        var style = (MasteringStyle)Math.Clamp((int)Math.Round(answer[0]), 0, styles.Length - 1);
        var target = Loudness.Targets[Math.Clamp((int)Math.Round(answer[1]), 0, Loudness.Targets.Count - 1)];
        var eq = answer.Length > 2 && answer[2] >= 0.5 ? _lastReferenceGains : null;
        var effect = new MasteringEffect(style, target.Lufs, eq);
        if (await ApplyEffectAsync(effect, respectChannelTarget: false))
        {
            var (before, after) = effect.LastLoudness;
            StatusText = $"Mastering „{MasteringEffect.StyleName(style)}“{(eq is null ? "" : " mit Referenz-Klangfarbe")}: {before:0.0} → {after:0.0} LUFS – mit V vorher/nachher vergleichen.";
        }
    }

    // ───────────── Atemgeräusche ─────────────

    [RelayCommand(CanExecute = nameof(CanUseAudio))]
    private async Task ReduceBreathsAsync()
    {
        var answer = _dialogs.AskParameters(new ParameterRequest("Atemgeräusche leiser",
            "Sucht kurze, leise und rauschige Stellen zwischen gesungenen oder gesprochenen Passagen und senkt sie ab – sie bleiben hörbar, stören aber nicht mehr.",
            [
                new SliderParameter("Absenkung", 3, 30, 10, 1, "dB", "10 dB klingt natürlich; 20 dB und mehr lässt den Atem fast verschwinden."),
                new SliderParameter("Empfindlichkeit", 1, 10, 5, 1, "", "Höher = auch lautere Atemzüge werden erkannt (Vorsicht bei Zischlauten)."),
            ]));
        if (answer is null)
        {
            return;
        }

        var effect = new BreathReductionEffect(answer[0], answer[1]);
        if (await ApplyEffectAsync(effect))
        {
            StatusText = effect.LastCount == 0
                ? "Keine Atemgeräusche gefunden – eventuell die Empfindlichkeit erhöhen."
                : $"{effect.LastCount} {(effect.LastCount == 1 ? "Atemgeräusch" : "Atemgeräusche")} um {answer[0]:0} dB abgesenkt.";
        }
    }

    // ───────────── Vorher/Nachher ─────────────

    partial void OnIsOriginalActiveChanged(bool value)
    {
        if (value && IsReferenceActive)
        {
            IsReferenceActive = false; // nur eins von beiden
        }

        if (!IsPlaying)
        {
            StatusText = value ? "Vorher: Die Wiedergabe spielt die Datei, wie sie geöffnet wurde (gleich laut)." : "Nachher: aktueller Stand.";
            return;
        }

        int frame = _playback.CurrentFrame;
        _playback.Stop();
        Selection = SelectionRange.Caret(Math.Clamp(frame, 0, Buffer.FrameCount));
        Play();
        StatusText = value ? "Vorher (Originaldatei, gleich laut)" : "Nachher (aktueller Stand)";
    }

    [RelayCommand(CanExecute = nameof(HasOriginal))]
    private void ToggleOriginal() => IsOriginalActive = !IsOriginalActive;

    private void RememberOriginal(AudioBuffer buffer)
    {
        _originalBuffer = buffer;
        _originalPlayback = null;
        _originalMatchedTo = null;
        IsOriginalActive = false;
        OnPropertyChanged(nameof(HasOriginal));
        ToggleOriginalCommand.NotifyCanExecuteChanged();
    }

    /// <summary>Originaldatei auf die Lautheit des aktuellen Stands bringen – sonst klingt das Lautere „besser“.</summary>
    private AudioBuffer OriginalForPlayback()
    {
        var original = _originalBuffer!;
        if (_originalPlayback is not null && ReferenceEquals(_originalMatchedTo, Buffer))
        {
            return _originalPlayback;
        }

        double now = Loudness.Measure(Buffer).IntegratedLufs, then = Loudness.Measure(original).IntegratedLufs;
        double gainDb = double.IsFinite(now) && double.IsFinite(then) ? Math.Clamp(now - then, -30, 30) : 0;
        float gain = (float)Decibels.ToGain(gainDb);
        var samples = original.Samples.ToArray();
        for (int i = 0; i < samples.Length; i++)
        {
            samples[i] = Math.Clamp(samples[i] * gain, -1f, 1f);
        }

        _originalPlayback = new AudioBuffer(samples, original.SampleRate, original.Channels);
        _originalMatchedTo = Buffer;
        return _originalPlayback;
    }

    /// <summary>Spielt (bei aktivem Vorher/Nachher) die Originaldatei statt des aktuellen Stands; sonst false.</summary>
    private bool TryPlayOriginal(int start, int end, int loopStart)
    {
        if (!IsOriginalActive || _originalBuffer is null)
        {
            return false;
        }

        var original = OriginalForPlayback();
        int length = original.FrameCount;
        int s = Math.Min(start, Math.Max(0, length - 1));
        int e = Math.Clamp(end, s + 1, length);
        _playback.Play(original, s, e, IsLooping, null, Math.Min(loopStart, s), PlaybackTempo, PracticeSemitones);
        return true;
    }

    // ───────────── Vorschau-Ausschnitt ─────────────

    [RelayCommand(CanExecute = nameof(CanUseAudio))]
    private async Task SavePreviewClipAsync()
    {
        bool hasSelection = !Selection.IsEmpty;
        var answer = _dialogs.AskParameters(new ParameterRequest("Vorschau-Ausschnitt speichern",
            "Speichert einen kurzen Ausschnitt mit Ein- und Ausblenden – zum Verschicken per Messenger, als Hörprobe oder für soziale Netzwerke.",
            [
                new SliderParameter("Länge", 10, 90, 30, 5, "s"),
                new ChoiceParameter("Beginn", hasSelection ? ["Automatisch (Refrain oder lauteste Stelle)", "Am Anfang der Auswahl"] : ["Automatisch (Refrain oder lauteste Stelle)"], hasSelection ? 1 : 0),
            ]));
        if (answer is null)
        {
            return;
        }

        double seconds = answer[0];
        bool auto = answer[1] < 0.5;
        string name = Path.GetFileNameWithoutExtension(FileName) + " – Vorschau";
        if (_dialogs.ShowExportDialog(name, "Vorschau-Ausschnitt speichern", PreferredExportFormat) is not { } target)
        {
            return;
        }

        RememberExportFormat(target.Format);
        StopPlayback();
        IsBusy = true;
        StatusText = auto ? "Suche den Refrain für den Ausschnitt …" : "Speichere den Ausschnitt …";
        try
        {
            var buffer = Buffer;
            long selStart = Selection.Start;
            var tags = Tags;
            long start = await Task.Run(() =>
            {
                long s = auto ? PreviewClip.FindStart(buffer, seconds, SongStructure.Detect(buffer)) : selStart;
                _files.Export(PreviewClip.Make(buffer, s, seconds), target.Path, target.Format, tags);
                return s;
            });
            StatusText = $"Vorschau gespeichert: {seconds:0} s ab {TimeFormatter.Format(TimeSpan.FromSeconds((double)start / buffer.SampleRate), false)} → „{Path.GetFileName(target.Path)}“.";
        }
        catch (Exception ex)
        {
            StatusText = "Vorschau konnte nicht gespeichert werden.";
            _dialogs.ShowError($"Der Ausschnitt konnte nicht gespeichert werden.\n\n{ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    // ───────────── Verlauf ─────────────

    [RelayCommand(CanExecute = nameof(CanUseAudio))]
    private void ShowHistory()
    {
        var undo = _editor.UndoSteps;   // ältester zuerst
        var redo = _editor.RedoSteps;   // nächster zuerst
        if (undo.Count == 0 && redo.Count == 0)
        {
            _dialogs.ShowInfo("Noch keine Bearbeitungsschritte – der Verlauf ist leer.", "Verlauf");
            return;
        }

        var options = new List<string> { "Ausgangszustand" };
        options.AddRange(undo.Select((d, i) => $"{i + 1}. {d}"));
        options.AddRange(redo.Select((d, i) => $"{undo.Count + i + 1}. {d} (rückgängig gemacht)"));
        var answer = _dialogs.AskParameters(new ParameterRequest("Verlauf",
            "Wähle den Stand, zu dem du springen möchtest. Alles danach wird rückgängig gemacht – mit Wiederholen (Strg+Y) kommst du jederzeit zurück, " +
            "solange du nichts Neues bearbeitest.",
            [new ChoiceParameter("Stand nach Schritt", options, undo.Count)]));
        if (answer is null)
        {
            return;
        }

        int targetIndex = Math.Clamp((int)Math.Round(answer[0]), 0, options.Count - 1);
        int delta = targetIndex - undo.Count;
        if (delta == 0)
        {
            return;
        }

        StopPlayback();
        for (int i = 0; i < -delta; i++)
        {
            _editor.Undo();
        }

        for (int i = 0; i < delta; i++)
        {
            _editor.Redo();
        }

        StatusText = targetIndex == 0 ? "Verlauf: zurück zum Ausgangszustand." : $"Verlauf: Stand nach „{options[targetIndex]}“.";
    }

    // ───────────── Eigene Tastenkürzel ─────────────

    [RelayCommand]
    private void EditShortcuts()
    {
        var current = _settings.Settings.CustomShortcuts;
        var entries = ShortcutCommands
            .Select(c => new ShortcutEntry(c.Command, c.Label, c.BuiltIn, current.TryGetValue(c.Command, out var g) ? g : null))
            .ToList();
        if (_dialogs.EditShortcuts(entries) is not { } result)
        {
            return;
        }

        _settings.Settings.CustomShortcuts = new Dictionary<string, string>(result);
        _settings.Save();
        ShortcutsChanged?.Invoke(this, EventArgs.Empty);
        StatusText = result.Count == 0 ? "Keine eigenen Tastenkürzel." : $"{result.Count} eigene {(result.Count == 1 ? "Tastenkürzel" : "Tastenkürzel")} gespeichert.";
    }

    // ───────────── Stapel-Vorlagen ─────────────

    /// <summary>Mitgelieferte Vorlagen (Lautstärke als Index wie im Stapel-Dialog: 0 = nicht verändern, 1 = Spitze, ab 2 = Lautheitsziele).</summary>
    public static IReadOnlyList<BatchPreset> BuiltInBatchPresets { get; } =
    [
        new() { Name = "Podcast (-16 LUFS, MP3)", TrimSilence = true, LevelChoice = 2 + 2, FadeIn = 0, FadeOut = 0, Format = nameof(ExportFormat.Mp3) },
        new() { Name = "Album fürs Handy (-14 LUFS, MP3)", TrimSilence = true, LevelChoice = 2, FadeIn = 0, FadeOut = 1, Format = nameof(ExportFormat.Mp3) },
        new() { Name = "Archiv (FLAC, unverändert)", TrimSilence = false, LevelChoice = 0, FadeIn = 0, FadeOut = 0, Format = nameof(ExportFormat.Flac24) },
    ];

    private IReadOnlyList<BatchPreset> AllBatchPresets => [.. BuiltInBatchPresets, .. _settings.Settings.BatchPresets];

    private void SaveBatchPreset(BatchPreset preset)
    {
        var list = _settings.Settings.BatchPresets;
        list.RemoveAll(p => string.Equals(p.Name, preset.Name, StringComparison.CurrentCultureIgnoreCase));
        list.Add(preset);
        _settings.Save();
    }
}
