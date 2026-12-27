using System.Text.Json;
using Amberline.Network.Sessions;
using System.Collections;
using System.Globalization;
using Amberline.Host;
using RtmpSharp.IO;
using static Amberline.Platform.AirWire;

namespace Amberline.Platform;

/// <summary>
/// The AIR RPC boundary. No fallback success for unimplemented mutations. 1.0.0.150 line: this line's own copy of host/'s file (the
/// 1.0.0.126 and 1.0.0.132 lines keep that one), for AIR 1.70's services: the practice game config object, the mastery book, the rune book's
/// new field names, trades by internal name, the summoner icon inventory and the small new calls (isLoggedIn, the seen flags, the popped game,
/// the feedback survey, the player preferences, the team name checks). The operation list and argument shapes are read from the 1.70 bundle
/// (mod/ser's *ServiceImpl classes) with 150/tools/air.
/// </summary>
public sealed class PlatformServices
{
    private readonly PlatformAccounts accounts;
    private readonly PlatformSessions sessions;
    private readonly PlatformGames games;
    private readonly string storeOrigin;
    private readonly PlatformMasteryBooks masteryBooks;
    private readonly PlatformKudos kudos;

    /// <param name="masteryBooks">1.0.0.150 line: the mastery pages (Program keeps them beside the accounts); memory only when null.</param>
    public PlatformServices(PlatformAccounts accounts, PlatformSessions sessions, PlatformGames games,
        int httpPort = PlatformLine.HttpPort, PlatformMasteryBooks? masteryBooks = null, PlatformKudos? kudos = null)
    {
        this.kudos = kudos ?? new PlatformKudos();
        this.accounts = accounts;
        this.sessions = sessions;
        this.games = games;
        this.masteryBooks = masteryBooks ?? new PlatformMasteryBooks();
        if (httpPort is < 1 or > 65535) throw new ArgumentOutOfRangeException(nameof(httpPort));
        // StoreController appends /store/... to UrlVo.baseUrl, rather than
        // resolving it against an entry-page URI. The canonical URL is origin-only.
        storeOrigin = $"http://127.0.0.1:{httpPort}";
        games.AccountForConnection = sessions.AccountForConnection;
    }

    /// <summary>The host's current ticker message (<see cref="AirDtos.BroadcastNotification"/>), handed to every later login too; null when cleared.</summary>
    public AsObject? Broadcast { get; set; }

    public void Disconnect(string connection)
    {
        var account = sessions.AccountForConnection(connection);
        sessions.Logout(connection);
        if (account is long id) games.CancelQueue(id, connection);
    }

    /// <summary>
    /// The RTMP connection closed without a logout. The login session is parked for a brief reconnect
    /// (<see cref="PlatformSessions.Suspend"/>); the queue entry is not, because it is bound to the connection.
    /// </summary>
    public void ConnectionClosed(string connection)
    {
        var account = sessions.AccountForConnection(connection);
        sessions.Suspend(connection);
        if (account is long id) games.CancelQueue(id, connection);
    }

    /// <summary>Closes one RTMP connection (<see cref="AirRtmpHost.Close"/>).</summary>
    public Action<string>? CloseConnection { get; set; }

    /// <summary>
    /// A reconnect with the channel credentials. A player whose network changes (another Wi-Fi) comes back while the connection he left
    /// still looks open here: nothing tells the host that it is dead until its own TCP gives up. The session was then not parked yet, the
    /// reconnect was refused and the client logged out. The same proof now ends the old connection first, as if it had closed, and the
    /// usual resume follows. Closing it also frees its tunnel's place, of which an account has four.
    /// </summary>
    public bool Resume(string connection, string username, string token)
    {
        var left = sessions.Holder(username, token);
        if (left == connection) return false;
        if (left is not null) ConnectionClosed(left);
        var resumed = sessions.Resume(connection, username, token);
        if (left is not null) CloseConnection?.Invoke(left);
        return resumed;
    }

    // Matching becomes eligible only after the RTMP acknowledgement has been
    // queued on this connection, so AIR enters its waiting state before a push.
    public void ResponseSent(string connection, string destination, string operation)
    {
        if (destination == "matchmakerService" && operation is
            "attachToQueue" or "attachToQueues" or "attachTeamToQueue" or "attachTeamToQueues")
            games.ConfirmQueueReply(connection);
    }

    public object? Route(string connection, string destination, string operation, object?[] args)
    {
        var answer = RouteCall(connection, destination, operation, args);
        AirWireAudit.Sent($"rpc {destination}.{operation}", answer);
        return answer;
    }

