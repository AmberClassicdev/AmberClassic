using System.Text.Json;
using Amberline.Data;
using Amberline.Host;
using Amberline.Platform;
using Amberline.Server;
using RtmpSharp.IO;
using RtmpSharp.IO.AMF3;

namespace Amberline.Tests.Air;

/// <summary>
/// 1.0.0.150 line: the platform's wire shapes for AIR 1.70.12_10_25_23_35 (lol_air_client 0.0.0.220). The reference is
/// <c>150/tools/air/air170-classes.json</c>, read from the 1.70 bundle (lib/*.dat, mod/*/*.dat) by <c>150/tools/air/dto.py</c>: every class
/// alias the client registers (registerClassAlias), with the fields AMF can set on it (public vars and get/set pairs, the superclasses'
/// included) and the getter-only ones.
/// </summary>
public static class Air170WireChecks
{
    private sealed record ClientClass(string Class, bool Externalizable, Dictionary<string, string> Fields, string[] ReadOnly);

    private static readonly Lazy<Dictionary<string, ClientClass>> Classes = new(() =>
    {
        using var document = JsonDocument.Parse(File.ReadAllText(WorkspaceFiles.Find(Path.Combine("tools", "air", "air170-classes.json"))));
        return document.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => new ClientClass(
            p.Value.GetProperty("class").GetString()!, p.Value.GetProperty("externalizable").GetBoolean(),
            p.Value.GetProperty("fields").EnumerateObject().ToDictionary(f => f.Name, f => f.Value.GetString()!),
            p.Value.GetProperty("readOnly").EnumerateArray().Select(x => x.GetString()!).ToArray()));
    });

    /// <summary>Every typed object under <paramref name="value"/> names a class 1.70 registers, and sets only fields that class can take.</summary>
    internal static void RequireClientShapes(object? value, string path)
    {
        switch (value)
        {
            case AsObject typed when typed.IsTyped:
                TestAssert.True(Classes.Value.TryGetValue(typed.TypeName, out var known), $"{path}: AIR 1.70 registers no alias {typed.TypeName}");
                if (!known!.Externalizable)
                    foreach (var (name, field) in typed)
                    {
                        TestAssert.True(known.Fields.ContainsKey(name),
                            $"{path}.{name}: {typed.TypeName} has no settable field {name} in AIR 1.70" + (known.ReadOnly.Contains(name) ? " (getter only)" : ""));
                        RequireClientShapes(field, path + "." + name);
                    }
                break;
            case AsObject untyped:
                foreach (var (name, field) in untyped) RequireClientShapes(field, path + "." + name);
                break;
            case System.Collections.IEnumerable items and not string:
                var index = 0;
                foreach (var item in items) RequireClientShapes(item, $"{path}[{index++}]");
                break;
        }
    }

    private static PlatformAccount Account() => new(1, 1_000_001, "air170", "Air One", "", "",
        new MatchPlayer("Air One", "Annie", Amberline.Core.Team.Order));

    [Check("server.air170-login-shapes")]
    public static void LoginPacketMatches170()
    {
        var account = Account();
        TestAssert.Equal("1.70.12_10_25_23_35", AirLine.ClientVersion);
        var login = AirDtos.LoginData(account);
        RequireClientShapes(login, "LoginDataPacket");
        TestAssert.True(login.ContainsKey("languages") && !login.ContainsKey("langauges"), "1.70 fixed the typo");
        RequireClientShapes(AirDtos.AllSummonerData(account), "AllSummonerData");
        RequireClientShapes(AirDtos.PublicSummonerData(account), "AllPublicSummonerDataDTO");
        RequireClientShapes(AirDtos.SpellBook(account), "SpellBookDTO");
        RequireClientShapes(AirDtos.Talents(account), "SummonerTalentsAndPoints");
        RequireClientShapes(AirGameDtos.ObserverCredentials(7, "0123456789abcdef"), "PlayerCredentialsDto");
        TestAssert.True(AirGameDtos.ObserverCredentials(7, "0123456789abcdef")["serverIp"] is null,
            "1.70 starts a direct-connect spectator for any non-null serverIp (SpectatorController.startSpectating)");
        RequireClientShapes(PlatformMasteryBooks.Book(account.SummonerId,
            new PlatformMasteryBooks().For(account.SummonerId, new Dictionary<int, int> { [4111] = 1 })), "MasteryBookDTO");
    }

    /// <summary>
    /// 1.70's ClientSystemStatesNotification and BroadcastNotification read <c>readInt()</c> then <c>readUTFBytes(length)</c> (their
    /// readExternal, lib/ClientLibDomain), and assignProps reads these keys and no others.
    /// </summary>
    [Check("server.air170-system-states-int-length-json")]
    public static void SystemStatesAreIntLengthJson()
    {
        var login = Decode(AirDtos.LoginData(Account()));
        using var json = JsonDocument.Parse(((Body170)((AsObject)login)["clientSystemStates"]).Text);
        string[] declared = ["advancedTutorialEnabled", "archivedStatsEnabled", "buddyNotesEnabled", "championTradeThroughLCDS",
            "clientHeartBeatRateSeconds", "displayPromoGamesPlayedEnabled", "enabledQueueIdsList", "freeToPlayChampionIdList",
            "gameMapEnabledDTOList", "inactiveAramSpellIdList", "inactiveChampionIdList", "inactiveClassicSpellIdList", "inactiveOdinSpellIdList",
            "inactiveSpellIdList", "inactiveTutorialSpellIdList", "kudosEnabled", "localeSpecificChatRoomsEnabled", "masteryPageOnServer",
            "maxMasteryPagesOnServer", "minNumPlayersForPracticeGame", "modularGameModeEnabled", "observableCustomGameModes",
            "observableGameModes", "observerModeEnabled", "playerPreferencesSyncing", "practiceGameEnabled", "practiceGameTypeConfigIdList",
            "queueThrottleDTO", "replayServiceAddress", "riotDataServiceDataSendProbability", "runeUniquePerSpellBook", "socialIntegrationEnabled",
            "spectatorSlotLimit", "storeCustomerEnabled", "teamServiceEnabled", "tournamentSendStatsEnabled", "tribunalEnabled",
            "unobtainableChampionSkinIDList"];
        TestAssert.Equal(string.Join(",", declared.Order(StringComparer.Ordinal)),
            string.Join(",", json.RootElement.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal)), "the keys 1.70's assignProps reads");
        TestAssert.False(json.RootElement.GetProperty("playerPreferencesSyncing").GetBoolean());
        TestAssert.True(json.RootElement.GetProperty("masteryPageOnServer").GetBoolean());
        using var broadcast = JsonDocument.Parse(((Body170)Decode(AirDtos.BroadcastNotification("Hello"))).Text);
        TestAssert.Equal("Hello", broadcast.RootElement.GetProperty("broadcastMessages")[0].GetProperty("content").GetString());
    }

    [Check("server.air170-practice-config-mastery-book-rune-book")]
    public static void PracticeConfigMasteryBookAndRuneBook() => PracticeConfigAsync().GetAwaiter().GetResult();

    private static async Task PracticeConfigAsync()
    {
        var root = Path.Combine(Path.GetTempPath(), "league-air170-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var accounts = new PlatformAccounts(Path.Combine(root, "accounts"));
            var account = accounts.RegisterPublic("air170", "testing-password", "Air Seventy");
            var sessions = new PlatformSessions(accounts);
            var session = sessions.Login("c", account.Username, sessions.IssueTicket(account), AirLine.ClientVersion);
            TestAssert.True(sessions.AuthenticateChannel("c", account.Username, session.Token));
            // An empty stand-in: the settings need an existing file, and creating a practice game starts no server.
            Directory.CreateDirectory(root);
            File.WriteAllBytes(Path.Combine(root, "none.exe"), []);
            await using var manager = new GameManager(new HostSettings(GameData.Default.Paths.Root, Path.Combine(root, "none.exe"),
                FirstGamePort: PlatformLine.FirstGamePort, MaxGames: 1, BindAddress: "127.0.0.1"), Path.Combine(root, "games"));
            var games = new PlatformGames(accounts, manager, "127.0.0.1");
            var books = new PlatformMasteryBooks(Path.Combine(root, "accounts"));
            var rpc = new PlatformServices(accounts, sessions, games, masteryBooks: books);

            // createPracticeGame takes one PracticeGameConfig in 1.70 (GameServiceImpl.createGame).
            var config = new AsObject(AirProtocolNames.PracticeGameConfig)
            {
                ["gameName"] = "Seventy", ["gamePassword"] = "", ["gameMap"] = AirDtos.Maps()[0], ["maxNumPlayers"] = 10,
                ["gameTypeConfig"] = AirGameDtos.BlindPickConfigId, ["gameMode"] = "CLASSIC", ["allowSpectators"] = "ALL",
            };
            var lobby = (AsObject)rpc.Route("c", "gameService", "createPracticeGame", [config])!;
            RequireClientShapes(lobby, "GameDTO");
            // The owner starts champion selection with the lock the answer carried (TeamSelectionController.beginChampionSelection).
            var started = rpc.Route("c", "gameService", "startChampionSelection", [lobby["id"], lobby["optimisticLock"]]);
            RequireClientShapes(started, "StartChampSelectDTO");
            // selectChampion: SummonController.onSummonChampionSuccess shows "already taken" after a GameDTO result, so the answer is
            // null and the pick comes by the GameDTO push (its CURRENT_GAME_CHANGED listener).
            var pushed = new List<object>();
            games.Push = (_, body) => pushed.Add(body);
            TestAssert.Equal(null, rpc.Route("c", "gameService", "selectChampion", [1]), "selectChampion answers null on 1.70");
            var pick = pushed.OfType<AsObject>().Last(dto => dto.TypeName == AirProtocolNames.GameDTO);
            TestAssert.Equal(1, ((System.Collections.IList)pick["playerChampionSelections"]).Cast<AsObject>()
                .Single(row => (string)row["summonerInternalName"] == AirGameDtos.InternalName(accounts.Get(account.Id)))["championId"]);
            TestAssert.Equal("Seventy", lobby["name"]);
            TestAssert.True(lobby["spectatorsAllowed"] is "ALL" or "NONE", "1.70's GameDTO.spectatorsAllowed is a String");

            // The mastery book: a saved book comes back, its current page becomes the match masteries.
            var me = accounts.Get(account.Id);
            var page = PlatformMasteryBooks.PageDto(me.SummonerId, new PlatformMasteryBooks.Page(2, "Attack", true, new() { [4111] = 1 }, DateTime.UnixEpoch));
            var other = PlatformMasteryBooks.PageDto(me.SummonerId, new PlatformMasteryBooks.Page(1, "Defense", false, new(), DateTime.UnixEpoch));
            var book = PlatformMasteryBooks.Book(me.SummonerId, []);
            book["bookPages"] = AirWire.List([other, page]);
            rpc.Route("c", "masteryBookService", "saveMasteryBook", [Decode(book)]);
            var read = (AsObject)rpc.Route("c", "masteryBookService", "getMasteryBook", [(double)me.SummonerId])!;
            RequireClientShapes(read, "MasteryBookDTO");
            var pages = ((System.Collections.IList)read["bookPages"]).Cast<AsObject>().ToArray();
            // The role presets come after the summoner's own pages (MasteryRolePresets).
            TestAssert.Equal("Defense,Attack,Preset Top,Preset Jungle,Preset Mid,Preset ADC,Preset Support", string.Join(",", pages.Select(p => p["name"])));
            TestAssert.True(pages[1]["current"] is true);
            TestAssert.Equal(1, accounts.Get(account.Id).Loadout.Masteries![4111], "the current page is the match's masteries");
            TestAssert.Equal(7, new PlatformMasteryBooks(Path.Combine(root, "accounts")).For(me.SummonerId, null).Length, "kept on disk");

            // The rune book: bookPages and current (1.52: spellBookPages, isCurrent).
            var runes = AirDtos.SpellBook(accounts.Get(account.Id));
            var saved = (AsObject)rpc.Route("c", "spellBookService", "saveSpellBook", [Decode(runes)])!;
            RequireClientShapes(saved, "SpellBookDTO");
        }
        finally { try { Directory.Delete(root, recursive: true); } catch (IOException) { } }
    }

    /// <summary>
    /// NOT RETAIL (owner's request, 20 December 2026): the role presets. Each is a legal 30-point page of this patch's tree; a level-30 summoner
    /// gets them once through getMasteryBook, after the pages they had, with the current page kept; a level-1 summoner gets none until level 30;
    /// a preset the player deleted does not come back, also after a restart.
    /// </summary>
    [Check("server.air170-mastery-role-presets")]
    public static void MasteryRolePresets() => MasteryRolePresetsAsync().GetAwaiter().GetResult();

    private static async Task MasteryRolePresetsAsync()
    {
        var catalog = new MasteryCatalog(GameData.Default.Paths);
        foreach (var (name, points) in PlatformMasteryBooks.RolePresets)
        {
            var page = Amberline.Core.MasteryPage.Create(catalog, points.ToDictionary(p => p.Talent, p => p.Rank), 30);
            TestAssert.Equal(30, page.TotalPoints, $"{name} spends 30 points");
        }
        TestAssert.Equal("Preset Top,Preset Jungle,Preset Mid,Preset ADC,Preset Support",
            string.Join(",", PlatformMasteryBooks.RolePresets.Select(p => p.Name)));

        var root = Path.Combine(Path.GetTempPath(), "league-air170-presets-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var accounts = new PlatformAccounts(Path.Combine(root, "accounts"));
            var account = accounts.RegisterPublic("presets", "testing-password", "Preset Summoner");
            var fresh = accounts.RegisterPublic("freshone", "testing-password", "Fresh Summoner", maxed: false);
            var sessions = new PlatformSessions(accounts);
            var session = sessions.Login("c", account.Username, sessions.IssueTicket(account), AirLine.ClientVersion);
            TestAssert.True(sessions.AuthenticateChannel("c", account.Username, session.Token));
            var books = new PlatformMasteryBooks(Path.Combine(root, "accounts"));
            // An older account: one page of its own, current.
            books.Save(account.SummonerId, [new PlatformMasteryBooks.Page(1, "Mine", true, new() { [212] = 3 }, DateTime.UnixEpoch)]);
            File.WriteAllBytes(Path.Combine(root, "none.exe"), []);
            await using var manager = new GameManager(new HostSettings(GameData.Default.Paths.Root, Path.Combine(root, "none.exe"),
                FirstGamePort: PlatformLine.FirstGamePort, MaxGames: 1, BindAddress: "127.0.0.1"), Path.Combine(root, "games"));
            var rpc = new PlatformServices(accounts, sessions, new PlatformGames(accounts, manager, "127.0.0.1"), masteryBooks: books);

            var read = (AsObject)rpc.Route("c", "masteryBookService", "getMasteryBook", [(double)account.SummonerId])!;
            RequireClientShapes(read, "MasteryBookDTO");
            var pages = ((System.Collections.IList)read["bookPages"]).Cast<AsObject>().ToArray();
            TestAssert.Equal("Mine,Preset Top,Preset Jungle,Preset Mid,Preset ADC,Preset Support", string.Join(",", pages.Select(p => p["name"])));
            TestAssert.True(pages[0]["current"] is true && pages.Skip(1).All(p => p["current"] is false), "the player's current page stays current");
            TestAssert.Equal(0, books.GivePresets(account.SummonerId, null, 30), "given once");

            // The player deletes the Top preset: it does not come back, also with the books read again from disk.
            var kept = books.For(account.SummonerId, null).Where(p => p.Name != "Preset Top").ToArray();
            books.Save(account.SummonerId, kept);
            var again = new PlatformMasteryBooks(Path.Combine(root, "accounts"));
            TestAssert.Equal(0, again.GivePresets(account.SummonerId, null, 30), "still given after a restart");
            TestAssert.Equal(5, again.For(account.SummonerId, null).Length, "the deleted preset stays deleted");

            // A level-1 summoner gets none (a 30-point page would be refused at launch), then all five at level 30.
            TestAssert.Equal(0, books.GivePresets(fresh.SummonerId, null, 1));
            TestAssert.Equal(1, books.For(fresh.SummonerId, null).Length);
            TestAssert.Equal(5, books.GivePresets(fresh.SummonerId, null, 30));
            TestAssert.Equal("Mastery Page 1", books.For(fresh.SummonerId, null).Single(p => p.Current).Name);
        }
        finally { try { Directory.Delete(root, recursive: true); } catch (IOException) { } }
    }

    /// <summary>
    /// Honor (PlatformKudos): the JSON commands of KudosServicePlatform and the shapes the client reads (totals and pending counts by kind,
    /// index 0 unused; LcdsResponseString.value), one honor per pair and game, the kinds each side offers, pending counts popped once.
    /// </summary>
    /// <summary>
    /// The end of game for AIR 1.70 on each of its maps (1, 7 the Proving Grounds' ARAM played on LEVELS/Map3, 8, 10): EndOfGameStats, its
    /// rows and stats, and the match history row, send only fields 1.70 declares; the rows carry the damage dealt to champions that 1.70's
    /// EndOfGameStatsController.filterStats shows; an ARAM game's history row names AIR's map 7 (GameMap.PROVING_GROUNDS_ARAM_ID), not 3.
    /// </summary>
    [Check("server.air170-end-of-game-shapes")]
    public static void EndOfGameMatches170()
    {
        var alice = new PlatformAccount(1, 1_000_001, "alice170", "Alice", "", "", new MatchPlayer("Alice", "Annie", Amberline.Core.Team.Order));
        var bob = new PlatformAccount(2, 1_000_002, "bob170", "Bob", "", "", new MatchPlayer("Bob", "Ashe", Amberline.Core.Team.Chaos));
        var members = new[] { new PlatformGames.Member(alice, Amberline.Core.Team.Order), new PlatformGames.Member(bob, Amberline.Core.Team.Chaos) };
        var stats = new Amberline.Core.HeroMatchStatistics().Snapshot(0) with
        {
            TotalDamageDealtToChampions = 812.4, PhysicalDamageDealtToChampions = 300.5, MagicDamageDealtToChampions = 511.9,
        };
        Amberline.Network.Sessions.PlayerMatchResult Row(PlatformAccount account, string champion, string team) => new(
            (ulong)account.SummonerId, (uint)account.Id, account.Summoner, champion, team, 0, true, 3, 1, 0, 0, 0, 0, 0, 0, 0, 5, 0, 0, 0, 0,
            stats, ["SummonerFlash", "SummonerHeal"], [1, 1, 1, 0], []);
        foreach (var (platformMap, gameMap, mode) in new[] { (1, 1, "CLASSIC"), (7, 3, "ARAM"), (8, 8, "ODIN"), (10, 10, "CLASSIC") })
        {
            var result = new Amberline.Network.Sessions.MatchResult(8, "Version 1.0.0.150", gameMap, mode, "Order", 600,
                [Row(alice, "Annie", "Order"), Row(bob, "Ashe", "Chaos")], false);
            var lobby = new PlatformGames.Lobby(9, "End of game", "", alice.Id, 2) { MapId = platformMap, Members = [.. members], Result = result };
            var dto = AirGameDtos.Results(lobby, members[0]);
            RequireClientShapes(dto, $"EndOfGameStats(map {platformMap})");
            // The report dialog and the Honor buttons take the game id from reportGameId (EndOfGameTeamMemberRenderer.getGameId).
            TestAssert.Equal(Convert.ToDouble(dto["gameId"]), Convert.ToDouble(dto["reportGameId"]), "reportGameId is the game id");
            var row = ((ArrayCollection)((AsObject)((ArrayCollection)dto["teamPlayerParticipantStats"])[0])["statistics"]).Cast<AsObject>()
                .ToDictionary(stat => (string)stat["statTypeName"], stat => (double)stat["value"]);
            TestAssert.Equal(812d, row["TOTAL_DAMAGE_DEALT_TO_CHAMPIONS"], $"map {platformMap}");
            TestAssert.Equal(301d, row["PHYSICAL_DAMAGE_DEALT_TO_CHAMPIONS"]);
            TestAssert.Equal(512d, row["MAGIC_DAMAGE_DEALT_TO_CHAMPIONS"]);
            var receipt = new PlatformResult(9, Guid.NewGuid(), [alice.Id, bob.Id], JsonSerializer.SerializeToElement(result), DateTimeOffset.UtcNow);
            var history = AirGameDtos.RecentGames(alice, [receipt]);
            RequireClientShapes(history, $"RecentGames(map {platformMap})");
            TestAssert.Equal((double)platformMap, ((AsObject)((ArrayCollection)history["gameStatistics"])[0])["gameMapId"],
                $"history names AIR's map {platformMap}");
        }
    }

    [Check("server.air170-honor-commands")]
    public static void HonorCommands()
    {
        var kudos = new PlatformKudos();
        var giver = Account();
        var roster = new Dictionary<long, string> { [giver.SummonerId] = "Order", [2_000_002] = "Order", [3_000_003] = "Chaos" };
        IReadOnlyDictionary<long, string>? Teams(long game) => game == 7 ? roster : null;
        string Call(string json) => (string)kudos.Call(giver, json, Teams)["value"]!;
        string Give(long receiver, int kind, long game = 7) => Call(
            $"{{\"giverId\":{giver.SummonerId},\"receiverId\":{receiver},\"gameId\":{game},\"kudosType\":{kind},\"commandName\":\"GIVE\"}}");
        var answer = kudos.Call(giver, "{\"commandName\":\"TOTALS\",\"summonerId\":2000002}", Teams);
        TestAssert.Equal(AirProtocolNames.LcdsResponseString, answer.TypeName);
        RequireClientShapes(answer, "LcdsResponseString");
        TestAssert.Equal("{\"totals\":[0,0,0,0,0]}", (string)answer["value"]!);
        TestAssert.Equal("{\"returnCode\":\"SUCCESS\"}", Give(2_000_002, PlatformKudos.Helpful));
        TestAssert.Throws<ArgumentException>(() => Give(2_000_002, PlatformKudos.Friendly), "one honor per player and game");
        TestAssert.Throws<ArgumentException>(() => Give(3_000_003, PlatformKudos.Teamwork), "an opponent gets Honorable Opponent only");
        TestAssert.Throws<ArgumentException>(() => Give(giver.SummonerId, PlatformKudos.Friendly), "not oneself");
        TestAssert.Throws<ArgumentException>(() => Give(3_000_003, PlatformKudos.Honorable, game: 8), "only a game both played");
        Give(3_000_003, PlatformKudos.Honorable);
        TestAssert.Equal("{\"totals\":[0,0,1,0,0]}", Call("{\"commandName\":\"TOTALS\",\"summonerId\":2000002}"));
        TestAssert.Equal("0,0,0,0,1", string.Join(",", kudos.Totals(3_000_003)));
        var pending = kudos.PendingForLogin(3_000_003)!;
        RequireClientShapes(pending, "PendingKudosDTO");
        TestAssert.Equal("0,0,0,0,1", string.Join(",", ((System.Collections.IEnumerable)pending["pendingCounts"]!).Cast<object>()));
        TestAssert.True(kudos.PendingForLogin(3_000_003) is null, "shown once");
        TestAssert.Equal("0,0,1,0,0", string.Join(",", kudos.PopPending(2_000_002)!));
        TestAssert.Equal("{\"pendingCounts\":[0,0,0,0,0]}", Call("{\"commandName\":\"POP_PENDING_KUDOS_COUNTS\"}"));
    }

    /// <summary>
    /// The Honor crests the host gives by summoner name (PlatformKudos.BadgesFile): worn in the GameDTO's participants (GameParticipant.badges,
    /// bit 3 honorable opponent), congratulated for once at login, read again when the file changes, kept when it cannot be read; the launched
    /// game's roster takes them to the match server for the loading screen.
    /// </summary>
    [Check("server.air170-honor-crests")]
    public static void HonorCrests() => HonorCrestsAsync().GetAwaiter().GetResult();

    private static async Task HonorCrestsAsync()
    {
        var root = AirBootstrapChecks.TemporaryDirectory("league-air170-crests");
        try
        {
            var home = Path.Combine(root, "accounts");
            using var accounts = new PlatformAccounts(home);
            var worn = accounts.RegisterPublic("crested", "testing-password", "Crest Bearer");
            var plain = accounts.RegisterPublic("plainone", "testing-password", "Plain One");
            var sessions = new PlatformSessions(accounts);
            foreach (var (connection, account) in new[] { ("a", worn), ("b", plain) })
                TestAssert.True(sessions.AuthenticateChannel(connection, account.Username,
                    sessions.Login(connection, account.Username, sessions.IssueTicket(account), AirLine.ClientVersion).Token));
            File.WriteAllBytes(Path.Combine(root, "none.exe"), []);
            await using var manager = new GameManager(new HostSettings(GameData.Default.Paths.Root, Path.Combine(root, "none.exe"),
                FirstGamePort: PlatformLine.FirstGamePort, MaxGames: 1, BindAddress: "127.0.0.1"), Path.Combine(root, "games"));
            var kudos = new PlatformKudos(home);
            var clock = new HostActivityChecks.Clock();
            var games = new PlatformGames(accounts, manager, "127.0.0.1", clock) { HonorBadges = kudos.Badges };
            var rpc = new PlatformServices(accounts, sessions, games, kudos: kudos);
            var file = Path.Combine(home, PlatformKudos.BadgesFile);
            var date = DateTime.UtcNow;
            void Write(string text) { File.WriteAllText(file, text); File.SetLastWriteTimeUtc(file, date = date.AddSeconds(5)); }
            int Pending(string connection) =>
                Convert.ToInt32(((AsObject)rpc.Route(connection, "clientFacadeService", "getLoginDataPacketForUser", [])!)["pendingBadges"]);

            TestAssert.Equal(0, Pending("a"), "no file, no crest");
            Write("{\"crest bearer\": [\"HonorableOpponent\"]}");
            TestAssert.Equal(8, Pending("a"), "congratulated at the next login, without a restart");
            TestAssert.Equal(0, Pending("a"), "once");
            TestAssert.Equal(0, new PlatformKudos(home).PendingBadges(worn), "once, also after a restart");
            TestAssert.Equal(0, Pending("b"), "nobody else");

            // The server executable is an empty file, so no match starts; the roster it would read is written before the process.
            HostActivityChecks.Solo(games, clock, worn, "launched");
            var written = Directory.GetFiles(Path.Combine(root, "games"), "roster.json", SearchOption.AllDirectories).Single();
            TestAssert.Equal(8, MatchRoster.Read(written).Single().HonorBadges, "the match server's roster");
            TestAssert.False(File.ReadAllText(written).Replace("\"HonorBadges\": 8", "").Contains("HonorBadges"), "once");
            TestAssert.False(JsonSerializer.Serialize(plain.Loadout, MatchRoster.JsonOptions).Contains("HonorBadges"),
                "a seat without a crest is written as before");

            games.Create(worn, "crests", "", 1, 2, AirGameDtos.BlindPickConfigId, "CLASSIC", "NONE");
            var lobby = (AsObject)games.Current(worn.Id)!;
            RequireClientShapes(lobby, "GameDTO");
            var seat = (AsObject)((ArrayCollection)lobby["teamOne"])[0];
            TestAssert.Equal(8, (int)seat["badges"], "worn in the game");

            Write("not json");
            TestAssert.Equal(8, kudos.Badges(worn), "an unreadable file changes nothing");
            Write("{\"Crest Bearer\": [\"NoSuchCrest\"]}");
            TestAssert.Equal(8, kudos.Badges(worn), "nor does an unknown crest");
            File.Delete(file);
            TestAssert.Equal(0, kudos.Badges(worn), "taken back with the file");
        }
        finally { try { Directory.Delete(root, recursive: true); } catch (IOException) { } }
    }

    /// <summary>
    /// AIR 1.70's Ranked Teams statistics: getTeamAggregatedStats lists, per queue the team played, each of its players' aggregated stats over
    /// the team's games only; getTeamEndOfGameStats shows one of those games from the team's side; both send only fields 1.70 declares.
    /// </summary>
    [Check("server.air170-ranked-team-statistics")]
    public static void RankedTeamStatistics() => RankedTeamStatisticsAsync().GetAwaiter().GetResult();

    private static async Task RankedTeamStatisticsAsync()
    {
        var root = AirBootstrapChecks.TemporaryDirectory("league-air170-team-stats");
        try
        {
            await using var rig = new Air132RankedTeamChecks.TeamRig(root);
            var players = Enumerable.Range(1, 5).Select(i => rig.SignIn("teamstat" + i)).ToArray();
            var rivals = Enumerable.Range(1, 5).Select(i => rig.SignIn("teamrival" + i)).ToArray();
            var outsider = rig.SignIn("teamstatx");
            var id = rig.MakeTeam(players, "Stat Makers", "STAT");
            var rivalId = rig.MakeTeam(rivals, "Rival Makers", "RIVAL");
            var teamId = Air132RankedTeamChecks.TeamId(id);
            object? Stats(string operation, params object?[] args) => rig.Rpc.Route(outsider.Username, "playerStatsService", operation, args);
            TestAssert.Equal(0, ((ArrayCollection)Stats("getTeamAggregatedStats", teamId)!).Count, "no games, no queue rows");

            // A Ranked Team 5v5 game handed to the match server (the platform's own handoff, naming both teams) and its result.
            var everyone = players.Concat(rivals).ToArray();
            var champions = AirGameDtos.ChampionNames.OrderBy(pair => pair.Key).Select(pair => pair.Value).Take(5).ToArray();
            var seats = everyone.Select((account, i) => account.Loadout with
            {
                Champion = champions[i % 5],
                PlayerId = (int)account.SummonerId, Team = i < 5 ? Amberline.Core.Team.Order : Amberline.Core.Team.Chaos,
            }).ToArray();
            var gameId = rig.Accounts.AllocateGameId();
            var handoff = new PlatformPendingMatch(gameId, Guid.NewGuid(), PlatformGames.RankedTeam5x5QueueId, everyone.Select(p => p.Id).ToArray(),
                seats, new Dictionary<string, PlatformTeamSide>
                {
                    ["Order"] = new(id, "Stat Makers", "STAT"), ["Chaos"] = new(rivalId, "Rival Makers", "RIVAL"),
                });
            rig.Accounts.PrepareMatch(handoff);
            var rows = everyone.Select((account, i) => AirQueueChecks.Player(account) with
            {
                Name = seats[i].Name, Team = seats[i].Team.ToString(), Champion = seats[i].Champion, SkinId = seats[i].SkinId, Kills = 2,
                SummonerSpells = [seats[i].SummonerSpell1, seats[i].SummonerSpell2],
            }).ToArray();
            var result = new Amberline.Network.Sessions.MatchResult(8, "Version 1.0.0.150", 1, "CLASSIC", "Order", 1800, rows, false);
            TestAssert.True(rig.Accounts.RecordResult(new(gameId, handoff.HostGameId, handoff.Accounts,
                JsonSerializer.SerializeToElement(result, MatchRoster.JsonOptions), DateTimeOffset.UtcNow, handoff.QueueId)));

            var aggregated = (ArrayCollection)Stats("getTeamAggregatedStats", teamId)!;
            RequireClientShapes(aggregated, "getTeamAggregatedStats");
            TestAssert.Equal(1, aggregated.Count, "one row: the one queue played");
            var queue = (AsObject)aggregated[0];
            TestAssert.Equal("RANKED_TEAM_5x5", queue["queueType"]);
            var list = (ArrayCollection)queue["playerAggregatedStatsList"];
            TestAssert.Equal(string.Join(",", players.Select(p => (double)p.SummonerId)),
                string.Join(",", list.Cast<AsObject>().Select(row => (double)row["playerId"])), "every player of the team side");

            var details = (AsObject)Stats("getTeamEndOfGameStats", teamId, (double)gameId)!;
            RequireClientShapes(details, "getTeamEndOfGameStats");
            TestAssert.Equal("STAT", ((AsObject)details["myTeamInfo"])["tag"]);
            TestAssert.True((int)details["eloChange"] > 0, "the winners' team rating went up");
            TestAssert.Equal(5, ((ArrayCollection)details["teamPlayerParticipantStats"]).Count);
            TestAssert.True(Stats("getTeamEndOfGameStats", teamId, (double)gameId + 1) is null, "a game the team did not play");
            TestAssert.Throws<ArgumentException>(() => Stats("getTeamAggregatedStats", Air132RankedTeamChecks.TeamId("nope")), "unknown team");
        }
        finally { AirQueueChecks.DeleteDirectory(root); }
    }

    /// <summary>
    /// AIR 1.70's parent frame forwards every balance and purchase push to the store page's <c>childSandboxBridge.updateCdpBalance</c>
    /// and <c>markCdpPurchase</c>: the page defines both. With AIR_CLIENT_ROOT set, the stock parentFrame.html is read to confirm it still
    /// makes those two calls.
    /// </summary>
    [Check("server.air170-store-page-bridge")]
    public static void StorePageBridge()
    {
        var page = PlatformStore.ErrorPage("test");
        TestAssert.True(page.Contains("window.childSandboxBridge={childSetupBridge:", StringComparison.Ordinal), "the 1.52 bridge stays");
        TestAssert.True(page.Contains("b.updateCdpBalance=function", StringComparison.Ordinal), "updateCdpBalance");
        TestAssert.True(page.Contains("b.markCdpPurchase=function", StringComparison.Ordinal), "markCdpPurchase");
        var root = Environment.GetEnvironmentVariable("AIR_CLIENT_ROOT");
        var frame = string.IsNullOrEmpty(root) ? "" : Path.Combine(root, "assets", "htmlTemplates", "parentFrame.html");
        if (!File.Exists(frame)) return;
        var stock = File.ReadAllText(frame);
        TestAssert.True(stock.Contains("childInterface.markCdpPurchase(data)", StringComparison.Ordinal), "stock frame calls markCdpPurchase");
        TestAssert.True(stock.Contains("childInterface.updateCdpBalance(data)", StringComparison.Ordinal), "stock frame calls updateCdpBalance");
    }

    /// <summary>
    /// The one argument 1.70 sends to <c>gameService.createPracticeGame</c> (GameServiceImpl.createGame), built from the seven values 1.52
    /// sent as arguments: name, mode, map, players, game type config, password, spectators.
    /// </summary>
    internal static AsObject PracticeConfig(string name, string mode, object map, int players, int typeConfig, string? password, string spectators) =>
        new(AirProtocolNames.PracticeGameConfig)
        {
            ["gameName"] = name, ["gamePassword"] = password, ["gameMap"] = map, ["maxNumPlayers"] = players,
            ["gameTypeConfig"] = typeConfig, ["gameMode"] = mode, ["allowSpectators"] = spectators,
        };

    /// <summary>The client's side of a 1.70 externalizable JSON body: a 32-bit length, then that many UTF-8 bytes.</summary>
    internal sealed class Body170 : IExternalizable
    {
        public string Text { get; private set; } = "";
        public void ReadExternal(IDataInput input) => Text = input.ReadUtf(input.ReadInt32());
        public void WriteExternal(IDataOutput output) => throw new NotSupportedException();
    }

    internal static object Decode(object value)
    {
        var context = new SerializationContext();
        context.Register(typeof(Body170));
        context.RegisterAlias(typeof(Body170), AirProtocolNames.ClientSystemStatesNotification, false);
        context.RegisterAlias(typeof(Body170), AirProtocolNames.BroadcastNotification, false);
        using var buffer = new MemoryStream();
        using (var writer = new AmfWriter(buffer, new SerializationContext())) writer.WriteAmf3Item(value);
        using var reader = new AmfReader(new MemoryStream(buffer.ToArray()), context);
        return reader.ReadAmf3Item();
    }
}
