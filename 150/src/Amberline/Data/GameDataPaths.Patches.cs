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
/// <c>Remove</c> (a list of parameter names) takes parameters off each matched block, and <c>Before</c> (a list of blocks) goes in front of each
/// matched block, in the same list: a block that reads a <c>DamageByLevel</c> table can then read <c>DamageVar</c>, set by a
/// <c>BBGetSpellEffect</c> placed before it. An entry needs at least one of <c>Set</c>, <c>Block</c>, <c>Remove</c> and <c>Before</c>, or is an
/// <c>Append</c> entry: <c>Global</c> and <c>Append</c> (a list of blocks) only, which adds the blocks at the end of that hook and makes the hook when the
/// shipped script has none (Jax's 1.0.0.138 stack on a missed attack goes in a <c>CharOnMiss</c> that CharScriptJax lacks).
/// <c>Blocks</c> (a list of blocks) replaces each matched block, where it sits in a list (a hook or <c>SubBlocks</c>), by those blocks in order; a
/// block written <c>{ Function = "Matched" }</c>, at any depth of the list, stands for the matched block itself (with <c>Set</c> applied when
/// given; <c>{ Function = "Matched", Set = { ... } }</c> sets those parameters on that copy only), so a patch can put a condition around a shipped
/// block; <c>Blocks = {}</c> deletes it. An entry with <c>Global</c> and <c>Value</c> only sets a plain global of the script (<c>ChannelDuration</c>);
/// with <c>New = true</c> as well, it adds a global the script does not have (<c>PersistsThroughDeath</c>).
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
            if (Field(map, "Value") is { } constant && Field(map, "Function") is null)
            {
                // A plain global (ChannelDuration = 1.25): the entry's Value replaces it; the script must already have it, unless the entry says
                // New = true (a flag the shipped script lacks: PersistsThroughDeath on Viktor's Gravity Field, 1.0.0.136).
                var isNew = Field(map, "New") is LuaValue.Boolean { Value: true };
                if (isNew && globals.ContainsKey(global)) throw new InvalidDataException($"{patch}: {Path.GetFileName(shipped)} already has {global}");
                if (!isNew && !globals.ContainsKey(global)) throw new InvalidDataException($"{patch}: {Path.GetFileName(shipped)} has no {global}");
                globals[global] = constant;
                continue;
            }
            if (Field(map, "Append") is { } appended)
            {
                // A hook the shipped script may not have (CharOnMissBuildingBlocks): the blocks go at the end of its list, which is made if absent.
                var existing = globals.TryGetValue(global, out var current) ? Items(current) : [];
                globals[global] = new LuaValue.Array([.. existing, .. Items(appended)]);
                continue;
            }
            var function = Text(map, "Function") ?? throw new InvalidDataException($"{patch}: an entry has no Function");
            var where = Field(map, "Where") as LuaValue.Map;
            var replacement = Field(map, "Block") as LuaValue.Map;
            var set = Field(map, "Set") as LuaValue.Map;
            var remove = Field(map, "Remove") is { } removed ? Items(removed).ToList() : null;
            var before = Field(map, "Before") is { } inserted ? Items(inserted).ToList() : null;
            var splice = Field(map, "Blocks") is { } spliced ? Items(spliced).ToList() : null;
            if (set is null && replacement is null && remove is null && before is null && splice is null)
                throw new InvalidDataException($"{patch}: an entry has no Set, Block, Remove, Before or Blocks");
            var edit = new BlockEdit(function, where, set, replacement, remove, before) { Splice = splice };
            var expected = Field(map, "Count") is LuaValue.Number count ? (int)count.Value : 1;
            if (!globals.TryGetValue(global, out var hook)) throw new InvalidDataException($"{patch}: {Path.GetFileName(shipped)} has no {global}");
            var matched = 0;
            globals[global] = Rewrite(hook, edit, ref matched);
            if (matched != expected)
                throw new InvalidDataException($"{patch}: {function} in {global} matched {matched} blocks, expected {expected}");
            if (before is not null && edit.Inserted != matched)
                throw new InvalidDataException($"{patch}: {function} in {global}: Before went in front of {edit.Inserted} of {matched} blocks");
        }
        var builder = new System.Text.StringBuilder();
        builder.Append("-- ").Append(Path.GetFileName(shipped)).Append(" of the player's files, with ").Append(Path.GetFileName(patch)).Append('\n');
        foreach (var (name, value) in globals)
        {
            // A closure (UpdateBuffs = function() end in InfernalGuardian) has no table spelling; the engine never calls one (BbValue.Closure is
            // inert data), so it is left out, as the written scripts leave theirs out (GameDataPaths.Authored).
            if (value is LuaValue.Global { Name: null })
            {
                builder.Append("-- ").Append(name).Append(": a closure in the shipped file, left out\n");
                continue;
            }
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

    private sealed record BlockEdit(string Function, LuaValue.Map? Where, LuaValue.Map? Set, LuaValue.Map? Replacement, List<LuaValue>? Remove,
        List<LuaValue>? Before)
    {
        /// <summary>How many times <see cref="Before"/> went in (a matched block outside a list of blocks gets none).</summary>
        public int Inserted { get; set; }

        /// <summary>The blocks that take the matched block's place in its list (<c>Blocks</c>), or null.</summary>
        public List<LuaValue>? Splice { get; init; }
    }

    // A spliced block with the placeholder { Function = "Matched" } replaced, at any depth, by the matched block.
    private static LuaValue Substitute(LuaValue value, LuaValue self) => value switch
    {
        LuaValue.Map map when Text(map, "Function") == "Matched" => Field(map, "Set") is LuaValue.Map own ? WithParams(self, own) : self,
        LuaValue.Map map => new LuaValue.Map(map.Values.ToDictionary(pair => pair.Key, pair => Substitute(pair.Value, self))),
        LuaValue.Array array => new LuaValue.Array(array.Values.Select(item => Substitute(item, self)).ToList()),
        _ => value,
    };

    // The matched block with some of its parameters replaced: { Function = "Matched", Set = { PercentOfAttack = 1.5 } } in a Blocks list.
    private static LuaValue WithParams(LuaValue block, LuaValue.Map set)
    {
        if (block is not LuaValue.Map map || Field(map, "Params") is not LuaValue.Map parameters) return block;
        var merged = new Dictionary<LuaValue, LuaValue>(parameters.Values);
        foreach (var (key, value) in set.Values) merged[key] = value;
        var whole = new Dictionary<LuaValue, LuaValue>(map.Values) { [new LuaValue.String("Params")] = new LuaValue.Map(merged) };
        return new LuaValue.Map(whole);
    }

    private static bool Matches(LuaValue value, BlockEdit edit) =>
        value is LuaValue.Map map && Text(map, "Function") == edit.Function && Field(map, "Params") is LuaValue.Map block &&
        (edit.Where is null || edit.Where.Values.All(pair => block.Values.TryGetValue(pair.Key, out var actual) && Same(pair.Value, actual)));

    private static LuaValue Rewrite(LuaValue value, BlockEdit edit, ref int matched)
    {
        switch (value)
        {
            case LuaValue.Array array:
            {
                var items = new List<LuaValue>(array.Values.Count);
                foreach (var item in array.Values)
                {
                    if (edit.Before is not null && Matches(item, edit))
                    {
                        items.AddRange(edit.Before);
                        edit.Inserted++;
                    }
                    if (edit.Splice is not null && Matches(item, edit))
                    {
                        // The matched block itself, with its own depth rewritten and Set/Remove applied (counted once, there).
                        var self = Rewrite(item, edit with { Splice = null, Before = null, Replacement = null }, ref matched);
                        foreach (var added in edit.Splice) items.Add(Substitute(added, self));
                        continue;
                    }
                    items.Add(Rewrite(item, edit, ref matched));
                }
                return new LuaValue.Array(items);
            }
            case LuaValue.Map map:
            {
                var values = new Dictionary<LuaValue, LuaValue>();
                foreach (var (key, child) in map.Values) values[key] = Rewrite(child, edit, ref matched);
                if (Matches(map, edit))
                {
                    matched++;
                    if (edit.Replacement is not null)
                    {
                        var whole = new Dictionary<LuaValue, LuaValue>(edit.Replacement.Values);
                        if (values.TryGetValue(new LuaValue.String("SubBlocks"), out var kept)) whole[new LuaValue.String("SubBlocks")] = kept;
                        return new LuaValue.Map(whole);
                    }
                    var changed = new Dictionary<LuaValue, LuaValue>(((LuaValue.Map)values[new LuaValue.String("Params")]).Values);
                    if (edit.Remove is not null)
                        foreach (var key in edit.Remove)
                            if (!changed.Remove(key)) throw new InvalidDataException($"{edit.Function}: no parameter {Describe(key)} to remove");
                    if (edit.Set is not null)
                        foreach (var (key, written) in edit.Set.Values) changed[key] = written;
                    values[new LuaValue.String("Params")] = new LuaValue.Map(changed);
                }
                return new LuaValue.Map(values);
            }
            default:
                return value;
        }
    }

    private static string Describe(LuaValue value) => value switch
    {
        LuaValue.String s => s.Value,
        LuaValue.Global g => g.Name ?? "nil",
        _ => $"{value}",
    };
}