    private object? RouteCall(string connection, string destination, string operation, object?[] args)
    {
        object? A(int index) => index < args.Length ? args[index] : throw new ArgumentException("Missing RPC argument.");
        int N(int index) => Integer(A(index));
        string S(int index) => Text(A(index));
        if (destination == "loginService" && operation == "login")
        {
            var credentials = Fields(A(0));
            // LoginView falls back to a login without a queue ticket when the queue answers anything but 403; a plain
            // validation fault there never reaches its handler and leaves the login screen busy.
            if (Field(credentials, "authToken") is not string { Length: > 0 } ticket) throw AirFault.BypassedQueue();
            var session = sessions.Login(connection, Text(Field(credentials, "username")),
                ticket, Text(Field(credentials, "clientVersion")));
            return AirDtos.Login(accounts.Get(session.AccountId), session);
        }
        var current = sessions.Require(connection);
        var account = accounts.Get(current.AccountId);
        // Reconstruction: the stock profile issues its stats reads with profileAcctId, which is NaN before
        // the summoner data arrives and 0 once SummonerProfileController.deactivate() has run. Changing
        // tabs quickly leaves such reads in flight, and every one became a Validation fault (a service
        // error on the guest's client, 17 Oct 2026 platform log). Retail's answer for an account that
        // does not exist is not recorded here (the native answer is unknown): answer with the empty record a new account would get.
        PlatformAccount StatsAccount()
        {
            long id;
            try { id = N(0); } catch (ArgumentException) { id = 0; }
            return accounts.Find(id) ?? PlatformAccounts.Unknown(id);
        }
        // The TeamId argument of 1.70's team statistics calls (TeamId.fullId, as summonerTeamService reads it).
        PlatformTeam StatsTeam(int index) =>
            Text(Field(Fields(A(index)), "fullId")) is { Length: > 0 and <= 64 } id && accounts.FindTeam(id) is { } found
                ? found : throw new ArgumentException("The team could not be found.");
        // Honor: the team of each human who played a game the session's account played (its result receipt), or null.
        IReadOnlyDictionary<long, string>? KudosTeams(long gameId) =>
            accounts.ResultsFor(account.Id).FirstOrDefault(receipt => receipt.GameId == gameId) is { } receipt &&
            receipt.Result.Deserialize<MatchResult>() is { } played
                ? played.Players.Where(p => !p.IsBot).GroupBy(p => (long)p.PlayerId).ToDictionary(g => g.Key, g => g.First().Team)
                : null;
        void OwnSummoner(int index = 0)
        {
            if (N(index) != account.SummonerId) throw new ArgumentException("This summoner does not belong to your session.");
        }
        // NOT RETAIL (batch 748; retail had no host-side delete): a player the host deleted (a match history still names them) is read as an empty record under the names they had, as
        // StatsAccount answers the stats reads; an id no login ever had fails as before.
        PlatformAccount ByAccount(int id) => accounts.Find(id) ?? accounts.FormerAccount(id) ?? throw new ArgumentException("Account does not exist.");
        PlatformAccount BySummoner(int id) => accounts.FindSummoner(id) ?? accounts.FormerSummoner(id) ?? throw new ArgumentException("Summoner not found.");
        try
        {
            switch (destination, operation)
            {
                case ("loginService", "performLCDSHeartBeat"):
                    // This build sends a fixed validation marker rather than
                    // the session token. It still renews the authenticated socket.
                    if (N(0) == 0 && S(1) == "validate-lcds-connection-4-invite")
                        sessions.Heartbeat(connection, account.Id, current.Token);
                    else sessions.Heartbeat(connection, N(0), S(1));
                    return true;
                case ("loginService", "logout"):
                    if (!PlatformSessions.SecretEquals(current.Token, S(0))) throw new ArgumentException("Invalid session token.");
                    Disconnect(connection);
                    return null;
                case ("loginService", "getLoggedInAccountView"):
                    if (!PlatformSessions.SecretEquals(current.Token, S(0))) throw new ArgumentException("Invalid session token.");
                    return AirDtos.Login(account, current)["accountSummary"];
                case ("loginService", "getStoreUrl"):
                    return storeOrigin + "?sessionId=" + sessions.IssueStoreTicket(connection);
                case ("clientFacadeService", "reportPlayer"):
                    // NOT RETAIL: retail sent the PlayerComplaint (reporter, reported summoner, offense, comment, game) to the
                    // Tribunal; here the host reviews it on /manage (owner, 1 November 2026). The reporter is the session's own
                    // account and summoner, not the client's reportingSummonerId. The comment is the player's untrusted text:
                    // stored capped and plain, never logged (the operation line names no argument), HTML-encoded on the page.
                    // ReportPlayerView.sendReport registers no handler and shows its own confirmation; ClientSystemStates sends
                    // tribunalEnabled=true so the stock DialogController opens the dialog.
                    var complaint = Fields(A(0));
                    accounts.RecordReport(account.Id, Integer(Field(complaint, "reportedSummonerId")), Text(Field(complaint, "offense")),
                        Integer(Field(complaint, "gameId")), complaint.TryGetValue("comment", out var comment) ? comment as string : null);
                    return null;
                case ("clientFacadeService", "getLoginDataPacketForUser"):
                    var loginData = AirDtos.LoginData(account, games.Reconnect(account.Id), accounts.EconomyRules, accounts.Controls.PaidContentOff,
                        accounts.Controls.DisabledChampions);
                    loginData["playerStatSummaries"] = AirProfileDtos.PlayerStatSummaries(account, accounts.ResultsFor(account.Id));
                    // Honor received since the last login (PlatformKudos): shown once in the login's context alert, then cleared.
                    loginData["pendingKudosDTO"] = kudos.PendingForLogin(account.SummonerId);
                    loginData["pendingBadges"] = kudos.PendingBadges(account);
                    // Batch 587: a level above 0 makes the stock client show its leaver warning at this login (checkLeaverPenaltyPopup).
                    loginData["leaverPenaltyLevel"] = accounts.LeaverStatus(account.Id).Level;
                    loginData["broadcastNotification"] = Broadcast;
                    return loginData;
                case ("gameMapService", "getGameMapList"):
                    return AirDtos.Maps();
                case ("gameMapService", "getGameMapSet"):
                    return List(PlatformStoreCalendar.OpenMapIds
                        .Select(id => Object(AirProtocolNames.GameMapEnabledDTO, ("gameMapId", id), ("minPlayers", 1))).ToArray());
                case ("inventoryService", "getAvailableChampions"):
                    return AirDtos.Champions(account, accounts.EconomyRules, accounts.Controls.PaidContentOff, accounts.Controls.DisabledChampions);
                case ("inventoryService", "getSumonerActiveBoosts"):
                    return AirDtos.ActiveBoosts(account);
                case ("inventoryService", "isStoreEnabled"):
                    return true;
                case ("matchmakerService", "isMatchmakingEnabled"):
                    return true;
                case ("matchmakerService", "getAvailableQueues"):
                    return AirDtos.QueueCatalog();
                case ("matchmakerService", "attachToQueue"):
                case ("matchmakerService", "attachToQueues"):
                case ("matchmakerService", "attachTeamToQueue"):
                case ("matchmakerService", "attachTeamToQueues"):
                    var parameters = Fields(A(0));
                    var queueIds = Items(Field(parameters, "queueIds")).Select(Integer).ToArray();
                    // A party leader sends attachTeamToQueue with the team's summoner ids and the invitation id (joinQueue_attach).
                    var team = parameters.TryGetValue("team", out var members) && members is not null
                        ? Items(members).Select(member => (long)Integer(member)).ToArray() : null;
                    var invitationId = parameters.TryGetValue("invitationId", out var invitation) && invitation is not null ? Text(invitation) : null;
                    var difficulty = parameters.TryGetValue("botDifficulty", out var botDifficulty) && botDifficulty is not null
                        ? Text(botDifficulty) : null;
                    // Batch 844: 1.52's MatchMakerParams.teamId (a TeamId, or null outside a Ranked Teams party); 1.45 sends no such field.
                    var teamId = parameters.TryGetValue("teamId", out var rankedTeam) && rankedTeam is not null
                        ? Text(Field(Fields(rankedTeam), "fullId")) : null;
                    return games.AttachQueue(account, connection, queueIds, difficulty, team, invitationId, teamId);
                case ("matchmakerService", "acceptInviteForMatchmakingGame"):
                    // The invitee's accept of a party invitation (batch 579); its success handler reads only the call's token.
                    games.AcceptInvite(account, connection, S(0));
                    return null;
                case ("matchmakerService", "cancelFromQueueIfPossible"):
                    if (PlatformGames.OfferedQueueOf(N(0)) is null) throw new ArgumentException("This queue is not enabled.");
                    return games.CancelQueue(account.Id, connection);
                case ("matchmakerService", "purgeFromQueues"):
                    games.CancelQueue(account.Id, connection);
                    return null;
                case ("matchmakerService", "getQueueInfo"):
                    if (PlatformGames.OfferedQueueOf(N(0)) is null) throw new ArgumentException("This queue is not enabled.");
                    return games.QueueInfo(N(0));
                case ("inventoryService", "getAllRuneCombiners"):
                    // Retail answers the recipe list to every account; the client's combiner view is built from it, so an
                    // empty list leaves its Combine button doing nothing at all. A refusal on a combine is answered in the
                    // shape InventoryServiceImpl.useRuneCombiner registers a handler for (see useRuneCombiner below).
                    return List(PlatformRuneCombiner.All.Select(PlatformRuneCombiner.ToAir));
                case ("inventoryService", "useGrabBag"):
                    throw new ArgumentException("Free rune gifts are disabled. Purchase runes in the Store or combine spare runes.");
                case ("inventoryService", "useRuneCombiner"):
                    // The client's only handler for this call is registered for UnexpectedServiceException
                    // (InventoryServiceImpl.useRuneCombiner); RuneCombinerController.onRuneCombineError reads
                    // ServerError.errorCode and .exception off the rootCause, and a plain fault leaves both null, so the
                    // handler ended in TypeError #1009 with its alert half drawn. Every refusal below, the malformed
                    // input included, answers the shape the client handles.
                    int awardedRune;
                    try
                    {
                        var runeIds = Items(A(1)).Select(item => Integer(Field(Fields(item), "itemId"))).ToArray();
                        awardedRune = games.UseRuneCombiner(account.Id, N(0), runeIds);
                    }
                    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
                    { throw AirFault.Unexpected(exception.Message); }
                    // RuneBookController applies this delta and removes its input
                    // copies. An additional store push would award it twice.
                    return List([Object(AirProtocolNames.RuneQuantity,
                        ("runeId", awardedRune), ("quantity", 1))]);
                case ("summonerService", "getSocialNetworkFriends"):
                    return List([]);
                case ("summonerService", "getSummonerCatalog"):
                    return AirDtos.SummonerCatalog();
                case ("summonerService", "saveSummoner"):
                    var summoner = Fields(A(0));
                    if (Integer(Field(summoner, "sumId")) != account.SummonerId ||
                        Integer(Field(summoner, "summonerId")) != account.SummonerId ||
                        (summoner.TryGetValue("acctId", out var owner) && Integer(owner) != account.Id))
                        throw new ArgumentException("This summoner does not belong to your session.");
                    if (Field(summoner, "tutorialFlag") is not bool tutorial || Field(summoner, "helpFlag") is not bool help)
                        throw new ArgumentException("Invalid summoner preference flags.");
                    // Identity, permissions and progression remain server-owned. The
                    // stock sealed Summoner class sends no acctId on this path.
                    games.SaveProfileIcon(account.Id, Integer(Field(summoner, "profileIconId")), tutorial, help);
                    return AirDtos.Summoner(accounts.Get(account.Id));
                case ("summonerService", "updateProfileIconId"):
                    games.SaveProfileIcon(account.Id, N(0));
                    return null;
                case ("summonerService", "getSummoner"):
                    var bySummoner = BySummoner(N(0));
                    return AirDtos.Summoner(bySummoner, isMe: bySummoner.Id == account.Id);
                case ("summonerService", "getSummonerByAccountId"):
                    var byAccount = ByAccount(N(0));
                    return AirDtos.Summoner(byAccount, isMe: byAccount.Id == account.Id);
                case ("summonerService", "getSummonerByName"):
                    return accounts.FindName(S(0)) is { } found ? AirDtos.PublicSummoner(found) : null;
                case ("summonerService", "getSummonerInternalNameByName"):
                    return accounts.FindName(S(0)) is { } named ? AirGameDtos.InternalName(named) : null;
                case ("statisticsService", "getSummonerSummaryByInternalName"):
                    if (accounts.FindInternalName(S(0)) is not { } friend) return null;
                    var summary = AirDtos.SummonerSummary(friend);
                    var stats = AirProfileDtos.PlayerStatSummaries(friend, accounts.ResultsFor(friend.Id));
                    summary["playerStatSummaries"] = stats;
                    var unranked = Items(stats["playerStatSummarySet"]).Select(Fields)
                        .Single(row => Text(row["playerStatSummaryType"]) == "Unranked");
                    foreach (var field in new[] { "wins", "losses", "leaves" }) summary[field] = unranked[field];
                    return summary;
                case ("summonerService", "checkSummonerName"):
                    return accounts.FindName(S(0)) is null;
                case ("summonerService", "getAllSummonerData"):
                    OwnSummoner();
                    return AirDtos.AllSummonerData(account, accounts.EconomyRules);
                case ("summonerService", "getAllSummonerDataByAccount"):
                    if (N(0) != account.Id) throw new ArgumentException("This account does not belong to your session.");
                    return AirDtos.AllSummonerData(account, accounts.EconomyRules);
                case ("summonerService", "getAllPublicSummonerDataByAccount"):
                    return AirDtos.PublicSummonerData(ByAccount(N(0)), accounts.EconomyRules);
                case ("summonerService", "getSummonerNames"):
                    // NOT RETAIL (batch 748; retail had no host-side delete): a match history's fellow player whom the host deleted keeps the name they had.
                    return List(Items(A(0)).Select(x => accounts.FindSummoner(Integer(x))?.Summoner ?? accounts.FindDeletedSummoner(Integer(x))?.Summoner ?? ""));
                case ("summonerService", "getPublicSummonersByAccountIds"):
                    return List(Items(A(0)).Select(x => AirDtos.PublicSummoner(ByAccount(Integer(x)))));
                case ("summonerService", "changeTalentRankings"):
                    OwnSummoner();
                    var ranks = Fields(A(1)).ToDictionary(p => ParseId(p.Key), p => Integer(p.Value));
                    games.SaveMasteries(account.Id, ranks);
                    return AirDtos.Talents(accounts.Get(account.Id));
                case ("summonerService", "resetTalents"):
                    OwnSummoner();
                    games.SaveMasteries(account.Id, []);
                    return AirDtos.Talents(accounts.Get(account.Id));
                case ("summonerRuneService", "getSummonerRuneInventory"):
                case ("summonerRuneService", "getSummonerRunes"):
                    OwnSummoner();
                    return AirDtos.RuneInventory(account);
                case ("spellBookService", "getSpellBook"):
                    return AirDtos.SpellBook(BySummoner(N(0)));
                case ("spellBookService", "saveSpellBook"):
                    return SaveRunes(account, A(0));
                case ("spellBookService", "selectDefaultSpellBookPage"):
                    var page = Fields(A(0));
                    var pageId = Integer(Field(page, "pageId"));
                    games.SelectRunePage(account.Id, Integer(Field(page, "summonerId")), pageId);
                    // RuneBookController consumes ResultEvent.result as a page.
                    // Champion selection receives the ResultEvent wrapper and
                    // coerces it to Boolean, so the same typed result serves both.
                    return AirDtos.SpellBookPage(accounts.Get(account.Id),
                        accounts.GetRunePages(account.Id).Single(p => p.PageId == pageId));
                case ("playerStatsService", "retrievePlayerStatsByAccountId"):
                    var lifetimeOwner = StatsAccount();
                    return LifetimeStats170(AirProfileDtos.LifetimeStats(lifetimeOwner, accounts.ResultsFor(lifetimeOwner.Id)));
                case ("playerStatsService", "retrieveTopPlayedChampions"):
                    return AirProfileDtos.TopPlayedChampions(StatsAccount(), S(1), accounts.ResultsFor(StatsAccount().Id));
                case ("playerStatsService", "getAggregatedStats"):
                    return AirProfileDtos.AggregatedStats(StatsAccount(), S(1), accounts.ResultsFor(StatsAccount().Id), S(2));
                // 1.0.0.150 line: AIR 1.70's Ranked Teams statistics (AirGameDtos.TeamStats.cs); a team that does not exist is refused.
                case ("playerStatsService", "getTeamAggregatedStats") when AirLine.RankedTeamQueues.Length > 0:
                    return AirGameDtos.TeamAggregatedStats(accounts, StatsTeam(0));
                case ("playerStatsService", "getTeamEndOfGameStats") when AirLine.RankedTeamQueues.Length > 0:
                    return AirGameDtos.TeamEndOfGameStats(accounts, StatsTeam(0), Integer(A(1)), account);
                case ("playerStatsService", "getRecentGames"):
                    return AirGameDtos.RecentGames(StatsAccount(), accounts.ResultsFor(StatsAccount().Id));
                case ("gameService", "listAllPracticeGames"):
                    return games.List();
                case ("gameService", "createTutorialGame"):
                    // Batch 580: 0 is the Basic Tutorial (CreateTutorialGameController.as:75), a one-player map-3 game. Batch 669: 1 is
                    // Battle Training, Summoner's Rift in TUTORIAL with bots (PlatformGames.CreateBattleTraining).
                    return N(0) switch
                    {
                        0 => games.CreateTutorial(account),
                        1 => games.CreateBattleTraining(account),
                        _ => throw AirFault.ModeNotSupported("this server"),
                    };
                case ("gameService", "createPracticeGame"):
                    // 1.0.0.150 line: AIR 1.70 sends one PracticeGameConfig (gameName, gamePassword, gameMap, maxNumPlayers, gameTypeConfig,
                    // gameMode, allowSpectators, passbackUrl, passbackDataPacket), where 1.52 sent the seven values as arguments.
                    var config = PracticeConfig(A(0));
                    return games.Create(account, config.Name, config.Password, config.MapId, config.Capacity, config.ConfigId, config.Mode, config.Spectators);
                case ("gameService", "joinOrCreatePracticeGame"):
                    // 1.0.0.150 line: new in AIR 1.70 (GameServiceImpl.joinOrCreateGame): the open custom game of that name, else a new one.
                    // Reconstruction: retail matched by name; a game whose password differs is refused by Join, as a typed join is.
                    var wanted = PracticeConfig(A(0));
                    return FindOpenByName(wanted.Name) is int existing
                        ? games.Join(account, existing, wanted.Password)
                        : games.Create(account, wanted.Name, wanted.Password, wanted.MapId, wanted.Capacity, wanted.ConfigId, wanted.Mode, wanted.Spectators);
                case ("gameService", "acceptPoppedGame"):
                    // 1.0.0.150 line: the answer to AIR 1.70's accept window of a popped queue game (JOINING_CHAMP_SELECT), one Boolean
                    // (GameServiceImpl.acceptOrDeclinePoppedGame). The client reads nothing from the answer; the votes come back in GameDTO pushes.
                    games.AcceptPopped(account.Id, A(0) is true);
                    return null;
                case ("gameService", "joinGame"):
                    return games.Join(account, N(0), A(1) is null ? "" : S(1));
                case ("gameService", "getGameForUser"):
                    return games.Current(account.Id);
                case ("gameService", "getGame"):
                    return games.Get(account.Id, N(0));
                case ("gameService", "getLatestGameTimerState"):
                    // The champion-select tickle sends it with no error handler after its timer ran out; a game the player
                    // is no longer in is a null answer (the handler checks 'result as GameDTO'), not an error window.
                    return games.Latest(account.Id, N(0));
                case ("gameService", "switchTeams"):
                    return games.SwitchTeam(account.Id, N(0)); // Boolean, see PlatformGames.SwitchTeam
                case ("gameService", "startChampionSelection"):
                    games.Start(account.Id, N(0), N(1));
                    return Object(AirProtocolNames.StartChampSelectDTO, ("invalidPlayers", List([])));
                case ("gameService", "selectChampion"):
                    // 1.0.0.150 line: AIR 1.70's SummonController.onSummonChampionSuccess sets a GameDTO result as the current game
                    // (which runs updateChampionState through its CURRENT_GAME_CHANGED listener and clears pendingChamp) and then runs
                    // updateChampionState once more, which finds no pending champion and shows "already taken". A result that is not a
                    // GameDTO makes it wait for the GameDTO push instead (listener added in summonChampion). So the game goes by push
                    // only. Reconstruction: read from the client code; retail's reply was not captured.
                    games.Pick(account.Id, N(0));
                    return null;
                case ("gameService", "cancelSelectChampion"):
                    return games.ClearPick(account.Id);
                case ("gameService", "selectChampionSkin"):
                    return games.SelectSkin(account.Id, N(0), N(1));
                case ("gameService", "selectSpells"):
                    // 1.0.0.150 line: AIR 1.70's SpellSelectCommand.onResult stores the answer as the selection's game without a test
                    // (championSelectionModel.currentGame = result as GameDTO), so anything but the GameDTO leaves it null until the next push.
                    return games.SelectSpells(account.Id, N(0), N(1));
                case ("gameService", "championSelectCompleted"):
                    games.LockIn(account.Id);
                    return null;
                // Draft Mode (batch 543): ChampionSelectionController and ChampionTradeController; the stock result handlers
                // (onGetBannableChampionsSuccess, onBanSucccess, onBanCompleteSuccess, onTradeSuccess) read only the ban list.
                case ("gameService", "getChampionsForBan"):
                    return games.ChampionsForBan(account.Id);
                case ("gameService", "banChampion"):
                    games.Ban(account.Id, N(0));
                    return null;
                case ("gameService", "banChampionCompleted"):
                    // Reconstruction: the client sends it right after each banChampion answer (onBanSucccess); the ban already
                    // ended the turn (PlatformGames.Ban), so this only acknowledges. It has no error handler.
                    return null;
                case ("gameService", "tradeChampion"):
                    // 1.0.0.150 line: AIR 1.70 names the other player by summoner internal name (ChampionTradeControllerNew.executeTrade
                    // passes traderSummonerInternalName); 1.52 sent the summoner id.
                    var trader = accounts.FindInternalName(S(0)) ?? throw AirFault.TradeRefused("That player is not in this game.");
                    games.Trade(account.Id, trader.SummonerId);
                    return null;
                case ("gameService", "selectBotChampion"):
                    var botToAdd = Fields(A(1));
                    RequireBotChampion(botToAdd, N(0));
                    // The client localizes the difficulty name itself; keep its text for the lobby row.
                    games.AddBot(account.Id, N(0), BotTeam(botToAdd), Integer(Field(botToAdd, "botSkillLevel")),
                        botToAdd.TryGetValue("botSkillLevelName", out var difficultyName) && difficultyName is string text &&
                            text.Length is > 0 and <= 32 && !text.Any(char.IsControl) ? text : null);
                    return null;
                case ("gameService", "removeBotChampion"):
                    var botToRemove = Fields(A(1));
                    RequireBotChampion(botToRemove, N(0));
                    games.RemoveBot(account.Id, N(0), BotTeam(botToRemove));
                    return null;
                case ("gameService", "quitGame"):
                    games.Quit(account.Id);
                    return null;
                case ("gameService", "banUserFromGame"):
                    games.Kick(account.Id, N(0), N(1));
                    return null;
                // Batch 848 (spectating S3): the lobby's spectator calls, the same on AIR 1.45 and 1.52 (GameServiceImpl.as).
                case ("gameService", "observeGame"):
                    return games.Observe(account, N(0), A(1) is null ? "" : S(1));
                case ("gameService", "switchPlayerToObserver"):
                    return games.SwitchToObserver(account.Id, N(0)); // Boolean, as switchTeams
                case ("gameService", "switchObserverToPlayer"):
                    return games.SwitchToPlayer(account.Id, N(0), N(1)); // Boolean, as switchTeams
                case ("gameService", "banObserverFromGame"):
                    games.BanObserver(account.Id, N(0), N(1));
                    return null;
                case ("gameService", "declineObserverReconnect"):
                    games.StopSpectating(account.Id);
                    return null;
                case ("gameService", "retrieveInProgressGameInfo"):
                    return games.Reconnect(account.Id);
                // Batch 854 (spectating S5): AIR 1.52's drop-in from the friends list (GameServiceImpl.spectateGameInProgress); AIR 1.45 has
                // no such call, and the 1.0.0.126 line answers it as before (AirLine.SpectatorDropIn).
                case ("gameService", "retrieveInProgressSpectatorGameInfo") when AirLine.SpectatorDropIn:
                    return games.DropIn(account, S(0));
                case ("gameService", "setClientReceivedGameMessage"):
                case ("gameService", "setClientReceivedMaestroMessage"):
                    // Fire-and-forget audit pings: every stock call site passes no error handler, so a refusal here
                    // would only raise an error window, so any game id is acknowledged. Only the champion grid's CHAMP_SELECT_CLIENT
                    // changes state: it is what spares a leaver whose grid never loaded from the dodge timer (batch 589).
                    if (S(1).Length > 64) throw new ArgumentException("Invalid acknowledgement.");
                    if (operation == "setClientReceivedGameMessage" && S(1) == "CHAMP_SELECT_CLIENT") games.AcknowledgeChampionSelect(account.Id, N(0));
                    return null;
                // Batch 844: Ranked Teams, only on a line whose client has the team service (AirLine.RankedTeamQueues); the 1.0.0.126 line
                // answers it as before.
                // 1.0.0.150 line: AIR 1.70's mastery book (PlatformMasteryBooks). getMasteryBook answers any summoner's book (the profile
                // shows others' pages); saving and selecting are the session's own.
                case ("masteryBookService", "getMasteryBook"):
                    var bookOwner = BySummoner(N(0));
                    // NOT RETAIL: the role presets, given once to each summoner at level 30, new and old accounts alike (RolePresets).
                    masteryBooks.GivePresets(bookOwner.SummonerId, AirDtos.KnownTalents(bookOwner.Loadout.Masteries), bookOwner.Loadout.SummonerLevel);
                    return PlatformMasteryBooks.Book(bookOwner.SummonerId,
                        masteryBooks.For(bookOwner.SummonerId, AirDtos.KnownTalents(bookOwner.Loadout.Masteries)));
                case ("masteryBookService", "saveMasteryBook"):
                    var book = Fields(A(0));
                    if (Integer(Field(book, "summonerId")) != account.SummonerId) throw new ArgumentException("This mastery book is not yours.");
                    var saved = masteryBooks.Save(account.SummonerId,
                        Items(Field(book, "bookPages")).Select(item => PlatformMasteryBooks.ReadPage(Fields(item), account.SummonerId)).ToArray());
                    games.SaveMasteries(account.Id, saved.Talents);
                    return PlatformMasteryBooks.Book(account.SummonerId, masteryBooks.For(account.SummonerId, null));
                case ("masteryBookService", "selectDefaultMasteryBookPage"):
                    var chosen = masteryBooks.Select(account.SummonerId, Integer(Field(Fields(A(0)), "pageId")),
                        AirDtos.KnownTalents(account.Loadout.Masteries));
                    games.SaveMasteries(account.Id, chosen.Talents);
                    return PlatformMasteryBooks.PageDto(account.SummonerId, chosen);
                // 1.0.0.150 line: AIR 1.70's profile icon list adds the icons this inventory names to the stock ones
                // (ChooseSummonerIconController.handleSummonerIconsObtained, BuddyImages.buildUserIconList). This platform sells no icon.
                case ("summonerIconService", "getSummonerIconInventory"):
                    return Object(AirProtocolNames.SummonerIconInventoryDTO, ("summonerIcons", List([])));
                case ("loginService", "isLoggedIn"):
                    return S(0) == account.Summoner || S(0) == AirGameDtos.InternalName(account);
                case ("summonerService", "saveSeenHelpFlag"):
                    games.SaveProfileIcon(account.Id, account.ProfileIconId, help: true);
                    return null;
                case ("summonerService", "saveSeenTutorialFlag"):
                    games.SaveProfileIcon(account.Id, account.ProfileIconId, tutorial: true);
                    return null;
                // Off by the system states (playerPreferencesSyncing false): the client keeps its own preferences. Answered so a stray call
                // raises no error window: nothing stored, nothing to load.
                case ("playerPreferencesService", "loadPreferencesByKey"):
                case ("playerPreferencesService", "savePreferences"):
                case ("playerPreferencesService", "setEnabled"):
                    return null;
                // NOT RETAIL: the end-of-game feedback question (SurveyDTO) is never asked here; an answer is dropped.
                case ("clientFacadeService", "processMicroFeedbackSurveyResponse"):
                    return null;
                // Honor (PlatformKudos): GIVE, TOTALS and POP_PENDING_KUDOS_COUNTS, one JSON string each (KudosServicePlatform).
                case ("clientFacadeService", "callKudos"):
                    return kudos.Call(account, S(0), KudosTeams);
                case ("summonerTeamService", _) when AirLine.RankedTeamQueues.Length > 0:
                    return TeamService(account, operation, args);
                default:
                    throw new ArgumentException($"{destination}.{operation} is not implemented in this testing platform.");
            }
        }
        catch (RemoteFault fault) { throw new ArgumentException(fault.Message, fault); }
    }

