using System.Text;
using Amberline.Core;
using Amberline.Data;
using Amberline.Host;
using Amberline.Network.Protocol;
using Amberline.Network.Sessions;
using Amberline.Network.Transport;
using Amberline.Server;
using Amberline.Simulation;

namespace Amberline.Tests.Network;

/// <summary>NOT RETAIL (Amber addition): each seat's own encryption key (<see cref="SeatKey"/>) over the real transport.</summary>
public static class SeatKeyChecks150
{
    private const string MatchKey = "Abcd1234Efgh5678";

    /// <summary>The key a player receives opens their own seat only, before and after another player holds a seat.</summary>
    [Check("network.150-seat-keys", Serial = true)]
    public static void AKeyOpensItsOwnSeatOnly()
    {
        var runtime = MatchRuntime.CreateProduction(NavigationGrid.LoadDefault(), GameData.Default, readySettleSeconds: 0.0,
            cipher: new LegacyBlowfishCipher(Encoding.ASCII.GetBytes(MatchKey)),
            roster: [new SessionParticipantDefinition(123, 0, "Order", "Annie", Team.Order),
                new SessionParticipantDefinition(456, 1, "Chaos", "Garen", Team.Chaos)]);
        runtime.World.Clock.SetVirtual(0.0);
        runtime.Session.UseSeatKeys(MatchKey);
        using var network = new MatchRuntimeNetwork(runtime, new LeagueEnetHost(0, 8, 8, bindHost: "127.0.0.1"), ownsHost: true);
        using var client = new LeagueEnetHost(0, 8, 8, bindHost: "127.0.0.1");
        var first = runtime.Session.Participants[0];
        var second = runtime.Session.Participants[1];
        var keyOfSecond = ClientCipher(456);

        // The second player's key cannot take the first player's seat while it is free.
        Refused(SessionKeyCheck.Build(123, keyOfSecond));
        TestAssert.True(first.ConnectionId is null, "the free seat stays free");
        // Nor can the match key, which no client receives.
        Refused(SessionKeyCheck.Build(123, runtime.Cipher));
        // Nor can a player the roster does not have.
        Refused(SessionKeyCheck.Build(789, keyOfSecond));

        var owner = Connect(SessionKeyCheck.Build(123, ClientCipher(123)));
        Pump(() => first.ConnectionId is not null);
        var ownerConnection = first.ConnectionId;
        _ = Connect(SessionKeyCheck.Build(456, keyOfSecond));
        Pump(() => second.ConnectionId is not null);

        // Nor can it replace the connection of the player who holds the seat.
        Refused(SessionKeyCheck.Build(123, keyOfSecond));
        TestAssert.Equal(ownerConnection, first.ConnectionId, "the owner keeps the connection");

        // Packets of each connection are read with that seat's key: SynchVersion arms the first seat's spawn.
        var version = new byte[265];
        version[0] = 0xBA;
        Encoding.ASCII.GetBytes("Version 1.0.0.150 [PUBLIC]").CopyTo(version, 9);
        var charSelected = new byte[] { Patch150Wire.Opcode150(0xC7)!.Value, 0, 0, 0, 0 };
        owner.Send(1, ClientCipher(123).Encrypt(version), LeagueEnetPacketFlags.Reliable);
        owner.Send(1, charSelected, LeagueEnetPacketFlags.Reliable);
        client.Flush();
        Pump(() => first.Spawned);

        // The owner's own key still replaces their connection, as after a client crash.
        _ = Connect(SessionKeyCheck.Build(123, ClientCipher(123)));
        Pump(() => first.ConnectionId is not null && first.ConnectionId != ownerConnection);

        LeagueEnetPeer Connect(byte[] keyCheck)
        {
            var before = network.ConnectionIds.ToHashSet();
            var peer = client.Connect("127.0.0.1", network.Port, 8);
            Pump(() => network.ConnectionIds.Any(id => !before.Contains(id)));
            peer.Send(0, keyCheck, LeagueEnetPacketFlags.Reliable);
            client.Flush();
            return peer;
        }

        void Refused(byte[] keyCheck)
        {
            var before = network.ConnectionIds.ToHashSet();
            _ = Connect(keyCheck);
            Pump(() => network.ConnectionIds.All(before.Contains));
        }

        void Pump(Func<bool> done)
        {
            var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(10);
            while (!done())
            {
                network.Pump(1, 32, flushDelivery: false);
                network.Tick(1.0 / 30.0);
                while (client.Service(0).Type != LeagueEnetEventType.None) { }
                TestAssert.True(DateTime.UtcNow < deadline, "the loopback step finishes");
            }
        }
    }

