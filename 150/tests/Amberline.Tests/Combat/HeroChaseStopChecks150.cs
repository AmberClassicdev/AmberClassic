using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Network.Replication;
using Amberline.Network.Sessions;
using Amberline.Simulation.Minions;

namespace Amberline.Tests;

/// <summary>
/// Patch 150, a hero chasing what it attacks (Teddy, 20 December 2026: "auto attack en chassant quelqu'un marche mal"). Riot's 1.0.0.150
/// server (spectator replay 97b41d48, player replays 14aa14e8, 5f6e5c45, ac137bec) stopped the hero's attack on the clients (0x33, 0x02)
/// before the route that takes it after its target again, and stopped the walk (a one-point route) right after a swing that cut it.
/// These run the production composition and read the delivered bytes.
/// </summary>
public static class HeroChaseStopChecks150
{
    private const byte StopAttackOpcode = 0x39;

    [Check("combat.150-hero-route-in-its-swing-period-follows-a-stop-to-walk")]
    public static void AHeroRouteInItsSwingPeriodFollowsAStopToWalk()
    {
        using var rig = new Rig();
        var hero = rig.Hero;
        var target = rig.Enemy(new(hero.Position.X + 400.0, hero.Position.Z));
        rig.Flush();
        TestAssert.True(rig.Runtime.Combat.QueueBasicAttack(hero, target), "the attack starts");
        TestAssert.True(hero.ClientAttackArmed, "a 0x0D arms the client's attack state");
        rig.Flush();
        rig.Clear();

        // A chase: the hero keeps its target and walks after it.
        hero.AttackTarget = target.NetId;
        var away = new Position2(hero.Position.X + 300.0, hero.Position.Z + 300.0);
        rig.Runtime.Effects.SendWaypoints(hero, [hero.Position, away], rig.Runtime.World.Clock.SyncId());
        rig.Flush();
        var stop = rig.Index(packet => packet[0] == StopAttackOpcode && Unit(packet) == hero.NetId);
        var route = rig.Index(packet => IsRoute(packet, hero.NetId));
        TestAssert.True(stop >= 0, "a hero that walks while its swing plays is stopped first");
        TestAssert.True(route > stop, "the stop goes before the route, as Riot's");
        TestAssert.Equal(CombatPackets.WalkAwayFlags, rig.Packets[stop][5], "a chase's stop to walk (0x02) while the swing's period runs");
        TestAssert.False(hero.ClientAttackArmed, "the client's attack state ended");

        rig.Clear();
        rig.Runtime.Effects.SendWaypoints(hero, [hero.Position, away], rig.Runtime.World.Clock.SyncId());
        rig.Flush();
        TestAssert.Equal(-1, rig.Index(packet => packet[0] == StopAttackOpcode && Unit(packet) == hero.NetId),
            "a hero already stopped is not stopped again");
    }

    [Check("combat.150-hero-walking-away-from-its-target-gets-the-stop-after-the-hit")]
    public static void AHeroWalkingAwayFromItsTargetGetsTheStopAfterTheHit()
    {
        using var rig = new Rig();
        var hero = rig.Hero;
        var target = rig.Enemy(new(hero.Position.X + 400.0, hero.Position.Z));
        rig.Flush();
        TestAssert.True(rig.Runtime.Combat.QueueBasicAttack(hero, target), "the attack starts");
        rig.Runtime.Combat.CombatTick(hero.AttackWindup + 0.01, regenerate: false);
        hero.AttackTarget = null;
        rig.Flush();
        rig.Clear();
        rig.Runtime.Effects.SendWaypoints(hero, [hero.Position, new(hero.Position.X - 300.0, hero.Position.Z)],
            rig.Runtime.World.Clock.SyncId());
        rig.Flush();
        var stop = rig.Index(packet => packet[0] == StopAttackOpcode && Unit(packet) == hero.NetId);
        TestAssert.True(stop >= 0 && rig.Index(packet => IsRoute(packet, hero.NetId)) > stop, "the stop goes before the route");
        TestAssert.Equal(CombatPackets.StandingSwingFlags, rig.Packets[stop][5],
            "a move that left the target gets Riot's usual 0x03 (KeepAnimating, ForceSpellCast), no DestroyMissile");
    }

