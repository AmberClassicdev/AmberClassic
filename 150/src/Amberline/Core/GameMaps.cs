namespace Amberline.Core;

/// <summary>
/// The maps a match can be played on, and the mode string each one is played in (<see cref="ModeOf"/>): the client reads both from
/// the SynchVersion packet, and the Platform and the Host pick them per game. 1.0.0.150 line: this line's own copy (host/'s stays the
/// 1.0.0.126 and 1.0.0.132 lines'). The 1.0.0.150 client ships LEVELS Map1, Map3, Map4 (only its old files), Map8 and Map10; the server
/// loads Summoner's Rift (1), Proving Grounds (3: the Basic Tutorial in TUTORIAL, ARAM in <see cref="AramMode"/>), The Crystal Scar (8),
/// this line's <see cref="LineMaps"/> (the new Twisted Treeline, 10) and, NOT RETAIL, the old Twisted Treeline (4, see
/// <see cref="TwistedTreeline"/>) and Summoner's Rift's two other sceneries, Autumn (<see cref="Harrowing"/>, 2) and Winter
/// (<see cref="Winter"/>, 6), whose folders the line's own map pack adds to the client.
/// </summary>
public static partial class GameMaps
{
    /// <summary>Summoner's Rift, LEVELS/Map1: the shipped map every match ran on.</summary>
    public const int Normal = 1;

    /// <summary>
    /// Summoner's Rift (Autumn), LEVELS/Map2, the Harrowing's scenery. NOT RETAIL (Amber Classic, owner's request of 22 December 2026): the
    /// 1.0.0.150 client does not ship it. The line's map pack (150/tools/maps/build_rift_pack.py) brings 1.0.0.132's folder with the
    /// 1.0.0.150 rules of LEVELS/Map1 in it, so the match is Summoner's Rift's (<see cref="IsRift"/>) on another scene.
    /// </summary>
    public const int Harrowing = 2;

    /// <summary>
    /// The Proving Grounds, LEVELS/Map3: one centre lane. In <see cref="TutorialMode"/> the Basic Tutorial (its own
    /// <c>Scripts/TutorialScript.luaobj</c> on top of the LevelScript; PlatformGames.CreateTutorial); in <see cref="AramMode"/> the custom
    /// 5v5 game of patch 1.0.0.141 (AIR's map 7, <see cref="ProvingGroundsAram"/>). Map3's LevelScript, CreateLevelProps and
    /// NeutralMinionSpawn ask <c>GetGameMode()</c> which of the two they run.
    /// </summary>
    public const int Tutorial = 3;

    /// <summary>
    /// The old Twisted Treeline, LEVELS/Map4 (AIR 1.70 GameMap.TWISTED_TREELINE_OLD_ID). Patch 1.0.0.150 remade the map as map 10
    /// (<see cref="TwistedTreeline2012"/>), but the 1.0.0.150 client still ships the whole of LEVELS/Map4 (scene, textures, minimap,
    /// scripts) and the Twisted* monsters, and AIR 1.70 keeps its name, description and picture (map_displayname_4, map_4).
    /// NOT RETAIL (Amber Classic, owner's request of 20 December 2026: "une option pour lancer l'ancienne TT"): this line plays it, from
    /// the custom game's pick-type list (AirGameDtos.OldTreelineConfigId on the Twisted Treeline tile; AIR 1.70's map picker has no region
    /// for map 4). Retail 1.0.0.150 offered it nowhere.
    /// </summary>
    public const int TwistedTreeline = 4;

    /// <summary>Summoner's Rift (Winter), LEVELS/Map6: removed from retail before patch 1.0.0.141. NOT RETAIL here, as <see cref="Harrowing"/>.</summary>
    public const int Winter = 6;

    /// <summary>
    /// AIR 1.70's custom-game map 7, <c>GameMap.PROVING_GROUNDS_ARAM_ID</c> (MapGeneratedData: "ProvingGroundsARAM", "The Proving Grounds",
    /// ten players; resources map_displayname_7). AIR creates its games in <c>GameMode.ARAM</c> (CreatePracticeGameController.createGame:
    /// CRYSTAL_SCAR_ID gives ODIN, PROVING_GROUNDS_ARAM_ID gives ARAM, every other map CLASSIC). It is a platform id only: the 1.0.0.150
    /// game client has no LEVELS/Map7, and the game is played on <see cref="Tutorial"/> (LEVELS/Map3) in <see cref="AramMode"/>
    /// (<see cref="GameMapOf"/>).
    /// </summary>
    public const int ProvingGroundsAram = 7;

