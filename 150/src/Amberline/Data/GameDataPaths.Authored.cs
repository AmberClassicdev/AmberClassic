namespace Amberline.Data;

/// <summary>
/// NOT RETAIL: the scripts written for Amberline (150/scripts), read as data source by <see cref="LuaTableSource"/>. The 1.0.0.150 client ships
/// its scripts without gameplay (<see cref="ScriptsRoot"/>), and the champions 150 adds (and a few reworked spells) have no shipped script in any
/// release, so their kits are written by hand in the shipped building-block vocabulary. A written script wins over every shipped file of its name:
/// <list type="bullet">
/// <item><c>Spells/&lt;Name&gt;.lua</c> enters the merged Spells folder as <c>&lt;Name&gt;.luaobj</c> (<see cref="BuildMerged"/>), so the readers
/// that list the folder (the script resolver's index) see it as they see a shipped one;</item>
/// <item><c>Items/&lt;id&gt;.lua</c> enters the merged Items folder as <c>&lt;id&gt;.luaobj</c> the same way (the item module lists that folder);</item>
/// <item><c>Characters/CharScript&lt;Name&gt;.lua</c> answers <c>Characters/&lt;any&gt;/Scripts/CharScript&lt;Name&gt;.luaobj</c> in <see cref="Data"/>.</item>
/// </list>
/// The folder is <c>AMBERLINE_AUTHORED_SCRIPTS</c> when set, else <c>authored-scripts</c> beside the binaries (the build copies 150/scripts there),
/// else the repository's 150/scripts above them (a build run from the tree); none found, nothing changes.
/// </summary>
public sealed partial class GameDataPaths
{
    /// <summary>The environment variable of <see cref="AuthoredRoot"/>.</summary>
    public const string AuthoredScriptsVariable = "AMBERLINE_AUTHORED_SCRIPTS";

    /// <summary>The folder name the build gives 150/scripts beside the binaries.</summary>
    public const string AuthoredScriptsFolder = "authored-scripts";

    private static readonly Lazy<string?> LocatedAuthoredRoot = new(LocateAuthoredRoot);

    /// <summary>The folder of the written scripts, or null.</summary>
    public static string? AuthoredRoot => LocatedAuthoredRoot.Value;

