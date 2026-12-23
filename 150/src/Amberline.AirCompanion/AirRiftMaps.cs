namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (Amber Classic, owner's request of 22 December 2026: Summoner's Rift in autumn and in winter, each with a tile of its own in the custom
/// game window). AIR 1.70's window lists the maps the server enables (gameMapEnabledDTOList) that its MapGeneratedData knows, each with the picture
/// map_&lt;id&gt; of ImagePack_misc and the name map_displayname_&lt;id&gt;. The client still has both pictures; it knows map 2 but has no name for it (it
/// would print "**SummonersRiftWinter"), and no longer knows map 6. So before each start the player tool adds, in the AIR copy:
/// <list type="bullet">
/// <item>to every assets/locale/resources-&lt;locale&gt;.swf, the name of maps 2 and 6 and, as their description, the one the bundle has for map 1;</item>
/// <item>to assets/swfs/AirGeneratedContent.swf, map 6 as AIR 1.52 had it (SummonersRiftXmas, ten players).</item>
/// </list>
/// NOT RETAIL either (owner's request of 23 December 2026): the old Twisted Treeline (4) has a tile next to the new one (10), and Riot's two names differ by
/// a "!" at most, so the same bundles' name of map 4 says that it is the old one (<see cref="WithOldTreeline"/>). Everything AIR shows reads that name.
/// A file that already has them, or that is not laid out as the 1.70 one, is left as it is. It never stops a start.
/// </summary>
internal static class AirRiftMaps
{
    /// <summary>
    /// What follows (or, in German, qualifies) the bundle's own name of map 1. Winter is Riot's, from the 1.52 bundles of the seven locales that had map 6;
    /// Autumn follows it (English: MapGeneratedData's "Summoner's Rift (Autumn)"). The Greek, Portuguese, Romanian, Turkish and Chinese ones are
    /// Reconstruction: no client text exists.
    /// </summary>
    internal static readonly (string Locale, string Autumn, string Winter)[] Names =
    [
        ("de_DE", " im Herbst", " im Winter"),
        ("el_GR", " (Φθινόπωρο)", " (Χειμώνας)"),
        ("en_GB", " (Autumn)", " (Winter)"),
        ("en_US", " (Autumn)", " (Winter)"),
        ("es_ES", " (otoño)", " (invierno)"),
        ("fr_FR", " (Automne)", " (Hiver)"),
        ("ko_KR", " (가을)", " (겨울)"),
        ("pl_PL", " (Jesień)", " (Zima)"),
        ("pt_BR", " (Outono)", " (Inverno)"),
        ("ro_RO", " (Toamnă)", " (Iarnă)"),
        ("tr_TR", " (Sonbahar)", " (Kış)"),
        ("zh_CN", "（秋季）", "（冬季）"),
        ("zh_TW", "（秋季）", "（冬季）"),
    ];

    /// <summary>
    /// The name of map 4, {0} being the bundle's own. All are Reconstruction: no client text exists. The tile gives the name 284 pixels and champion select
    /// 271, at 20 pixels of ApplicationFont2; Riot's Greek name with a word after it is wider, so the Greek one is written whole, without its article.
    /// </summary>
    internal static readonly (string Locale, string Name)[] OldTreelineNames =
    [
        ("de_DE", "{0} (alt)"),
        ("el_GR", "Παλιό Δάσος της Σύγχυσης"),
        ("en_GB", "{0} (Old)"),
        ("en_US", "{0} (Old)"),
        ("es_ES", "{0} (viejo)"),
        ("fr_FR", "{0} (ancienne)"),
        ("ko_KR", "{0} (구버전)"),
        ("pl_PL", "{0} (Stara)"),
        ("pt_BR", "{0} (Antigo)"),
        ("ro_RO", "{0} (Vechi)"),
        ("tr_TR", "{0} (Eski)"),
        ("zh_CN", "{0}（旧版）"),
        ("zh_TW", "{0}（舊版）"),
    ];

    private const string NameKey = "map_displayname_", DescriptionKey = "map_description_";
    private const string WinterName = "SummonersRiftXmas", WinterDisplay = "Summoner's Rift (Winter)", AutumnName = "SummonersRiftWinter";
    private const byte PushByte = 0x24, PushString = 0x2C, CallProperty = 0x46, ReturnVoid = 0x47, NewObject = 0x55, FindPropStrict = 0x5D, GetLex = 0x60,
        SetProperty = 0x61, GetLocal0 = 0xD0, PushScope = 0x30;

    internal static string Apply(string airRoot)
    {
        int changed = 0, ready = 0, other = 0;
        void Patch(string path, Func<byte[], (byte[]? File, string State)> rewrite)
        {
            if (!File.Exists(path)) return;
            var state = "other";
            try
            {
                (var file, state) = rewrite(File.ReadAllBytes(path));
                if (file is not null)
                {
                    var temporary = path + ".amber";
                    File.WriteAllBytes(temporary, file);
                    File.Move(temporary, path, overwrite: true);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException or IndexOutOfRangeException
                                                  or ArgumentException or OverflowException) { state = "other"; }
            if (state == "changed") changed++;
            else if (state == "ready") ready++;
            else other++;
        }
        foreach (var (locale, autumn, winter) in Names)
        {
            var oldTreeline = OldTreelineNames.Single(entry => entry.Locale == locale).Name;
            // Two steps, each with its own state: a bundle an earlier player tool changed has the first already.
            Patch(Path.Combine(airRoot, "assets", "locale", $"resources-{locale}.swf"), stock =>
            {
                var (named, first) = WithNames(stock, autumn, winter);
                var (renamed, second) = WithOldTreeline(named ?? stock, oldTreeline);
                return (renamed ?? named, first == "changed" || second == "changed" ? "changed" : first == "other" ? first : second);
            });
        }
        Patch(Path.Combine(airRoot, "assets", "swfs", "AirGeneratedContent.swf"), WithWinterMap);
        return $"autumn, winter and old Treeline maps: {changed} files changed, {ready} ready, {other} left as they are";
    }

    /// <summary>A resources bundle with the names and descriptions of maps 2 and 6: its map bundle's getContent returns one object literal, whose pairs
    /// are pushed one after the other.</summary>
    internal static (byte[]? File, string State) WithNames(byte[] swf, string autumn, string winter)
    {
        if (SwfAbc.Holding(swf, NameKey + 1) is not { } abc) return (null, "other");
        if (abc.IndexOf(NameKey + 2) > 0 || abc.IndexOf(NameKey + 6) > 0) return (null, "ready");
        var (name, description) = (abc.IndexOf(NameKey + 1), abc.IndexOf(DescriptionKey + 1));
        if (description < 0) return (null, "other");
        foreach (var body in abc.Bodies)
        {
            var code = abc.Abc[..body.CodeEnd];
            if (Pushed(code, body) is not { } pushed) continue;
            int ValueOf(int key) { for (var i = 0; i + 1 < pushed.Count; i += 2) if (pushed[i].Text == key) return pushed[i + 1].Text; return -1; }
            var (rift, text) = (ValueOf(name), ValueOf(description));
            if (rift < 1 || text < 1) continue;
            var literal = pushed[^1].End;
            var at = literal;
            if (at >= code.Length || code[at++] != NewObject || SwfAbc.ReadU30(code, ref at) * 2 != pushed.Count) return (null, "other");
            var first = abc.Strings.Count;
            string[] added = [NameKey + 2, abc.Strings[rift] + autumn, DescriptionKey + 2, NameKey + 6, abc.Strings[rift] + winter, DescriptionKey + 6];
            var insert = new List<byte>();
            foreach (var index in new[] { first, first + 1, first + 2, text, first + 3, first + 4, first + 5, text })
            {
                insert.Add(PushString);
                insert.AddRange(SwfAbc.U30(index));
            }
            insert.Add(NewObject);
            insert.AddRange(SwfAbc.U30(pushed.Count / 2 + 4));
            return (Checked(abc.With(added, body, literal, at - literal, [.. insert], stack: 8), added), "changed");
        }
        return (null, "other");
    }

    /// <summary>A resources bundle whose name of map 4 is <paramref name="format"/>, {0} being the name it has: the pair's value becomes another string, so a
    /// text that shares the old one keeps it.</summary>
    internal static (byte[]? File, string State) WithOldTreeline(byte[] swf, string format)
    {
        if (SwfAbc.Holding(swf, NameKey + 4) is not { } abc) return (null, "other");
        var name = abc.IndexOf(NameKey + 4);
        foreach (var body in abc.Bodies)
        {
            var code = abc.Abc[..body.CodeEnd];
            if (Pushed(code, body) is not { } pushed) continue;
            var pair = 0;
            while (pair + 1 < pushed.Count && pushed[pair].Text != name) pair += 2;
            if (pair + 1 >= pushed.Count) continue;
            var at = pushed[^1].End;
            if (at >= code.Length || code[at++] != NewObject || SwfAbc.ReadU30(code, ref at) * 2 != pushed.Count) return (null, "other");
            var (text, start, end) = pushed[pair + 1];
            var own = abc.Strings[text];
            var around = format.Split("{0}");
            if (around.Length == 1 ? own == format : own.StartsWith(around[0], StringComparison.Ordinal) && own.EndsWith(around[1], StringComparison.Ordinal))
                return (null, "ready");
            string[] added = [format.Replace("{0}", own, StringComparison.Ordinal)];
            return (Checked(abc.With(added, body, start, end - start, [PushString, .. SwfAbc.U30(abc.Strings.Count)], stack: 0), added), "changed");
        }
        return (null, "other");
    }

    /// <summary>The strings a bundle's getContent pushes from its start, each with where its instruction starts and ends; null for another method.</summary>
    private static List<(int Text, int Start, int End)>? Pushed(ReadOnlySpan<byte> code, SwfAbc.Body body)
    {
        var at = body.CodeStart;
        if (body.Exceptions || body.CodeEnd - at < 2 || code[at] != GetLocal0 || code[at + 1] != PushScope) return null;
        at += 2;
        var pushed = new List<(int, int, int)>();
        while (at < code.Length && code[at] == PushString)
        {
            var start = at++;
            var text = SwfAbc.ReadU30(code, ref at);
            pushed.Add((text, start, at));
        }
        return pushed.Count == 0 ? null : pushed;
    }

    /// <summary>AirGeneratedContent.swf with map 6 added after the last map of MapGeneratedData.fillMapData, by the same instructions.</summary>
    internal static (byte[]? File, string State) WithWinterMap(byte[] swf)
    {
        if (SwfAbc.Holding(swf, AutumnName) is not { } abc) return (null, "other");
        if (abc.IndexOf(WinterName) > 0) return (null, "ready");
        var autumn = abc.IndexOf(AutumnName);
        foreach (var body in abc.Bodies)
        {
            var code = abc.Abc[..body.CodeEnd];
            for (var start = body.CodeStart; start < body.CodeEnd; start++)
            {
                var at = start;
                Row? last = null;
                var hasAutumn = false;
                while (Map(code, ref at) is { } row) { last = row; hasAutumn |= row.Id == 2 && row.Name == autumn; }
                if (last is null) continue;
                // The rows run to the end of the method, whose last instruction is returnvoid.
                if (!hasAutumn || body.Exceptions || at != body.CodeEnd - 1 || code[at] != ReturnVoid) break;
                var first = abc.Strings.Count;
                byte[] insert =
                [
                    GetLex, .. SwfAbc.U30(last.Maps), PushByte, 6, FindPropStrict, .. SwfAbc.U30(last.Create), PushByte, 6,
                    PushString, .. SwfAbc.U30(first), PushString, .. SwfAbc.U30(first + 1), PushString, .. SwfAbc.U30(last.Description), PushByte, 10,
                    CallProperty, .. SwfAbc.U30(last.Create), 5, SetProperty, .. SwfAbc.U30(last.Key),
                ];
                string[] added = [WinterName, WinterDisplay];
                return (Checked(abc.With(added, body, at, 0, insert, stack: 0), added), "changed");
            }
        }
        return (null, "other");
    }

    private sealed record Row(int Id, int Maps, int Create, int Name, int Description, int Key);

    /// <summary>One <c>maps[id] = createMap(id, name, displayName, description, totalPlayers)</c>; null (and <paramref name="at"/> kept) for anything else.</summary>
    private static Row? Map(ReadOnlySpan<byte> code, ref int at)
    {
        var next = at;
        if (!Op(code, ref next, GetLex) || Number(code, ref next) is not { } maps || Small(code, ref next) is not { } id ||
            !Op(code, ref next, FindPropStrict) || Number(code, ref next) is not { } create || Small(code, ref next) != id ||
            !Op(code, ref next, PushString) || Number(code, ref next) is not { } name || !Op(code, ref next, PushString) || Number(code, ref next) is null ||
            !Op(code, ref next, PushString) || Number(code, ref next) is not { } description || Small(code, ref next) is null ||
            !Op(code, ref next, CallProperty) || Number(code, ref next) != create || Number(code, ref next) != 5 ||
            !Op(code, ref next, SetProperty) || Number(code, ref next) is not { } key) return null;
        at = next;
        return new(id, maps, create, name, description, key);
    }

    private static bool Op(ReadOnlySpan<byte> code, ref int at, byte op) => at < code.Length && code[at++] == op;
    private static int? Small(ReadOnlySpan<byte> code, ref int at) => Op(code, ref at, PushByte) && at < code.Length ? code[at++] : null;
    private static int? Number(ReadOnlySpan<byte> code, ref int at) => at < code.Length ? SwfAbc.ReadU30(code, ref at) : null;

    /// <summary>The new file, once it reads back whole with the added strings at the end of its pool.</summary>
    private static byte[] Checked(byte[] file, string[] added) =>
        SwfAbc.Holding(file, added[0]) is { } abc && abc.Strings.TakeLast(added.Length).SequenceEqual(added) ? file
            : throw new InvalidDataException("the rewritten file does not read back");
}
