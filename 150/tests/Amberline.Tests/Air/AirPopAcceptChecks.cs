using System.Collections.Concurrent;
using System.Net;
using System.Text;
using Amberline.Host;
using Amberline.Platform;
using Amberline.Server;
using RtmpSharp.IO;
using RtmpSharp.IO.AMF3;
using RtmpSharp.Net;

namespace Amberline.Tests.Air;

/// <summary>
/// 1.0.0.150 line: AIR 1.70's accept window of a popped queue game (JOINING_CHAMP_SELECT, gameService.acceptPoppedGame,
/// GameDTO.statusOfParticipants; PlatformGames.PopAcceptTime, AcceptPopped, ParticipantStatus).
/// </summary>
public static class AirPopAcceptChecks
{
    [Check("server.air170-pop-accept-window-opens-and-all-accepts-start-champion-select")]
    public static void AllAcceptsStartChampionSelect() => Run("league-air-pop-all", (rig, players) =>
    {
        var game = rig.Current(players[0]);
        TestAssert.Equal("JOINING_CHAMP_SELECT", game["gameState"], "a matched game first asks its players");
        TestAssert.Equal("000000", game["statusOfParticipants"], "one '0' per participant, teamOne then teamTwo");
        TestAssert.True(Convert.ToDouble(game["expiryTime"]) > 0, "the window's time left");
        TestAssert.True(rig.Pushed(players[5]).Any(dto => Equals(dto["gameState"], "JOINING_CHAMP_SELECT")), "every player is pushed the window");

        rig.Accept(players[0], true);
        TestAssert.Equal("100000", rig.Current(players[1])["statusOfParticipants"], "an accept shows in everyone's indicators");
        rig.Accept(players[0], true);
        TestAssert.Equal("100000", rig.Current(players[1])["statusOfParticipants"], "a second answer changes nothing");
        foreach (var player in players.Skip(1)) rig.Accept(player, true);
        game = rig.Current(players[3]);
        TestAssert.Equal("CHAMP_SELECT", game["gameState"], "once all accept, champion select begins");
        TestAssert.True(game["statusOfParticipants"] is null, "no votes outside the window");
        TestAssert.True(rig.Games.Pick(players[0].Id, 1) is not null, "picks work as before");
    });

    [Check("server.air170-pop-decline-dissolves-and-requeues-the-others")]
    public static void DeclineDissolvesAndRequeuesTheOthers() => Run("league-air-pop-decline", (rig, players) =>
    {
        rig.Accept(players[0], true);
        rig.Accept(players[4], false);
        TestAssert.Equal("100020", rig.Current(players[1])["statusOfParticipants"], "the others still answer after a decline");
        foreach (var player in players.Where((_, index) => index is 1 or 2 or 3 or 5)) rig.Accept(player, true);
        var ended = rig.Pushed(players[0]).Last();
        TestAssert.Equal("TERMINATED", ended["gameState"], "with every answer in, the declined game is dissolved");
        TestAssert.Equal("111121", ended["statusOfParticipants"], "the votes stay in the TERMINATED game for the client's notices");
        TestAssert.True(rig.Games.Current(players[0].Id) is null && rig.Games.Current(players[4].Id) is null, "nobody is in it any more");
        TestAssert.Equal(5, ((AsObject)rig.Games.QueueInfo(PlatformGames.TwistedTreelineQueueId))["queueLength"],
            "the five others are back in the queue (AIR 1.70's rejoinQueue(false) sends no new join); the decliner is not");

        // A sixth player joins, and the five get a new pop together with the newcomer.
        var newcomer = rig.Join("treelinenew");
        rig.Games.Tick();
        var again = rig.Current(players[0]);
        TestAssert.Equal("JOINING_CHAMP_SELECT", again["gameState"]);
        TestAssert.True(rig.Current(newcomer)["id"] is double id && id == (double)again["id"], "the newcomer is in the same new game");
        TestAssert.True(rig.Games.Current(players[4].Id) is null, "the decliner stays out");
    });

