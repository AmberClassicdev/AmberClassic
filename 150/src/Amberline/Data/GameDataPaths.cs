using System.IO;
using Amberline.Core;

namespace Amberline.Data;

/// <summary>
/// Locates the shipped 1.0.0.132 game data without depending on the Python runtime.
/// </summary>
public sealed partial class GameDataPaths
{
    public const string ReleaseRelativePath = "game-data";

    public string Root { get; }

    /// <summary>The LEVELS folder the map files are read from: "Map1" by default, "Map2" for the Harrowing rift (<see cref="ForMap"/>).</summary>
    public string MapName { get; }

    /// <summary>The map id of <see cref="MapName"/> ("Map4" is 4), the inverse of <see cref="MapFolder"/>; 0 for a folder not named Map&lt;n&gt;.</summary>
    public int MapId => MapName.StartsWith("Map", StringComparison.Ordinal) && int.TryParse(MapName.AsSpan(3), out var id) ? id : 0;

    /// <summary>
    /// Port 1.0.0.150: the folder the gameplay scripts are read from, or null. The 1.0.0.150 client (live release 0.0.0.133) ships its spell,
    /// item, talent and character scripts with their preload tables only: no event table, no gameplay block (Disintegrate is 3924 bytes in 132
    /// and 574 in 150, every one of the 2819 scripts under Spells, Items, Talents and Characters/*/Scripts holds only BBPreloadSpell,
    /// BBPreloadParticle and BBPreloadCharacter). Those scripts were the server's part. No release of the archive, in any region, has the code
    /// of the champions 150 adds; the newest release with the code of the others is the game's own project at release 0.0.0.68 (1.0.0.132).
    /// The 1.0.0.150 installation carries that release's server scripts beside the game, in the RADS layout the language project uses:
    /// <c>projects/lol_game_client/releases/0.0.0.68</c> with its <c>DATA</c> and <c>LEVELS</c> (only the scripts, see
    /// <c>150/tools/archive/server_scripts.py</c>), found from the game folder as <see cref="LanguageRelease"/> is. A script under those
    /// folders is read from there when it has the file (<see cref="Data"/>), every other file from <see cref="Root"/>. The constructor's
    /// <c>scriptsRoot</c> names another folder (tests); a blank one means none.
    /// </summary>
    public string? ScriptsRoot { get; }

    /// <summary>The game project's release that carries the server scripts: 1.0.0.132's game release.</summary>
    public const string ServerScriptsRelease = "0.0.0.68";

    private const string GameProject = "lol_game_client";

    public GameDataPaths(string? root = null, string mapName = "Map1", string? scriptsRoot = null)
    {
        Root = CaseInsensitivePaths.Resolve(Path.GetFullPath(string.IsNullOrWhiteSpace(root) ? ResolveRoot() : root));
        ArgumentException.ThrowIfNullOrWhiteSpace(mapName);
        MapName = mapName;
        ScriptsRoot = scriptsRoot is null ? FindServerScripts(Root)
            : string.IsNullOrWhiteSpace(scriptsRoot) ? null : CaseInsensitivePaths.Resolve(Path.GetFullPath(scriptsRoot));
    }

    /// <summary>
    /// The server scripts' release beside the game at <paramref name="root"/>: <c>lol_game_client/releases/0.0.0.68</c> in an ancestor of the
    /// game or in its <c>projects</c> folder, the folder that holds its <c>DATA</c> (the release itself, or its <c>files</c> or <c>deploy</c>
    /// folder, as an archive copy or a RADS deploy lays it out). Null when there is none.
    /// </summary>
    public static string? FindServerScripts(string root)
    {
        for (var directory = new DirectoryInfo(Path.GetFullPath(root)); directory is not null; directory = directory.Parent)
            foreach (var release in new[]
                     {
                         Path.Combine(directory.FullName, GameProject, "releases", ServerScriptsRelease),
                         Path.Combine(directory.FullName, "projects", GameProject, "releases", ServerScriptsRelease),
                     })
                foreach (var folder in new[] { release, Path.Combine(release, "files"), Path.Combine(release, "deploy") })
                {
                    var resolved = CaseInsensitivePaths.Resolve(folder);
                    if (Directory.Exists(CaseInsensitivePaths.Resolve(Path.Combine(resolved, "DATA", "Spells")))) return resolved;
                }
        return null;
    }

    /// <summary>The same release, reading the map files of <paramref name="mapId"/> (<see cref="GameMaps"/>).</summary>
    public GameDataPaths ForMap(int mapId) => new(Root, MapFolder(mapId), ScriptsRoot);