    /// <summary>
    /// Dominion, The Crystal Scar, LEVELS/Map8 (AIR <c>GameMap.CRYSTAL_SCAR_ID</c>). The stock AIR client creates it with
    /// <c>GameMode.DOMINION</c> (batch 441 research, section 5.1). Custom games only: the queue keeps Summoner's Rift (batch 443).
    /// </summary>
    public const int CrystalScar = 8;

    /// <summary>The mode string of the classic game (Summoner's Rift and the Twisted Treeline).</summary>
    public const string ClassicMode = "CLASSIC";

    /// <summary>
    /// The mode string of The Crystal Scar: <c>GameMode.DOMINION</c> = "ODIN" (AIR GameMode.as:10). Reconstruction: how the client uses the
    /// string is not traced yet (batch 441 section 4.2; batch 442 answers it). Keep this one value as the place that changes.
    /// </summary>
    public const string DominionMode = "ODIN";

    /// <summary>
    /// AIR 1.70's <c>GameMode.ARAM</c>: the mode of map 7's custom games, sent to the game client as is (SynchVersion). The 1.0.0.150 client
    /// ships its files: DATA/Globals/ARAM_Stats.inibin (the end-of-game collection), ExcludedItemsARAM and LimitedQuantityItemsARAM, and
    /// Map3's Mission.inibin names ExtraSummonerItem 2007 with the "Recall is disabled on this map" tooltip for it
    /// (ExtraSummonerItemTUTORIAL keeps 2001 for the tutorial).
    /// </summary>
    public const string AramMode = "ARAM";

    /// <summary>
    /// The mode string of both tutorials at the Platform: AIR <c>GameMode.TUTORIAL</c> = "TUTORIAL". The client compares the
    /// SynchVersion mode case-blind with "Tutorial" and then loads <c>Data\LoadingScreen\TutorialModeSettings.ini</c>, Battle Training's
    /// screen; the Basic Tutorial's client is told CLASSIC (<see cref="ClientModeOf"/>, batch 674).
    /// </summary>
    public const string TutorialMode = "TUTORIAL";

    /// <summary>
    /// Batch 669: whether a map is played in a mode. Each map has its own mode (<see cref="ModeOf"/>), and Battle Training is Summoner's Rift
    /// in TUTORIAL: the AIR bundle calls it "Battle Training - Summoner's Rift" (chooseGameType_tutorialGameTypes_advanced), and the client's
    /// TUTORIAL loading screen, <c>Data\LoadingScreen\TutorialModeSettings.ini</c>, is Battle Training's (advanced_tutorial_loadscreen.dds,
    /// game_advanced_tutorial_title; the client).
    /// </summary>
    public static bool IsPlayedIn(int mapId, string mode) => mode == ModeOf(mapId) || (mapId == Normal && mode == TutorialMode) || IsAram(mapId, mode);

    /// <summary>Whether a game is the Proving Grounds' ARAM: LEVELS/Map3 in <see cref="AramMode"/> (AIR's map 7, <see cref="GameMapOf"/>).</summary>
    public static bool IsAram(int mapId, string? mode) => mapId == Tutorial && mode == AramMode;

    /// <summary>Whether this process's match is an ARAM game (<see cref="IsAram"/>); a server plays one match, so the match composition sets it
    /// once, before any map code runs.</summary>
    public static bool AramMatch { get; set; }

    /// <summary>
    /// The game map (LEVELS folder) and mode a platform map is played on: AIR's map 7 is LEVELS/Map3 in <see cref="AramMode"/>; every other
    /// map is its own id, in its own mode (<see cref="ModeOf"/>) unless the platform names one.
    /// </summary>
    public static (int MapId, string Mode) GameMapOf(int platformMapId, string? mode = null) => platformMapId == ProvingGroundsAram
        ? (Tutorial, AramMode)
        : (platformMapId, mode ?? ModeOf(platformMapId));

