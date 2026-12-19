using System.Security.Cryptography;
using System.Text.Json;

namespace Amberline.Platform;

/// <summary>
/// NOT RETAIL (1.0.0.150 line, 19 December 2026): the 1.0.0.150 client ships its spell, item and talent scripts without code, so the server
/// reads the 91 older champions' scripts from a 1.0.0.132 game folder (<c>GAME_SCRIPTS_ROOT</c>, <see cref="Amberline.Data.GameDataPaths.ScriptsRoot"/>).
/// When that variable is not set, the Platform finds the game of the Amberline 132 install on this PC itself: the pointer
/// <c>%LOCALAPPDATA%\Amberline 132\install.json</c> names its folder (with its marker), whose <c>data\platform.json</c> <c>dataRoot</c> names the
/// game, else <c>game</c> inside the install. The folder is used only when its <c>League of Legends.exe</c> is the 1.0.0.132 one. Only read.
/// </summary>
public static class Line132Scripts
{
    public const string Variable = "GAME_SCRIPTS_ROOT";
    public const string Executable132Sha256 = "B2A1BF13FF633DAFDAA1A7BF51011B5D6B002342F0F31F13B40A5E70A83A5E18";
    private const string HostName132 = "Amberline 132", Marker132 = "amberline-132-install.json";

    /// <summary>Sets <see cref="Variable"/> when it is empty and a 1.0.0.132 game is found; returns the line to log.</summary>
    public static string Apply(string? localAppData = null)
    {
        var set = Environment.GetEnvironmentVariable(Variable);
        string? refused = null;
        if (!string.IsNullOrWhiteSpace(set))
        {
            // The variable may name the install (or the player's folder) rather than its game: its game folder is tried too.
            foreach (var candidate in new[] { set, Path.Combine(set, "game") })
                if (Is132Game(candidate))
                {
                    var full = Path.GetFullPath(candidate);
                    Environment.SetEnvironmentVariable(Variable, full);
                    return $"1.0.0.132 scripts: {full} ({Variable}).";
                }
            refused = $"{Variable} ({set}) is not a 1.0.0.132 game folder; ";
        }
        localAppData ??= Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (Find(localAppData) is { } found)
        {
            Environment.SetEnvironmentVariable(Variable, found);
            return $"1.0.0.132 scripts: {refused}{found} (the Amberline 132 install's game).";
        }
        if (refused is not null)
        {
            Environment.SetEnvironmentVariable(Variable, null);
            return $"1.0.0.132 scripts: NOT FOUND. {refused}set it to the folder that holds the 1.0.0.132 League of Legends.exe and DATA.";
        }
        return $"1.0.0.132 scripts: NOT FOUND. Set {Variable} to a 1.0.0.132 game folder, or install Amberline 132 on this PC; " +
               "without it the older champions' spells have no code.";
    }

    /// <summary>The Amberline 132 install's 1.0.0.132 game folder, or null.</summary>
    public static string? Find(string localAppData, string? defaultInstall = null)
    {
        foreach (var candidate in Candidates(localAppData).Concat(InstallGames(defaultInstall ?? DefaultInstall())))
            if (Is132Game(candidate)) return Path.GetFullPath(candidate);
        return null;
    }

    private static IEnumerable<string> Candidates(string localAppData)
    {
        string? install = null;
        try
        {
            using var pointer = JsonDocument.Parse(File.ReadAllText(Path.Combine(localAppData, HostName132, "install.json")));
            if (pointer.RootElement.ValueKind == JsonValueKind.Object && pointer.RootElement.TryGetProperty("folder", out var folder) &&
                folder.ValueKind == JsonValueKind.String && folder.GetString() is { Length: > 0 } path && Path.IsPathFullyQualified(path) &&
                File.Exists(Path.Combine(path, Marker132)))
                install = path;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or ArgumentException) { }
        if (install is null) yield break;
        foreach (var game in InstallGames(install)) yield return game;
    }

    /// <summary>
    /// The folder the 132 setup offers by default (host/tools/guide.ps1: <c>C:\</c> + the line's name), for a PC whose 132 install left
    /// no pointer under %LOCALAPPDATA%. Its game is still checked by the executable's digest.
    /// </summary>
    private static string DefaultInstall() =>
        Path.Combine(Path.GetPathRoot(Environment.SystemDirectory) is { Length: > 0 } drive ? drive : "C:\\", HostName132);

    private static IEnumerable<string> InstallGames(string install)
    {
        var data = Path.Combine(install, "data");
        string? dataRoot = null;
        try
        {
            using var settings = JsonDocument.Parse(File.ReadAllText(Path.Combine(data, "platform.json")));
            if (settings.RootElement.ValueKind == JsonValueKind.Object)
                foreach (var property in settings.RootElement.EnumerateObject())
                    if (property.Name.Equals("dataRoot", StringComparison.OrdinalIgnoreCase) && property.Value.ValueKind == JsonValueKind.String &&
                        property.Value.GetString() is { Length: > 0 } root)
                        dataRoot = Path.GetFullPath(root, data);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or ArgumentException or NotSupportedException) { }
        if (dataRoot is not null) yield return dataRoot;
        yield return Path.Combine(install, "game");
    }

    /// <summary>Whether <paramref name="folder"/> holds the 1.0.0.132 executable and a DATA folder.</summary>
    public static bool Is132Game(string folder, string sha256 = Executable132Sha256)
    {
        try
        {
            var exe = Path.Combine(folder, "League of Legends.exe");
            if (!File.Exists(exe) || !Directory.Exists(Path.Combine(folder, "DATA"))) return false;
            using var stream = File.OpenRead(exe);
            return Convert.ToHexString(SHA256.HashData(stream)) == sha256;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException) { return false; }
    }
}
