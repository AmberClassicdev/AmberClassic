namespace Amberline.Data;

/// <summary>
/// NOT RETAIL: changes to a shipped 1.0.0.132 script that the 1.0.0.150 balance needs, without writing the whole script again (150/scripts/Patches).
/// The 150 client ships its scripts without gameplay, so the 132 script of the same name runs; where a later patch note changes one of its numbers
/// (Sona's songs, 1.0.0.143), a patch file names the block and the parameters to set, and the server applies it to the player's own 132 file when it
/// reads it. The repository holds only the change, not the script.
/// <para>
/// <c>Patches/&lt;Name&gt;.lua</c> (read by <see cref="LuaTableSource"/>) assigns <c>Patches</c>, a list of entries: <c>Global</c> (the hook table,
/// <c>SelfExecuteBuildingBlocks</c>), <c>Function</c> (the block's function name, as a string), <c>Where</c> (parameters the block must have, with
/// these values; a constant such as <c>MO_MULTIPLY</c> is written as a string), <c>Set</c> (the parameters to write) and <c>Count</c> (how many blocks
/// must match; default 1). In place of <c>Set</c>, <c>Block</c> (a whole block: <c>Function</c> and <c>Params</c>) replaces each matched block, keeping
/// its <c>SubBlocks</c>: a number the 132 script writes in a table can then be read from the player's 150 spell data instead (<c>BBGetSpellEffect</c>).
/// An entry with <c>Global</c> and <c>Value</c> only (no <c>Function</c>) sets a number global of the script (<c>ChannelDuration</c>).
/// <c>Before</c> (a list of blocks) puts those blocks ahead of each matched block in its list, alone or with <c>Set</c>/<c>Block</c>: a value the
/// matched block then reads (a rank, a number of the 150 data).
/// Blocks are found at any depth (<c>SubBlocks</c> included). A patch that matches another number of blocks, or a file
/// the patch cannot be written back for, fails the load: the script then reads as an error, never as the unpatched script.
/// </para>
/// <c>&lt;Name&gt;</c> is a spell or item script (<c>SonaHymnofValor</c>, applied when the merged folder is built) or a character script
/// (<c>CharScriptSona</c>, applied when <see cref="Data"/> answers for it).
/// </summary>
public sealed partial class GameDataPaths
{
    /// <summary>The patch file for a script file name (<c>SonaHymnofValor.luaobj</c>, <c>CharScriptSona.luaobj</c>), or null.</summary>
    internal static string? PatchFor(string scriptFileName)
    {
        if (AuthoredRoot is not { } root || !scriptFileName.EndsWith(".luaobj", StringComparison.OrdinalIgnoreCase)) return null;
        var file = CaseInsensitivePaths.Resolve(Path.Combine(root, "Patches", scriptFileName[..^".luaobj".Length] + ".lua"));
        return File.Exists(file) ? file : null;
    }

    /// <summary>The patch files, for the merged folder's plan key.</summary>
    internal static IEnumerable<string> PatchFiles()
    {
        var folder = AuthoredRoot is { } root ? Path.Combine(root, "Patches") : null;
        if (folder is null || !Directory.Exists(folder)) return [];
        return Directory.EnumerateFiles(folder, "*.lua").OrderBy(file => file, StringComparer.Ordinal);
    }

    /// <summary>The shipped script <paramref name="shipped"/> with <paramref name="patch"/> applied, as source text.</summary>
    internal static string ComposePatched(string shipped, string patch)
    {
        var loaded = LuaObjectReader.Load(shipped);
        if (loaded.Status != LuaLoadStatus.Success)
            throw new InvalidDataException($"{Path.GetFileName(patch)}: {Path.GetFileName(shipped)} does not load ({loaded.Error ?? loaded.Reason})");
        var patches = LuaTableSource.Load(File.ReadAllText(patch), patch);
        if (patches.Status != LuaLoadStatus.Success) throw new InvalidDataException(patches.Error);
        if (!patches.Globals.TryGetValue("Patches", out var list)) throw new InvalidDataException($"{patch}: no Patches table");
        var globals = new Dictionary<string, LuaValue>(loaded.Globals, StringComparer.Ordinal);
        foreach (var entry in Items(list))
        {
            if (entry is not LuaValue.Map map) throw new InvalidDataException($"{patch}: a patch entry is not a table");
            var global = Text(map, "Global") ?? throw new InvalidDataException($"{patch}: an entry has no Global");
            if (Field(map, "Value") is LuaValue.Number scalar && Field(map, "Function") is null)
            {
                // A scalar global of the script (ChannelDuration): the 132 file must hold a number there.
                if (!globals.TryGetValue(global, out var held) || held is not LuaValue.Number)
                    throw new InvalidDataException($"{patch}: {Path.GetFileName(shipped)} has no number {global}");
                globals[global] = scalar;
                continue;
            }
            var function = Text(map, "Function") ?? throw new InvalidDataException($"{patch}: an entry has no Function");
            var where = Field(map, "Where") as LuaValue.Map;
            var replacement = Field(map, "Block") as LuaValue.Map;
            var before = Field(map, "Before") is { } inserted ? Items(inserted).ToArray() : null;
            var set = Field(map, "Set") as LuaValue.Map ??
                      (replacement is null && before is null ? throw new InvalidDataException($"{patch}: an entry has no Set, Block or Before") : null);
            var expected = Field(map, "Count") is LuaValue.Number count ? (int)count.Value : 1;
            if (!globals.TryGetValue(global, out var hook)) throw new InvalidDataException($"{patch}: {Path.GetFileName(shipped)} has no {global}");
            var matched = 0;
            globals[global] = Rewrite(hook, function, where, set, replacement, before, ref matched);
            if (matched != expected)
                throw new InvalidDataException($"{patch}: {function} in {global} matched {matched} blocks, expected {expected}");
        }
        var builder = new System.Text.StringBuilder();
        builder.Append("-- ").Append(Path.GetFileName(shipped)).Append(" of the player's files, with ").Append(Path.GetFileName(patch)).Append('\n');
        foreach (var (name, value) in globals)
        {
            var source = WriteValue(value) ?? throw new InvalidDataException($"{patch}: {name} of {Path.GetFileName(shipped)} cannot be written back");
            builder.Append(name).Append(" = ").Append(source).Append('\n');
        }
        return builder.ToString();
    }

