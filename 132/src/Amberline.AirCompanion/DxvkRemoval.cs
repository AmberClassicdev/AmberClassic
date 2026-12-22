namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (Amber Classic, owner's request of 22 December 2026: no DXVK, "supprime DXVK des fichiers du jeu"). This line's player tool never put
/// DXVK in the game; a player may have. Before each start it is deleted from the folder of <c>League of Legends.exe</c>, and only there: its DLLs
/// (a file of one of <see cref="Libraries"/> whose version resource says ProductName "DXVK", as every DXVK release's does: 1.5.1, 1.10.3, 2.0 and
/// 2.7.1 were read), <c>dxvk.conf</c>, its state cache and its logs. The stock client has none of these files, so nothing is put back. A DLL of the
/// same name that is not DXVK's stays. It never stops a start.
/// </summary>
internal static class DxvkRemoval
{
    /// <summary>The DLL names the DXVK releases ship.</summary>
    internal static readonly string[] Libraries = ["d3d8.dll", "d3d9.dll", "d3d10.dll", "d3d10_1.dll", "d3d10core.dll", "d3d11.dll", "dxgi.dll"];
    internal const string Settings = "dxvk.conf", CacheSuffix = ".dxvk-cache";
    private const string LogStart = "League of Legends_";
    private const long LargestLibrary = 64L << 20, LargestLog = 16L << 20;

    /// <summary>Deletes DXVK from <paramref name="gameRelease"/>; returns what it did, for the start's log.</summary>
    internal static string Apply(string gameRelease)
    {
        var deleted = new List<string>();
        var kept = new List<string>();
        try
        {
            foreach (var path in Directory.GetFiles(gameRelease))
            {
                var name = Path.GetFileName(path);
                try
                {
                    var library = Libraries.Contains(name, StringComparer.OrdinalIgnoreCase);
                    if (library ? IsDxvk(path) : IsLeftover(path, name))
                    {
                        File.Delete(path);
                        deleted.Add(name);
                    }
                    else if (library) kept.Add($"{name} is not DXVK's");
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    kept.Add($"{name}: {exception.GetType().Name}");
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return "game folder not read (" + exception.GetType().Name + ")";
        }
        var words = deleted.Count == 0 ? "none" : "deleted " + string.Join(", ", deleted);
        return kept.Count == 0 ? words : words + "; left: " + string.Join(", ", kept);
    }

    /// <summary>Whether the file's version resource names the product DXVK: "ProductName", its terminator and padding, then "DXVK", in UTF-16.</summary>
    internal static bool IsDxvk(string path)
    {
        if (new FileInfo(path).Length > LargestLibrary) return false;
        ReadOnlySpan<byte> bytes = File.ReadAllBytes(path);
        var key = System.Text.Encoding.Unicode.GetBytes("ProductName\0");
        var product = System.Text.Encoding.Unicode.GetBytes("DXVK\0");
        for (var at = bytes.IndexOf(key); at >= 0; at = bytes.IndexOf(key))
        {
            bytes = bytes[(at + key.Length)..];
            var value = bytes;
            while (value.Length >= 2 && value[0] == 0 && value[1] == 0) value = value[2..];
            if (value.StartsWith(product)) return true;
        }
        return false;
    }

    private static bool IsLeftover(string path, string name)
    {
        if (name.Equals(Settings, StringComparison.OrdinalIgnoreCase) || name.EndsWith(CacheSuffix, StringComparison.OrdinalIgnoreCase)) return true;
        // DXVK's log beside the exe: "League of Legends_d3d9.log", whose first line is "info:  Game: ..." and which names DXVK.
        if (!name.StartsWith(LogStart, StringComparison.OrdinalIgnoreCase) || !name.EndsWith(".log", StringComparison.OrdinalIgnoreCase) ||
            !Libraries.Contains(name[LogStart.Length..^4] + ".dll", StringComparer.OrdinalIgnoreCase) || new FileInfo(path).Length > LargestLog)
            return false;
        return File.ReadAllText(path).Contains("DXVK", StringComparison.Ordinal);
    }
}