    /// <summary>
    /// Batch 844: summonerTeamService, the sixteen call sites of 1.52's TeamServiceImpl (all invokeServiceWithoutSession: the caller is the
    /// connection's login). The RT module reads a TeamDTO from createTeam, findTeamBy*, kickPlayer, joinTeam, declineInvite, leaveTeam and
    /// changeOwner (PlayerProxy, TeamProxy), a Player from createPlayer and findPlayer, a Boolean from doesNameExist and doesTagExist, and
    /// nothing from invitePlayer and disbandTeam. A find that matches nothing answers null (the client's own "team could not be found").
    /// leaveTeam has two arities: (teamId) and the captain's (newOwnerId, teamId) (TeamServiceImpl.ownerLeaveTeam). Refusals:
    /// PlatformAccounts.Teams. The notices to the other players (invite, kick, join, leave, decline, new captain) are the clients' own chat
    /// messages (RANKED_TEAM_UPDATE, RankedTeamXMLStanza), which the chat host relays as any direct message.
    /// </summary>
    private object? TeamService(PlatformAccount account, string operation, object?[] args)
    {
        object? A(int index) => index < args.Length ? args[index] : throw new ArgumentException("Missing RPC argument.");
        string Team(int index) => Text(Field(Fields(A(index)), "fullId")) is { Length: > 0 and <= 64 } id ? id : throw new ArgumentException("Invalid team id.");
        long Summoner(int index) => Integer(A(index));
        AsObject? Dto(PlatformTeam? team) => team is null ? null : AirTeamDtos.Team(accounts, team);
        switch (operation)
        {
            case "createPlayer": return AirTeamDtos.Player(accounts, account, own: true);
            case "findPlayer":
                var other = accounts.FindSummoner(Summoner(0)) ?? throw new AirFault(AirFault.GameException, "PLAYER_NOT_FOUND", "Player could not be found.");
                return AirTeamDtos.Player(accounts, other, own: other.Id == account.Id);
            case "doesNameExist": return accounts.FindTeamByName(Text(A(0))) is not null;
            case "doesTagExist": return accounts.FindTeamByTag(Text(A(0))) is not null;
            // 1.0.0.150 line: AIR 1.70 asks the reverse question (TeamServiceImpl.isNameValidAndAvailable, isTagValidAndAvailable).
            // Reconstruction: valid is what createTeam accepts; createTeam still refuses a bad name with its own message.
            case "isNameValidAndAvailable": return Text(A(0)).Trim().Length is > 0 and <= 24 && accounts.FindTeamByName(Text(A(0))) is null;
            case "isTagValidAndAvailable": return Text(A(0)).Trim().Length is > 0 and <= 6 && accounts.FindTeamByTag(Text(A(0))) is null;
            case "createTeam": return Dto(accounts.CreateTeam(account.Id, Text(A(0)), Text(A(1))));
            case "findTeamById": return Dto(accounts.FindTeam(Team(0)));
            case "findTeamByName": return Dto(accounts.FindTeamByName(Text(A(0))));
            case "findTeamByTag": return Dto(accounts.FindTeamByTag(Text(A(0))));
            case "invitePlayer": accounts.InviteToTeam(account.Id, Team(1), Summoner(0)); return null;
            case "kickPlayer": return Dto(accounts.KickFromTeam(account.Id, Team(1), Summoner(0)));
            case "joinTeam": return Dto(accounts.JoinTeam(account.Id, Team(0)));
            case "declineInvite": return Dto(accounts.DeclineTeam(account.Id, Team(0)));
            case "leaveTeam":
                return Dto(args.Length >= 2 ? accounts.LeaveTeam(account.Id, Team(1), Summoner(0)) : accounts.LeaveTeam(account.Id, Team(0)));
            case "changeOwner": return Dto(accounts.ChangeTeamOwner(account.Id, Team(1), Summoner(0)));
            case "disbandTeam": accounts.DisbandTeam(account.Id, Team(0)); return null;
            default: throw new ArgumentException($"summonerTeamService.{operation} is not implemented in this testing platform.");
        }
    }

