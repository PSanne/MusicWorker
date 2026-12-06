using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.Input;
using MusicWorker.Core.Analysis;

namespace MusicWorker.App.ViewModels;

/// <summary>
/// Mehrere Aufnahmen desselben Stücks zeitlich abgleichen: Die Referenzspur bleibt liegen, alle anderen
/// Spuren werden so verschoben (und bei Bedarf in der Geschwindigkeit korrigiert), dass sie genau darauf passen.
/// </summary>
public partial class MixerViewModel
{
    /// <summary>Gleicht alle Spuren mit Audio an der Spur des gewählten Clips (sonst der ersten Spur) aus.</summary>
    [RelayCommand(CanExecute = nameof(CanEdit))]
    private async Task SyncTracksAsync()
    {
        var reference = SelectedClip is { IsNoteClip: false } selected ? selected.Track : Tracks.FirstOrDefault(HasAudio);
        if (reference is null || Tracks.Count(HasAudio) < 2)
        {
            StatusText = "Zum Abgleichen werden mindestens zwei Spuren mit Aufnahmen gebraucht.";
            return;
        }

        await SyncAsync(reference, Tracks.Where(t => t != reference && HasAudio(t)).ToList());
    }

    /// <summary>Lädt mehrere Aufnahmen als neue Spuren und gleicht sie an der ersten aus.</summary>
    public async Task LoadAndSyncAsync(IReadOnlyList<string> paths)
    {
        int before = Tracks.Count;
        await AddFilesAsync(paths);
        var added = Tracks.Skip(before).Where(HasAudio).ToList();
        if (added.Count < 2)
        {
            StatusText = added.Count == 1 ? "Es wurde nur eine Aufnahme geladen – zum Abgleichen werden mindestens zwei gebraucht." : StatusText;
            return;
        }

        // Als Gruppe zusammenfassen: gemeinsamer Fader, Mute und Equalizer für alle Aufnahmen
        var group = GroupTracks(added, "Aufnahmen");
        SelectedClip = added[0].Clips.First(c => !c.IsNoteClip);
        await SyncAsync(added[0], added.Skip(1).ToList());
        StatusText += $" Alle liegen in der Gruppe „{group.Name}“ – dort gibt es den gemeinsamen Equalizer.";
    }

    private static bool HasAudio(TrackViewModel track) => track.Clips.Any(c => !c.IsNoteClip);

    private static ClipViewModel FirstAudioClip(TrackViewModel track) =>
        track.Clips.Where(c => !c.IsNoteClip).OrderBy(c => c.StartFrame).First();

