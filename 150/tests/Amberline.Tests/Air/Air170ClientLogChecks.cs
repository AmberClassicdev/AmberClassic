using Amberline.AirCompanion;
using Amberline.Data;
using Amberline.Host;
using Amberline.Platform;
using Amberline.Server;
using RtmpSharp.IO;
using RtmpSharp.IO.AMF3;

namespace Amberline.Tests.Air;

/// <summary>
/// 1.0.0.150 line: what the real AIR 1.70 client wrote in the project owner's log of 19 December 2026, held against the platform. The client methods
/// named here were read in the 1.70 bundle (150/tools/air).
/// </summary>
public static class Air170ClientLogChecks
{
    /// <summary>
    /// SummonerProfileController.onRetrieveLifetimeStatsSuccess reads <c>playerStats.promoGamesPlayed</c> from the answer; a
    /// PlayerLifetimeStats without playerStats stopped it on a null reference each time the profile opened.
    /// </summary>
    [Check("server.air170-lifetime-stats-carry-player-stats")]
    public static void LifetimeStatsCarryPlayerStats() => LifetimeStatsAsync().GetAwaiter().GetResult();

    private static async Task LifetimeStatsAsync()
    {
        var root = Path.Combine(Path.GetTempPath(), "league-air170-lifetime-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var accounts = new PlatformAccounts(Path.Combine(root, "accounts"));
            var account = accounts.RegisterPublic("air170stats", "testing-password", "Air Stats");
            var sessions = new PlatformSessions(accounts);
            var session = sessions.Login("c", account.Username, sessions.IssueTicket(account), AirLine.ClientVersion);
            TestAssert.True(sessions.AuthenticateChannel("c", account.Username, session.Token));
            await using var manager = NonLaunching(root);
            var rpc = new PlatformServices(accounts, sessions, new PlatformGames(accounts, manager, "127.0.0.1"));
            foreach (var asked in new object[] { (double)account.Id, double.NaN })
            {
                var lifetime = (AsObject)rpc.Route("c", "playerStatsService", "retrievePlayerStatsByAccountId", [asked, "CURRENT"])!;
                Air170WireChecks.RequireClientShapes(lifetime, "PlayerLifetimeStats");
                TestAssert.Equal(AirProtocolNames.PlayerLifetimeStats, lifetime.TypeName);
                var stats = lifetime.TryGetValue("playerStats", out var value) ? value as AsObject : null;
                TestAssert.True(stats is not null, "1.70 reads playerStats.promoGamesPlayed from every non-null answer");
                TestAssert.Equal(AirProtocolNames.PlayerStats, stats!.TypeName);
                TestAssert.Equal(0, Convert.ToInt32(stats["promoGamesPlayed"]));
            }
        }
        finally { try { Directory.Delete(root, recursive: true); } catch (IOException) { } }
    }

    /// <summary>
    /// RestAuthServiceImpl.getClientIP asks RiotServiceConfig.clientIpUrl and, when the properties files leave it empty, the resource
    /// bundle's Riot address. Both files name the Platform's /ip under the key 1.70 reads.
    /// </summary>
    [Check("server.air170-overlay-client-ip-url")]
    public static void OverlayNamesTheClientIpUrl()
    {
        var root = Path.Combine(Path.GetTempPath(), $"league-air170-ip-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            AirOverlay.Configure(root, AirOverlay.ParsePlatformUrl("http://127.0.0.1:8590"), 8393, 2299, 5232);
            foreach (var file in new[] { "lol.properties", "locale.properties" })
            {
                var lines = File.ReadAllLines(Path.Combine(root, file));
                TestAssert.Equal("clientIpUrl=http://127.0.0.1:8590/ip", lines.SingleOrDefault(line => line.StartsWith("clientIpUrl=", StringComparison.Ordinal)),
                    $"{file}: RiotServiceConfig.clientIpUrl");
            }
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
        }
    }

