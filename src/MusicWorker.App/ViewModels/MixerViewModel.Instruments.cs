using MusicWorker.Core.Dsp;

namespace MusicWorker.App.ViewModels;

/// <summary>Instrumente getrennt regeln: die drei Anteile einer Aufnahme als eigene Spuren.</summary>
public partial class MixerViewModel
{
    /// <summary>
    /// Legt Schlagzeug, Bass sowie Gitarren &amp; Rest als drei Spuren in einer gemeinsamen Gruppe an –
    /// an der Startposition <paramref name="startFrame"/>, mit den gewünschten Lautstärken (ganz leise = stumm).
    /// </summary>
    public GroupViewModel AddInstrumentTracks(InstrumentParts parts, string name, double drumsDb, double bassDb, double restDb, long startFrame = 0)
    {
        ArgumentNullException.ThrowIfNull(parts);
        var tracks = new List<TrackViewModel>
        {
            AddTrack(parts.Drums, $"{name} – Schlagzeug", startFrame),
            AddTrack(parts.Bass, $"{name} – Bass", startFrame),
            AddTrack(parts.Rest, $"{name} – Gitarren & Rest", startFrame),
        };
        double[] levels = [drumsDb, bassDb, restDb];
        for (int i = 0; i < tracks.Count; i++)
        {
            bool off = levels[i] <= InstrumentBalanceEffect.OffDb;
            tracks[i].Mute = off;
            tracks[i].VolumeDb = off ? 0 : Math.Min(levels[i], 6); // Fader reicht bis +6 dB
        }

        return GroupTracks(tracks, $"{name} – Instrumente");
    }
}