    [Check("server.air170-pop-timeout-requeues-only-the-players-who-accepted")]
    public static void TimeoutRequeuesOnlyAccepters() => Run("league-air-pop-timeout", (rig, players) =>
    {
        foreach (var player in players.Take(5)) rig.Accept(player, true);
        rig.Clock.Now = rig.Clock.Now.Add(AirLine.PopAcceptTime).AddSeconds(-1);
        rig.Games.Tick();
        TestAssert.Equal("JOINING_CHAMP_SELECT", rig.Current(players[5])["gameState"], "the window is still open before its deadline");
        rig.Clock.Now = rig.Clock.Now.AddSeconds(1);
        rig.Games.Tick();
        var ended = rig.Pushed(players[5]).Last();
        TestAssert.Equal("TERMINATED", ended["gameState"]);
        TestAssert.Equal("111110", ended["statusOfParticipants"], "the player who never answered shows as '0'");
        TestAssert.Equal(5, ((AsObject)rig.Games.QueueInfo(PlatformGames.TwistedTreelineQueueId))["queueLength"]);
        rig.Accept(players[5], true);
        TestAssert.True(rig.Games.Current(players[5].Id) is null, "a late answer changes nothing");
    });

    [Check("server.air170-pop-leaving-during-the-window-declines")]
    public static void LeavingDeclines() => Run("league-air-pop-quit", (rig, players) =>
    {
        rig.Games.Quit(players[2].Id);
        TestAssert.Equal("002000", rig.Current(players[0])["statusOfParticipants"], "the leaver shows as declined");
        foreach (var player in players.Where((_, index) => index != 2)) rig.Accept(player, true);
        var ended = rig.Pushed(players[0]).Last();
        TestAssert.Equal("TERMINATED", ended["gameState"]);
        TestAssert.Equal("112111", ended["statusOfParticipants"]);
        TestAssert.Equal(5, ((AsObject)rig.Games.QueueInfo(PlatformGames.TwistedTreelineQueueId))["queueLength"]);
    });

    [Check("server.air170-pop-coop-bots-count-as-accepted")]
    public static void CoopBotsCountAsAccepted() => RunAsync("league-air-pop-coop", async rig =>
    {
        var human = rig.Accounts.RegisterPublic("popcoop", "testing-password", "Pop Coop");
        rig.Connections["coop"] = human.Id;
        rig.Games.AttachQueue(human, "coop", [PlatformGames.CoopVsAiQueueId], "EASY");
        rig.Games.ConfirmQueueReply("coop");
        rig.Clock.Now = rig.Clock.Now.AddSeconds(5);
        rig.Games.Tick();
        var game = rig.Current(human);
        TestAssert.Equal("JOINING_CHAMP_SELECT", game["gameState"]);
        TestAssert.Equal("0111111111", game["statusOfParticipants"], "the human first on team one, the nine bots already accepted");
        rig.Accept(human, true);
        TestAssert.Equal("CHAMP_SELECT", rig.Current(human)["gameState"]);
        await Task.CompletedTask;
    }).GetAwaiter().GetResult();

    [Check("server.air170-pop-accept-rpc-reaches-the-window")]
    public static void AcceptRpcReachesTheWindow() => RunAsync("league-air-pop-rpc", async rig =>
    {
        // The queue is joined first: PlatformServices puts its own session lookup on the games' queue connections.
        var players = rig.Pop();
        var sessions = new PlatformSessions(rig.Accounts);
        var rpc = new PlatformServices(rig.Accounts, sessions, rig.Games);
        var first = players[0];
        var session = sessions.Login("rpc", first.Username, sessions.IssueTicket(first), AirLine.ClientVersion);
        TestAssert.True(sessions.AuthenticateChannel("rpc", first.Username, session.Token));
        TestAssert.True(rpc.Route("rpc", "gameService", "acceptPoppedGame", [true]) is null, "the client reads no answer");
        TestAssert.Equal("100000", rig.Current(first)["statusOfParticipants"]);
        _ = rpc.Route("rpc", "gameService", "acceptPoppedGame", [false]);
        TestAssert.Equal("200000", rig.Current(first)["statusOfParticipants"], "the same player can still decline before the game starts");
        await Task.CompletedTask;
    }).GetAwaiter().GetResult();

