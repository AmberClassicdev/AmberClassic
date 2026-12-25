namespace Amberline.Platform;

/// <summary>
/// The AIR client line this platform serves: patch 1.0.0.132's LolClient 1.52 (owner, 14 November 2026: master serves 1.52 only; the
/// 1.45 client stays on the 126 line). The 1.52 differences of the shared platform code are kept together: the values here, the wire
/// shapes in <c>AirDtos.Line.cs</c> (the externalized system states and broadcast, the login packet's 1.52 fields, the null default
/// spells, the inactive summoner spells) and <c>AirFault.Line.cs</c> (the root causes); batch 798 adds <c>AirGameDtos.Line.cs</c> (the
/// summoner pool, the GameDTO's bans).
/// </summary>
public static class AirLine
{
    /// <summary>
    /// The client's <c>Version.CURRENT_VERSION</c>, which <c>loginService.login</c> sends as its client version. The login admits only it;
    /// <c>/health</c>, the landing page and the companion's health probe name it. 1.0.0.150 line: AIR 1.70 (lol_air_client release 0.0.0.220;
    /// the string is set in lib/ClientLibCommon's Version class, read from the 1.70 bundle with 150/tools/air).
    /// </summary>
    public const string ClientVersion = "1.70.12_10_25_23_35";

    /// <summary>
    /// Batch 798: Draft Mode's ban turns. Patch 1.0.0.129 made the draft six bans (was four; wiki V1.0.0.129, research
    /// <c>scratch/patch132/a-wiki</c> 129.57); the server sends it as the draft config's <c>maxAllowableBans</c>, which 1.52 prints as the ban
    /// progress "(pickTurn/maxAllowableBans)" (ChampionSelectionTipsController.findBanProgress, as:540-546) and whose six-ban branch keeps the
    /// "ban again" tip up to the fifth ban (as:398). The 1.52 bundle's tip texts still say "up to 4" and "a total of 2"
    /// (championSelection_newbietip_notBanningTip, potentialBannerTip): the client's text, not the rule.
    /// Reconstruction (the order): the client has none of its own. It takes the banning team from the ACTIVE participant
    /// (ChampionSelectionController.findBanTeam, as:1413-1432) and counts bans by pickTurn (getCurrentBanCount), so the server sets the
    /// order: one ban per turn, the captains alternating with team one first, 1-2-1-2-1-2 (<see cref="PlatformGames.PickMode"/>), each captain
    /// banning three times, which is what the tips' third-ban branch expects.
    /// </summary>
    public const int DraftMaxBans = 6;

    /// <summary>
    /// Batch 799: the rune page cap (<c>PlatformEconomyRules.MaximumRunePages</c>: the pages an account may own, the extra pages the
    /// store sells and the room a bundle needs). Patch 1.0.0.129 raised it from ten to twenty (wiki V1.0.0.129, change 129.56; research
    /// <c>scratch/patch132/a-wiki</c>). The 1.52 runebook counts the pages it is sent (SimpleRuneBookView.getNumPages) and holds no limit of
    /// its own, so the server's cap is the one that applies.
    /// </summary>
    public const int MaximumRunePages = 20;

    /// <summary>
    /// 1.0.0.150 line: the mastery pages a summoner may keep on the server (ClientSystemStates.maxMasteryPagesOnServer; AIR 1.70's masteries
    /// module keeps its pages with masteryBookService). Patch 1.0.0.147 (PVP.net 1.67): "Players may now create up to 20 mastery pages, up
    /// from 10" (Leaguepedia, Patch 1.0.0.147); 1.0.0.138 had moved the pages to the server.
    /// </summary>
    public const int MaximumMasteryPages = 20;

    /// <summary>
    /// 1.0.0.150 line: Honor (the client's "kudos"; ClientSystemStates.kudosEnabled). Retail turned it on on 1 October 2012 (Engadget,
    /// "League of Legends Honor system is now live"), before patch 1.0.0.150 (25 October 2012), whose notes already show the Honorable
    /// Opponent crest in champion select. Served by <see cref="PlatformKudos"/>.
    /// </summary>
    public const bool KudosEnabled = true;

    /// <summary>
    /// 1.0.0.150 line: how long the players of a matched queue game have to accept it (<see cref="PlatformGames.PopAcceptTime"/>): the
    /// window's own 10 seconds. AIR 1.70's window starts at 9 (EnterChampionSelectView.initializeView: voteTimeRemaining 9, its pie ending
    /// at (9 + 1) * 1000 ms) and counts down once a second (voteTimer 1000 ms); the tick that finds 0, ten seconds in, disables Accept and
    /// Decline, shows "Leaving game..." (ecsp_AFKLeavingGame) and sends nothing (onNoButtonClicked: respondedToPoppedGame false), so the
    /// server's deadline is what ends the window. Reconstruction: retail's server value is not in the client; this is the client's own.
    /// </summary>
    public static readonly TimeSpan PopAcceptTime = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Batch 799: the champions a summoner must have available to join a ranked queue. 1.52's bundle says "must have at least 16
    /// champions available." (matchmaking_join_rankedqueue_reason_champs, the 1.52 bundle's resource script,
    /// shown for RANKED_NUM_CHAMPS by RankedQueueFailuresDialog); 16 is the six bans and ten picks of <see cref="DraftMaxBans"/>.
    /// </summary>
    public const int RankedMinChampions = 16;

