using Amberline.Core;
using static Amberline.Platform.AirWire;

namespace Amberline.Platform;

/// <summary>
/// The AIR line's champion-select tables for LolClient 1.52 (patch 1.0.0.132, <see cref="AirLine"/>; batch 798): the summoner pool and the
/// GameDTO's bans. Evidence: the JPEXS export of the 1.52 modules (batch 791, <c>scratch/patch132/u-air132</c>); file:line references are
/// into it.
/// </summary>
public static partial class AirGameDtos
{
    /// <summary>
    /// 1.0.0.150 line: AIR 1.70's summoner catalogue, row by row as its generated <c>SpellGeneratedData.fillSpellData</c> lists it
    /// (AirGeneratedContent.swf of the 1.0.0.150 client bundle): id, script name, active, gameModes; the minimum levels are
    /// <see cref="AirDtos.SpellMinimumLevel"/>. Against 1.52 it adds Barrier (21, SummonerBarrier, ARAM only: wiki Proving Grounds, "A
    /// unique new summoner spell called Barrier is exclusive to this map") and the mode ARAM, which every spell but Clairvoyance, Fortify,
    /// Garrison, Rally, Revive, Smite and Teleport lists. Fortify (5) and Rally (9) stay listed, inactive.
    /// </summary>
    private static readonly (int Id, string Name, bool Active, string[] Modes)[] Catalogue =
    [
        (21, "SummonerBarrier", true, ["ARAM"]),
        (16, "SummonerBattleCry", true, ["CLASSIC", "ARAM", "TUTORIAL", "ODIN"]),
        (1, "SummonerBoost", true, ["CLASSIC", "ARAM", "TUTORIAL", "ODIN"]),
        (2, "SummonerClairvoyance", true, ["CLASSIC", "TUTORIAL", "ODIN"]),
        (14, "SummonerDot", true, ["CLASSIC", "ARAM", "TUTORIAL", "ODIN"]),
        (3, "SummonerExhaust", true, ["CLASSIC", "ARAM", "TUTORIAL", "ODIN"]),
        (4, "SummonerFlash", true, ["CLASSIC", "ARAM", "TUTORIAL", "ODIN"]),
        (5, "SummonerFortify", false, ["CLASSIC", "TUTORIAL"]),
        (6, "SummonerHaste", true, ["CLASSIC", "ARAM", "TUTORIAL", "ODIN"]),
        (7, "SummonerHeal", true, ["CLASSIC", "ARAM", "TUTORIAL", "ODIN"]),
        (13, "SummonerMana", true, ["CLASSIC", "ARAM", "TUTORIAL", "ODIN"]),
        (17, "SummonerOdinGarrison", true, ["ODIN"]),
        (20, "SummonerPromoteSR", true, ["CLASSIC", "ARAM", "ODIN"]),
        (9, "SummonerRally", false, ["CLASSIC", "TUTORIAL"]),
        (10, "SummonerRevive", true, ["CLASSIC", "TUTORIAL", "ODIN"]),
        (11, "SummonerSmite", true, ["CLASSIC", "TUTORIAL", "ODIN"]),
        (12, "SummonerTeleport", true, ["CLASSIC", "TUTORIAL"]),
    ];

    /// <summary>
    /// The inactive spells, sent as the system states' <c>inactiveSpellIdList</c>: Fortify and Rally. The list is not optional: whenever it
    /// arrives (and 1.52 always builds one, ClientSystemStatesNotification.as:113) the client sets every spell's <c>active</c> to "not in this
    /// list" (Inventory.updateSpellDictionary and updateInactiveSpells_internal, Inventory.as:294-305, 787-806), so an empty list would offer
    /// the two again.
    /// </summary>
    public static readonly int[] InactiveSpellIds = [.. Catalogue.Where(row => !row.Active).Select(row => row.Id)];

    /// <summary>
    /// Every summoner the catalogue lists for CLASSIC or TUTORIAL, inactive ones included, so that a saved Fortify or Rally still resolves
    /// (<see cref="SpellId"/>). Batch 798, Reconstruction: such a seat gets the line's default pair, as for any spell its map does not offer
    /// (PlatformGames.OfferedSeat); 1.52 shows a seat's spells as the GameDTO names them (ChampionSelectionController.findAssignedItems,
    /// as:1694-1729) and has no handling of its own for an inactive one, and retail's server-side answer is not recovered.
    /// </summary>
    public static readonly IReadOnlyDictionary<int, string> SpellNames = Catalogue
        .Where(row => row.Modes.Contains(GameMaps.ClassicMode) || row.Modes.Contains(GameMaps.TutorialMode))
        .ToDictionary(row => row.Id, row => row.Name);
    /// <summary>The Dominion-only summoners (gameModes ODIN alone): Garrison. A Dominion pick of one is for that game only (PlatformGames.SelectSpells).</summary>
    public static readonly IReadOnlyDictionary<int, string> DominionSpellNames = Catalogue.Where(row => row.Modes is ["ODIN"])
        .ToDictionary(row => row.Id, row => row.Name);
    /// <summary>The ARAM-only summoners (gameModes ARAM alone): Barrier. A pick of one is for that game only, as Dominion's (PlatformGames.SelectSpells).</summary>
    public static readonly IReadOnlyDictionary<int, string> AramSpellNames = Catalogue.Where(row => row.Modes is [GameMaps.AramMode])
        .ToDictionary(row => row.Id, row => row.Name);
    /// <summary>Every summoner spell id the platform knows, on any map.</summary>
    public static readonly IReadOnlyDictionary<int, string> AllSpellNames = SpellNames.Concat(DominionSpellNames).Concat(AramSpellNames)
        .ToDictionary(pair => pair.Key, pair => pair.Value);

