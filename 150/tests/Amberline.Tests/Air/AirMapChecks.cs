using System.Collections;
using Amberline.Host;
using Amberline.Platform;
using Amberline.Server;
using RtmpSharp.IO;
using RtmpSharp.IO.AMF3;

namespace Amberline.Tests.Air;

/// <summary>
/// The maps of 1.0.0.150's custom games in AIR 1.70. AIR 1.70's own map table (AirGeneratedContent.swf, MapGeneratedData.fillMapData) and
/// its CreatePracticeGameController.createGame: Summoner's Rift (1, CLASSIC), the Proving Grounds' ARAM (7, ARAM), The Crystal Scar (8,
/// ODIN) and the new Twisted Treeline (10, CLASSIC, six players). NOT RETAIL (owner, 22 December 2026): Summoner's Rift in autumn (2) and in
/// winter (6) are offered when the host's game folder has them, and (owner, 23 December 2026) the old Twisted Treeline (4, CLASSIC, six players) always. The normal queue plays Summoner's Rift.
/// </summary>
public static class AirMapChecks
{
    private const string Version = AirLine.ClientVersion;

    private static readonly DateTimeOffset InsideWindow = new(2026, 10, 25, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset OutsideWindow = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    [Check("server.air-normal-queue-plays-summoners-rift-at-all-times")]
    public static void TheNormalQueuePlaysSummonersRiftInsideAndOutsideTheHarrowingWindow() =>
        RunQueueAsync().GetAwaiter().GetResult();

    /// <summary>The parts of the map list that need no account: AIR 1.70's map rows, the refusals, the launch map, the spells, All Random's config.</summary>
    [Check("server.air150-map-table-launch-and-spells", Serial = true)] // Serial: it sets which maps the host has.
    public static void TheMapTableLaunchAndSpells()
    {
        WithHostMaps([], () => TestAssert.Equal(new[] { 1, 4, 7, 8, 10 }, PlatformStoreCalendar.OpenMapIds.ToArray(),
            "without the autumn and winter folders gameMapEnabledDTOList names maps 1, 4, 7, 8 and 10"));
        WithHostMaps([6], () => TestAssert.Equal(new[] { 1, 4, 6, 7, 8, 10 }, PlatformStoreCalendar.OpenMapIds.ToArray(), "each comes with its own folder"));
        WithHostMaps([2, 6], () => TestAssert.Equal(new[] { 1, 2, 4, 6, 7, 8, 10 }, PlatformStoreCalendar.OpenMapIds.ToArray(), "and both with both"));
        foreach (var (map, name, display, players_) in new[]
                 {
                     (1, "SummonersRift", "Summoner's Rift", 10), (2, "SummonersRiftWinter", "Summoner's Rift (Autumn)", 10),
                     (4, "TwistedTreeline", "The Twisted Treeline", 6), (6, "SummonersRiftXmas", "Summoner's Rift (Winter)", 10), (7, "ProvingGroundsARAM", "The Proving Grounds", 10),
                     (8, "CrystalScar", "The Crystal Scar", 10), (10, "TwistedTreeline", "The Twisted Treeline", 6),
                 })
        {
            var row = AirDtos.MapFor(map);
            TestAssert.Equal(name, row["name"], $"map {map}'s name is AIR 1.70's");
            TestAssert.Equal(display, row["displayName"], $"map {map}'s display name is AIR 1.70's");
            TestAssert.Equal(players_, Convert.ToInt32(row["totalPlayers"]), $"map {map}'s size is AIR 1.70's");
        }
        foreach (var map in new[] { 2, 6 })
        {
            TestAssert.True(Amberline.Core.GameMaps.IsSupported(map), $"NOT RETAIL: the game server plays map {map}");
            TestAssert.Equal((map, (string?)null), PlatformGames.LaunchMap(new PlatformGames.Lobby(1, "Launch", "", 1, 10) { MapId = map, Mode = "CLASSIC" }),
                $"map {map} launches as itself");
            TestAssert.Equal("Map" + map, Amberline.Data.GameDataPaths.MapFolder(map), $"from LEVELS/Map{map}");
            TestAssert.Equal(AirGameDtos.SpellNamesFor(1).Values.Order(StringComparer.Ordinal).ToArray(),
                AirGameDtos.SpellNamesFor(map).Values.Order(StringComparer.Ordinal).ToArray(), $"map {map} offers Summoner's Rift's summoner spells");
        }
        TestAssert.True(Amberline.Core.GameMaps.IsSupported(4), "NOT RETAIL: the game server plays the old Twisted Treeline (map 4)");

        PlatformGames.Lobby Custom(int map, string mode) => new(1, "Launch", "", 1, 10) { MapId = map, Mode = mode };
        TestAssert.Equal((Amberline.Core.GameMaps.Tutorial, (string?)Amberline.Core.GameMaps.AramMode), PlatformGames.LaunchMap(Custom(7, "ARAM")),
            "the game server plays it on LEVELS/Map3 in the mode ARAM");
        TestAssert.True(PlatformGames.IsAram(Custom(7, "ARAM")), "it is an ARAM game");
        TestAssert.Equal((1, (string?)null), PlatformGames.LaunchMap(Custom(1, "CLASSIC")), "Summoner's Rift launches as itself");
        TestAssert.Equal((10, (string?)null), PlatformGames.LaunchMap(Custom(10, "CLASSIC")), "and the Twisted Treeline as map 10");
        TestAssert.True(Amberline.Core.GameMaps.IsPlayedIn(Amberline.Core.GameMaps.Tutorial, "ARAM"), "the game server plays Map3 in ARAM");
        TestAssert.Equal("ARAM", Amberline.Core.GameMaps.ClientModeOf(Amberline.Core.GameMaps.Tutorial, "ARAM"), "and tells the client ARAM");

        // Summoner spells: Barrier is ARAM's alone (AIR 1.70 SpellGeneratedData), Smite, Teleport and Clairvoyance are not ARAM's.
        var aramSpells = AirGameDtos.SpellNamesFor(7).Values.ToHashSet(StringComparer.Ordinal);
        var riftSpells = AirGameDtos.SpellNamesFor(1).Values.ToHashSet(StringComparer.Ordinal);
        TestAssert.True(aramSpells.Contains("SummonerBarrier") && !riftSpells.Contains("SummonerBarrier"), "Barrier is offered in ARAM only");
        TestAssert.False(aramSpells.Contains("SummonerSmite") || aramSpells.Contains("SummonerTeleport") || aramSpells.Contains("SummonerClairvoyance"),
            "ARAM offers no Smite, Teleport or Clairvoyance");
        var config = AirDtos.GameTypes().Cast<AsObject>().Single(row => Convert.ToInt32(row["id"]) == AirGameDtos.AllRandomConfigId);
        TestAssert.Equal("AllRandomPickStrategy", config["pickMode"], "the config is AIR 1.70's All Random pick mode");
        TestAssert.Equal("GAME_CFG_PICK_RANDOM", config["name"], "named as its resources name it");
        TestAssert.True((bool)config["allowTrades"], "teammates may trade");

        // NOT RETAIL (owner, 23 December 2026): the old Twisted Treeline is map 4's own tile, no longer a line of the pick-type list.
        TestAssert.Equal((Amberline.Core.GameMaps.TwistedTreeline, (string?)null), PlatformGames.LaunchMap(Custom(4, "CLASSIC")),
            "the old Twisted Treeline launches as map 4 in CLASSIC");
        TestAssert.Equal("Map4", Amberline.Data.GameDataPaths.MapFolder(Amberline.Core.GameMaps.TwistedTreeline), "from LEVELS/Map4");
        TestAssert.Equal(AirGameDtos.SpellNamesFor(10).Values.Order(StringComparer.Ordinal).ToArray(),
            AirGameDtos.SpellNamesFor(4).Values.Order(StringComparer.Ordinal).ToArray(), "with the new one's summoner spells");
        TestAssert.False(AirDtos.GameTypes().Cast<AsObject>().Any(row => ((string)row["pickMode"]).Contains("Treeline", StringComparison.Ordinal)),
            "no pick type names a map");
    }

    [Check("server.air150-custom-game-maps-are-1-4-7-8-10", Serial = true)] // Serial: it sets which maps the host has.
    public static void TheCustomGameMapsAreAir170s() => WithHostMaps([], () => RunOfferAsync().GetAwaiter().GetResult());

    /// <summary>NOT RETAIL (owner, 22 December 2026): the autumn and winter rifts, created and searched like Summoner's Rift.</summary>
    [Check("server.air150-custom-games-offer-the-autumn-and-winter-rifts", Serial = true)]
    public static void TheAutumnAndWinterRiftsAreOffered() => WithHostMaps([2, 6], () => RunRiftScenesAsync().GetAwaiter().GetResult());

    private static async Task RunRiftScenesAsync()
    {
        var root = TemporaryDirectory("league-air150-rift-scenes");
        try
        {
            using var accounts = new PlatformAccounts(Path.Combine(root, "accounts"));
            await using var manager = NonLaunchingManager(root);
            var games = new PlatformGames(accounts, manager, "127.0.0.1", new MovableClock(OutsideWindow));
            var sessions = new PlatformSessions(accounts);
            var rpc = new PlatformServices(accounts, sessions, games);
            var players = Enumerable.Range(1, 3).Select(index =>
                accounts.RegisterPublic("scenes" + index, "testing-password", "Scenes " + index)).ToArray();
            Login(sessions, "first", players[0]);
            TestAssert.Equal(new[] { 1, 2, 4, 6, 7, 8, 10 }, MapIds(rpc), "getGameMapSet offers both");
            foreach (var (map, name, player) in new[] { (2, "SummonersRiftWinter", players[1]), (6, "SummonersRiftXmas", players[2]) })
            {
                TestAssert.Equal(map, ServerOptions.Parse(["--map-id", map.ToString(System.Globalization.CultureInfo.InvariantCulture)]).MapId, $"--map-id {map} is accepted");
                TestAssert.Throws<ArgumentException>(() => games.Create(player, "Odin " + map, "", map, 10, AirGameDtos.BlindPickConfigId, "ODIN", "NONE"),
                    $"map {map} is refused in ODIN");
                var lobby = (AsObject)games.Create(player, "Scene " + map, "", map, 10, AirGameDtos.BlindPickConfigId, "CLASSIC", "NONE");
                TestAssert.Equal(map, MapIdOf(lobby), $"a lobby on map {map} reports it");
                TestAssert.Equal("CLASSIC", GameModeOf(lobby), "in CLASSIC");
                TestAssert.Equal(name, ((AsObject)Searched(games, lobby)["gameMap"])["name"], $"the lobby search names map {map}");
            }
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    private static void WithHostMaps(int[] maps, Action run)
    {
        var before = RiftScenesDownload.HasMap;
        RiftScenesDownload.HasMap = maps.Contains;
        try { run(); }
        finally { RiftScenesDownload.HasMap = before; }
    }

    private static async Task RunOfferAsync()
    {
        var root = TemporaryDirectory("league-air150-maps");
        try
        {
            using var accounts = new PlatformAccounts(Path.Combine(root, "accounts"));
            await using var manager = NonLaunchingManager(root);
            var games = new PlatformGames(accounts, manager, "127.0.0.1", new MovableClock(OutsideWindow));
            var sessions = new PlatformSessions(accounts);
            var rpc = new PlatformServices(accounts, sessions, games);
            var players = Enumerable.Range(1, 6).Select(index =>
                accounts.RegisterPublic("maps" + index, "testing-password", "Maps " + index)).ToArray();
            Login(sessions, "first", players[0]);

            TestAssert.Equal(new[] { 1, 4, 7, 8, 10 }, MapIds(rpc), "getGameMapSet offers Summoner's Rift, the old Twisted Treeline, the Proving Grounds, The Crystal Scar and the Twisted Treeline");
            TestAssert.Equal(new[] { 1, 4, 7, 8, 10 }, PlatformStoreCalendar.OpenMapIds.ToArray(), "and so does gameMapEnabledDTOList");
            TestAssert.Throws<ArgumentException>(() => ServerOptions.Parse(["--map-id", "5"]), "--map-id 5 is refused");
            TestAssert.Equal(4, ServerOptions.Parse(["--map-id", "4"]).MapId, "NOT RETAIL: --map-id 4, the old Twisted Treeline, is accepted");
            foreach (var map in new[] { 2, 3, 6 })
                TestAssert.Throws<ArgumentException>(() => games.Create(players[1], "Refused " + map, "", map, 2, AirGameDtos.BlindPickConfigId, "CLASSIC", "NONE"),
                    $"map {map} is not offered");

            // The Twisted Treeline is map 10: ten slots at most like every map (NOT RETAIL, owner, 1 January 2027; PG-0037, "maximum of {0} players").
            var eleven = Fault(() => games.Create(players[1], "Too Many Treeline", "", 10, 11, AirGameDtos.BlindPickConfigId, "CLASSIC", "NONE"));
            TestAssert.Equal("PG-0037", eleven.ErrorCode, "an eleventh slot on the Twisted Treeline is refused as too many slots");
            TestAssert.Equal((object)10, eleven.SubstitutionArguments[0], "the refusal names the ten-player maximum");
            var fives = (AsObject)games.Create(players[1], "Five A Side", "", 10, 10, AirGameDtos.BlindPickConfigId, "CLASSIC", "NONE");
            TestAssert.Equal(10, Convert.ToInt32(fives["maxNumPlayers"]), "a 5v5 lobby on the Twisted Treeline");
            TestAssert.Equal(10, Convert.ToInt32(((AsObject)Searched(games, fives)["gameMap"])["totalPlayers"]), "the lobby search says 5x5 for it");
            var treeline = (AsObject)games.Create(players[2], "Six Slot Treeline", "", 10, 6, AirGameDtos.BlindPickConfigId, "CLASSIC", "NONE");
            TestAssert.Equal(10, MapIdOf(treeline), "a lobby on the Twisted Treeline reports map 10");
            TestAssert.Equal("CLASSIC", GameModeOf(treeline), "in CLASSIC");
            TestAssert.Equal(10, Convert.ToInt32(((AsObject)Searched(games, treeline)["gameMap"])["mapId"]), "the lobby search names map 10");
            TestAssert.Equal(6, Convert.ToInt32(((AsObject)Searched(games, treeline)["gameMap"])["totalPlayers"]), "and 3x3 for a six-slot one");

            // NOT RETAIL (owner, 23 December 2026): the old Twisted Treeline, map 4's own tile, in every pick type; ten slots, bots included.
            var oldEleven = Fault(() => games.Create(players[4], "Too Many Old", "", 4, 11, AirGameDtos.BlindPickConfigId, "CLASSIC", "NONE"));
            TestAssert.Equal("PG-0037", oldEleven.ErrorCode, "an eleventh slot on the old Twisted Treeline is refused");
            TestAssert.Throws<ArgumentException>(() => games.Create(players[4], "Retired Config", "", 10, 6, 40, "CLASSIC", "NONE"),
                "the pick type that used to start it is gone");
            var oldTreeline = (AsObject)games.Create(players[4], "Old Treeline", "", 4, 6, AirGameDtos.DraftConfigId, "CLASSIC", "NONE");
            TestAssert.Equal(4, MapIdOf(oldTreeline), "a lobby on the old Twisted Treeline reports map 4");
            TestAssert.Equal("CLASSIC", GameModeOf(oldTreeline), "in CLASSIC");
            TestAssert.Equal(4, Convert.ToInt32(((AsObject)Searched(games, oldTreeline)["gameMap"])["mapId"]), "the lobby search names map 4");

            // The Proving Grounds' ARAM: created only in ARAM (createGame's mode for map 7), launched on LEVELS/Map3 in the mode ARAM.
            TestAssert.Throws<ArgumentException>(() => games.Create(players[3], "Aram Classic", "", 7, 10, AirGameDtos.BlindPickConfigId, "CLASSIC", "NONE"),
                "the Proving Grounds is refused in CLASSIC");
            var aram = (AsObject)games.Create(players[3], "Proving Grounds", "", 7, 10, AirGameDtos.BlindPickConfigId, "ARAM", "NONE");
            TestAssert.Equal(7, MapIdOf(aram), "a lobby on the Proving Grounds reports map 7");
            TestAssert.Equal("ARAM", GameModeOf(aram), "in ARAM");
            var map7 = (AsObject)Searched(games, aram)["gameMap"];
            TestAssert.Equal("ProvingGroundsARAM", map7["name"], "the lobby search names the Proving Grounds");
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Check("server.air150-all-random-draws-every-champion-then-trades")]
    public static void AllRandomDrawsEveryChampion() => RunAllRandomAsync().GetAwaiter().GetResult();

    // All Random (GameTypeConfig PICK_MODE_ALL_RANDOM, GAME_CFG_PICK_RANDOM): offered in custom games; champion selection starts with every
    // seat's champion drawn and locked, none twice, and goes straight to the trade phase.
    private static async Task RunAllRandomAsync()
    {
        var root = TemporaryDirectory("league-air150-all-random");
        try
        {
            using var accounts = new PlatformAccounts(Path.Combine(root, "accounts"));
            await using var manager = NonLaunchingManager(root);
            var games = new PlatformGames(accounts, manager, "127.0.0.1", new MovableClock(OutsideWindow));
            var owner = accounts.RegisterPublic("random1", "testing-password", "Random 1");
            var lobby = (AsObject)games.Create(owner, "All Random [bots 2]", "", 7, 10, AirGameDtos.AllRandomConfigId, "ARAM", "NONE");
            var started = (AsObject)games.Start(owner.Id, Convert.ToInt32(lobby["id"]), Convert.ToInt64(lobby["optimisticLock"]));
            TestAssert.Equal("POST_CHAMP_SELECT", started["gameState"], "All Random goes straight to the trades");
            var selections = ((IEnumerable)started["playerChampionSelections"]).Cast<AsObject>().Select(row => Convert.ToInt32(row["championId"])).ToArray();
            TestAssert.True(selections.Length >= 3 && selections.All(id => id > 0), $"every seat's champion is drawn ({string.Join(",", selections)})");
            TestAssert.Equal(selections.Length, selections.Distinct().Count(), "no champion is drawn twice");
            var champions = selections;
            TestAssert.Throws<Exception>(() => games.Pick(owner.Id, champions[0]), "no pick is taken in All Random");
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Check("server.air-dominion-map-offered-and-created-only-with-odin", Serial = true)] // Serial: it sets which maps the host has.
    public static void TheCrystalScarIsOfferedAndCreatableOnlyInOdinMode() =>
        WithHostMaps([], () => RunDominionAsync().GetAwaiter().GetResult());

    // Batch 443 (owner decision, 28 October 2026: Dominion for custom games only, no bots at first): The Crystal Scar (LEVELS/Map8) is
    // offered and created only in its own mode, ODIN (AIR GameMode.DOMINION). Summoner's Rift and the Twisted Treeline stay CLASSIC and refuse ODIN.
    private static async Task RunDominionAsync()
    {
        var root = TemporaryDirectory("league-air-dominion-map");
        try
        {
            using var accounts = new PlatformAccounts(Path.Combine(root, "accounts"));
            await using var manager = NonLaunchingManager(root);
            var clock = new MovableClock(InsideWindow);
            var games = new PlatformGames(accounts, manager, "127.0.0.1", clock);
            var sessions = new PlatformSessions(accounts);
            var rpc = new PlatformServices(accounts, sessions, games);
            var players = Enumerable.Range(1, 6).Select(index =>
                accounts.RegisterPublic("dominion" + index, "testing-password", "Odin " + index)).ToArray();
            Login(sessions, "first", players[0]);

            TestAssert.Equal(new[] { 1, 4, 7, 8, 10 }, MapIds(rpc), "the client is offered The Crystal Scar in custom games");
            var lobby = games.Create(players[0], "Crystal Scar", "", 8, 2, AirGameDtos.BlindPickConfigId, "ODIN", "NONE");
            TestAssert.Equal(8, MapIdOf(lobby), "a lobby on The Crystal Scar reports map 8");
            TestAssert.Equal("ODIN", GameModeOf(lobby), "its game DTO reports the Dominion mode");
            TestAssert.Equal("CLASSIC", GameModeOf(games.Create(players[1], "Summoners Odin", "", 1, 2, AirGameDtos.BlindPickConfigId, "CLASSIC", "NONE")),
                "Summoner's Rift stays CLASSIC");
            TestAssert.Throws<ArgumentException>(() =>
                games.Create(players[2], "Crystal Classic", "", 8, 2, AirGameDtos.BlindPickConfigId, "CLASSIC", "NONE"),
                "The Crystal Scar is refused in CLASSIC");
            TestAssert.Throws<ArgumentException>(() =>
                games.Create(players[3], "Summoners Odin Refused", "", 1, 2, AirGameDtos.BlindPickConfigId, "ODIN", "NONE"),
                "Summoner's Rift is refused in ODIN");
            TestAssert.Throws<ArgumentException>(() =>
                games.Create(players[4], "Treeline Odin Refused", "", 10, 2, AirGameDtos.BlindPickConfigId, "ODIN", "NONE"),
                "the Twisted Treeline is refused in ODIN");
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    private static async Task RunQueueAsync()
    {
        var root = TemporaryDirectory("league-air-queue-rift");
        try
        {
            using var accounts = new PlatformAccounts(Path.Combine(root, "accounts"));
            await using var manager = NonLaunchingManager(root);
            var clock = new MovableClock(InsideWindow);
            var games = new PlatformGames(accounts, manager, "127.0.0.1", clock);
            var current = new Dictionary<string, long>();
            games.AccountForConnection = connection => current.GetValueOrDefault(connection);

            TestAssert.Equal(1, MatchedMapId(accounts, games, current, "inside"),
                "the normal queue plays Summoner's Rift inside the Harrowing window");
            clock.Now = OutsideWindow;
            TestAssert.Equal(1, MatchedMapId(accounts, games, current, "outside"),
                "the normal queue plays Summoner's Rift outside the Harrowing window");
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    // Ten solo players queue for the normal queue; the matched game reports the map the queue chose for it.
    private static int MatchedMapId(PlatformAccounts accounts, PlatformGames games, Dictionary<string, long> current, string round)
    {
        var players = Enumerable.Range(0, 10).Select(index =>
            accounts.RegisterPublic(round + index, "testing-password", "Queue " + round + " " + index)).ToArray();
        var connections = players.Select((_, index) => round + "-" + index).ToArray();
        for (var index = 0; index < players.Length; index++)
        {
            current[connections[index]] = players[index].Id;
            _ = games.AttachQueue(players[index], connections[index], [2]);
            if (index < players.Length - 1) games.ConfirmQueueReply(connections[index]);
        }
        games.Tick();
        games.ConfirmQueueReply(connections[^1]);
        games.Tick();
        return Convert.ToInt32(((AsObject)games.Current(players[0].Id)!)["mapId"]);
    }

    private static int MapIdOf(object lobby) => Convert.ToInt32(((AsObject)lobby)["mapId"]);

    // The lobby's row in the browser's search result (PlatformGames.List, PracticeGameSearchResult).
    private static AsObject Searched(PlatformGames games, AsObject lobby) =>
        ((ArrayCollection)games.List()).Cast<AsObject>().Single(row => Convert.ToInt32(row["id"]) == Convert.ToInt32(lobby["id"]));

    private static string GameModeOf(object lobby) => (string)((AsObject)lobby)["gameMode"];

    // The game-map set the stock client reads (gameMapService.getGameMapSet), in the order the Platform lists it.
    private static int[] MapIds(PlatformServices rpc) =>
        ((IEnumerable)rpc.Route("first", "gameMapService", "getGameMapSet", [])!).Cast<AsObject>()
            .Select(map => Convert.ToInt32(map["gameMapId"])).ToArray();

    private static AirFault Fault(Action action)
    {
        try { action(); }
        catch (AirFault fault) { return fault; }
        throw new InvalidOperationException("The call was expected to be refused with a typed platform exception.");
    }

    private static void Login(PlatformSessions sessions, string connection, PlatformAccount account)
    {
        var session = sessions.Login(connection, account.Username, sessions.IssueTicket(account), Version);
        TestAssert.True(sessions.AuthenticateChannel(connection, account.Username, session.Token));
    }

    // The placeholder executable never starts: only the lobby, the queue and the map list matter here.
    private static GameManager NonLaunchingManager(string root)
    {
        var executable = Path.Combine(root, "server-placeholder.exe");
        Directory.CreateDirectory(Path.Combine(root, "game-data"));
        File.WriteAllBytes(executable, []);
        using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
        return new GameManager(new HostSettings(Path.Combine(root, "game-data"), executable,
            FirstGamePort: port, MaxGames: 1, BindAddress: "127.0.0.1"), Path.Combine(root, "games"));
    }

    private static string TemporaryDirectory(string prefix)
    {
        var path = Path.Combine(Path.GetTempPath(), $"{prefix}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteDirectory(string path)
    {
        try { Directory.Delete(path, recursive: true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private sealed class MovableClock(DateTimeOffset start) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = start;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