    // BotParticipant.teamId is the String form of Team.TEAM_ID_BLUE (100) or TEAM_ID_PURPLE (200).
    private static Amberline.Core.Team BotTeam(IDictionary<string, object> bot) => Text(Field(bot, "teamId")) switch
    {
        "100" => Amberline.Core.Team.Order,
        "200" => Amberline.Core.Team.Chaos,
        _ => throw new ArgumentException("Invalid bot team.")
    };

    /// <summary>
    /// 1.0.0.150 line: AIR 1.70's PlayerLifetimeStats has a <c>playerStats</c> (PlayerStats: <c>promoGamesPlayed</c>,
    /// <c>promoGamesPlayedLastUpdated</c>), and SummonerProfileController.onRetrieveLifetimeStatsSuccess reads
    /// <c>playerStats.promoGamesPlayed</c> from any non-null answer (it builds an empty PlayerStats only when the whole answer is null).
    /// Without it the handler stopped on a null reference before <c>isSummonerStatsLoaded</c> ("Uncaught error: null" then
    /// TypeError #1009 in the owner's log of 19/12 each time the profile opened), and the summary kept its spinner.
    /// Reconstruction: the count is 0 and the date absent. The client shows it only under the loyalty promotion
    /// (<c>loyalty_promo_button_label</c>, platform switch <c>displayPromotionalGamesEnabled</c>), which this server does not set.
    /// </summary>
    internal static AsObject LifetimeStats170(AsObject lifetime)
    {
        lifetime["playerStats"] = Object(AirProtocolNames.PlayerStats, ("promoGamesPlayed", 0), ("promoGamesPlayedLastUpdated", null));
        return lifetime;
    }

