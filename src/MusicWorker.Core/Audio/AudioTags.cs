using System.Buffers.Binary;
using System.Text;

namespace MusicWorker.Core.Audio;

/// <summary>Titelinformationen („Tags“), die Player und Handys anzeigen: Titel, Interpret, Album … und ein Cover.</summary>
public sealed record AudioTags
{
    public string Title { get; init; } = "";
    public string Artist { get; init; } = "";
    public string Album { get; init; } = "";
    public string Year { get; init; } = "";
    public string Genre { get; init; } = "";
    public string Track { get; init; } = "";
    public string Comment { get; init; } = "";

    /// <summary>Coverbild (JPEG oder PNG) – null = kein Cover.</summary>
    public byte[]? Cover { get; init; }

    public static AudioTags Empty { get; } = new();

    public bool IsEmpty =>
        Cover is null && string.IsNullOrWhiteSpace(Title + Artist + Album + Year + Genre + Track + Comment);

    /// <summary>MIME-Typ des Covers, aus den ersten Bytes erkannt.</summary>
    public string CoverMime => Cover is [0x89, 0x50, 0x4E, 0x47, ..] ? "image/png" : "image/jpeg";

    /// <summary>Kurzbeschreibung für die Statuszeile, z. B. „Interpret – Titel“.</summary>
    public string Summary => (Artist.Trim(), Title.Trim()) switch
    {
        ("", "") => Cover is null ? "keine" : "nur Cover",
        ("", var t) => t,
        (var a, "") => a,
        (var a, var t) => $"{a} – {t}",
    };

    /// <summary>Die Felder als Vorbis-Kommentare (FLAC, OGG).</summary>
    public IEnumerable<(string Key, string Value)> VorbisComments()
    {
        (string, string)[] all =
        [
            ("TITLE", Title), ("ARTIST", Artist), ("ALBUM", Album), ("DATE", Year),
            ("GENRE", Genre), ("TRACKNUMBER", Track), ("COMMENT", Comment),
        ];
        return all.Where(p => !string.IsNullOrWhiteSpace(p.Item2)).Select(p => (p.Item1, p.Item2.Trim()));
    }

    /// <summary>Liest Felder aus Vorbis-Kommentaren (Schlüssel ohne Rücksicht auf Groß-/Kleinschreibung).</summary>
    public static AudioTags FromVorbisComments(IEnumerable<(string Key, string Value)> comments)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        byte[]? cover = null;
        foreach (var (key, value) in comments)
        {
            if (key.Equals("METADATA_BLOCK_PICTURE", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    cover ??= AudioTagFiles.ParseFlacPicture(Convert.FromBase64String(value));
                }
                catch (FormatException)
                {
                }
            }
            else
            {
                map.TryAdd(key, value);
            }
        }

        string Get(string k) => map.TryGetValue(k, out var v) ? v : "";
        return new AudioTags
        {
            Title = Get("TITLE"), Artist = Get("ARTIST"), Album = Get("ALBUM"), Year = Get("DATE"),
            Genre = Get("GENRE"), Track = Get("TRACKNUMBER"), Comment = Get("COMMENT"), Cover = cover,
        };
    }
}

/// <summary>
/// Schreibt und liest <see cref="AudioTags"/> in fertigen Dateien: ID3v2.3 in MP3, Vorbis-Kommentare und Bild in FLAC,
/// LIST/INFO in WAV (ohne Cover – das kennt WAV nicht). OGG bekommt die Tags direkt beim Kodieren
/// (<see cref="OggVorbisFile"/>); M4A wird nicht unterstützt.
/// </summary>
public static class AudioTagFiles
{
    /// <summary>Ob Tags für diese Dateiendung nachträglich geschrieben werden können.</summary>
    public static bool CanWrite(string path) => Path.GetExtension(path).ToLowerInvariant() is ".mp3" or ".flac" or ".wav";

    /// <summary>Ob dieses Format ein Cover speichern kann.</summary>
    public static bool SupportsCover(string path) => Path.GetExtension(path).ToLowerInvariant() is ".mp3" or ".flac" or ".ogg";