    /// <summary>
    /// Whether a DATA-relative path is a script read from the 132 folder when it has it: a <c>.luaobj</c> under <c>Spells</c>, <c>Items</c>,
    /// <c>Talents</c> or <c>Characters/&lt;name&gt;/Scripts</c> (shipped stripped in 150, see <see cref="ScriptsRoot"/>), or an AI script of
    /// <c>Scripts</c>.
    /// </summary>
    public static bool IsStrippedScript(string relativePath)
    {
        var parts = relativePath.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2 || !parts[^1].EndsWith(".luaobj", StringComparison.OrdinalIgnoreCase)) return false;
        if (parts[0].Equals("Spells", StringComparison.OrdinalIgnoreCase) || parts[0].Equals("Items", StringComparison.OrdinalIgnoreCase) ||
            parts[0].Equals("Talents", StringComparison.OrdinalIgnoreCase)) return true;
        // The AI scripts (DATA/Scripts) are whole in 150, but its Aggro, Hero, Leashed, Pet, UncontrollablePet, YorickPHPet, Zone and minionLib
        // call natives the 132 scripts never needed (AI_FLEEING, MakeFleePoint, DistanceBetweenObjectBounds, AIScriptSpellBuffAdd,
        // SetLeashOrientation...). The pets and buffs that drive them are the 132 scripts, so the 132 AI script of the same name goes with them;
        // the three 150 has alone (LuluFairyAI, MalzaharVoidling, TempMinionAI) are read from 150.
        if (parts.Length == 2 && parts[0].Equals("Scripts", StringComparison.OrdinalIgnoreCase)) return true;
        return parts.Length >= 4 && parts[0].Equals("Characters", StringComparison.OrdinalIgnoreCase) &&
            parts[2].Equals("Scripts", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The LEVELS folder of a map id: Map1 for Summoner's Rift, Map3 for the Proving Grounds (the Basic Tutorial and ARAM), Map8 for The
    /// Crystal Scar, Map10 for the new Twisted Treeline, the maps this line plays (<see cref="GameMaps.IsSupported"/>). The 1.0.0.150 data
    /// still ships LEVELS/Map4, the old Twisted Treeline's files, so map 4 names it for the checks that read those files; no game is played
    /// on it (the game server and the platform refuse map 4). The data has no Map2 or Map6.
    /// </summary>
    public static string MapFolder(int mapId) => mapId switch
    {
        GameMaps.Normal => "Map1",
        GameMaps.Tutorial => "Map3",
        GameMaps.CrystalScar => "Map8",
        GameMaps.TwistedTreeline2012 => "Map10",
        GameMaps.TwistedTreeline => "Map4",
        _ => throw new ArgumentOutOfRangeException(nameof(mapId), $"Map id must be {GameMaps.SupportedText}."),
    };

    public static GameDataPaths Default => new();

    /// <summary>
    /// A path under the release's DATA. Retail's RADS deploy composed the language project (<c>lol_game_client_en_us</c>, whose DATA
    /// holds <c>Menu\fontconfig_en_US.txt</c> and the voice banks) into the game's folder. A download whose client never started has
    /// those files only in that project (the companion deploys them before the client starts, GameLanguagePack), so a path missing
    /// from the release is read from the project's newest release, as the deployed folder would have it (batch 655).
    /// </summary>
    public string Data(string relativePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
        var relative = relativePath.Replace('/', Path.DirectorySeparatorChar);
        if (MergedPath(relativePath) is { } merged && Path.Exists(merged)) return merged;
        if (AuthoredCharacterScript(relativePath) is { } written) return written;
        if (ScriptsRoot is not null && IsStrippedScript(relativePath))
        {
            var script = CaseInsensitivePaths.Resolve(Path.Combine(ScriptsRoot, "DATA", relative));
            // NOT RETAIL: a shipped character script with a patch for 150 (GameDataPaths.Patches.cs).
            if (File.Exists(script) && PatchFor(Path.GetFileName(script)) is { } patch && relative.Contains("Scripts", StringComparison.OrdinalIgnoreCase) &&
                relativePath.Replace('\\', '/').StartsWith("Characters/", StringComparison.OrdinalIgnoreCase))
                return PatchedCharacterScript(script, patch);
            if (File.Exists(script)) return script;
        }
        var path = CaseInsensitivePaths.Resolve(Path.Combine(Root, "DATA", relative));
        // NOT RETAIL, port 150: the particle list with the skin folders' particles (GameDataPaths.SkinParticles.cs).
        if (File.Exists(path) && relativePath.Replace('\\', '/').Equals("Particles/troy.filelist", StringComparison.OrdinalIgnoreCase) &&
            ParticleListWithSkins(path) is { } withSkins) return withSkins;
        if (Path.Exists(path)) return path;
        if (LanguageRelease() is { } language)
        {
            var deployed = CaseInsensitivePaths.Resolve(Path.Combine(language, "DATA", relative));
            if (Path.Exists(deployed)) return deployed;
        }
        // Port 1.0.0.150: the English texts of game release 0.0.0.133 are the en_US project's release 0.0.0.112 (solution 0.0.0.197; its
        // fontconfig_en_US.txt is release 0.0.0.109's, with the season 3 masteries 211-463 of Talents/TalentTree.xml). A game folder without
        // that project still has Menu/fontconfig_en_Scaleform4.txt, the same tr "key" = "text" lines but older: the runes and champions are
        // there, the masteries are the 132 ones (100-148), so the mastery catalog fails on it. It stands in for the en_US file only when
        // neither the release nor the language project has one.
        if (string.Equals(relativePath.Replace('\\', '/'), EnglishFontConfig, StringComparison.OrdinalIgnoreCase))
        {
            var scaleform = CaseInsensitivePaths.Resolve(Path.Combine(Root, "DATA", "Menu", "fontconfig_en_Scaleform4.txt"));
            if (File.Exists(scaleform)) return scaleform;
        }
        return path;
    }

    private const string EnglishFontConfig = "Menu/fontconfig_en_US.txt";

    private string? _language;

    /// <summary>
    /// The newest release of the en_US language project beside the game, found as the companion finds it (GameLanguagePack's
    /// FindNewestRelease): in an ancestor of the release, or in its <c>projects</c> folder. The server's texts are the en_US ones.
    /// </summary>
    private string? LanguageRelease()
    {
        if (_language is not null) return _language.Length == 0 ? null : _language;
        var found = "";
        for (var directory = new DirectoryInfo(Root); directory is not null && found.Length == 0; directory = directory.Parent)
            foreach (var releases in new[] { Path.Combine(directory.FullName, LanguageProject, "releases"), Path.Combine(directory.FullName, "projects", LanguageProject, "releases") })
                if (Directory.Exists(releases) && Directory.EnumerateDirectories(releases)
                        .Where(release => Directory.Exists(Path.Combine(release, "DATA")))
                        .MaxBy(release => Version.TryParse(Path.GetFileName(release), out var version) ? version : new Version()) is { } newest)
                {
                    found = newest;
                    break;
                }
        return (_language = found).Length == 0 ? null : found;
    }

    private const string LanguageProject = "lol_game_client_en_us";

    /// <summary>A path under the release root (<c>LEVELS/&lt;map&gt;/...</c> and the rest), spelled as the disk spells it.</summary>
    public string Under(params string[] segments)
    {
        var path = CaseInsensitivePaths.Resolve(Path.Combine(new[] { Root }.Concat(segments).ToArray()));
        // Port 1.0.0.150: the release no longer ships the Crystal Scar's behaviour trees (LEVELS/Map8/Scripts/OdinScriptBehaviorTrees.xml,
        // OdinTowerBehaviorTrees.xml and the quest file are in 132, not in 150's manifest): like the gameplay scripts, they are the server's
        // part, so a level script file the release lacks is read from the server scripts (ScriptsRoot) when they have it.
        if (ScriptsRoot is not null && !Path.Exists(path) && segments.Length == 4 &&
            segments[0].Equals("LEVELS", StringComparison.OrdinalIgnoreCase) && segments[2].Equals("Scripts", StringComparison.OrdinalIgnoreCase))
        {
            var script = CaseInsensitivePaths.Resolve(Path.Combine(new[] { ScriptsRoot }.Concat(segments).ToArray()));
            if (File.Exists(script)) return script;
        }
        return path;
    }

    public static string ResolveRoot()
    {
        var configured = Environment.GetEnvironmentVariable("GAME_DATA_ROOT");
        if (!string.IsNullOrWhiteSpace(configured))
            return Path.GetFullPath(configured);

        // Keep the deterministic default in the error path so a missing install
        // is reported as a useful file-not-found error by the individual reader.
        var fallback = Path.Combine(Directory.GetCurrentDirectory(), ReleaseRelativePath.Replace('/', Path.DirectorySeparatorChar));
        return Path.GetFullPath(fallback);
    }

    private static IEnumerable<DirectoryInfo> Starts()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var value in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            var full = Path.GetFullPath(value);
            var directory = new DirectoryInfo(full);
            if (seen.Add(directory.FullName))
                yield return directory;
        }
    }
}
