using System.Text;

namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (Amber Classic, owner's request of 17 December 2026): ready-made mastery pages for players. The 1.0.0.132 AIR client keeps its
/// mastery pages on the player's PC, not on the server: <c>LocalMasteriesController</c> stores them in the summoner's preferences file,
/// <c>&lt;air&gt;\preferences\&lt;summoner&gt;.properties</c>, an AMF3 <c>UserPrefs</c> object whose <c>masteryPages</c> is an ArrayCollection of
/// <c>MasteryPage { name, points: [MasteryEntry { rank, talentId }] }</c> and <c>currentMasteryPage</c> the selected index (read from the
/// owner's own file). Before each start the player tool adds the presets below to every summoner's file once: never a page the player made, the
/// selected page unchanged, a copy of the file kept beside it, and nothing written unless the whole file was understood and reads back the same.
/// </summary>
internal static class MasteryPresetFiles
{
    /// <summary>The presets, each 30 points the 1.0.0.132 tree accepts (checked with MasteryPage.Create on DATA\Talents\TalentTree.xml).</summary>
    internal static readonly (string Name, (int Talent, int Rank)[] Points)[] Presets =
    [
        ("Preset AD", [(212, 3), (214, 1), (222, 4), (231, 4), (232, 1), (241, 1), (242, 3), (252, 3), (262, 1), (312, 3), (313, 3), (322, 3)]),
        ("Preset AP", [(262, 1), (213, 4), (223, 4), (233, 1), (234, 3), (243, 4), (253, 4), (412, 1), (413, 3), (422, 2), (423, 3)]),
        ("Preset Tank", [(311, 1), (312, 3), (313, 3), (314, 2), (322, 4), (323, 3), (331, 2), (332, 1), (334, 1), (341, 1), (342, 3), (352, 3),
            (362, 1), (211, 1), (212, 1)]),
        // Owner's page of 19 December 2026 (19/11/0), also every bot jungler's (Amberline.Platform PlatformGames.JungleMasteries).
        ("Preset Jungle", [(212, 3), (214, 2), (222, 4), (232, 1), (234, 3), (242, 3), (252, 3), (313, 2), (314, 2), (322, 4), (331, 2), (332, 1)]),
        ("Preset Support", [(411, 1), (412, 3), (413, 3), (414, 1), (422, 4), (423, 3), (432, 4), (433, 3), (434, 1), (442, 2), (443, 4), (444, 1)]),
    ];

    /// <summary>
    /// Earlier versions of a preset, as the tool wrote them. A page with that name and exactly these points (the player never changed it)
    /// is brought to the current version; a page the player changed keeps its points.
    /// </summary>
    internal static readonly (string Name, (int Talent, int Rank)[] Points)[] Earlier =
    [
        ("Preset Jungle", [(211, 1), (212, 3), (214, 2), (222, 4), (231, 4), (232, 1), (241, 1), (242, 3), (252, 3), (262, 1), (311, 1), (312, 3),
            (313, 3)]),
    ];

    /// <summary>Written in the marker; a file marked by an earlier version gets its unchanged presets updated (no page added).</summary>
    private const string MarkerVersion = "presets v2";

    /// <summary>At most this many pages in a book (the presets stop there).</summary>
    internal const int MaxPages = 20;
    private const string MarkerSuffix = ".amber-presets";
    private const string PageClass = ">com.riotgames.platform.gameclient.summoner.masteries.MasteryPage";
    private const string EntryClass = ">com.riotgames.platform.gameclient.summoner.masteries.MasteryEntry";

    /// <summary>Adds the presets to every summoner's preferences file under <paramref name="airRoot"/>; one line of what it did. Never throws.</summary>
    internal static string Apply(string airRoot)
    {
        try
        {
            var folder = Path.Combine(airRoot, "preferences");
            if (!Directory.Exists(folder)) return "mastery-presets: no preferences folder yet";
            var done = new List<string>();
            foreach (var file in Directory.EnumerateFiles(folder, "*.properties"))
            {
                var name = Path.GetFileName(file);
                if (name.StartsWith("shared_", StringComparison.OrdinalIgnoreCase)) continue;
                var marked = File.Exists(file + MarkerSuffix);
                if (marked && File.ReadAllText(file + MarkerSuffix).Contains(MarkerVersion, StringComparison.Ordinal)) continue;
                // A file the presets already went through gets no page back that the player deleted, only its unchanged presets updated.
                var result = ApplyFile(file, addMissing: !marked);
                if (result is not null) done.Add($"{Path.GetFileNameWithoutExtension(name)}: {result}");
            }
            return done.Count == 0 ? "mastery-presets: nothing to do" : "mastery-presets: " + string.Join("; ", done);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return "mastery-presets: skipped (" + ex.Message + ")";
        }
    }

    /// <summary>
    /// A new summoner's preferences file as the 1.0.0.132 AIR client writes it on its first session (read on 19 December 2026 from a new install:
    /// every setting at its default, one mastery page). <see cref="ApplyNewSummoner"/> keeps the settings and replaces the book.
    /// </summary>
    private const string NewPrefsTemplate =
        "CoMTZz5jb20ucmlvdGdhbWVzLnBsYXRmb3JtLmdhbWVjbGllbnQuZG9tYWluLlVzZXJQcmVmcx1uZXdNdXNpY1ZvbHVtZRNtdXNpY011dGUnZnJpZW5kT25s" +
        "aW5lUHJvbXB0cxdjaGF0U2hvd01zZx1oYWRJUFRpbWVCb29zdCVjdXJyZW50TWFzdGVyeVBhZ2UbaGFkWFBXaW5Cb29zdDVoYXNTZWVuU29jaWFsTmV0d29y" +
        "a1Byb21wdB9hbGxvd1NwZWN0YXRvcnMNdm9sdW1lHWhhZFhQVGltZUJvb3N0JWNoYXRSb29tc1RpbWVTdGFtcB9wcmV2aW91c1JlbnRhbHMJbXV0ZSVjaGFt" +
        "cGlvblNtYWxsSWNvbnMhbGFzdFN0b3JlUlNTUmVhZB1sYXN0Sm9KUlNTUmVhZClwZXJzb25hbEltVGltZVN0YW1wcyNuZXdiaWVUaXBzRW5hYmxlZCFFbmFi" +
        "bGVDaGF0RmlsdGVyIWVuYWJsZUFuaW1hdGlvbnMlY2hhdFJvb21zTWF4aW1pemVkGW1hc3RlcnlQYWdlcxlhdXRvSm9pbkxpc3QbaGFkSVBXaW5Cb29zdAQH" +
        "AgIGAQIEAAICAwQDAgIBAgIEAAQAAwMDAwIKB0NmbGV4Lm1lc3NhZ2luZy5pby5BcnJheUNvbGxlY3Rpb24JAwEKI4EDPmNvbS5yaW90Z2FtZXMucGxhdGZv" +
        "cm0uZ2FtZWNsaWVudC5zdW1tb25lci5tYXN0ZXJpZXMuTWFzdGVyeVBhZ2UJbmFtZQ1wb2ludHMGKVBhZ2UgZGUgbWHDrnRyaXNlcyAxCQcBCiOBBT5jb20u" +
        "cmlvdGdhbWVzLnBsYXRmb3JtLmdhbWVjbGllbnQuc3VtbW9uZXIubWFzdGVyaWVzLk1hc3RlcnlFbnRyeQlyYW5rEXRhbGVudElkBAMEgVQKDQQEBIFVCg0E" +
        "BASBXgkBAQI=";

    /// <summary>The empty page a new book starts with, as AIR's own first page; it stays the selected one.</summary>
    internal const string FirstPageName = "Mastery Page 1";

    /// <summary>
    /// NOT RETAIL (Amber Classic, owner's request of 19 December 2026: a new player has the presets from the first session): before AIR logs in,
    /// the file of <paramref name="name"/> (the account's summoner name, or its login) when there is none yet: AIR's default settings with an
    /// empty first page (selected) and the presets, marked as done. A file already there is left to <see cref="Apply"/>. One line of what it did;
    /// never throws for a file problem.
    /// </summary>
    internal static string ApplyNewSummoner(string airRoot, string name)
    {
        if (name.Length is 0 or > 64 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name.Trim() != name || name.Trim('.').Length == 0 ||
            name.StartsWith("shared_", StringComparison.OrdinalIgnoreCase))
            return "mastery-presets: new summoner: name not usable as a file name";
        try
        {
            var folder = Path.Combine(airRoot, "preferences");
            var file = Path.Combine(folder, name + ".properties");
            if (File.Exists(file)) return "mastery-presets: new summoner: the summoner's file is already there";
            if (NewSummonerFile() is not { } bytes) return "mastery-presets: new summoner: the template was not understood";
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(file + ".tmp", bytes);
            File.Move(file + ".tmp", file, overwrite: false);
            File.WriteAllText(file + MarkerSuffix, $"{MarkerVersion}: new summoner, {Presets.Length} preset pages added {DateTime.UtcNow:O}\n");
            return $"mastery-presets: new summoner: {Presets.Length} preset pages written";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return "mastery-presets: new summoner: skipped (" + ex.Message + ")";
        }
    }

    /// <summary>The new summoner's file: the template's settings, its book replaced by an empty first page and the presets; null when the
    /// template does not read back.</summary>
    internal static byte[]? NewSummonerFile()
    {
        var root = new Amf3.Reader(Convert.FromBase64String(NewPrefsTemplate)).Read();
        if (root is not Amf3.Obj prefs || prefs.Get("masteryPages") is not Amf3.Obj { External: Amf3.Arr list }) return null;
        var current = prefs.SealedNames.IndexOf("currentMasteryPage");
        if (current < 0) return null;
        prefs.SealedValues[current] = new Amf3.Int(0);
        list.Dense.Clear();
        list.Dense.Add(NewPage(FirstPageName, []));
        foreach (var (presetName, points) in Presets) list.Dense.Add(NewPage(presetName, points));
        var written = Amf3.Writer.Write(root);
        var check = new Amf3.Reader(written);
        return Amf3.Same(check.Read(), root) && check.AtEnd ? written : null;
    }

    /// <summary>One summoner's file: the presets added (or why not), the marker written once the file is settled; null when it was left alone.</summary>
    internal static string? ApplyFile(string file, bool addMissing = true)
    {
        var bytes = File.ReadAllBytes(file);
        var updated = AddPresets(bytes, out var added, out var replaced, addMissing);
        if (updated is null) return "left as it is (not understood)";
        if (added > 0 || replaced > 0)
        {
            var backup = file + ".before-presets";
            if (!File.Exists(backup)) File.Copy(file, backup);
            File.WriteAllBytes(file + ".tmp", updated);
            File.Move(file + ".tmp", file, overwrite: true);
        }
        File.WriteAllText(file + MarkerSuffix, $"{MarkerVersion}: {added} preset pages added, {replaced} updated {DateTime.UtcNow:O}\n");
        return added > 0 || replaced > 0 ? $"{added} preset pages added, {replaced} updated" : "presets already there";
    }

    /// <summary>The file with the presets its book lacks (by name), up to <see cref="MaxPages"/>; null when the file is not the expected AMF3
    /// <c>UserPrefs</c> or does not read back as the original plus the new pages.</summary>
    internal static byte[]? AddPresets(byte[] original, out int added) => AddPresets(original, out added, out _, addMissing: true);

    /// <summary>As above; also brings a preset page still at an earlier version (<see cref="Earlier"/>) to the current points
    /// (<paramref name="replaced"/>), and adds no page when <paramref name="addMissing"/> is false.</summary>
    internal static byte[]? AddPresets(byte[] original, out int added, out int replaced, bool addMissing)
    {
        added = 0;
        replaced = 0;
        Amf3.Value root;
        try
        {
            var reader = new Amf3.Reader(original);
            root = reader.Read();
            if (!reader.AtEnd) return null;
        }
        catch (Exception ex) when (ex is FormatException or IndexOutOfRangeException or ArgumentException or NotSupportedException) { return null; }
        if (root is not Amf3.Obj prefs || !prefs.ClassName.EndsWith("gameclient.domain.UserPrefs", StringComparison.Ordinal)) return null;
        if (prefs.Get("masteryPages") is not Amf3.Obj { ClassName: "flex.messaging.io.ArrayCollection", External: Amf3.Arr list }) return null;
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var page in list.Dense)
        {
            if (page is not Amf3.Obj p || p.Get("name") is not Amf3.Str n) return null;
            names.Add(n.Text);
        }
        for (var i = 0; i < list.Dense.Count; i++)
        {
            var page = (Amf3.Obj)list.Dense[i];
            var name = ((Amf3.Str)page.Get("name")!).Text;
            var current = Presets.FirstOrDefault(preset => preset.Name == name);
            if (current.Points is null || !Earlier.Any(old => old.Name == name && Ranks(page) is { } ranks && SameRanks(ranks, old.Points)))
                continue;
            list.Dense[i] = NewPage(name, current.Points);
            replaced++;
        }
        foreach (var (name, points) in Presets)
        {
            if (!addMissing || names.Contains(name) || list.Dense.Count >= MaxPages) continue;
            list.Dense.Add(NewPage(name, points));
            added++;
        }
        if (added == 0 && replaced == 0) return original;
        var written = Amf3.Writer.Write(root);
        // The written file must read back as the same tree (the original's values and the new pages).
        try
        {
            var check = new Amf3.Reader(written);
            if (!Amf3.Same(check.Read(), root) || !check.AtEnd) return null;
        }
        catch (Exception ex) when (ex is FormatException or IndexOutOfRangeException or ArgumentException or NotSupportedException) { return null; }
        return written;
    }

    private static Amf3.Obj NewPage(string name, (int Talent, int Rank)[] points)
    {
        var entries = new Amf3.Arr();
        foreach (var (talent, rank) in points)
            entries.Dense.Add(new Amf3.Obj(EntryClass, ["rank", "talentId"], [new Amf3.Int(rank), new Amf3.Int(talent)]));
        return new Amf3.Obj(PageClass, ["name", "points"], [new Amf3.Str(name), entries]);
    }

    /// <summary>A page's ranks above 0 by talent; null when its points are not the expected entries.</summary>
    private static Dictionary<int, int>? Ranks(Amf3.Obj page)
    {
        if (page.Get("points") is not Amf3.Arr points) return null;
        var ranks = new Dictionary<int, int>();
        foreach (var entry in points.Dense)
        {
            if (entry is not Amf3.Obj e || e.Get("talentId") is not Amf3.Int talent || e.Get("rank") is not Amf3.Int rank) return null;
            if (rank.Number > 0) ranks[talent.Number] = ranks.GetValueOrDefault(talent.Number) + rank.Number;
        }
        return ranks;
    }

    private static bool SameRanks(Dictionary<int, int> ranks, (int Talent, int Rank)[] points) =>
        ranks.Count == points.Length && points.All(p => ranks.GetValueOrDefault(p.Talent) == p.Rank);

    /// <summary>A small AMF3 reader and writer: the types a UserPrefs file holds (no Date, XML, ByteArray or Vector: such a file is left alone).
    /// The writer writes every string, object and trait in full (no references), which every AMF3 reader takes.</summary>
    internal static class Amf3
    {
        internal abstract class Value { }
        internal sealed class Undefined : Value { }
        internal sealed class Null : Value { }
        internal sealed class Bool(bool on) : Value { public bool On { get; } = on; }
        internal sealed class Int(int number) : Value { public int Number { get; } = number; }
        internal sealed class Dbl(double number) : Value { public double Number { get; } = number; }
        internal sealed class Str(string text) : Value { public string Text { get; } = text; }

        internal sealed class Arr : Value
        {
            public List<(string Key, Value Value)> Assoc { get; } = [];
            public List<Value> Dense { get; } = [];
        }

        internal sealed class Obj : Value
        {
            public Obj(string className, List<string> sealedNames, List<Value> sealedValues)
            {
                ClassName = className;
                SealedNames = sealedNames;
                SealedValues = sealedValues;
            }
            public string ClassName { get; }
            public bool Dynamic { get; init; }
            public List<string> SealedNames { get; }
            public List<Value> SealedValues { get; }
            public List<(string Key, Value Value)> DynamicMembers { get; } = [];
            /// <summary>An externalizable object's content (flex.messaging.io.ArrayCollection / ObjectProxy: one AMF3 value).</summary>
            public Value? External { get; init; }
            public Value? Get(string name)
            {
                var i = SealedNames.IndexOf(name);
                if (i >= 0) return SealedValues[i];
                foreach (var (key, value) in DynamicMembers) if (key == name) return value;
                return null;
            }
        }

        internal static bool Same(Value a, Value b) => (a, b) switch
        {
            (Undefined, Undefined) or (Null, Null) => true,
            (Bool x, Bool y) => x.On == y.On,
            (Int x, Int y) => x.Number == y.Number,
            (Dbl x, Dbl y) => x.Number.Equals(y.Number),
            (Str x, Str y) => x.Text == y.Text,
            (Arr x, Arr y) => x.Dense.Count == y.Dense.Count && x.Assoc.Count == y.Assoc.Count &&
                x.Dense.Zip(y.Dense).All(p => Same(p.First, p.Second)) &&
                x.Assoc.Zip(y.Assoc).All(p => p.First.Key == p.Second.Key && Same(p.First.Value, p.Second.Value)),
            (Obj x, Obj y) => x.ClassName == y.ClassName && x.Dynamic == y.Dynamic && x.SealedNames.SequenceEqual(y.SealedNames) &&
                x.SealedValues.Zip(y.SealedValues).All(p => Same(p.First, p.Second)) && x.DynamicMembers.Count == y.DynamicMembers.Count &&
                x.DynamicMembers.Zip(y.DynamicMembers).All(p => p.First.Key == p.Second.Key && Same(p.First.Value, p.Second.Value)) &&
                (x.External is null) == (y.External is null) && (x.External is null || Same(x.External, y.External!)),
            _ => false,
        };

        private static readonly HashSet<string> Externals = new(StringComparer.Ordinal)
        {
            "flex.messaging.io.ArrayCollection", "flex.messaging.io.ObjectProxy",
        };

        internal sealed class Reader(byte[] data)
        {
            private int _at;
            private readonly List<string> _strings = [];
            private readonly List<Value> _objects = [];
            private readonly List<(string Class, bool External, bool Dynamic, List<string> Names)> _traits = [];

            public bool AtEnd => _at == data.Length;

            private byte Byte() => _at < data.Length ? data[_at++] : throw new FormatException("AMF3: end of data");

            private int U29()
            {
                var value = 0;
                for (var n = 0; n < 4; n++)
                {
                    var b = Byte();
                    if (n < 3)
                    {
                        value = (value << 7) | (b & 0x7F);
                        if ((b & 0x80) == 0) return value;
                    }
                    else return (value << 8) | b;
                }
                return value;
            }

            private string String()
            {
                var header = U29();
                if ((header & 1) == 0) return _strings[header >> 1];
                var length = header >> 1;
                if (length == 0) return "";
                if (_at + length > data.Length) throw new FormatException("AMF3: string past the end");
                var text = Encoding.UTF8.GetString(data, _at, length);
                _at += length;
                _strings.Add(text);
                return text;
            }

            public Value Read()
            {
                var marker = Byte();
                switch (marker)
                {
                    case 0x00: return new Undefined();
                    case 0x01: return new Null();
                    case 0x02: return new Bool(false);
                    case 0x03: return new Bool(true);
                    case 0x04:
                    {
                        var v = U29();
                        return new Int((v & 0x10000000) != 0 ? v - 0x20000000 : v);
                    }
                    case 0x05:
                    {
                        if (_at + 8 > data.Length) throw new FormatException("AMF3: double past the end");
                        var v = System.Buffers.Binary.BinaryPrimitives.ReadDoubleBigEndian(data.AsSpan(_at, 8));
                        _at += 8;
                        return new Dbl(v);
                    }
                    case 0x06: return new Str(String());
                    case 0x09:
                    {
                        var header = U29();
                        if ((header & 1) == 0) return _objects[header >> 1];
                        var array = new Arr();
                        _objects.Add(array);
                        for (var key = String(); key.Length > 0; key = String()) array.Assoc.Add((key, Read()));
                        for (var i = 0; i < header >> 1; i++) array.Dense.Add(Read());
                        return array;
                    }
                    case 0x0A:
                    {
                        var header = U29();
                        if ((header & 1) == 0) return _objects[header >> 1];
                        (string Class, bool External, bool Dynamic, List<string> Names) traits;
                        if ((header & 2) == 0) traits = _traits[header >> 2];
                        else
                        {
                            var external = (header & 4) != 0;
                            var dynamic = (header & 8) != 0;
                            var count = header >> 4;
                            var className = String();
                            var names = new List<string>();
                            for (var i = 0; i < count; i++) names.Add(String());
                            traits = (className, external, dynamic, names);
                            _traits.Add(traits);
                        }
                        if (traits.External)
                        {
                            if (!Externals.Contains(traits.Class)) throw new NotSupportedException("AMF3: unknown externalizable " + traits.Class);
                            var slot = _objects.Count;
                            _objects.Add(new Null());
                            var proxy = new Obj(traits.Class, [], []) { External = Read() };
                            _objects[slot] = proxy;
                            return proxy;
                        }
                        var obj = new Obj(traits.Class, [.. traits.Names], []) { Dynamic = traits.Dynamic };
                        _objects.Add(obj);
                        foreach (var _ in traits.Names) obj.SealedValues.Add(Read());
                        if (traits.Dynamic)
                            for (var key = String(); key.Length > 0; key = String()) obj.DynamicMembers.Add((key, Read()));
                        return obj;
                    }
                    default: throw new NotSupportedException($"AMF3: marker 0x{marker:X2} at {_at - 1}");
                }
            }
        }

        internal static class Writer
        {
            public static byte[] Write(Value value)
            {
                var output = new MemoryStream();
                WriteValue(output, value);
                return output.ToArray();
            }

            private static void U29(Stream s, int value)
            {
                if (value < 0 || value > 0x1FFFFFFF) throw new ArgumentException("AMF3: U29 out of range");
                if (value < 0x80) s.WriteByte((byte)value);
                else if (value < 0x4000) { s.WriteByte((byte)((value >> 7) | 0x80)); s.WriteByte((byte)(value & 0x7F)); }
                else if (value < 0x200000)
                {
                    s.WriteByte((byte)((value >> 14) | 0x80)); s.WriteByte((byte)(((value >> 7) & 0x7F) | 0x80)); s.WriteByte((byte)(value & 0x7F));
                }
                else
                {
                    s.WriteByte((byte)((value >> 22) | 0x80)); s.WriteByte((byte)(((value >> 15) & 0x7F) | 0x80));
                    s.WriteByte((byte)(((value >> 8) & 0x7F) | 0x80)); s.WriteByte((byte)(value & 0xFF));
                }
            }

            private static void String(Stream s, string text)
            {
                var bytes = Encoding.UTF8.GetBytes(text);
                U29(s, (bytes.Length << 1) | 1);
                s.Write(bytes);
            }

            private static void WriteValue(Stream s, Value value)
            {
                switch (value)
                {
                    case Undefined: s.WriteByte(0x00); break;
                    case Null: s.WriteByte(0x01); break;
                    case Bool b: s.WriteByte(b.On ? (byte)0x03 : (byte)0x02); break;
                    case Int i when i.Number is >= -0x10000000 and <= 0x0FFFFFFF:
                        s.WriteByte(0x04); U29(s, i.Number & 0x1FFFFFFF); break;
                    case Int i:
                        WriteValue(s, new Dbl(i.Number)); break;
                    case Dbl d:
                    {
                        s.WriteByte(0x05);
                        Span<byte> buffer = stackalloc byte[8];
                        System.Buffers.Binary.BinaryPrimitives.WriteDoubleBigEndian(buffer, d.Number);
                        s.Write(buffer);
                        break;
                    }
                    case Str str: s.WriteByte(0x06); String(s, str.Text); break;
                    case Arr a:
                        s.WriteByte(0x09);
                        U29(s, (a.Dense.Count << 1) | 1);
                        foreach (var (key, member) in a.Assoc) { String(s, key); WriteValue(s, member); }
                        String(s, "");
                        foreach (var member in a.Dense) WriteValue(s, member);
                        break;
                    case Obj o when o.External is not null:
                        s.WriteByte(0x0A);
                        U29(s, 0b0111);
                        String(s, o.ClassName);
                        WriteValue(s, o.External);
                        break;
                    case Obj o:
                        s.WriteByte(0x0A);
                        U29(s, (o.SealedNames.Count << 4) | (o.Dynamic ? 8 : 0) | 0b0011);
                        String(s, o.ClassName);
                        foreach (var name in o.SealedNames) String(s, name);
                        foreach (var member in o.SealedValues) WriteValue(s, member);
                        if (o.Dynamic)
                        {
                            foreach (var (key, member) in o.DynamicMembers) { String(s, key); WriteValue(s, member); }
                            String(s, "");
                        }
                        break;
                    default: throw new NotSupportedException("AMF3: cannot write " + value.GetType().Name);
                }
            }
        }
    }
}
