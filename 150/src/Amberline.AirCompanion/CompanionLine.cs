#if !AMBERLINE_HOST_FOLDERS
using Amberline.AirCompanion.Rads;
#endif

// Linked as source into the Platform as well (see RetailClients.cs): the AIR layout values; the companion-only part is under #if.
#if AMBERLINE_HOST_FOLDERS
namespace Amberline.Platform.Folders;
#else
namespace Amberline.AirCompanion;
#endif

/// <summary>
/// The companion's values that belong to its release line: patch 1.0.0.150 and its AIR 1.70 client (1.70.12_10_25_23_35). Started as a copy of
/// the 1.0.0.132 line's file; the AIR layout, the ports and the AIR changes before a start are this line's, the rest still says 1.0.0.132.
/// The files that read them (AirSourceLayout, FolderMove, GameManagedLayout, Program) are meant to be the same text on the 1.0.0.126 line,
/// which keeps its own copy of this file (batch 795; the repository is to be split into 126/, 132/ and host/). A compiled-in value per line,
/// not a runtime switch.
/// </summary>
internal static class CompanionLine
{
    /// <summary>
    /// The stock AIR 1.70 files a source must hold, at their sizes (<see cref="AirSourceLayout"/>; the friend launcher's
    /// <c>Get-AirSourceProblems</c> in tools/air-client-bootstrap.cmd mirrors them). 1.0.0.150 line: AIR 1.70.12_10_25_23_35 (lol_air_client
    /// release 0.0.0.220, C:\amber-lab\clients\1.0.0.150\air, every file checked by MD5 against Riot's manifest). 1.70 is modular: LolClient.swf
    /// is a 6 KB loader, the code is in lib\*.dat (libraries, with lib\dependencies.properties) and mod\&lt;module&gt;\*.dat (modules, each
    /// with info.riotmod), where 1.52 had a 7 MB LolClient.swf and mod_*.dat beside it. The list holds the loader, the dependency table and
    /// the modules of the login, main screen, services, champion select and custom games, so a copy missing its code is refused.
    /// </summary>
    internal static readonly (string Name, long Size)[] AirFiles =
    [
        ("LolClient.exe", 144384),
        ("LolClient.swf", 6284),
        ("META-INF\\AIR\\application.xml", 5270),
        ("mimetype", 59),
        ("Adobe AIR\\Versions\\1.0\\Adobe AIR.dll", 14072192),
        ("css\\fonts.swf", 180279),
        ("lib\\dependencies.properties", 4454),
        ("lib\\ClientLibDomain.dat", 139563),
        ("lib\\ClientLibSystem.dat", 54213),
        ("mod\\lgn\\mod_lgn.dat", 3957144),
        ("mod\\man\\mod_man.dat", 12052887),
        ("mod\\ser\\mod_ser.dat", 111364),
        ("mod\\cs\\mod_cs.dat", 753650),
        ("mod\\cg\\mod_csg.dat", 22591),
    ];

    /// <summary>The asset folders that must hold something; 1.70 has no <c>championDetail</c> (1.52 had) and adds lib and mod.</summary>
    internal static readonly string[] AirFolders =
    [
        "assets\\data",
        "assets\\help",
        "assets\\htmlTemplates",
        "assets\\images",
        "assets\\locale",
        "assets\\rankedTeams",
        "assets\\sounds",
        "assets\\storeImages",
        "assets\\swfs",
        "lib",
        "mod",
    ];