    /// <summary>
    /// A custom game with bots, as 1.70 plays it: TeamSelectionController.internalAddBotToGame ignores the selectBotChampion answer
    /// (onDefaultBotAddSuccess is empty), so the client learns of the bot and of the new optimisticLock only by the GameDTO push, and
    /// beginChampionSelection sends <c>currentGame.optimisticLock</c>. The lock of the push starts the selection; an older one is PG-0002.
    /// </summary>
    [Check("server.air170-bot-lobby-start-with-pushed-lock")]
    public static void BotLobbyStartsWithThePushedLock() => BotLobbyAsync().GetAwaiter().GetResult();

    private static async Task BotLobbyAsync()
    {
        var root = Path.Combine(Path.GetTempPath(), "league-air170-bots-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var accounts = new PlatformAccounts(Path.Combine(root, "accounts"));
            var account = accounts.RegisterPublic("air170bots", "testing-password", "Air Bots");
            var sessions = new PlatformSessions(accounts);
            var session = sessions.Login("c", account.Username, sessions.IssueTicket(account), AirLine.ClientVersion);
            TestAssert.True(sessions.AuthenticateChannel("c", account.Username, session.Token));
            await using var manager = NonLaunching(root);
            var games = new PlatformGames(accounts, manager, "127.0.0.1");
            var pushed = new List<AsObject>();
            games.Push = (_, body) => pushed.Add((AsObject)body);
            var rpc = new PlatformServices(accounts, sessions, games);

            var created = (AsObject)rpc.Route("c", "gameService", "createPracticeGame",
                [Air170WireChecks.PracticeConfig("Bots", "CLASSIC", AirDtos.Maps()[0], 10, AirGameDtos.BlindPickConfigId, "", "NONE")])!;
            var id = created["id"];
            foreach (var (champion, team) in new[] { (1, "100"), (61, "200") })
            {
                var champ = ((ArrayCollection)AirDtos.Champions()).Cast<AsObject>().Single(c => Convert.ToInt32(c["championId"]) == champion);
                var bot = AirWire.Object("com.riotgames.platform.game.BotParticipant", ("summonerName", "bot"), ("teamId", team),
                    ("botSkillLevel", 0d), ("botSkillLevelName", "Beginner"), ("champion", champ));
                TestAssert.Equal(null, rpc.Route("c", "gameService", "selectBotChampion", [(double)champion, bot]), "the answer is not read");
            }
            var latest = pushed.Last(dto => dto.TypeName == AirProtocolNames.GameDTO);
            Air170WireChecks.RequireClientShapes(latest, "GameDTO");
            TestAssert.True(Convert.ToDouble(latest["optimisticLock"]) > Convert.ToDouble(created["optimisticLock"]), "each bot is a new revision");
            string? staleCode = null;
            try { rpc.Route("c", "gameService", "startChampionSelection", [id, created["optimisticLock"]]); }
            catch (AirFault fault) { staleCode = fault.ErrorCode; }
            TestAssert.Equal("PG-0002", staleCode, "the lock of the create answer is stale once a bot is in");
            rpc.Route("c", "gameService", "startChampionSelection", [id, latest["optimisticLock"]]);
            TestAssert.Equal("CHAMP_SELECT", pushed.Last(dto => dto.TypeName == AirProtocolNames.GameDTO)["gameState"]);
        }
        finally { try { Directory.Delete(root, recursive: true); } catch (IOException) { } }
    }

    // An empty stand-in: the settings need an existing file, and these calls start no game server.
    private static GameManager NonLaunching(string root)
    {
        Directory.CreateDirectory(root);
        File.WriteAllBytes(Path.Combine(root, "none.exe"), []);
        return new GameManager(new HostSettings(GameData.Default.Paths.Root, Path.Combine(root, "none.exe"),
            FirstGamePort: PlatformLine.FirstGamePort, MaxGames: 1, BindAddress: "127.0.0.1"), Path.Combine(root, "games"));
    }
}
