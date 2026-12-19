using System.Globalization;
using System.IO;
using CommunityToolkit.Mvvm.Input;
using MusicWorker.App.Services;
using MusicWorker.Core.Audio;
using MusicWorker.Core.Editing;

namespace MusicWorker.App.ViewModels;

/// <summary>Schneiden: knackfreie Schnitte, Pausen kürzen, an Markern aufteilen.</summary>
public partial class MainViewModel
{
    private (double Threshold, double MinPause, double Keep) _pauses = (-45, 1, 0.5);

    /// <summary>Knackfreie Schnitte (Mikro-Überblendung beim Löschen, Ausschneiden und Einfügen) – wird gespeichert.</summary>
    public bool SmoothEdits
    {
        get => _editor.SmoothEdits;
        set
        {
            if (_editor.SmoothEdits == value)
            {
                return;
            }

            _editor.SmoothEdits = value;
            _settings.Settings.SmoothEdits = value;
            _settings.Save();
            OnPropertyChanged();
            StatusText = value
                ? "Knackfreie Schnitte an: Nahtstellen werden ganz kurz (4 ms) übergeblendet."
                : "Knackfreie Schnitte aus: Schnitte sind jetzt sample-genau hart.";
        }
    }

    /// <summary>Lange Pausen (Stille) auf eine Wunschlänge kürzen – in der Auswahl oder der ganzen Datei.</summary>
    [RelayCommand(CanExecute = nameof(CanUseAudio))]
    private async Task ShortenPausesAsync()
    {
        var values = _dialogs.AskParameters(new ParameterRequest(
            "Pausen kürzen",
            "Findet lange Pausen – z. B. in Podcasts, Vorträgen oder Probenmitschnitten – und kürzt sie auf eine Wunschlänge. " +
            "Anfang und Ende jeder Pause bleiben stehen, nur die Mitte fällt weg. Wirkt auf die Auswahl, ohne Auswahl auf die ganze Datei; mit Strg+Z rückgängig.",
            [
                new SliderParameter("Als Pause gilt leiser als", -70, -20, _pauses.Threshold, 1, "dB",
                    "Bei Rauschen im Hintergrund höher stellen (z. B. -35 dB), bei sehr leisen Aufnahmen tiefer."),
                new SliderParameter("Pausen ab", 0.3, 5, _pauses.MinPause, 0.1, "s", "Kürzere Pausen bleiben unverändert – damit Sprechpausen natürlich klingen."),
                new SliderParameter("Kürzen auf", 0, 3, _pauses.Keep, 0.05, "s", "So lang ist jede gekürzte Pause danach."),
            ]));
        if (values is null)
        {
            return;
        }

        _pauses = (values[0], values[1], Math.Min(values[2], values[1]));
        var effect = new ShortenPausesEffect(_pauses.Threshold, _pauses.MinPause, _pauses.Keep);
        var range = _editor.EffectRange;
        var preview = await Task.Run(() => CutTools.FindPauses(Buffer.Slice(range.Start, range.Length), _pauses.Threshold, _pauses.MinPause));
        if (preview.Count == 0)
        {
            StatusText = string.Format(CultureInfo.CurrentCulture,
                "Keine Pausen über {0:0.#} s gefunden. Tipp: Die Schwelle höher stellen, wenn im Hintergrund Rauschen ist.", _pauses.MinPause);
            return;
        }

        if (await ApplyEffectAsync(effect, respectChannelTarget: false))
        {
            double seconds = effect.LastRemovedFrames / (double)Buffer.SampleRate;
            StatusText = string.Format(CultureInfo.CurrentCulture, "{0} {1} gekürzt – {2:0.#} Sekunden kürzer. Mit Strg+Z rückgängig.",
                effect.LastCount, effect.LastCount == 1 ? "Pause" : "Pausen", seconds);
        }
    }

    /// <summary>Jeden Abschnitt zwischen Markern als eigene Datei speichern (z. B. ein Konzert in einzelne Stücke).</summary>
    [RelayCommand(CanExecute = nameof(CanUseAudio))]
    private async Task SplitAtMarkersAsync()
    {
        var parts = CutTools.SplitAtMarkers(Buffer, Markers);
        if (Markers.Count == 0)
        {
            _dialogs.ShowInfo(
                "Setze zuerst an jedem Stückanfang einen Marker (Taste M oder Bearbeiten → Marker setzen) und gib ihm per Doppelklick einen Namen, " +
                "z. B. „Intro“, „Song 2“. Danach speichert dieser Befehl jedes Stück als eigene Datei.",
                "An Markern aufteilen");
            return;
        }

        string baseName = Path.GetFileNameWithoutExtension(FileName);
        if (_dialogs.ShowExportDialog(string.IsNullOrWhiteSpace(baseName) ? "Aufnahme" : baseName,
                $"An Markern aufteilen – {parts.Count} Dateien: Ordner, Basisname und Format wählen", PreferredExportFormat) is not { } target)
        {
            return;
        }

        RememberExportFormat(target.Format);
        string directory = Path.GetDirectoryName(target.Path) ?? string.Empty;
        string prefix = Path.GetFileNameWithoutExtension(target.Path);
        string extension = Path.GetExtension(target.Path);
        var paths = parts
            .Select((p, i) => Path.Combine(directory, $"{prefix} {i + 1:00} – {CutTools.SafeFileName(p.Name)}{extension}"))
            .ToList();
        var existing = paths.Where(File.Exists).ToList();
        if (existing.Count > 0 && !_dialogs.Confirm(
                $"{existing.Count} dieser Dateien gibt es schon. Überschreiben?\n\n{string.Join("\n", existing.Take(5).Select(Path.GetFileName))}{(existing.Count > 5 ? "\n…" : string.Empty)}",
                "Dateien überschreiben?"))
        {
            return;
        }

        var liveEffects = AskIncludeLiveEffects(
            $"Folgende Live-Effekte sind eingeschaltet: {LiveEffectsName}. Sollen sie in die Dateien eingerechnet werden?");
        StopPlayback();
        IsBusy = true;
        var buffer = Buffer;
        try
        {
            for (int i = 0; i < parts.Count; i++)
            {
                StatusText = $"Speichere Teil {i + 1} von {parts.Count}: {parts[i].Name} …";
                var part = parts[i];
                string path = paths[i];
                await Task.Run(() => _files.Export(ApplyAll(liveEffects, buffer.Slice(part.Start, part.End - part.Start)), path, target.Format));
            }

            StatusText = $"{parts.Count} Dateien gespeichert in „{directory}“.";
        }
        catch (Exception ex)
        {
            StatusText = "Aufteilen fehlgeschlagen.";
            _dialogs.ShowError($"Die Dateien konnten nicht gespeichert werden.\n\n{ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
