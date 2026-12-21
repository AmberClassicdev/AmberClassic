using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Network.Protocol;
using Amberline.Data;

namespace Amberline.Tests;

/// <summary>
/// Recorded 1.0.0.132 games (20 Summoner's Rift games, 20 December 2026): a champion's walk after a swing has a stop-attack (0x39) between
/// the swing and the walk (8 380 of 8 440 cases when it goes back to the same target, 25 159 of 25 404 otherwise), and a champion that swings
/// while its route is still being walked gets a one-point route (a stop) after the swing (18 285 of 25 172 swings). Each check runs a
/// production <c>MatchRuntime</c> and reads the bytes a client was sent.
/// </summary>
public static partial class ChampionLiveRegressionChecks
{
    private static int ChaseIndexOf(IReadOnlyList<PlaintextPacket> packets, Entity unit, Func<PlaintextPacket, bool> match, int from = 0)
    {
        for (var index = from; index < packets.Count; index++)
            if (packets[index].Plaintext.Length >= 5 &&
                BinaryPrimitives.ReadUInt32LittleEndian(packets[index].Plaintext.Span[1..]) == unit.NetId && match(packets[index]))
                return index;
        return -1;
    }

    private static int ChaseRoutePoints(PlaintextPacket packet) =>
        packet.Plaintext.Span[0] == VisionPackets.WaypointListOpcode ? (packet.Plaintext.Length - 9) / 8 : -1;

    [Check("movement.132-a-champion-walk-after-a-swing-stops-the-attack-first")]
    public static void AChampionWalkAfterASwingStopsTheAttackFirst()
    {
        using var match = new Match("Annie", Team.Order);
        var runtime = match.Runtime;
        var hero = match.Hero(0); var enemy = match.Hero(1);
        hero.AttackTarget = enemy.NetId;
        TestAssert.True(runtime.Combat.QueueBasicAttack(hero, enemy), "the swing starts");
        runtime.Combat.CombatTick(hero.AttackWindup + 0.01, regenerate: false);
        runtime.Delivery.Flush();
        TestAssert.True(hero.ClientAttackArmed, "the client is in the swing");
        match.Clear();

        match.Move(0, hero.Position + new Position2(-600, 0));
        var packets = match.Captures[0].Packets;
        var stop = ChaseIndexOf(packets, hero, packet => Opcode(packet) == N2StopAttackOpcode);
        var walk = ChaseIndexOf(packets, hero, packet => ChaseRoutePoints(packet) > 1);
        TestAssert.True(walk >= 0, "the walk is sent");
        TestAssert.True(stop >= 0 && stop < walk, "the stop-attack comes before the walk");
        TestAssert.False(hero.ClientAttackArmed, "the stop ended the client's attack state");

        match.Clear();
        match.Move(0, hero.Position + new Position2(-600, 300));
        TestAssert.Equal(0, N2Stops(match, 0, hero).Count, "a second walk sends no second stop");
    }

    [Check("movement.132-a-champion-that-swings-while-walking-is-stopped-after-the-swing")]
    public static void AChampionThatSwingsWhileWalkingIsStoppedAfterTheSwing()
    {
        var (start, heading) = OpenPursuitCorridor(NavigationGrid.LoadDefault(), 1500.0);
        Position2 Along(double distance) => new(start.X + heading.X * distance, start.Z + heading.Z * distance);
        using var match = new Match("Annie", Team.Order, enemyChampion: "Ezreal");
        var runtime = match.Runtime;
        var hero = match.Hero(0); var enemy = match.Hero(1);
        hero.Position = Along(0.0);
        enemy.Position = Along(1000.0);
        runtime.Delivery.Flush();
        match.Clear();
        SendHeroOrder(match, 3, enemy.Position, enemy.NetId);
        var swing = -1;
        for (var step = 0; step < 120 && swing < 0; step++)
        {
            runtime.Tick(1.0 / 30.0);
            runtime.Delivery.Flush();
            swing = ChaseIndexOf(match.Captures[0].Packets, hero, packet => Opcode(packet) is N2BasicAttackOpcode or 0x1D);
        }
        TestAssert.True(swing >= 0, "the champion swings");
        var walk = ChaseIndexOf(match.Captures[0].Packets, hero, packet => ChaseRoutePoints(packet) > 1);
        TestAssert.True(walk >= 0 && walk < swing, "the champion walked to its target before the swing");
        TestAssert.Equal(-1, ChaseIndexOf(match.Captures[0].Packets, hero, packet => ChaseRoutePoints(packet) == 1, walk + 1),
            "no stop shares the swing's flush");
        runtime.Tick(1.0 / 30.0);
        runtime.Delivery.Flush();
        var stopAfter = ChaseIndexOf(match.Captures[0].Packets, hero, packet => ChaseRoutePoints(packet) == 1, swing + 1);
        TestAssert.True(stopAfter > swing, "a one-point route (a stop) follows the swing of a walking champion on the next step");
        TestAssert.Equal(0, hero.Waypoints.Count, "the champion stands while it swings");
    }
}