    /// <summary>
    /// The spectator delay (<see cref="SpectatorGrid.Delay"/>: how long a game chunk is held back). NOT RETAIL, Amber Classic (owner,
    /// 18 December 2026: "remove the spectator delay in customs"): none.
    /// The platform only offers spectating in custom games (a lobby's ALL, the drop-in of a non-matchmade game), so this is the customs'
    /// delay. A chunk is still published only once closed, and the client needs one in hand, so a spectator stays one to two minutes behind.
    /// </summary>
    public static readonly TimeSpan SpectatorDelay = TimeSpan.Zero;

    /// <summary>
    /// 1.0.0.150 line: how long after the game's start AIR starts a spectator (<c>GameDTO.spectatorDelay</c>, <c>reconnectDelay</c>). The
    /// 1.0.0.150 client needs two chunks of the match when it joins (<see cref="SpectatorGrid"/>), the first of 4 s, the second of 30 s;
    /// earlier, the picture stands still for want of the next one. A spectator who comes later does not wait.
    /// </summary>
    public static readonly TimeSpan SpectatorStart = SpectatorDelay + TimeSpan.FromSeconds(36);

    /// <summary>
    /// Batch 844 (owner, 17 November 2026: implement Ranked Teams on 132): the Ranked Teams queues (wiki V1.0.0.129 "Ranked Teams now
    /// available"). The 1.52 play menu has its own "Ranked Teams" leaves beside Solo/Duo (4/6) and the Twisted Treeline draft (11/9):
    /// <c>&lt;queue soloid="-1" partyid="42"/&gt;</c> on Summoner's Rift and <c>partyid="41"</c> on the Twisted Treeline
    /// (ChooseGameFlowViewLayoutDefinition.as:56-59, 72-75), QueueType RANKED_TEAM_5x5 / RANKED_TEAM_3x3 (QueueType.as:22-24), the bundle's
    /// game name practiceGame_gameMode_RANKED_TEAM_GAME "Ranked Team Game". GameQueueConfig.teamOnly makes the leaf a team party: it needs
    /// the team service and a team the summoner is a MEMBER of (ChooseGameFlowViewController.as:245-262), the invite bay lists only that team's
    /// members (RankedTeamInviteBayRules) and the leader's attachTeamToQueue names the team (MatchMakerParams.teamId,
    /// MasterGameViewController.as:670). The Start button of a RANKED_TEAM queue needs minimumParticipantListSize players
    /// (CreateNormalArrangedGame.updateStartButton) and a smaller party gets QUEUE_DISABLED (joinQueue_attach), so a team plays with its full
    /// side. Every Ranked leaf is draft_mode, at level 30 (Team.MIN_SUMMONER_LEVEL_FOR_RANKED_TEAMS). Reconstruction: the names.
    /// The 1.0.0.126 line's copy is empty: AIR 1.45 has no team service.
    /// </summary>
    public static PlatformGames.QueueRule[] RankedTeamQueues =>
    [
        new(PlatformGames.RankedTeam5x5QueueId, "RANKED_TEAM_5x5", "RANKED_TEAM_GAME", PlatformStoreCalendar.NormalRiftMapId, 5,
            "Ranked Team 5v5", "Ranked Team Game", AirGameDtos.DraftConfigId, Ranked: true, MinParty: 5, TeamOnly: true),
        new(PlatformGames.RankedTeam3x3QueueId, "RANKED_TEAM_3x3", "RANKED_TEAM_GAME", PlatformStoreCalendar.TwistedTreelineMapId, 3,
            "Ranked Team 3v3", "Ranked Team Game", AirGameDtos.DraftConfigId, Ranked: true, MinParty: 3, TeamOnly: true),
    ];

    /// <summary>
    /// Batch 854 (spectating S5; owner, 17 November 2026: drop-in from the friends list, custom games only): AIR 1.52 spectates a friend's
    /// running game from the friends list (BuddyListTreeRenderer.spectateGame, SpectatorController.spectateSummoner, gameService
    /// retrieveInProgressSpectatorGameInfo, GameServiceImpl.as:197-204) and, after such a game, asks the grid for its end of game
    /// (SpectatorController.retrieveEndOfGameStats). So a custom game that allows spectators records its stream from the launch, with
    /// nobody in the spectator slots yet (<c>PlatformGames.Launch</c>). The 1.0.0.126 line's copy is false: AIR 1.45 has neither call
    /// (design 845, B1).
    /// </summary>
    public static bool SpectatorDropIn => true;
}