    /// <summary>
    /// The AIR client's own top-level entries this line adds to 1.45's (<see cref="FolderMove.AirEntries"/>): 1.70's lib and mod folders.
    /// 1.45's mod_lgn.dat, mod_man.dat and mod_ser.dat stay in that list though 1.70 has none at the top; a missing entry is skipped.
    /// </summary>
    internal static readonly string[] AddedAirEntries = ["lib", "mod"];

#if !AMBERLINE_HOST_FOLDERS
    /// <summary>
    /// The friend's loopback endpoints on this line: the ports of this line's Platform block (patch.json "ports": web 8490, RTMP 2199,
    /// chat 5222; tools/install-132.ps1). A friend's companion listens on them, so the store origin the Platform hands out
    /// (<c>getStoreUrl</c>, http://127.0.0.1:&lt;the Platform's HttpPort&gt;) and the friend's AIR copy (<c>lq_uri</c>, <c>remoting_port</c>,
    /// <c>xmpp_muc_server_port</c>) reach it on the friend's PC. Batch 808. The 1.0.0.126 line keeps its own copy of this file (8390, 2099, 5222).
    /// </summary>
    internal const int PlatformHttpPort = 8590;
    internal const int RtmpPort = 2299;
    // Not the line's own 5322: the 1.52 client's main chat connection takes no port from lol.properties (ChatController passes 0 and
    // ChatServiceImpl.connect falls back to 5222, or 5223 with SSL; read from the 1.52 client's services module), so a chat server on 5322 is never
    // reached ("could not connect to PVP.NET chat", owner, 16 November 2026). Only xmpp_muc_server_port is read, and it follows this value.
    internal const int ChatPort = 5222;
    internal const string LocalPlatform = "http://127.0.0.1:8590";

    /// <summary>Names this line's RADS root for the whole process; a stage's <c>radsRoot</c> sets it (<see cref="Program.RunDesktopAsync"/>).</summary>
    internal const string RadsRootVariable = "AMBERLINE_RADS_ROOT";

    /// <summary>
    /// The RADS root of this line's own files (<see cref="GameManagedLayout.ResolveRoot"/>, batch 776; the managed game layout, which this line
    /// keeps off): <see cref="RadsRootVariable"/> (<paramref name="configured"/> is the test seam), else <see cref="RadsLayout.Line132Root"/>.
    /// NOT RETAIL: rads.dll reads <c>HKLM\Software\Riot Games\RADS\LocalRootFolder</c> (32-bit view), else c:\rads, which the 1.0.0.126 line's
    /// managed layout uses, so this one reads neither. Null for a value that is not a full path, or one at, inside or above c:\rads: then
    /// nothing is built. The classic start is the exception (batch 814): the 2011 launcher reads only that registry root, so it uses
    /// <see cref="RadsRegistry.Root"/> and takes the launcher layout over from the other line there.
    /// </summary>
    internal static string? RadsRoot(Func<string?>? configured = null)
    {
        var value = (configured ?? (() => Environment.GetEnvironmentVariable(RadsRootVariable)))();
        if (string.IsNullOrWhiteSpace(value)) return RadsLayout.Line132Root;
        return Path.IsPathFullyQualified(value) && !RadsLayout.TouchesLine126Root(value) ? value : null;
    }

    /// <summary>
    /// The start's managed-layout step (<see cref="Program.PrepareGameFolder"/>). Batch 795, 1.0.0.132: none. rads.dll, in 126 and 132 alike,
    /// reads a layout only under <c>HKLM\...\RADS\LocalRootFolder</c> or c:\rads, both the 1.0.0.126 line's, so a layout under this line's root
    /// (C:\rads132) is never read and the game runs loose from its own folder ("The 1.0.0.132 install"). A loose client
    /// needs 8.3 short names, so their absence is the one warning. (The 126 line builds the layout here: <see cref="GameManagedLayout.Start"/>.)
    /// </summary>
    internal static void PrepareLayout(string gameDirectory, Action<string> write)
    {
        write(ManagedLayoutOff);
        if (GameFolderReport.ShortNames(gameDirectory) == "off") write(NoShortNamesWarning);
    }