    // The stock client sends the champion id and the BotParticipant it built for that champion.
    private static void RequireBotChampion(IDictionary<string, object> bot, int championId)
    {
        if (bot.TryGetValue("champion", out var champion) && champion is IDictionary<string, object> fields &&
            fields.TryGetValue("championId", out var id) && Integer(id) != championId)
            throw new ArgumentException("The bot does not match its champion.");
    }

    private object SaveRunes(PlatformAccount account, object? value)
    {
        var book = Fields(value);
        if (Integer(Field(book, "summonerId")) != account.SummonerId) throw new ArgumentException("This rune book is not yours.");
        // 1.0.0.150 line: AIR 1.70's SpellBookDTO and SpellBookPageDTO name these bookPages and current (1.52: spellBookPages, isCurrent).
        var pages = Items(Field(book, "bookPages")).Select(item =>
        {
            var page = Fields(item);
            if (Integer(Field(page, "summonerId")) != account.SummonerId)
                throw new ArgumentException("This rune page is not yours.");
            if (Field(page, "current") is not bool isCurrent)
                throw new ArgumentException("Invalid current rune page flag.");
            var slots = new Dictionary<int, int>();
            foreach (var slotItem in Items(Field(page, "slotEntries")))
            {
                var entry = Fields(slotItem);
                var slot = Integer(Field(entry, "runeSlotId"));
                if (slot is < 1 or > 30 || !slots.TryAdd(slot, Integer(Field(entry, "runeId"))))
                    throw new ArgumentException("Invalid or duplicate rune slot.");
            }
            return new PlatformRunePage(Integer(Field(page, "pageId")), Text(Field(page, "name")),
                isCurrent, slots, DateTime.UnixEpoch);
        }).ToArray();
        games.SaveRunePages(account.Id, account.SummonerId, pages);
        return AirDtos.SpellBook(accounts.Get(account.Id));
    }