    /// <summary>
    /// The summoner spells a game on <paramref name="mapId"/> offers, as 1.52's champion select lists them
    /// (ChampionSelectionController.initializeSpells, as:2218-2247): an active spell (Inventory.getActiveSpells, as:500-511) whose gameModes
    /// holds the map's mode (<see cref="GameMaps.ModeOf"/>: ODIN on the Crystal Scar, TUTORIAL on the Basic Tutorial's map, else CLASSIC); the
    /// summoner level is <see cref="SpellUsable"/>'s. The per-mode inactive lists stay empty (AirDtos.ClientSystemStates).
    /// Reconstruction: the list is keyed by map, so Battle Training (Summoner's Rift in TUTORIAL) is offered the CLASSIC list, Promote
    /// included; its client lists only the TUTORIAL spells and so never sends Promote, and a saved Promote is kept there.
    /// </summary>
    public static IReadOnlyDictionary<int, string> SpellNamesFor(int mapId)
    {
        // 1.0.0.150: the ARAM lobby is map 7, whose mode is ARAM (GameMaps.ModeOf).
        var mode = GameMaps.ModeOf(mapId);
        return Catalogue.Where(row => row.Active && row.Modes.Contains(mode)).ToDictionary(row => row.Id, row => row.Name);
    }

    /// <summary>
    /// Batch 860 (owner report, 17 November 2026: a player saw two blank summoner spells): 1.52 shows the player's own spells only from the
    /// player's <c>PlayerChampionSelectionDTO</c> (ChampionSelectionController.findAssignedItems, as:1694-1729; GameDTO.getSpells, the
    /// <c>accountSpellsMap</c> reader, has no caller). Listed only after a champion pick, a seat's Spells box stayed empty and dimmed until then
    /// (SpellSelectionView.as:250-264, 329), and closing the spell dialog after one pick threw on the empty slot after setting
    /// <c>spellsBusy</c> (confirmSpellsInternal, as:1366-1381; SpellSelectDialog.closeButtonClicked, as:563-567), so the box stayed shut for
    /// that selection (openSpellSelectionDialog, as:1402). So every seat is listed through champion selection, championId 0 until its pick.
    /// Reconstruction: no retail GameDTO is on disk. 1.52 reads championId 0 as no pick: no champion has id 0 (Random is -1, Inventory.as:595),
    /// and the rows, the champion grid and trades all need a champion (ChampionSelectPlayer.as:745-760, MasterGameController.as:452-458,
    /// ChampionTradeController.allowedToTrade and canInitiateTradeWithPlayer).
    /// 1.0.0.150 line: AIR 1.70 reads the player's own row on every GameDTO its champion selection screen receives, whatever the state:
    /// ChampionSelectionControllerNew.onGameUpdated passes currentGame.getSelectionForSummonerName(own name) to UpdateSpellsFromDTOCommand,
    /// which reads its spell1Id without a test. A custom game sent back to TEAM_SELECT by a leaver clears every pick while the others are
    /// still on that screen, so every seat is listed in every state.
    /// </summary>
    private static bool SelectionBeforePick(string state) => true;

    /// <summary>
    /// The GameDTO's bans. 1.52 reads <c>bannedChampions</c>, a list of <c>BannedChampion</c> (championId, teamId, pickTurn, all int;
    /// BannedChampion.as), where 1.45 read <c>bannedChampionIds</c> (GameDTO.as). Champion select marks each championId banned
    /// (ChampionSelectionController.updateBannedChampionStates, as:1126-1148) and announces the new ones (printNewConfirmedBans,
    /// as:1659-1672); the spectator view files each ban under the banning team, teamId 100 or 200, and reads the list's length
    /// (SpectatorChampionSelectionView.addAlreadyBannedChampions, as:588-606), so the list is always sent. pickTurn is the ban's turn.
    /// </summary>
    private static (string Name, object? Value) Bans(PlatformGames.Lobby g) => ("bannedChampions", List(g.BannedChampions.Select(ban =>
        (object)Object(AirProtocolNames.BannedChampion, ("championId", ban.Champion), ("teamId", ban.Team == Team.Order ? 100 : 200),
            ("pickTurn", ban.Turn)))));

    /// <summary>
    /// Batch 848: a spectator's key goes in 1.52's new <c>observerEncryptionKey</c>, the field its SpectatorController.startSpectating hands
    /// Maestro (SpectatorController.as:219-239); <c>encryptionKey</c> stays empty for a spectator.
    /// </summary>
    private static void ObserverKey(RtmpSharp.IO.AsObject credentials, string key) => credentials["observerEncryptionKey"] = key;
}
