using System.IO;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicWorker.App.Audio;
using MusicWorker.App.Services;
using MusicWorker.Core.Analysis;
using MusicWorker.Core.Audio;
using MusicWorker.Core.Dsp;
using MusicWorker.Core.Editing;

namespace MusicWorker.App.ViewModels;

/// <summary>Komfort: Titelinformationen (Tags), Stapelverarbeitung und Referenz-Vergleich mit A/B-Hören.</summary>
public sealed partial class MainViewModel
{
    /// <summary>Titelinformationen der geöffneten Datei – werden beim Exportieren mitgeschrieben.</summary>
    [ObservableProperty]
    private AudioTags _tags = AudioTags.Empty;

    /// <summary>Referenzstück (bereits lautstärkeangeglichen) für das A/B-Hören.</summary>
    private AudioBuffer? _referencePlayback;

    [ObservableProperty]
    private string? _referenceName;

    /// <summary>A/B: true = die Wiedergabe spielt das Referenzstück statt der eigenen Aufnahme.</summary>
    [ObservableProperty]
    private bool _isReferenceActive;

    public bool HasReference => _referencePlayback is not null;

    public string TagsText => $"Tags: {Tags.Summary}";

    partial void OnTagsChanged(AudioTags value) => OnPropertyChanged(nameof(TagsText));

    partial void OnIsReferenceActiveChanged(bool value)
    {
        if (value && IsOriginalActive)
        {
            IsOriginalActive = false; // nur eins von beiden
        }

        if (!IsPlaying)
        {
            StatusText = value ? $"A/B: Referenz „{ReferenceName}“ ist ausgewählt – Wiedergabe spielt die Referenz." : "A/B: eigene Aufnahme.";
            return;
        }

        // Während der Wiedergabe nahtlos an derselben Stelle umschalten
        int frame = _playback.CurrentFrame;
        _playback.Stop();
        Selection = SelectionRange.Caret(Math.Clamp(frame, 0, Buffer.FrameCount));
        Play();
        StatusText = value ? $"A/B: Referenz „{ReferenceName}“ (gleich laut)" : "A/B: eigene Aufnahme";
    }

    /// <summary>Spielt (bei aktivem A/B) die Referenz statt der eigenen Aufnahme; sonst false.</summary>
    private bool TryPlayReference(int start, int end, int loopStart)
    {
        if (!IsReferenceActive || _referencePlayback is not { } reference)
        {
            return false;
        }

        int length = reference.FrameCount;
        int s = Math.Min(start, Math.Max(0, length - 1));
        int e = Math.Clamp(end, s + 1, length);
        _playback.Play(reference, s, e, IsLooping, null, Math.Min(loopStart, s), PlaybackTempo, PracticeSemitones);
        return true;
    }

    [RelayCommand(CanExecute = nameof(CanUseAudio))]
    private void EditTags()
    {
        string ext = Path.GetExtension(FilePath ?? "").ToLowerInvariant();
        string note = "Diese Angaben zeigen Player, Handys und Autoradios an. Sie werden beim Exportieren in MP3, FLAC, OGG " +
            "und WAV mitgespeichert (WAV ohne Cover, M4A ohne Tags).";
        if (FilePath is not null && ext is ".mp3" or ".flac" or ".ogg" or ".wav")
        {
            note += " Vorhandene Tags der geöffneten Datei sind schon eingetragen.";
        }

        if (_dialogs.EditTags(Tags, note) is { } tags)
        {
            Tags = tags;
            StatusText = tags.IsEmpty ? "Titelinformationen gelöscht." : $"Titelinformationen: {tags.Summary} – werden beim nächsten Export gespeichert.";
        }
    }

    // ───────────── Stapelverarbeitung ─────────────