    private async Task SyncAsync(TrackViewModel reference, IReadOnlyList<TrackViewModel> others)
    {
        if (others.Count == 0)
        {
            return;
        }

        StopPlayback();
        IsBusy = true;
        var referenceClip = FirstAudioClip(reference);
        var referenceAudio = referenceClip.Audio;
        var results = new List<(TrackViewModel Track, ClipViewModel Clip, SyncResult Result)>();
        try
        {
            for (int i = 0; i < others.Count; i++)
            {
                var track = others[i];
                var clip = FirstAudioClip(track);
                var audio = clip.Audio;
                StatusText = string.Format(CultureInfo.CurrentCulture, "Gleiche „{0}“ mit „{1}“ ab … ({2} von {3})", track.Name, reference.Name, i + 1, others.Count);
                var result = await Task.Run(() => AudioSync.Analyze(referenceAudio, audio));
                results.Add((track, clip, result));
            }
        }
        catch (Exception ex)
        {
            IsBusy = false;
            StatusText = "Der Abgleich ist fehlgeschlagen.";
            _dialogs.ShowError($"Die Spuren konnten nicht abgeglichen werden.\n\n{ex.Message}");
            return;
        }

        var reliable = results.Where(r => r.Result.IsReliable).ToList();
        if (reliable.Count == 0)
        {
            IsBusy = false;
            StatusText = "Keine Spur passte eindeutig zur Referenz – nichts wurde verschoben.";
            _dialogs.ShowInfo(Report(reference, results), "Spuren abgleichen");
            return;
        }

        // Drift ausgleichen (rechenintensiv, deshalb im Hintergrund), danach alles in einem Rückgängig-Schritt anwenden.
        var corrected = new Dictionary<ClipViewModel, MusicWorker.Core.Audio.AudioBuffer>();
        try
        {
            foreach (var (track, clip, result) in reliable.Where(r => r.Result.HasDrift))
            {
                StatusText = $"Gleiche die Geschwindigkeit von „{track.Name}“ an …";
                var audio = clip.Audio;
                corrected[clip] = await Task.Run(() => Conform(AudioSync.CorrectDrift(audio, result)));
            }
        }
        finally
        {
            IsBusy = false;
        }

        RecordUndo();
        foreach (var (clip, audio) in corrected)
        {
            clip.Audio = audio;
        }

        // Neue Startpunkte relativ zur Referenz; liegt eine Aufnahme davor, rutscht alles nach rechts.
        var starts = reliable.ToDictionary(r => r.Track, r => referenceClip.StartFrame + (long)Math.Round(r.Result.Offset.TotalSeconds * SampleRate));
        long shift = Math.Max(0, -Math.Min(0, starts.Values.Min()));
        Move(reference, shift);
        foreach (var (track, start) in starts)
        {
            Move(track, start + shift - FirstAudioClip(track).StartFrame);
        }

        OnStructureChanged();
        StatusText = reliable.Count == results.Count
            ? $"{reliable.Count} {(reliable.Count == 1 ? "Spur liegt" : "Spuren liegen")} jetzt synchron zu „{reference.Name}“."
            : $"{reliable.Count} von {results.Count} Spuren abgeglichen – Details im Hinweisfenster.";
        _dialogs.ShowInfo(Report(reference, results), "Spuren abgeglichen");
    }

    /// <summary>Verschiebt alle Clips einer Spur gemeinsam (ihre Abstände bleiben erhalten).</summary>
    private static void Move(TrackViewModel track, long delta)
    {
        if (delta == 0)
        {
            return;
        }

        foreach (var clip in track.Clips)
        {
            clip.StartFrame = Math.Max(0, clip.StartFrame + delta);
        }
    }

    private static string Report(TrackViewModel reference, IEnumerable<(TrackViewModel Track, ClipViewModel Clip, SyncResult Result)> results)
    {
        var text = new StringBuilder();
        text.AppendLine(CultureInfo.CurrentCulture, $"Referenz: „{reference.Name}“");
        text.AppendLine();
        foreach (var (track, _, result) in results)
        {
            if (!result.IsReliable)
            {
                text.AppendLine(CultureInfo.CurrentCulture, $"• „{track.Name}“: keine eindeutige Übereinstimmung gefunden – nicht verschoben. Ist es wirklich dasselbe Stück? Sonst von Hand verschieben.");
                continue;
            }

            double seconds = result.Offset.TotalSeconds;
            string when = seconds >= 0
                ? string.Format(CultureInfo.CurrentCulture, "beginnt {0:0.000} s später", seconds)
                : string.Format(CultureInfo.CurrentCulture, "beginnt {0:0.000} s früher", -seconds);
            text.Append(CultureInfo.CurrentCulture, $"• „{track.Name}“: {when} (Sicherheit {result.Confidence * 100:0} %)");
            if (result.HasDrift)
            {
                text.Append(CultureInfo.CurrentCulture, $", lief {Math.Abs(result.DriftPpm):0} ppm zu {(result.DriftPpm > 0 ? "schnell" : "langsam")} – ausgeglichen");
            }

            text.AppendLine(".");
        }

        text.AppendLine();
        text.Append("Rückgängig (Strg+Z) stellt die alte Lage wieder her.");
        return text.ToString();
    }
}