    // A player who changes network comes back while the connection he left is still open on the host: no close ever reached it.
    [Check("server.air150-reconnect-while-the-old-connection-looks-open")]
    public static void ReconnectTakesOverAConnectionThatNeverClosed() => RunAsync("league-air-network-change", async rig =>
    {
        var player = rig.Accounts.RegisterPublic("networkchange", "testing-password", "Network Change");
        var sessions = new PlatformSessions(rig.Accounts);
        var rpc = new PlatformServices(rig.Accounts, sessions, rig.Games);
        var opened = new ConcurrentQueue<string>();
        await using var host = new AirRtmpHost(new IPEndPoint(IPAddress.Loopback, 0), rpc.Route, sessions.AuthenticateChannel,
            sessions.AccountForConnection, rpc.Disconnect, resumeSession: rpc.Resume, connectionClosed: rpc.ConnectionClosed,
            peerObserved: (connection, _) => opened.Enqueue(connection));
        rpc.CloseConnection = host.Close;
        await host.StartAsync();

        async Task<RtmpClient> Open(string credentials = "", string flexClientId = "nil")
        {
            var client = new RtmpClient(new Uri($"rtmp://{host.BoundEndPoint.Address}:{host.BoundEndPoint.Port}"),
                Air132LoginChecks.Context(), ObjectEncoding.Amf3) { ConnectCredentials = credentials, ConnectFlexClientId = flexClientId };
            await client.ConnectAsync();
            if (flexClientId != "nil") client.ClientId = flexClientId;
            return client;
        }
        string Credentials(string token) => Convert.ToBase64String(Encoding.UTF8.GetBytes($"{player.Username}:{token}"));

        var left = await Open(Credentials("nothing"));
        TestAssert.True(opened.TryDequeue(out var leftId), "the first connection is known");
        var token = sessions.Login(leftId!, player.Username, sessions.IssueTicket(player), AirLine.ClientVersion).Token;
        TestAssert.False(rpc.Resume("early", player.Username, token), "a login whose channel is not authenticated yet is not taken over");
        TestAssert.True(await left.LoginAsync(player.Username, token));
        rig.Games.AttachQueue(player, leftId!, [PlatformGames.TwistedTreelineQueueId]);
        rig.Games.ConfirmQueueReply(leftId!);
        int Queued() => Convert.ToInt32(((AsObject)rig.Games.QueueInfo(PlatformGames.TwistedTreelineQueueId))["queueLength"]);
        TestAssert.Equal(1, Queued());

        var stranger = await Open(Credentials("wrong-token"), left.ClientId);
        TestAssert.True(opened.TryDequeue(out var strangerId));
        TestAssert.True(sessions.AccountForConnection(strangerId!) is null, "a wrong token takes nothing over");
        TestAssert.Equal(player.Id, sessions.AccountForConnection(leftId!));
        TestAssert.False(left.IsDisconnected);

        TestAssert.False(sessions.Resume("plain", player.Username, token), "the sessions alone resume only what has closed");
        var back = await Open(Credentials(token), left.ClientId);
        TestAssert.True(opened.TryDequeue(out var backId));
        TestAssert.Equal(player.Id, sessions.AccountForConnection(backId!), "the session follows the player");
        TestAssert.True(sessions.AccountForConnection(leftId!) is null, "the old connection holds nothing");
        TestAssert.Equal(0, Queued(), "the queue entry ends with its connection, as on any close");
        TestAssert.True(SpinWait.SpinUntil(() => left.IsDisconnected, TimeSpan.FromSeconds(5)), "the host closes the old connection");
        TestAssert.Equal(player.Id, sessions.AccountForConnection(backId!), "that late close does not end the session");
        TestAssert.Equal(token, sessions.Require(backId!).Token);

        // The new connection's own later close parks the session as before.
        back.Close();
        TestAssert.True(SpinWait.SpinUntil(() => sessions.AccountForConnection(backId!) is null, TimeSpan.FromSeconds(5)));
        TestAssert.True(rpc.Resume("again", player.Username, token));
        TestAssert.False(rpc.Resume("again", player.Username, token), "a connection does not take over from itself");
        stranger.Close();
    }).GetAwaiter().GetResult();