    /// <summary>
    /// NOT RETAIL (batch 889): the folder the game starts in (<see cref="StockClientLauncher.PlanStart"/>), spelt so that rads.dll reads no layout.
    /// Retail ran this game managed from its own RADS root. rads.dll (1.0.0.132, RuntimeEnvironment 0x100782a0) takes its mode from the current
    /// directory with a case-sensitive find: "projects/" loads <c>&lt;root&gt;\projects\&lt;name&gt;\releases\&lt;version&gt;\releasemanifest</c>
    /// under the registry root or c:\rads, "solutions/" the solution manifest. A player install keeps this game in
    /// <c>game\projects\lol_game_client\releases\0.0.0.51</c> (<see cref="FolderMove.GameRelease"/>), the release the 1.0.0.126 line's managed
    /// layout fills in c:\rads, so the 1.0.0.132 game read 126's archives (white HUD bars, img:// names, no colourblind option, a Map 6 crash).
    /// Those two words are given in capitals: the same folder to Windows, which keeps the spelling a start gives (nothing in the game or rads.dll
    /// sets the directory again), so rads.dll finds neither and the game runs loose from its own files, as this line intends (batch 795).
    /// </summary>
    internal static string GameWorkingDirectory(string folder) =>
        folder.Replace(@"projects\", @"PROJECTS\", StringComparison.Ordinal).Replace(@"solutions\", @"SOLUTIONS\", StringComparison.Ordinal);

    internal const string ManagedLayoutOff = "managed-layout: off (1.0.0.150: the game runs loose from its own folder; rads.dll reads no layout under this line's RADS root)";

    /// <summary>
    /// NOT RETAIL (batch 923; owner, 20 November 2026: "enforce the user to install the game on the C drive"; both lines since batch 926): a new player
    /// install is made on the Windows system drive, and its game files must have 8.3 short names. Retail's patcher put the game wherever the player
    /// chose, and ran it managed. This line's game runs loose (<see cref="PrepareLayout"/>), and its spell index then comes from
    /// <c>FindFirstFileA("Data\Spells\*.ini")</c>, which matches the <c>.inibin</c> files only through their short names (1.0.0.132 the client
    /// to the client); Windows gives them by default only on the system drive. So setup refuses other drives and copies a game found elsewhere
    /// (or whose files have none) onto it (<see cref="PlayerInstall.MakePlan"/>). The 1.0.0.126 line makes its new installs the same way but runs its game
    /// from the managed layout on any drive.
    /// </summary>
    internal static readonly bool SystemDriveInstall = true;

    /// <summary>
    /// NOT RETAIL (batch 926): on this line the shortcut's start offers to move an install's game that has no 8.3 short names
    /// (<see cref="PlayerMode.StartAsync"/>). The 1.0.0.126 line keeps it off: its managed layout runs its game from any drive.
    /// </summary>
    internal static readonly bool ShortNameStartRepair = true;

    /// <summary>NOT RETAIL (Amber Classic, 18 December 2026): "stay signed in" (<see cref="StaySignedInFile"/>): the "switch account" shortcut and
    /// its forgetting; on this line.</summary>
    internal static readonly bool StaySignedIn = true;

    /// <summary>
    /// NOT RETAIL (Amber Classic): readies the game before each start (<see cref="PlayerMode.StartAsync"/>). Returns what it did, for the
    /// start's log. 1.0.0.150 line: the game's own files play ARAM (LEVELS/Map3 in the mode ARAM: its shop and its CreateLevelProps), so the
    /// 132 line's ARAM shop and scene patches of Map3 are not applied here.
    /// </summary>
    internal static string PrepareGame(string gameRelease)
    {
        // Owner, 20 December 2026: no practice tool on this line; a chat movie an earlier build changed gets its stock file back.
        string hud;
        try { hud = "hud: " + HudChatRestore.Apply(gameRelease); }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { hud = "hud: HudChat.gfx not restored (" + exception.Message + ")"; }
        // Owner, 27 December 2026: a search box in the item shop; its piece comes from the file host the first time. Never stops a start.
        string shop;
        try { shop = "shop: " + ItemShopSearch.Apply(gameRelease); }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        { shop = "shop: ItemShop.gfx not changed (" + exception.Message + ")"; }
        // 1 January 2027: the old Twisted Treeline's shop without the new one's items. Never stops a start.
        string treeline;
        try { treeline = "old treeline shop: " + OldTreelineShop.Apply(gameRelease); }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { treeline = "old treeline shop: not changed (" + exception.Message + ")"; }
        // Owner, 1 January 2027: the old Twisted Treeline's own music; its part comes from the file host the first time. Never stops a start.
        string music;
        try { music = "old treeline music: " + OldTreelineMusic.Apply(gameRelease); }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        { music = "old treeline music: not changed (" + exception.Message + ")"; }
        // Owner, 21 December 2026: the sound listener is at the game's own height again; an earlier build's Audio.ini is removed. Never stops a start.
        string audio;
        try { audio = "audio: " + AudioListenerFile.Restore(gameRelease); }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { audio = "audio: Audio.ini not removed (" + exception.Message + ")"; }
        // Owner, 21 December 2026: no DXVK. The d3d9.dll and state file an earlier build put are taken off (GameDxvk.Remove). Never stops a start.
        string dxvk;
        try { dxvk = "dxvk: " + GameDxvk.Remove(gameRelease); }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        { dxvk = "dxvk: not removed this start (" + exception.Message + ")"; }
        return hud + "; " + shop + "; " + treeline + "; " + music + "; " + audio + "; " + dxvk + "; runtimes: " + GameRuntimes.Ensure(gameRelease).Log;
    }

    /// <summary>
    /// NOT RETAIL (owner's ask, 20 December 2026: a new player gets every missing file): the line's last step of a player's install
    /// (<see cref="PlayerInstall.Install"/>), with its progress. 1.0.0.150 line: the Windows runtimes the game needs (<see cref="GameRuntimes"/>).
    /// Returns the log's words and a sentence for the player when something is still missing.
    /// </summary>
    internal static (string Log, string? Problem) AfterInstall(string gameRelease, IProgress<InstallProgress>? progress, CancellationToken cancel) =>
        GameRuntimes.Ensure(gameRelease, progress, cancel);

    /// <summary>NOT RETAIL (Amber Classic): readies the AIR client before each start: Proving Grounds' name on the autumn rift's tile
    /// (<see cref="AirMapNames"/>), the mastery presets in each summoner's preferences (<see cref="MasteryPresetFiles"/>), and (18 December 2026)
    /// "stay signed in": the login box's label (<see cref="AirLoginLabel"/>) and the saved password for the classic start
    /// (<see cref="AirOverlay.SetSavePassword"/>).</summary>
    /// 1.0.0.150 line: the login label (owner, 20 December 2026: 1.70's login bundles are assets\locale\login\login-&lt;locale&gt;.swf) and the
    /// saved password (AIR 1.70 still reads lol.properties' savePassword, ClientConfig in lib\ClientLibSystem). The map name and the mastery
    /// presets are AIR 1.52 patches and stay off here until each is redone for 1.70 (owner, 19 December 2026: the Amber additions come later):
    /// the map name edits 1.52's resources bundles, and the mastery presets write 1.52's local mastery pages, which 1.70 keeps on the server:
    /// the 1.0.0.150 line gives its role presets there instead (masteryBookService, PlatformMasteryBooks.RolePresets, 20 December 2026).
    internal static string PrepareAir(string airRoot)
    {
        string savePassword;
        try { AirOverlay.SetSavePassword(airRoot); savePassword = "savePassword: on for the classic start"; }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { savePassword = "savePassword: skipped (" + exception.Message + ")"; }
        return AirLoginLabel.Apply(airRoot) + Environment.NewLine + "map names, mastery presets: off on the 1.0.0.150 line (AIR 1.52 patches)" +
               Environment.NewLine + savePassword;
    }

    internal const string NoShortNamesWarning = "game.folder: WARNING this volume has no 8.3 short names: the loose 1.0.0.132 client builds no spell index without them and stops at hero creation (\"Avatar spell not found!\"). Keep the game on a volume with short names (C: has them).";
#endif
}