    [Check("combat.150-hero-route-after-its-swing-period-sends-no-stop")]
    public static void AHeroRouteAfterItsSwingPeriodSendsNoStop()
    {
        using var rig = new Rig();
        var hero = rig.Hero;
        var target = rig.Enemy(new(hero.Position.X + 400.0, hero.Position.Z));
        rig.Flush();
        TestAssert.True(rig.Runtime.Combat.QueueBasicAttack(hero, target), "the attack starts");
        TestAssert.True(hero.ClientAttackArmed, "a 0x0D arms the client's attack state");
        hero.AttackCooldown = 0.0;
        rig.Flush();
        rig.Clear();
        rig.Runtime.Effects.SendWaypoints(hero, [hero.Position, new(hero.Position.X, hero.Position.Z + 300.0)],
            rig.Runtime.World.Clock.SyncId());
        rig.Flush();
        TestAssert.Equal(-1, rig.Index(packet => packet[0] == StopAttackOpcode && Unit(packet) == hero.NetId),
            "Riot sent no stop to a hero route 2 s and more after the attack: the attack is over on the client");
    }

    [Check("combat.150-hero-swing-that-cuts-a-walk-is-followed-by-a-stop-path")]
    public static void AHeroSwingThatCutsAWalkIsFollowedByAStopPath()
    {
        using var rig = new Rig();
        var hero = rig.Hero;
        var target = rig.Enemy(new(hero.Position.X + 400.0, hero.Position.Z));
        hero.AttackCooldown = 0.0;
        hero.AttackTarget = target.NetId;
        hero.Waypoints.Clear();
        hero.Waypoints.Add(new Position2(hero.Position.X + 2000.0, hero.Position.Z));
        rig.Flush();
        rig.Clear();
        for (var step = 0; step < 3 && rig.Index(packet => IsAttack(packet, hero.NetId)) < 0; step++)
        {
            rig.Runtime.Combat.CombatTick(1.0 / 30.0, regenerate: false);
            rig.Flush();
        }
        var attack = rig.Index(packet => IsAttack(packet, hero.NetId));
        TestAssert.True(attack >= 0, "the hero swings at the target in range");
        TestAssert.Equal(-1, rig.Index(packet => IsRoute(packet, hero.NetId)), "no route in the swing's own step");
        rig.Runtime.Combat.CombatTick(1.0 / 30.0, regenerate: false);
        rig.Flush();
        var stop = rig.Index(packet => IsRoute(packet, hero.NetId) && RoutePoints(packet) == 1);
        TestAssert.True(stop > attack, "the swing that cut the walk is followed one step later by the hero's one-point route, as Riot's");
        TestAssert.Equal(0, hero.Waypoints.Count, "the server's walk ended too");
    }

    [Check("protocol.150-held-channel-3-packets-of-a-unit-leave-before-its-route")]
    public static void HeldPacketsOfAUnitLeaveBeforeItsRoute()
    {
        var stop = new byte[] { 0x33, 0x06, 0x00, 0x00, 0x40, 0x02 };
        var other = new byte[] { 0x33, 0x07, 0x00, 0x00, 0x40, 0x02 };
        var route = VisionPackets.WaypointList(0x40000006u, [new Position2(1000, 1000), new Position2(1200, 1000)], 5u);
        TestAssert.True(Patch150Batch.HeldBeforeRoute(route, [other, stop]), "the unit's held stop leaves before its route");
        TestAssert.False(Patch150Batch.HeldBeforeRoute(route, [other]), "another unit's held packet waits for the batch");
        TestAssert.False(Patch150Batch.HeldBeforeRoute(route, []), "nothing held");
        TestAssert.False(Patch150Batch.HeldBeforeRoute(CombatPackets.NpcInstantStopAttack(0x40000006u, 0x02), [stop]),
            "only a route sends the batch early");
    }

