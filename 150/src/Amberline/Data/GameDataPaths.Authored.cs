namespace Amberline.Data;

/// <summary>
/// NOT RETAIL: the scripts written for Amberline (150/scripts), read as data source by <see cref="LuaTableSource"/>. The 1.0.0.150 client ships
/// its scripts without gameplay (<see cref="ScriptsRoot"/>), and the champions 150 adds (and a few reworked spells) have no shipped script in any
/// release, so their kits are written by hand in the shipped building-block vocabulary. A written script wins over every shipped file of its name:
/// <list type="bullet">
/// <item><c>Spells/&lt;Name&gt;.lua</c> enters the merged Spells folder as <c>&lt;Name&gt;.luaobj</c> (<see cref="BuildMerged"/>), so the readers
/// that list the folder (the script resolver's index) see it as they see a shipped one;</item>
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
    internal static IEnumerable<(string Name, string Source)> AuthoredSpells()
    {
        var folder = AuthoredRoot is { } root ? Path.Combine(root, "Spells") : null;
        if (folder is null || !Directory.Exists(folder)) yield break;
        foreach (var file in Directory.EnumerateFiles(folder, "*.lua").OrderBy(f => f, StringComparer.Ordinal))
            yield return (Path.GetFileNameWithoutExtension(file) + ".luaobj", file);
    }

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