    /// <summary>
    /// Batch 674: the mode string the game client is sent (SynchVersion; the hero-stats file the client reads, <c>DATA\Globals\&lt;mode&gt;_Stats</c>).
    /// The client loads <c>Data\LoadingScreen\TutorialModeSettings.ini</c> (Battle Training's advanced_tutorial_loadscreen.dds and title) for a
    /// mode equal, case-blind, to "Tutorial", and for any other mode <c>LEVELS\&lt;map&gt;\Mission.ini [LoadScreen] Default</c>, which on Map3 is
    /// "Tutorial": <c>TutorialSettings.ini</c>, basic_tutorial_loadscreen.dds and the TutorialLoadScreen class. So
    /// the Basic Tutorial's own screen shows only in a mode other than TUTORIAL, and the client ships three (CLASSIC, ODIN, TUTORIAL _Stats and
    /// RecItems files; RecItemsTUTORIAL only for Battle Training's ten champions). Reconstruction: the Basic Tutorial's client is told CLASSIC.
    /// The Platform's mode (AIR GameMode.TUTORIAL, the results, recent games and the reward rule) stays TUTORIAL.
    /// </summary>
    public static string ClientModeOf(int mapId, string mode) => mapId == Tutorial && mode == TutorialMode ? ClassicMode : mode;

    /// <summary>
    /// Whether a map id names a map this line's server loads: Summoner's Rift, the Proving Grounds (Map3), The Crystal Scar, the line's
    /// own <see cref="LineMaps"/> (the new Twisted Treeline) and, NOT RETAIL, the old Twisted Treeline (<see cref="TwistedTreeline"/>) and the
    /// autumn and winter rifts (<see cref="IsRift"/>). <see cref="SupportedText"/> lists them for the refusal messages of every
    /// <c>--map-id</c> gate.
    /// </summary>
    public static bool IsSupported(int mapId) => IsRift(mapId) || mapId is Tutorial or TwistedTreeline or CrystalScar || LineMaps.Contains(mapId);

    /// <summary>
    /// Summoner's Rift in any of its sceneries: the shipped one (map 1) and, NOT RETAIL, Autumn (2) and Winter (6). A rule that is Summoner's
    /// Rift's asks this, never "map 1", so a change to the rift reaches the three; only Battle Training is map 1's alone.
    /// </summary>
    public static bool IsRift(int mapId) => mapId is Normal or Harrowing or Winter;

    /// <summary>
    /// The skin of the lane minions on a map: Autumn's bats and pumpkins are MeshSkin1 (*_Harrowing.skn) and Winter's reindeer and elves
    /// MeshSkin2 (*_Snowdown.skn) in the eight 1.0.0.150 minion characters (Blue_/Red_Minion_Basic, _Wizard, _MechCannon, _MechMelee).
    /// </summary>
    public static int LaneMinionSkinOf(int mapId) => mapId switch { Harrowing => 1, Winter => 2, _ => 0 };

    /// <summary>Either Twisted Treeline: the new one (map 10) or the old one (map 4, NOT RETAIL on this line). Two lanes, three a side.</summary>
    public static bool IsTreeline(int mapId) => mapId is TwistedTreeline or TwistedTreeline2012;

    /// <summary>
    /// The mode string a map is played in: "ODIN" on The Crystal Scar, "ARAM" on AIR's map 7 (<see cref="ProvingGroundsAram"/>), "TUTORIAL"
    /// on the Basic Tutorial's Map3, "CLASSIC" on the other maps (AIR 1.70 CreatePracticeGameController.createGame).
    /// </summary>
    public static string ModeOf(int mapId) => mapId switch
    {
        CrystalScar => DominionMode,
        ProvingGroundsAram => AramMode,
        Tutorial => TutorialMode,
        _ => ClassicMode,
    };

    /// <summary>
    /// The mode a map's own scripts run in (their <c>GetGameMode()</c>): Map3 is the Basic Tutorial (TUTORIAL) or, in an ARAM match
    /// (<see cref="AramMatch"/>), ARAM; every other map its own mode. What the scripts build (MapScriptData, MapLayout) is kept per this mode.
    /// </summary>
    public static string ScriptModeOf(int mapId) => mapId == Tutorial ? AramMatch ? AramMode : TutorialMode : ModeOf(mapId);
}