    private static uint Unit(ReadOnlySpan<byte> packet) => BinaryPrimitives.ReadUInt32LittleEndian(packet[1..]);

    private static bool IsAttack(ReadOnlySpan<byte> packet, uint netId) =>
        packet[0] is CombatPackets.BasicAttackOpcode or CombatPackets.BasicAttackPositionedOpcode && Unit(packet) == netId;

    // The routes as the observer gets them: a WaypointList of the unit (float points), or a group naming it.
    private static bool IsRoute(ReadOnlySpan<byte> packet, uint netId) =>
        packet[0] == VisionPackets.WaypointListOpcode && Unit(packet) == netId;

    private static int RoutePoints(ReadOnlySpan<byte> packet) => (packet.Length - 9) / 8;

    private sealed class Rig : IDisposable
    {
        private readonly Recording _transport = new();
        public MatchRuntime Runtime { get; }
        public Entity Hero { get; }

        public Rig()
        {
            Runtime = MatchRuntime.CreateProduction(NavigationGrid.LoadDefault(), GameData.Default,
                orderChampion: "Annie", chaosChampion: "Annie", solo: true,
                originalRosterCounts: new SessionRosterCounts(1, 0), readySettleSeconds: 0.0, minionFidelity: true);
            Runtime.World.Clock.SetVirtual(0.0);
            Runtime.Session.CreateWorld();
            TestAssert.True(Runtime.Session.Authenticate(1, Runtime.Session.BuildKeyCheck(1)) is not null, "observer authentication");
            Runtime.Session.Spawn(1);
            TestAssert.True(Runtime.Session.MarkReady(1), "observer ready");
            TestAssert.True(Runtime.Session.Start(), "session start");
            var participant = Runtime.Session.Participants.Single();
            Hero = participant.Hero ?? throw new InvalidOperationException("observer has no hero");
            Runtime.Delivery.AddObserver(new ReplicationObserver(1, Team.Order, Hero.NetId, _transport, ready: true, view: participant.View));
            Runtime.Waves!.AutomaticSpawningEnabled = false;
            Runtime.Delivery.Flush();
            // Away from the fountain, on open ground.
            Hero.Position = new Position2(7000, 7000);
            Hero.AnchorPath = [Hero.Position];
            Hero.Waypoints.Clear();
            Hero.Target = null;
        }

        public Entity Enemy(Position2 position)
        {
            var minion = Runtime.Waves!.SpawnFixture(Team.Chaos, MinionType.Melee, Runtime.World.Entities.Count, "C", 0.0, 0.0);
            minion.Position = position;
            minion.Waypoints.Clear();
            minion.Target = null;
            minion.LaneWaypoints.Clear();
            minion.AnchorPath = [position];
            minion.Health = minion.MaxHealth = 1_000_000.0;
            return minion;
        }

        public void Flush() => Runtime.Delivery.Flush();

        public void Clear() => _transport.Packets.Clear();

        public IReadOnlyList<byte[]> Packets => _transport.Packets.Select(packet => packet.Plaintext.ToArray()).ToList();

        public int Index(Func<byte[], bool> match)
        {
            var packets = Packets;
            for (var index = 0; index < packets.Count; index++)
                if (packets[index].Length >= 5 && match(packets[index])) return index;
            return -1;
        }

        public void Dispose() => Runtime.Dispose();

        private sealed class Recording : IReplicationTransport
        {
            public List<PlaintextPacket> Packets { get; } = [];
            public void Send(PlaintextPacket packet) => Packets.Add(packet);
        }
    }
}
