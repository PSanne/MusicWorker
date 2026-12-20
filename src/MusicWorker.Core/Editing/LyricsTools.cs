namespace MusicWorker.Core.Editing;

/// <summary>Liedtext an Marker hängen und beim Abspielen die passende Zeile finden.</summary>
public static class LyricsTools
{
    /// <summary>Zerlegt einen Text in Zeilen (leere Zeilen fallen weg).</summary>
    public static IReadOnlyList<string> Lines(string text) =>
        (text ?? "").Replace("\r", "").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToArray();

    /// <summary>
    /// Benennt die Marker der Reihe nach mit den Textzeilen um. Mehr Zeilen als Marker: der Rest wird an die letzte Zeile
    /// angehängt („ / “), damit nichts verloren geht. Gibt die neuen Marker und die Zahl zugeordneter Zeilen zurück.
    /// </summary>
    public static (IReadOnlyList<Marker> Markers, int Assigned) Assign(IReadOnlyList<Marker> markers, IReadOnlyList<string> lines)
    {
        ArgumentNullException.ThrowIfNull(markers);
        ArgumentNullException.ThrowIfNull(lines);
        var sorted = markers.OrderBy(m => m.Frame).ToList();
        if (sorted.Count == 0 || lines.Count == 0)
        {
            return (sorted, 0);
        }

        for (int i = 0; i < sorted.Count && i < lines.Count; i++)
        {
            string name = i == sorted.Count - 1 && lines.Count > sorted.Count
                ? string.Join(" / ", lines.Skip(i))
                : lines[i];
            sorted[i] = sorted[i] with { Name = name };
        }

        return (sorted, Math.Min(lines.Count, sorted.Count));
    }

    /// <summary>Index des Markers, dessen Zeile an <paramref name="frame"/> gerade gesungen wird (-1 = noch keine).</summary>
    public static int CurrentIndex(IReadOnlyList<Marker> sortedMarkers, long frame)
    {
        int index = -1;
        for (int i = 0; i < sortedMarkers.Count && sortedMarkers[i].Frame <= frame; i++)
        {
            index = i;
        }

        return index;
    }
}