    [Check("server.air170-pop-window-is-off-without-an-accept-time")]
    public static void WindowIsOffWithoutAnAcceptTime() => RunAsync("league-air-pop-off", async rig =>
    {
        var players = rig.Pop();
        TestAssert.Equal("CHAMP_SELECT", rig.Current(players[0])["gameState"], "the host checks' default: straight to champion select");
        TestAssert.True(rig.Current(players[0])["statusOfParticipants"] is null);
        await Task.CompletedTask;
    }, acceptTime: TimeSpan.Zero).GetAwaiter().GetResult();

    private static void Run(string name, Action<Rig, PlatformAccount[]> body) =>
        RunAsync(name, rig => { body(rig, rig.Pop()); return Task.CompletedTask; }).GetAwaiter().GetResult();

    private static async Task RunAsync(string name, Func<Rig, Task> body, TimeSpan? acceptTime = null)
    {
        var root = Path.Combine(Path.GetTempPath(), $"{name}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            using var accounts = new PlatformAccounts(Path.Combine(root, "accounts"));
            await using var manager = NonLaunchingManager(root);
            var clock = new ManualClock();
            var games = new PlatformGames(accounts, manager, "127.0.0.1", clock) { PopAcceptTime = acceptTime ?? AirLine.PopAcceptTime };
            await body(new Rig(accounts, games, clock));
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
        }
    }

    private sealed class Rig
    {
        public readonly PlatformAccounts Accounts;
        public readonly PlatformGames Games;
        public readonly ManualClock Clock;
        public readonly Dictionary<string, long> Connections = [];
        private readonly List<(long Account, AsObject Dto)> _pushed = [];

        public Rig(PlatformAccounts accounts, PlatformGames games, ManualClock clock)
        {
            (Accounts, Games, Clock) = (accounts, games, clock);
            games.Push = (account, message) => { if (message is AsObject { TypeName: AirProtocolNames.GameDTO } dto) _pushed.Add((account, dto)); };
            games.AccountForConnection = connection => Connections.GetValueOrDefault(connection);
        }

        /// <summary>Six solo players in the Twisted Treeline queue, matched into one game.</summary>
        public PlatformAccount[] Pop()
        {
            var players = Enumerable.Range(0, 6).Select(index => Join("treeline" + index)).ToArray();
            Games.Tick();
            return players;
        }

        public PlatformAccount Join(string name)
        {
            var player = Accounts.RegisterPublic(name, "testing-password", name);
            Connections[name] = player.Id;
            Games.AttachQueue(player, name, [PlatformGames.TwistedTreelineQueueId]);
            Games.ConfirmQueueReply(name);
            return player;
        }

        public AsObject Current(PlatformAccount player) => (AsObject)Games.Current(player.Id)!;

        public void Accept(PlatformAccount player, bool accepted) => Games.AcceptPopped(player.Id, accepted);

        public AsObject[] Pushed(PlatformAccount player) => _pushed.Where(push => push.Account == player.Id).Select(push => push.Dto).ToArray();
    }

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

    private sealed class ManualClock : TimeProvider
    {
        public DateTimeOffset Now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