    [RelayCommand]
    private async Task BatchProcessAsync()
    {
        var sources = _dialogs.ShowOpenFilesDialog(AudioFileService.OpenFilter, "Dateien für die Stapelverarbeitung wählen (mehrere mit Strg oder Umschalt)");
        if (sources.Count == 0)
        {
            return;
        }

        var formats = AudioFileService.ExportFormats;
        var presets = AllBatchPresets;
        var presetAnswer = _dialogs.AskParameters(new ParameterRequest(
            $"Stapelverarbeitung – {sources.Count} {(sources.Count == 1 ? "Datei" : "Dateien")}",
            "Mit einer Vorlage sind die Einstellungen im nächsten Schritt schon ausgefüllt – du kannst sie dort noch anpassen.",
            [new ChoiceParameter("Vorlage", ["Eigene Einstellungen", .. presets.Select(p => p.Name)], 0)]));
        if (presetAnswer is null)
        {
            return;
        }

        int presetIndex = (int)Math.Round(presetAnswer[0]) - 1;
        var preset = presetIndex >= 0 && presetIndex < presets.Count ? presets[presetIndex] : null;
        int preferred = Math.Max(0, formats.ToList().FindIndex(f => preset is null
            ? f.Format == PreferredExportFormat
            : f.Format.ToString() == preset.Format));
        string[] levelNames = ["Nicht verändern", "Spitze auf -1 dB normalisieren", .. Loudness.Targets.Select(t => "Lautheit: " + t.Name)];
        var parameters = new List<DialogParameter>
        {
            new ChoiceParameter("Stille am Anfang und Ende", ["Behalten", "Abschneiden"], preset?.TrimSilence == true ? 1 : 0, "Schneidet alles ab, was leiser als -50 dB ist (50 ms bleiben als Luft)."),
            new ChoiceParameter("Lautstärke", levelNames, Math.Clamp(preset?.LevelChoice ?? 0, 0, levelNames.Length - 1), "LUFS-Ziele sorgen dafür, dass alle Dateien gleich laut klingen – ideal für ein Album oder eine Podcast-Reihe."),
            new SliderParameter("Einblenden", 0, 10, preset?.FadeIn ?? 0, 0.1, "s", "0 = nicht einblenden."),
            new SliderParameter("Ausblenden", 0, 10, preset?.FadeOut ?? 0, 0.1, "s", "0 = nicht ausblenden."),
            new ChoiceParameter("Format", formats.Select(f => f.Name).ToList(), preferred),
        };
        if (preset is null)
        {
            parameters.Add(new ChoiceParameter("Als Vorlage speichern", ["Nein", "Ja – Namen im nächsten Schritt eingeben"], 0));
        }

        var answer = _dialogs.AskParameters(new ParameterRequest(
            preset is null ? "Stapelverarbeitung – Einstellungen" : $"Stapelverarbeitung – Vorlage „{preset.Name}“",
            "Jede Datei wird geöffnet, mit diesen Schritten bearbeitet und im gewählten Format in einen Zielordner gespeichert. " +
            "Die Originale bleiben unverändert; vorhandene Titelinformationen werden übernommen.",
            parameters));
        if (answer is null)
        {
            return;
        }

        int level = (int)Math.Round(answer[1]);
        var options = new BatchOptions(
            TrimSilence: answer[0] >= 0.5,
            LevelMode: level switch { 0 => BatchLevelMode.None, 1 => BatchLevelMode.Peak, _ => BatchLevelMode.Loudness },
            LevelTarget: level switch { 1 => -1, >= 2 => Loudness.Targets[level - 2].Lufs, _ => 0 },
            FadeInSeconds: answer[2],
            FadeOutSeconds: answer[3]);
        var format = formats[Math.Clamp((int)Math.Round(answer[4]), 0, formats.Count - 1)];
        if (answer.Length > 5 && answer[5] >= 0.5 &&
            _dialogs.AskText("Vorlage speichern", "Name der Vorlage:", "Meine Vorlage") is { } presetName && !string.IsNullOrWhiteSpace(presetName))
        {
            SaveBatchPreset(new BatchPreset
            {
                Name = presetName.Trim(), TrimSilence = options.TrimSilence, LevelChoice = level,
                FadeIn = options.FadeInSeconds, FadeOut = options.FadeOutSeconds, Format = format.Format.ToString(),
            });
        }
        if (_dialogs.ShowFolderDialog("Zielordner für die bearbeiteten Dateien wählen") is not { } folder)
        {
            return;
        }

        RememberExportFormat(format.Format);
        StopPlayback();
        IsBusy = true;
        var failures = new List<string>();
        int done = 0;
        try
        {
            foreach (string source in sources)
            {
                StatusText = $"Stapelverarbeitung: {done + 1} von {sources.Count} – „{Path.GetFileName(source)}“ …";
                try
                {
                    await Task.Run(() =>
                    {
                        var input = _files.Load(source);
                        var tags = AudioTagFiles.Read(source);
                        var result = BatchProcessor.Process(input, options);
                        _files.Export(result, BatchProcessor.OutputPath(source, folder, format.Extension), format.Format, tags);
                    });
                    done++;
                }
                catch (Exception ex)
                {
                    failures.Add($"{Path.GetFileName(source)}: {ex.Message}");
                }
            }
        }
        finally
        {
            IsBusy = false;
        }

        StatusText = $"Stapelverarbeitung fertig: {done} von {sources.Count} Dateien gespeichert ({options.Describe()}).";
        if (failures.Count > 0)
        {
            var text = new StringBuilder($"{failures.Count} {(failures.Count == 1 ? "Datei konnte" : "Dateien konnten")} nicht bearbeitet werden:\n\n");
            foreach (string failure in failures.Take(10))
            {
                text.AppendLine("• " + failure);
            }

            _dialogs.ShowError(text.ToString());
        }
    }