    /// <summary>Schreibt die Tags in die Datei. Gibt false zurück, wenn das Format keine Tags kann.</summary>
    public static bool Write(string path, AudioTags tags)
    {
        ArgumentNullException.ThrowIfNull(tags);
        if (tags.IsEmpty || !CanWrite(path))
        {
            return false;
        }

        var data = File.ReadAllBytes(path);
        byte[] result = Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".mp3" => WriteId3(data, tags),
            ".flac" => WriteFlac(data, tags),
            _ => WriteWavInfo(data, tags),
        };
        File.WriteAllBytes(path, result);
        return true;
    }

    /// <summary>Liest vorhandene Tags (leer, wenn keine da sind oder das Format unbekannt ist).</summary>
    public static AudioTags Read(string path)
    {
        try
        {
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".mp3":
                    return ReadId3(File.ReadAllBytes(path));
                case ".flac":
                    return ReadFlac(File.ReadAllBytes(path));
                case ".wav":
                    return ReadWavInfo(File.ReadAllBytes(path));
                case ".ogg":
                    using (var reader = new NVorbis.VorbisReader(path))
                    {
                        // Tags.All wirft in NVorbis 0.10 eine Ausnahme – deshalb die bekannten Felder einzeln abfragen.
                        string[] keys = ["TITLE", "ARTIST", "ALBUM", "DATE", "GENRE", "TRACKNUMBER", "COMMENT", "METADATA_BLOCK_PICTURE"];
                        return AudioTags.FromVorbisComments(keys.SelectMany(k => reader.Tags.GetTagMulti(k).Select(v => (k, v))));
                    }
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or ArgumentException or IndexOutOfRangeException)
        {
            // Kaputte oder fremde Tags sind kein Grund, die Datei nicht zu öffnen.
        }

        return AudioTags.Empty;
    }

    // ── MP3: ID3v2.3 ──────────────────────────────────────────────────────────

    private static byte[] WriteId3(byte[] data, AudioTags tags)
    {
        int audioStart = Id3Length(data);
        var frames = new MemoryStream();
        void Text(string id, string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            var body = new MemoryStream();
            body.WriteByte(1); // UTF-16 mit BOM
            body.Write(Encoding.Unicode.GetPreamble());
            body.Write(Encoding.Unicode.GetBytes(value.Trim()));
            Frame(frames, id, body.ToArray());
        }

        Text("TIT2", tags.Title);
        Text("TPE1", tags.Artist);
        Text("TALB", tags.Album);
        Text("TYER", tags.Year);
        Text("TCON", tags.Genre);
        Text("TRCK", tags.Track);
        if (!string.IsNullOrWhiteSpace(tags.Comment))
        {
            var body = new MemoryStream();
            body.WriteByte(1);
            body.Write("deu"u8);
            body.Write(Encoding.Unicode.GetPreamble());
            body.Write([0, 0]); // leere Kurzbeschreibung
            body.Write(Encoding.Unicode.GetPreamble());
            body.Write(Encoding.Unicode.GetBytes(tags.Comment.Trim()));
            Frame(frames, "COMM", body.ToArray());
        }

        if (tags.Cover is { } cover)
        {
            var body = new MemoryStream();
            body.WriteByte(0);
            body.Write(Encoding.ASCII.GetBytes(tags.CoverMime));
            body.WriteByte(0);
            body.WriteByte(3); // Vorderseite
            body.WriteByte(0); // leere Beschreibung
            body.Write(cover);
            Frame(frames, "APIC", body.ToArray());
        }

        var tag = frames.ToArray();
        var output = new MemoryStream();
        output.Write("ID3"u8);
        output.Write([3, 0, 0]);
        output.Write(SyncSafe(tag.Length));
        output.Write(tag);
        output.Write(data, audioStart, data.Length - audioStart);
        return output.ToArray();
    }

    private static void Frame(Stream output, string id, byte[] body)
    {
        output.Write(Encoding.ASCII.GetBytes(id));
        var size = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(size, body.Length);
        output.Write(size);
        output.Write([0, 0]);
        output.Write(body);
    }

    private static byte[] SyncSafe(int value) =>
        [(byte)((value >> 21) & 0x7F), (byte)((value >> 14) & 0x7F), (byte)((value >> 7) & 0x7F), (byte)(value & 0x7F)];

    private static int ReadSyncSafe(byte[] d, int i) => (d[i] << 21) | (d[i + 1] << 14) | (d[i + 2] << 7) | d[i + 3];

    private static int Id3Length(byte[] data) =>
        data.Length >= 10 && data[0] == 'I' && data[1] == 'D' && data[2] == '3'
            ? 10 + ReadSyncSafe(data, 6) + ((data[5] & 0x10) != 0 ? 10 : 0)
            : 0;

    private static AudioTags ReadId3(byte[] data)
    {
        int end = Id3Length(data);
        if (end == 0 || data[3] is not (3 or 4))
        {
            return AudioTags.Empty;
        }

        bool v4 = data[3] == 4;
        var text = new Dictionary<string, string>();
        byte[]? cover = null;
        int i = 10;
        while (i + 10 <= end && data[i] != 0)
        {
            string id = Encoding.ASCII.GetString(data, i, 4);
            int size = v4 ? ReadSyncSafe(data, i + 4) : BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(i + 4));
            int body = i + 10;
            if (size <= 0 || body + size > data.Length)
            {
                break;
            }

            if (id[0] == 'T')
            {
                text[id] = DecodeText(data[body], data.AsSpan(body + 1, size - 1));
            }
            else if (id == "COMM" && size > 4)
            {
                var span = data.AsSpan(body + 4, size - 4);
                int skip = SkipTerminated(data[body], span);
                text[id] = DecodeText(data[body], span[skip..]);
            }
            else if (id == "APIC" && size > 4)
            {
                int p = body + 1;
                while (p < body + size && data[p] != 0)
                {
                    p++;
                }

                p += 2; // Null + Bildtyp
                p += SkipTerminated(data[body], data.AsSpan(p, body + size - p));
                cover = data[p..(body + size)];
            }

            i = body + size;
        }

        string Get(string k) => text.TryGetValue(k, out var v) ? v : "";
        return new AudioTags
        {
            Title = Get("TIT2"), Artist = Get("TPE1"), Album = Get("TALB"),
            Year = Get("TYER") is { Length: > 0 } year ? year : Get("TDRC"),
            Genre = Get("TCON"), Track = Get("TRCK"), Comment = Get("COMM"), Cover = cover,
        };
    }

    private static int SkipTerminated(byte encoding, ReadOnlySpan<byte> span)
    {
        bool wide = encoding is 1 or 2;
        for (int k = 0; k + (wide ? 1 : 0) < span.Length; k += wide ? 2 : 1)
        {
            if (span[k] == 0 && (!wide || span[k + 1] == 0))
            {
                return k + (wide ? 2 : 1);
            }
        }

        return span.Length;
    }

    private static string DecodeText(byte encoding, ReadOnlySpan<byte> bytes)
    {
        string s = encoding switch
        {
            1 => bytes is [0xFF, 0xFE, ..] ? Encoding.Unicode.GetString(bytes[2..]) :
                 bytes is [0xFE, 0xFF, ..] ? Encoding.BigEndianUnicode.GetString(bytes[2..]) : Encoding.Unicode.GetString(bytes),
            2 => Encoding.BigEndianUnicode.GetString(bytes),
            3 => Encoding.UTF8.GetString(bytes),
            _ => Encoding.Latin1.GetString(bytes),
        };
        return s.TrimEnd('\0');
    }

    // ── FLAC: VORBIS_COMMENT und PICTURE ───────────────────────────────────────

    private static List<(int Type, byte[] Body)> FlacBlocks(byte[] data, out int audioStart)
    {
        if (data.Length < 8 || data[0] != 'f' || data[1] != 'L' || data[2] != 'a' || data[3] != 'C')
        {
            throw new InvalidDataException("Keine FLAC-Datei.");
        }

        var blocks = new List<(int, byte[])>();
        int i = 4;
        bool last = false;
        while (!last && i + 4 <= data.Length)
        {
            last = (data[i] & 0x80) != 0;
            int type = data[i] & 0x7F;
            int length = (data[i + 1] << 16) | (data[i + 2] << 8) | data[i + 3];
            blocks.Add((type, data[(i + 4)..(i + 4 + length)]));
            i += 4 + length;
        }

        audioStart = i;
        return blocks;
    }

    private static byte[] WriteFlac(byte[] data, AudioTags tags)
    {
        var blocks = FlacBlocks(data, out int audioStart).Where(b => b.Type is not (1 or 4 or 6)).ToList();
        blocks.Add((4, VorbisCommentBody(tags)));
        if (tags.Cover is not null)
        {
            blocks.Add((6, FlacPictureBody(tags)));
        }

        var output = new MemoryStream();
        output.Write("fLaC"u8);
        for (int k = 0; k < blocks.Count; k++)
        {
            var (type, body) = blocks[k];
            output.WriteByte((byte)(type | (k == blocks.Count - 1 ? 0x80 : 0)));
            output.Write([(byte)(body.Length >> 16), (byte)(body.Length >> 8), (byte)body.Length]);
            output.Write(body);
        }

        output.Write(data, audioStart, data.Length - audioStart);
        return output.ToArray();
    }

    private static AudioTags ReadFlac(byte[] data)
    {
        var blocks = FlacBlocks(data, out _);
        var comments = new List<(string, string)>();
        byte[]? cover = null;
        foreach (var (type, body) in blocks)
        {
            if (type == 4)
            {
                comments.AddRange(ParseVorbisCommentBody(body));
            }
            else if (type == 6)
            {
                cover ??= ParseFlacPicture(body);
            }
        }

        return AudioTags.FromVorbisComments(comments) with { Cover = cover };
    }

    /// <summary>Vorbis-Kommentar-Block (Hersteller + Felder, Längen little-endian).</summary>
    internal static byte[] VorbisCommentBody(AudioTags tags) => VorbisCommentBody(tags.VorbisComments());

    internal static byte[] VorbisCommentBody(IEnumerable<(string Key, string Value)> comments)
    {
        var output = new MemoryStream();
        void Str(string s)
        {
            var bytes = Encoding.UTF8.GetBytes(s);
            output.Write(BitConverter.GetBytes((uint)bytes.Length));
            output.Write(bytes);
        }

        Str("MusicWorker");
        var fields = comments.ToList();
        output.Write(BitConverter.GetBytes((uint)fields.Count));
        foreach (var (key, value) in fields)
        {
            Str($"{key}={value}");
        }

        return output.ToArray();
    }

    private static IEnumerable<(string, string)> ParseVorbisCommentBody(byte[] body)
    {
        int p = 0;
        int vendor = BitConverter.ToInt32(body, p);
        p += 4 + vendor;
        int count = BitConverter.ToInt32(body, p);
        p += 4;
        var result = new List<(string, string)>();
        for (int k = 0; k < count && p + 4 <= body.Length; k++)
        {
            int length = BitConverter.ToInt32(body, p);
            p += 4;
            string entry = Encoding.UTF8.GetString(body, p, length);
            p += length;
            int eq = entry.IndexOf('=');
            if (eq > 0)
            {
                result.Add((entry[..eq], entry[(eq + 1)..]));
            }
        }

        return result;
    }

    /// <summary>FLAC-PICTURE-Block (auch Inhalt von METADATA_BLOCK_PICTURE in OGG), Zahlen big-endian.</summary>
    internal static byte[] FlacPictureBody(AudioTags tags)
    {
        var cover = tags.Cover ?? [];
        var mime = Encoding.ASCII.GetBytes(tags.CoverMime);
        var output = new MemoryStream();
        void U32(int v)
        {
            var b = new byte[4];
            BinaryPrimitives.WriteInt32BigEndian(b, v);
            output.Write(b);
        }

        U32(3); // Vorderseite
        U32(mime.Length);
        output.Write(mime);
        U32(0); // keine Beschreibung
        U32(0); // Breite, Höhe, Farbtiefe, Palette: unbekannt
        U32(0);
        U32(0);
        U32(0);
        U32(cover.Length);
        output.Write(cover);
        return output.ToArray();
    }

    internal static byte[]? ParseFlacPicture(byte[] body)
    {
        int p = 4;
        int mime = BinaryPrimitives.ReadInt32BigEndian(body.AsSpan(p));
        p += 4 + mime;
        int description = BinaryPrimitives.ReadInt32BigEndian(body.AsSpan(p));
        p += 4 + description + 16;
        int length = BinaryPrimitives.ReadInt32BigEndian(body.AsSpan(p));
        p += 4;
        return length > 0 && p + length <= body.Length ? body[p..(p + length)] : null;
    }

    // ── WAV: LIST/INFO ────────────────────────────────────────────────────────

    private static readonly (string Id, Func<AudioTags, string> Get)[] InfoFields =
    [
        ("INAM", t => t.Title), ("IART", t => t.Artist), ("IPRD", t => t.Album), ("ICRD", t => t.Year),
        ("IGNR", t => t.Genre), ("ITRK", t => t.Track), ("ICMT", t => t.Comment),
    ];

    private static byte[] WriteWavInfo(byte[] data, AudioTags tags)
    {
        if (data.Length < 12 || Encoding.ASCII.GetString(data, 0, 4) != "RIFF" || Encoding.ASCII.GetString(data, 8, 4) != "WAVE")
        {
            throw new InvalidDataException("Keine WAV-Datei.");
        }

        // Vorhandene LIST/INFO-Blöcke entfernen, alle anderen Chunks (Daten, Marker …) behalten.
        var output = new MemoryStream();
        output.Write(data, 0, 12);
        int i = 12;
        while (i + 8 <= data.Length)
        {
            string id = Encoding.ASCII.GetString(data, i, 4);
            int size = BitConverter.ToInt32(data, i + 4);
            int total = 8 + size + (size % 2);
            total = Math.Min(total, data.Length - i);
            bool isInfo = id == "LIST" && size >= 4 && Encoding.ASCII.GetString(data, i + 8, 4) == "INFO";
            if (!isInfo)
            {
                output.Write(data, i, total);
            }

            i += total;
        }

        var info = new MemoryStream();
        info.Write("INFO"u8);
        foreach (var (fieldId, get) in InfoFields)
        {
            string value = get(tags).Trim();
            if (value.Length == 0)
            {
                continue;
            }

            var bytes = Encoding.UTF8.GetBytes(value + "\0");
            info.Write(Encoding.ASCII.GetBytes(fieldId));
            info.Write(BitConverter.GetBytes(bytes.Length));
            info.Write(bytes);
            if (bytes.Length % 2 == 1)
            {
                info.WriteByte(0);
            }
        }

        if (info.Length > 4)
        {
            output.Write("LIST"u8);
            output.Write(BitConverter.GetBytes((int)info.Length));
            output.Write(info.ToArray());
        }

        var result = output.ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(4), (uint)(result.Length - 8));
        return result;
    }

    private static AudioTags ReadWavInfo(byte[] data)
    {
        var map = new Dictionary<string, string>();
        int i = 12;
        while (i + 8 <= data.Length)
        {
            string id = Encoding.ASCII.GetString(data, i, 4);
            int size = BitConverter.ToInt32(data, i + 4);
            if (id == "LIST" && size >= 4 && Encoding.ASCII.GetString(data, i + 8, 4) == "INFO")
            {
                int p = i + 12;
                int end = Math.Min(data.Length, i + 8 + size);
                while (p + 8 <= end)
                {
                    string field = Encoding.ASCII.GetString(data, p, 4);
                    int length = BitConverter.ToInt32(data, p + 4);
                    map[field] = Encoding.UTF8.GetString(data, p + 8, Math.Min(length, end - p - 8)).TrimEnd('\0');
                    p += 8 + length + (length % 2);
                }
            }

            i += 8 + size + (size % 2);
        }

        string Get(string k) => map.TryGetValue(k, out var v) ? v : "";
        return new AudioTags
        {
            Title = Get("INAM"), Artist = Get("IART"), Album = Get("IPRD"), Year = Get("ICRD"),
            Genre = Get("IGNR"), Track = Get("ITRK"), Comment = Get("ICMT"),
        };
    }
}