    private static string? LocateAuthoredRoot()
    {
        var configured = Environment.GetEnvironmentVariable(AuthoredScriptsVariable);
        if (!string.IsNullOrWhiteSpace(configured)) return Directory.Exists(configured) ? Path.GetFullPath(configured) : null;
        var beside = Path.Combine(AppContext.BaseDirectory, AuthoredScriptsFolder);
        if (Directory.Exists(beside)) return beside;
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var tree = Path.Combine(directory.FullName, "150", "scripts");
            if (Directory.Exists(tree)) return tree;
        }
        return null;
    }

    /// <summary>The written spell scripts: file name as the merged folder holds it (<c>&lt;Name&gt;.luaobj</c>) -> source file.</summary>
    internal static IEnumerable<(string Name, string Source)> AuthoredSpells() => AuthoredScripts("Spells");

    /// <summary>The written scripts of one merged folder (<c>Spells</c>, <c>Items</c>): file name as the merged folder holds it -> source file.</summary>
    internal static IEnumerable<(string Name, string Source)> AuthoredScripts(string merged)
    {
        var folder = AuthoredRoot is { } root ? Path.Combine(root, merged) : null;
        if (folder is null || !Directory.Exists(folder)) yield break;
        foreach (var file in Directory.EnumerateFiles(folder, "*.lua").OrderBy(f => f, StringComparer.Ordinal))
            yield return (Path.GetFileNameWithoutExtension(file) + ".luaobj", file);
    }

    /// <summary>
    /// The merged file of a written spell script: the globals of the release's own stub of that name (its <c>BuffName</c>, <c>SpellToggleSlot</c>,
    /// <c>AutoBuffActivateEffect</c>, flags and preload table, read from the player's files), written out as source, then the written script, whose
    /// assignments replace the stub's of the same name. No stub (or one that does not load): the written script alone.
    /// </summary>
    internal static string ComposeAuthored(string? stub, string written)
    {
        var text = File.ReadAllText(written);
        if (stub is null || !stub.EndsWith(".luaobj", StringComparison.OrdinalIgnoreCase)) return text;
        var loaded = LuaObjectReader.Load(stub);
        if (loaded.Status != LuaLoadStatus.Success) return text;
        var builder = new System.Text.StringBuilder();
        builder.Append("-- globals of the release's ").Append(Path.GetFileName(stub)).Append('\n');
        foreach (var (name, value) in loaded.Globals)
        {
            if (WriteValue(value) is not { } source) continue;
            builder.Append(name).Append(" = ").Append(source).Append('\n');
        }
        builder.Append("-- written for Amberline: ").Append(Path.GetFileName(written)).Append('\n').Append(text);
        return builder.ToString();
    }

    // A value as LuaTableSource reads it back; null for what it cannot (a closure).
    private static string? WriteValue(LuaValue value)
    {
        switch (value)
        {
            case LuaValue.Nil: return "nil";
            case LuaValue.Boolean b: return b.Value ? "true" : "false";
            case LuaValue.Number n: return n.Value.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
            case LuaValue.String s: return Quote(s.Value);
            case LuaValue.Global { Name: { } name }: return name;
            case LuaValue.Array a:
            {
                var items = a.Values.Select(WriteValue).ToArray();
                return items.Any(item => item is null) ? null : "{ " + string.Join(", ", items) + " }";
            }
            case LuaValue.Map m:
            {
                var parts = new List<string>();
                foreach (var (key, child) in m.Values)
                {
                    if (WriteValue(child) is not { } written) return null;
                    if (key is LuaValue.String { Value: "[array]" } && child is LuaValue.Array array)
                    {
                        foreach (var item in array.Values) parts.Add(WriteValue(item)!);
                        continue;
                    }
                    if (WriteValue(key) is not { } keyText) return null;
                    parts.Add($"[{keyText}] = {written}");
                }
                return "{ " + string.Join(", ", parts) + " }";
            }
            default: return null;
        }
    }

    private static string Quote(string text)
    {
        var builder = new System.Text.StringBuilder("\"");
        foreach (var c in text)
            builder.Append(c switch
            {
                '\\' => "\\\\",
                '"' => "\\\"",
                '\n' => "\\n",
                '\r' => "\\r",
                '\t' => "\\t",
                < ' ' => "\\" + ((int)c).ToString(System.Globalization.CultureInfo.InvariantCulture),
                _ => c.ToString(),
            });
        return builder.Append('"').ToString();
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> AuthoredSpellNames = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether <c>Spells/&lt;name&gt;.lua</c> is written for this spell or buff (a hand-written 150 script, not a shipped one).</summary>
    public static bool AuthoredSpell(string name) => AuthoredSpellNames.GetOrAdd(name, key =>
        AuthoredRoot is { } root && File.Exists(Path.Combine(root, "Spells", key + ".lua")));

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, bool> AuthoredItemIds = new();

    /// <summary>Whether <c>Items/&lt;id&gt;.lua</c> is written for this item. Asked for every held item at every step: the disk answers once.</summary>
    public static bool AuthoredItem(int itemId) => AuthoredItemIds.GetOrAdd(itemId, key =>
        AuthoredRoot is { } root && File.Exists(Path.Combine(root, "Items", key.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".lua")));

    /// <summary>The written character script standing for <paramref name="relativePath"/>, or null.</summary>
    internal static string? AuthoredCharacterScript(string relativePath)
    {
        if (AuthoredRoot is not { } root) return null;
        var parts = relativePath.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 4 || !parts[0].Equals("Characters", StringComparison.OrdinalIgnoreCase) ||
            !parts[2].Equals("Scripts", StringComparison.OrdinalIgnoreCase) ||
            !parts[3].StartsWith("CharScript", StringComparison.OrdinalIgnoreCase) ||
            !parts[3].EndsWith(".luaobj", StringComparison.OrdinalIgnoreCase)) return null;
        var file = CaseInsensitivePaths.Resolve(Path.Combine(root, "Characters", parts[3][..^".luaobj".Length] + ".lua"));
        return File.Exists(file) ? file : null;
    }
}
