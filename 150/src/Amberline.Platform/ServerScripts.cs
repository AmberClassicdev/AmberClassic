using Amberline.Data;

namespace Amberline.Platform;

/// <summary>
/// 1.0.0.150 line: the gameplay scripts the 1.0.0.150 client ships without code come with the game's installation, as the game project's
/// release 0.0.0.68 beside it (<see cref="GameDataPaths.ScriptsRoot"/>). Nothing outside the 1.0.0.150 installation is read. The start
/// log says where they were found, or that the installation lacks them.
/// </summary>
public static class ServerScripts
{
    /// <summary>The line to log for the game folder <paramref name="dataRoot"/> (null: the default game folder).</summary>
    public static string Describe(string? dataRoot)
    {
        var root = string.IsNullOrWhiteSpace(dataRoot) ? GameDataPaths.ResolveRoot() : Path.GetFullPath(dataRoot);
        return GameDataPaths.FindServerScripts(root) is { } found
            ? $"Server scripts: {found}."
            : $"Server scripts: NOT FOUND beside {root} (projects/lol_game_client/releases/{GameDataPaths.ServerScriptsRelease}). " +
              "This installation lacks them: the older champions' spells, the items and the masteries have no code. Reinstall from the " +
              "Amberline 150 client bundle.";
    }
}
