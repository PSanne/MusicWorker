using CommunityToolkit.Mvvm.Input;
using MusicWorker.Core.Dsp;

namespace MusicWorker.App.ViewModels;

/// <summary>
/// Gemeinsamer Equalizer einer Gruppe: Alle Spuren der Gruppe werden mit denselben 15 Reglern entzerrt –
/// ideal für mehrere Aufnahmen desselben Stücks.
/// </summary>
public partial class MixerViewModel
{
    /// <summary>Regler-Bewegungen innerhalb dieser Zeit ergeben zusammen nur einen Rückgängig-Schritt.</summary>
    private static readonly TimeSpan EqualizerUndoWindow = TimeSpan.FromSeconds(2);

    private GroupViewModel? _equalizerUndoGroup;
    private DateTime _equalizerUndoTime;
    private object? _equalizerUndoEntry;

    private GroupViewModel CreateGroup(string name)
    {
        var group = new GroupViewModel(name, OnMixChanged);
        group.EqualizerChanged += OnGroupEqualizerChanged;
        return group;
    }

    [RelayCommand]
    private void OpenGroupEqualizer(GroupViewModel? group)
    {
        if (group is null || group.IsNone)
        {
            return;
        }

        var members = Tracks.Where(t => t.Group == group).Select(t => $"„{t.Name}“").ToArray();
        string hint = members.Length == 0
            ? "Dieser Gruppe sind noch keine Spuren zugeordnet. Wähle im Kanalzug einer Spur unten die Gruppe aus – dann wirkt der Equalizer auf sie."
            : $"Wirkt gemeinsam auf {members.Length} {(members.Length == 1 ? "Spur" : "Spuren")}: {string.Join(", ", members)}. "
              + "Änderungen sind sofort zu hören, auch während der Wiedergabe. Der eigene EQ im Kanalzug jeder Spur wirkt zusätzlich.";
        _dialogs.ShowEqualizer(group.Equalizer, $"Equalizer – {group.Name}", hint);
    }

    /// <summary>Legt für eine Reglerbewegung einen Rückgängig-Schritt an (schnelle Folgen zählen als einer).</summary>
    private void OnGroupEqualizerChanged(GroupViewModel group, EqualizerSettings before)
    {
        var now = DateTime.UtcNow;
        bool sameGesture = _equalizerUndoGroup == group && now - _equalizerUndoTime < EqualizerUndoWindow
            && _undo.Count > 0 && ReferenceEquals(_undo[^1], _equalizerUndoEntry);
        _equalizerUndoTime = now;
        if (sameGesture)
        {
            return;
        }

        // Zustand von jetzt, aber mit dem Equalizer von vor der Änderung
        int index = Groups.IndexOf(group);
        var state = Capture();
        if (index >= 0 && index < state.Groups.Length)
        {
            var groups = state.Groups.ToArray();
            groups[index] = groups[index] with { Equalizer = before };
            state = state with { Groups = groups };
        }

        _undo.Add(state);
        if (_undo.Count > 50)
        {
            _undo.RemoveAt(0);
        }

        _redo.Clear();
        NotifyUndo();
        _equalizerUndoGroup = group;
        _equalizerUndoEntry = state;
        StatusText = $"Equalizer der Gruppe „{group.Name}“ geändert.";
    }

    /// <summary>Fasst Spuren in einer neuen Gruppe zusammen (z. B. abgeglichene Aufnahmen für den gemeinsamen Equalizer).</summary>
    private GroupViewModel GroupTracks(IReadOnlyList<TrackViewModel> tracks, string name)
    {
        RecordUndo();
        string unique = name;
        for (int n = 2; Groups.Any(g => g.Name == unique); n++)
        {
            unique = $"{name} {n}";
        }

        var group = CreateGroup(unique);
        Groups.Add(group);
        GroupChoices.Add(group);
        foreach (var track in tracks)
        {
            track.Group = group;
        }

        OnStructureChanged();
        return group;
    }
}