    // ───────────── Referenz-Vergleich ─────────────

    [RelayCommand(CanExecute = nameof(CanUseAudio))]
    private async Task CompareReferenceAsync()
    {
        if (_dialogs.ShowOpenFileDialog(AudioFileService.OpenFilter) is not { } path)
        {
            return;
        }

        StopPlayback();
        IsBusy = true;
        StatusText = $"Vergleiche mit „{Path.GetFileName(path)}“ …";
        ReferenceComparisonResult result;
        AudioBuffer reference;
        try
        {
            var own = Buffer;
            (reference, result) = await Task.Run(() =>
            {
                var loaded = _files.Load(path);
                if (loaded.SampleRate != own.SampleRate)
                {
                    loaded = AudioConversion.Resample(loaded, own.SampleRate);
                }

                return (loaded, ReferenceComparison.Compare(own, loaded));
            });
        }
        catch (Exception ex)
        {
            StatusText = "Referenz-Vergleich fehlgeschlagen.";
            _dialogs.ShowError($"Die Referenz konnte nicht geladen werden.\n\n{ex.Message}");
            return;
        }
        finally
        {
            IsBusy = false;
        }

        // Für A/B gleich laut machen – sonst klingt einfach das Lautere „besser“.
        float gain = (float)Decibels.ToGain(result.ReferenceMatchGainDb);
        var samples = reference.Samples.ToArray();
        for (int i = 0; i < samples.Length; i++)
        {
            samples[i] = Math.Clamp(samples[i] * gain, -1f, 1f);
        }

        _lastReferenceGains = result.SuggestedGainsDb;
        _referencePlayback = new AudioBuffer(samples, reference.SampleRate, reference.Channels);
        ReferenceName = Path.GetFileNameWithoutExtension(path);
        OnPropertyChanged(nameof(HasReference));
        StatusText = $"Referenz „{ReferenceName}“ geladen – mit „A/B“ (Taste B) zwischen eigener Aufnahme und Referenz umschalten.";

        bool apply = _dialogs.Confirm(
            $"Vergleich mit „{ReferenceName}“:\n\n{result.Describe()}\n\n" +
            "Soll der Vorschlag in den Equalizer übernommen werden? (Der Equalizer wird eingeschaltet; die bisherigen Einstellungen werden ersetzt.)\n\n" +
            "Tipp: Mit „A/B“ in der Werkzeugleiste oder der Taste B hörst du die Referenz gleich laut wie deine Aufnahme.",
            "Referenz-Vergleich");
        if (apply)
        {
            Equalizer.LoadSettings(new EqualizerSettings(result.SuggestedGainsDb));
            IsEqualizerEnabled = true;
            StatusText = "EQ-Vorschlag aus dem Referenz-Vergleich übernommen – mit A/B (Taste B) vergleichen.";
        }

        ToggleReferenceCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(HasReference))]
    private void ToggleReference() => IsReferenceActive = !IsReferenceActive;
}