    /// <summary>The key the host hands out opens that player's seat on the game server it started, and no other seat.</summary>
    [Check("server.150-seat-keys-real-server", Serial = true)]
    public static void TheHostAndItsGameServerAgree()
    {
        using var client = new LeagueEnetHost(0, 8, 8, bindHost: "127.0.0.1");
        var directory = Path.Combine(Path.GetTempPath(), "amberline-seat-keys-" + Guid.NewGuid().ToString("N"));
        var server = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "Amberline.Server", "release",
            OperatingSystem.IsWindows() ? "Amberline.Server.exe" : "Amberline.Server"));
        var manager = new GameManager(new HostSettings(GameData.Default.Paths.Root, server,
            FirstGamePort: 47000 + Random.Shared.Next(400), MaxGames: 1, BindAddress: "127.0.0.1"), directory) { SeatKeys = true };
        var (first, second) = (new HostGuest("air:1", "First", ""), new HostGuest("air:2", "Second", ""));
        var id = Guid.Empty;
        var port = 0;
        // The ENet client belongs to this thread, so nothing here awaits.
        try
        {
            id = manager.Create(first, new CreateGameRequest(Guid.NewGuid(),
                [new MatchPlayer("First", "Annie", Team.Order, PlayerId: 123), new MatchPlayer("Second", "Garen", Team.Chaos, PlayerId: 456)]), local: true).Id;
            Until(() => View().State == "Waiting for players", 60);
            port = View().Port;
            var (one, two) = (manager.Join(first, id, 1, local: true), manager.Join(second, id, 2, local: true));
            TestAssert.Equal(one.Key, manager.Join(first, id, 1, local: true).Key, "a reconnect receives the same key");
            TestAssert.True(one.Key != two.Key, "each seat has its own key");

            Send(two.PlayerId, two.Key);
            Until(() => View().Seats[1].Connected, 15);
            Send(one.PlayerId, two.Key);
            var wait = DateTime.UtcNow + TimeSpan.FromSeconds(3);
            while (DateTime.UtcNow < wait) Step();
            TestAssert.False(View().Seats[0].Connected, "another player's key does not open the seat");
            Send(one.PlayerId, one.Key);
            Until(() => View().Seats[0].Connected, 15);
        }
        finally { manager.DisposeAsync().AsTask().GetAwaiter().GetResult(); }

        RemoteGame View() => manager.List(first).Single(game => game.Id == id);

        void Send(int playerId, string key)
        {
            var peer = client.Connect("127.0.0.1", checked((ushort)port), 8);
            var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(10);
            while (client.Service(5).Type != LeagueEnetEventType.Connect) TestAssert.True(DateTime.UtcNow < deadline, "the server answers");
            peer.Send(0, SessionKeyCheck.Build((ulong)playerId, new LegacyBlowfishCipher(Encoding.ASCII.GetBytes(key))), LeagueEnetPacketFlags.Reliable);
            client.Flush();
        }

        void Step()
        {
            while (client.Service(0).Type != LeagueEnetEventType.None) { }
            Thread.Sleep(5);
        }

        void Until(Func<bool> done, int seconds)
        {
            var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(seconds);
            while (!done())
            {
                Step();
                TestAssert.True(DateTime.UtcNow < deadline, $"the game server gets there: {View().State} {View().Error}");
            }
        }
    }

    /// <summary>The derived keys are stable, 16 letters or digits, and different for every seat and match.</summary>
    [Check("network.150-seat-key-derivation")]
    public static void SeatKeysDifferBySeatAndMatch()
    {
        var keys = Enumerable.Range(1, 200).Select(id => SeatKey.Derive(MatchKey, (ulong)id))
            .Concat(Enumerable.Range(1, 200).Select(id => SeatKey.Derive("Abcd1234Efgh5679", (ulong)id))).ToArray();
        TestAssert.Equal(400, keys.Distinct(StringComparer.Ordinal).Count());
        TestAssert.True(keys.All(key => key.Length == 16 && key.All(char.IsAsciiLetterOrDigit)));
        TestAssert.Equal(SeatKey.Derive(MatchKey, 5), SeatKey.Derive(MatchKey, 5));
        TestAssert.False(keys.Contains(MatchKey));
    }

    private static LegacyBlowfishCipher ClientCipher(ulong playerId) => new(Encoding.ASCII.GetBytes(SeatKey.Derive(MatchKey, playerId)));
}
