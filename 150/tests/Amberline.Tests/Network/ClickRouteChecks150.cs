using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Network.Replication;
using Amberline.Network.Sessions;
using Amberline.Network.Transport;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests.Network;

/// <summary>
/// A click's route leaves for the clicker at once (ReplicationDelivery.SendClickRoute, the owner's choice of 21 December 2026) and once only;
/// every other client gets it with the step.
/// </summary>
public static class ClickRouteChecks150
{
    [Check("network.click-route-reaches-the-clicker-before-the-step")]
    public static void AClickRouteReachesTheClickerBeforeTheStep()
    {
        using var match = new Match("Annie", foeChampion: "Orianna");
        var hero = match.Hero;
        match.Learn(5);
        match.Foe.MaxHealth = match.Foe.Health = 50000.0;
        match.Foe.Position = new Position2(hero.Position.X + 400.0, hero.Position.Z);
        match.Ally.Position = new Position2(hero.Position.X - 150.0, hero.Position.Z - 300.0);
        var own = Observe(match, Team.Order, hero);
        var ally = Observe(match, Team.Order, match.Ally, 9002);
        match.Advance(0.5);
        var view = match.Runtime.Session.Participants[0].View;
        view.Known.Add(match.Foe.NetId);
        view.Visible.Add(match.Foe.NetId);
        var delivery = match.Runtime.Delivery;
        var observer = delivery.Observers.Single(entry => entry.HeroNetId == hero.NetId);

        int Routes(WireCapture capture, int from) => capture.Packets.Skip(from).Count(entry =>
            entry.Packet.Plaintext.Length >= 25 && entry.Packet.Plaintext.Span[0] == VisionPackets.WaypointListOpcode &&
            BinaryPrimitives.ReadUInt32LittleEndian(entry.Packet.Plaintext.Span[1..]) == hero.NetId);
        bool Click(byte order, Position2 at, uint target = 0)
        {
            var mark = delivery.QueueMark;
            var packet = ClientGameplayPackets.MoveOrder(hero.NetId, order, at, target);
            TestAssert.True(match.Runtime.Session.DispatchGameplay(1, 1, packet.Plaintext.Span, match.Runtime.Dependencies.Gameplay), $"order {order}");
            return delivery.SendClickRoute(observer, mark);
        }

        // Standing, then walking with two clicks between the same two steps.
        for (var round = 0; round < 3; round++)
        {
            var (mine, theirs) = (own.Packets.Count, ally.Packets.Count);
            TestAssert.True(Click(2, hero.Position + new Position2(0, 600 + 40 * round)), $"round {round}: the route leaves with the click");
            TestAssert.Equal(1, Routes(own, mine), $"round {round}: before the step, to the clicker");
            TestAssert.Equal(0, Routes(ally, theirs), $"round {round}: the ally waits for the step");
            var clicks = 1;
            if (round == 2)
            {
                TestAssert.True(Click(2, hero.Position + new Position2(0, 300)), "a second click before the step leaves too");
                clicks = 2;
            }
            match.Advance(Step);
            TestAssert.Equal(clicks, Routes(own, mine), $"round {round}: the step does not send it again");
            TestAssert.Equal(clicks, Routes(ally, theirs), $"round {round}: the step sends it to the ally");
            match.Advance(3 * Step);
        }

        // A click inside an uncancellable windup is held: nothing leaves, and the order comes after the cast frame as before.
        TestAssert.True(match.Cast(0, match.Foe, at: match.Foe.Position), "Disintegrate");
        TestAssert.False(Click(2, hero.Position + new Position2(0, -500)), "a click in the windup is held");
        match.Advance(1.0);

        // A click that finds other news of the hero queued waits behind it.
        delivery.Enqueue(SpellPackets.PlayAnimation(hero.NetId, "Spell1"));
        TestAssert.False(Click(2, hero.Position + new Position2(0, 500)), "the route does not overtake the hero's queued packets");
        match.Advance(Step);
    }

    /// <summary>The same over the network: the 150 client's move order (0x6F) is answered by a WaypointGroup (0x5E, channel 4) with no step between.</summary>
    [Check("network.click-route-leaves-the-network-before-the-step", Serial = true)]
    public static void AClickRouteLeavesTheNetworkBeforeTheStep()
    {
        using var runtime = MatchRuntime.CreateProduction(NavigationGrid.LoadDefault(), GameData.Default, solo: true, readySettleSeconds: 0.0);
        var session = runtime.Session;
        runtime.World.Clock.SetVirtual(0.0);
        using var network = new MatchRuntimeNetwork(runtime, new LeagueEnetHost(0, 1, 8, bindHost: "127.0.0.1"), ownsHost: true);
        using var client = new LeagueEnetHost(0, 1, 8, bindHost: "127.0.0.1");
        var groups = 0;
        var seat = session.Participants[0];
        var peer = client.Connect("127.0.0.1", network.Port, 8);
        bool Wait(Func<bool> done, int milliseconds = 5000)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (!done())
            {
                if (clock.ElapsedMilliseconds > milliseconds) return false;
                network.Pump(1, 32, flushDelivery: false);
                for (var received = client.Service(0); received.Type != LeagueEnetEventType.None; received = client.Service(0))
                    if (received.Type == LeagueEnetEventType.Receive && received.Channel == 4 &&
                        (received.Payload.Length >= 8 ? runtime.Cipher.Decrypt(received.Payload) : received.Payload)[0] == 0x5E) groups++;
            }
            return true;
        }
        TestAssert.True(Wait(() => network.ConnectionIds.Count == 1), "the client connects");
        peer.Send(0, session.BuildKeyCheck(seat.PlayerId), LeagueEnetPacketFlags.Reliable);
        client.Flush();
        TestAssert.True(Wait(() => seat.ConnectionId is not null), "the seat is authenticated");
        session.Spawn(seat.ConnectionId!.Value);
        session.MarkReady(seat.ConnectionId!.Value);
        TestAssert.True(Wait(() => session.Started), "the match starts");
        for (var step = 0; step < 30; step++) { network.Tick(Step); network.Pump(0, 32, flushDelivery: false); }
        Wait(() => false, 50);
        TestAssert.True(seat.View.Visible.Contains(seat.Hero!.NetId), "the player sees their hero");

        var hero = seat.Hero;
        var order = new byte[18];
        order[0] = 0x6F;
        BinaryPrimitives.WriteUInt32LittleEndian(order.AsSpan(1), hero.NetId);
        order[5] = 2;
        BinaryPrimitives.WriteSingleLittleEndian(order.AsSpan(6), (float)hero.Position.X + 500f);
        BinaryPrimitives.WriteSingleLittleEndian(order.AsSpan(10), (float)hero.Position.Z + 500f);
        var time = runtime.Combat.CurrentTime;
        groups = 0;
        peer.Send(1, NativeRequestWire.Encrypt(runtime.Cipher, order), LeagueEnetPacketFlags.Reliable);
        client.Flush();
        TestAssert.True(Wait(() => groups == 1, 1000), "the route comes back without a step");
        TestAssert.Equal(time, runtime.Combat.CurrentTime, "no step ran");
        network.Tick(Step);
        Wait(() => false, 50);
        TestAssert.Equal(1, groups, "the next step does not send it again");
    }
}