    /// <summary>A shipped character script with its patch applied, written to the cache; the path of the patched file.</summary>
    internal static string PatchedCharacterScript(string shipped, string patch)
    {
        var key = $"{shipped}|{new FileInfo(shipped).Length}|{File.GetLastWriteTimeUtc(shipped).Ticks}|{patch}|{new FileInfo(patch).Length}|" +
                  File.GetLastWriteTimeUtc(patch).Ticks;
        var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(key)))[..16].ToLowerInvariant();
        var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "amberline-150-data", "patched-" + hash)).FullName;
        var target = Path.Combine(folder, Path.GetFileName(shipped));
        if (File.Exists(target)) return target;
        var temporary = target + "." + Environment.ProcessId + "-" + Guid.NewGuid().ToString("N")[..8];
        File.WriteAllText(temporary, ComposePatched(shipped, patch));
        try { File.Move(temporary, target); }
        catch (IOException) when (File.Exists(target)) { File.Delete(temporary); }
        return target;
    }

    private static LuaValue? Field(LuaValue.Map map, string key) =>
        map.Values.TryGetValue(new LuaValue.String(key), out var value) ? value : null;

    private static string? Text(LuaValue.Map map, string key) => Field(map, key) switch
    {
        LuaValue.String s => s.Value,
        LuaValue.Global g => g.Name,
        _ => null,
    };

    private static IEnumerable<LuaValue> Items(LuaValue value) => value switch
    {
        LuaValue.Array array => array.Values,
        LuaValue.Map map => map.Values.Where(pair => pair.Key is LuaValue.Number).OrderBy(pair => ((LuaValue.Number)pair.Key).Value)
            .Select(pair => pair.Value)
            .Concat(map.Values.TryGetValue(new LuaValue.String("[array]"), out var mixed) && mixed is LuaValue.Array rest ? rest.Values : []),
        _ => [],
    };

    // A patch value and a shipped value agree: the same number, string or boolean, or a constant named as a string.
    private static bool Same(LuaValue wanted, LuaValue actual) => (wanted, actual) switch
    {
        (LuaValue.Number a, LuaValue.Number b) => a.Value == b.Value,
        (LuaValue.String a, LuaValue.String b) => a.Value == b.Value,
        (LuaValue.String a, LuaValue.Global b) => a.Value == b.Name,
        (LuaValue.Global a, LuaValue.Global b) => a.Name == b.Name,
        (LuaValue.Boolean a, LuaValue.Boolean b) => a.Value == b.Value,
        _ => false,
    };

    private static bool Matches(LuaValue value, string function, LuaValue.Map? where) =>
        value is LuaValue.Map map && Text(map, "Function") == function && Field(map, "Params") is LuaValue.Map block &&
        (where is null || where.Values.All(pair => block.Values.TryGetValue(pair.Key, out var actual) && Same(pair.Value, actual)));

    private static LuaValue Rewrite(LuaValue value, string function, LuaValue.Map? where, LuaValue.Map? set, LuaValue.Map? replacement,
        LuaValue[]? before, ref int matched)
    {
        switch (value)
        {
            case LuaValue.Array array:
            {
                var items = new List<LuaValue>(array.Values.Count);
                foreach (var item in array.Values)
                {
                    // Before: blocks run ahead of each matched block, in the same list (a value the matched block then reads).
                    if (before is not null && Matches(item, function, where)) items.AddRange(before);
                    items.Add(Rewrite(item, function, where, set, replacement, before, ref matched));
                }
                return new LuaValue.Array(items);
            }
            case LuaValue.Map map:
            {
                var values = new Dictionary<LuaValue, LuaValue>();
                foreach (var (key, child) in map.Values) values[key] = Rewrite(child, function, where, set, replacement, before, ref matched);
                var name = Text(map, "Function");
                if (name == function && values.TryGetValue(new LuaValue.String("Params"), out var parameters) && parameters is LuaValue.Map block &&
                    (where is null || where.Values.All(pair => block.Values.TryGetValue(pair.Key, out var actual) && Same(pair.Value, actual))))
                {
                    matched++;
                    if (replacement is not null)
                    {
                        var whole = new Dictionary<LuaValue, LuaValue>(replacement.Values);
                        if (values.TryGetValue(new LuaValue.String("SubBlocks"), out var kept)) whole[new LuaValue.String("SubBlocks")] = kept;
                        return new LuaValue.Map(whole);
                    }
                    if (set is null) return new LuaValue.Map(values);
                    var changed = new Dictionary<LuaValue, LuaValue>(block.Values);
                    foreach (var (key, written) in set.Values) changed[key] = written;
                    values[new LuaValue.String("Params")] = new LuaValue.Map(changed);
                }
                return new LuaValue.Map(values);
            }
            default:
                return value;
        }
    }
}