    // The custom games the browser lists (PlatformGames.List, the PracticeGameSearchResult rows), by exact name.
    private int? FindOpenByName(string name) => Items(games.List()).Select(Fields)
        .Where(row => row.TryGetValue("name", out var n) && n as string == name).Select(row => (int?)Integer(row["id"])).FirstOrDefault();

    private sealed record PracticeGameConfig(string Name, string Password, int MapId, int Capacity, int ConfigId, string Mode, string Spectators);

    // 1.0.0.150 line: AIR 1.70's PracticeGameConfig (CreatePracticeGameController builds it; GameServiceImpl.createGame sends it alone).
    private static PracticeGameConfig PracticeConfig(object? value)
    {
        var config = Fields(value);
        string Optional(string key) => config.TryGetValue(key, out var text) && text is string s ? s : "";
        return new PracticeGameConfig(Text(Field(config, "gameName")), Optional("gamePassword"),
            Integer(Field(Fields(Field(config, "gameMap")), "mapId")), Integer(Field(config, "maxNumPlayers")),
            Integer(Field(config, "gameTypeConfig")), Text(Field(config, "gameMode")), Optional("allowSpectators") is { Length: > 0 } spectators ? spectators : "NONE");
    }

    public static IDictionary<string, object> Fields(object? value) => value as IDictionary<string, object>
        ?? throw new ArgumentException("Expected an AMF object.");
    public static object? Field(IDictionary<string, object> value, string key) => value.TryGetValue(key, out var result)
        ? result : throw new ArgumentException($"Missing field {key}.");
    public static string Text(object? value) => value as string ?? throw new ArgumentException("Expected a string.");
    public static int Integer(object? value)
    {
        if (value is not (int or uint or long or ulong or double or float)) throw new ArgumentException("Expected an integer.");
        var number = Convert.ToDouble(value, CultureInfo.InvariantCulture);
        if (!double.IsFinite(number) || number != Math.Truncate(number) || number < int.MinValue || number > int.MaxValue)
            throw new ArgumentException("Integer outside the supported range.");
        return (int)number;
    }
    private static int ParseId(string text) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var id)
        ? id : throw new ArgumentException("Invalid mastery ID.");
    public static object?[] Items(object? value) => value is IList list && list.Count <= 512
        ? list.Cast<object?>().ToArray() : throw new ArgumentException("Expected a bounded AMF collection.");
}
