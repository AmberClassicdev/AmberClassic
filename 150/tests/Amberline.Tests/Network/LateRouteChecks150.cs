using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Network.Protocol;
using Amberline.Network.Replication;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests.Network;

/// <summary>
/// 1.0.0.150: the routes of lane minions while the server is behind the wall clock. The clients walk on in wall time; the match of 22 December
/// 2026 (steps of 48 to 60 ms for 40 s, 12.9 s late, then 1.5 times too fast) made its minions jump by hundreds of units.
/// </summary>
public static class LateRouteChecks150
{
    [Check("network.route-drift-follows-the-wall-clock-of-a-late-match")]
    public static void RouteDriftFollowsTheWallClock()
    {
        // 55 ms of wall time for each 33 ms step: the clients walk 16.5 units while the server walks 10.
        var (drift, unit, sent) = Walking();
        for (var step = 1; step <= 60; step++)
        {
            unit.Position = new Position2(unit.Position.X + 10.0, unit.Position.Z);
            var before = sent.Count;
            drift.Step(Step, step * (0.055 - Step));
            if (sent.Count > before) TestAssert.Equal(unit.Position, sent[^1][0], "the route goes out again from where the server has the unit");
        }
        TestAssert.True(sent.Count is >= 8 and <= 10, $"60 steps put the clients 390 units ahead, sent back every 40 or so: {sent.Count}");

        // The debt is paid back at 1.5 times the speed: the server walks 10 units while the clients walk 6.7.
        var lateness = 60 * (0.055 - Step);
        sent.Clear();
        for (var step = 1; step <= 60; step++)
        {
            unit.Position = new Position2(unit.Position.X + 10.0, unit.Position.Z);
            drift.Step(Step, lateness - step * Step / 3.0);
        }
        TestAssert.True(sent.Count is >= 3 and <= 5, $"and put forward as the server catches up: {sent.Count}");

        // One pause, all steps owed run at once: the re-sends wait, and the server ends where the clients are.
        (drift, unit, sent) = Walking();
        drift.Step(Step, 0.8, late: true);
        unit.Position = new Position2(unit.Position.X + 10.0, unit.Position.Z);
        for (var step = 1; step <= 24; step++)
        {
            unit.Position = new Position2(unit.Position.X + 10.0, unit.Position.Z);
            drift.Step(Step, Math.Max(0.0, 0.8 - step * Step), late: step < 24);
        }
        TestAssert.Equal(0, sent.Count, "a pause that is made up for sends nothing again");
    }

    [Check("network.a-late-match-catches-up-until-its-debt-keeps-growing")]
    public static void CatchesUpUntilTheDebtKeepsGrowing()
    {
        using var match = new Match("Annie");
        var delivery = match.Runtime.Delivery;
        var now = 100.0;
        delivery.SimulationTime = () => now;
        TestAssert.False(delivery.CatchingUp, "on time");
        delivery.Behind = 0.09;
        TestAssert.False(delivery.CatchingUp, "a few steps owed are no pause");
        TestAssert.Near(0.0, delivery.Lateness, 1e-9, "and correct no drawing");

        // A pause of 0.8 s, made up for in steps of half their length.
        for (var behind = 0.8; behind > 0.1; behind -= Step / 2.0, now += Step)
        {
            delivery.Behind = behind;
            TestAssert.True(delivery.CatchingUp, $"{behind:0.00} s behind after a pause");
        }
        delivery.Behind = 0.05;
        TestAssert.False(delivery.CatchingUp, "caught up");

        // Steps of 55 ms: the debt grows without end.
        var (wall, held) = (0.0, 0.0);
        for (var behind = 0.1; behind < 5.0; behind += 0.055 - Step, now += Step)
        {
            delivery.Behind = behind;
            wall += 0.055;
            if (delivery.CatchingUp) held = wall;
        }
        TestAssert.True(held is > 1.0 and < 1.5, $"an overloaded match holds nothing for long: {held:0.00} s");
        for (var behind = 5.0; behind > 0.1; behind -= Step / 3.0, now += Step)
        {
            delivery.Behind = behind;
            TestAssert.False(delivery.CatchingUp, "nor while it pays a long debt back");
        }

        // A debt that stays: the marches go out again after CatchUpSeconds.
        delivery.Behind = 0.0;
        delivery.Behind = 0.5;
        TestAssert.True(delivery.CatchingUp, "a new pause");
        now += ReplicationDelivery.CatchUpSeconds;
        delivery.Behind = 0.5;
        TestAssert.False(delivery.CatchingUp, "still late: the clients get the routes as they come");
    }

    [Check("network.a-chaos-lane-minion-route-is-repeated-from-its-creation", Serial = true, TimeoutSeconds = 300)]
    public static void AChaosLaneMinionRouteIsRepeatedFromItsCreation()
    {
        using var match = new Match("Annie");
        var (capture, minion) = FirstChaosMinion(match);
        var from = capture.Packets.Count;
        match.Advance(2.5);
        TestAssert.True(Routes(capture, from, minion).Any(route => route.Count > 1),
            "2 s after the creation that carried its first route, it goes out again, as an Order minion's does");
    }

    /// <summary>The spawns of the Crystal Scar set Created themselves and send no route: its minions were never corrected before their first order.</summary>
    [Check("network.a-minion-made-as-created-is-followed-without-a-route-packet", Serial = true, TimeoutSeconds = 300)]
    public static void AMinionMadeAsCreatedIsFollowed()
    {
        using var match = new Match("Annie");
        var (_, minion) = FirstChaosMinion(match);
        var made = match.Runtime.World.Register(new Entity(0x40FF0001, EntityKind.Minion, UnitType.Minion, Team.Chaos, minion.Position)
        {
            Name = minion.Name, MinionType = minion.MinionType, Speed = minion.Speed,
            MaxHealth = minion.MaxHealth, Health = minion.Health, Waypoints = [.. minion.Waypoints], Created = true, Visible = true,
        });
        TestAssert.False(match.Runtime.Delivery.RouteDrift!.Follows(made), "no packet of it yet");
        match.Runtime.Delivery.Flush();
        TestAssert.True(match.Runtime.Delivery.RouteDrift!.Follows(made), "its creation is followed");
    }

    [Check("network.a-paused-match-holds-minion-marches-until-it-has-caught-up", Serial = true, TimeoutSeconds = 300)]
    public static void APausedMatchHoldsMinionMarches()
    {
        using var match = new Match("Annie");
        var (capture, _) = FirstChaosMinion(match);
        match.Advance(4.0);
        Entity[] minions = [.. match.Runtime.World.Entities.Values.Where(unit => unit.Kind == EntityKind.Minion && unit.Team == Team.Chaos && unit.Alive)];
        // 0.9 s of pause, then steps that take a third of their length: every minion's 2 s repeat falls due before the debt is paid.
        for (var round = 0; round < 3; round++)
        {
            var from = capture.Packets.Count;
            var owed = 0.9;
            for (; owed - Step > ReplicationDelivery.LateSeconds + 0.05; owed -= Step * 2.0 / 3.0)
            {
                match.Runtime.Tick(Step, owed);
                TestAssert.True(match.Runtime.Delivery.CatchingUp, $"{owed:0.00} s owed");
            }
            foreach (var minion in minions)
                TestAssert.False(Routes(capture, from, minion).Any(route => route.Count > 1), $"round {round}: no march while late");
            from = capture.Packets.Count;
            var sent = 0;
            for (var step = 0; step < 6; step++)
            {
                match.Advance(Step);
                foreach (var minion in minions.Where(unit => unit.Alive))
                    foreach (var route in Routes(capture, from, minion).Where(route => route.Count > 1))
                    {
                        sent++;
                        TestAssert.Near(0.0, Math.Sqrt(Math.Pow(route[0].X - minion.Position.X, 2) + Math.Pow(route[0].Z - minion.Position.Z, 2)), 35.0,
                            "a march starts where the minion stands");
                    }
                from = capture.Packets.Count;
            }
            if (round == 0) TestAssert.True(sent > 0, "the marches held go out once the match has caught up");
            match.Advance(1.0);
        }
    }

    /// <summary>
    /// The clients end a minion's walk when its attack arrives. The server has it stand there too, through the windup, and says so one step
    /// later, as Riot's did (CombatService.MinionSwingStop150).
    /// </summary>
    [Check("network.a-minion-whose-attack-cuts-its-walk-stops-there", Serial = true, TimeoutSeconds = 300)]
    public static void AMinionWhoseAttackCutsItsWalkStopsThere()
    {
        using var match = new Match("Annie");
        var (capture, _) = FirstChaosMinion(match);
        var cuts = 0;
        var swings = new Dictionary<uint, (Position2 At, uint? Target, int Step)>();
        for (var step = 0; step < 2400 && cuts < 3; step++)
        {
            var from = capture.Packets.Count;
            match.Advance(Step);
            foreach (var (netId, swing) in swings.ToArray())
            {
                // The windup of a lane minion is 0.3 s or more: eight steps are inside it. The stop seats it on the 2-unit lattice of the wire.
                if (step - swing.Step > 8 || match.Runtime.World.Get(netId) is not { Alive: true, ForcedMove: null } swinger || swinger.AttackTarget != swing.Target)
                {
                    swings.Remove(netId);
                    continue;
                }
                TestAssert.Near(0.0, Apart(swing.At, swinger.Position), 3.0, $"{swinger.Name} stands where it attacked, {step - swing.Step} steps later");
                foreach (var route in Routes(capture, from, swinger))
                {
                    TestAssert.Equal(1, route.Count, "no walk inside the windup");
                    TestAssert.Equal(1, step - swing.Step, "the stop leaves one step after the attack");
                    TestAssert.Near(0.0, Apart(swing.At, route[0]), 3.0, "and is where it attacked");
                    cuts++;
                }
            }
            foreach (var (_, packet) in capture.Packets.Skip(from))
            {
                var span = packet.Plaintext.Span;
                if (span.Length < 5 || span[0] is not (CombatPackets.BasicAttackOpcode or CombatPackets.BasicAttackPositionedOpcode)) continue;
                if (match.Runtime.World.Get(BinaryPrimitives.ReadUInt32LittleEndian(span[1..])) is { Kind: EntityKind.Minion, Alive: true } attacker)
                    swings[attacker.NetId] = (attacker.Position, attacker.AttackTarget, step);
            }
        }
        TestAssert.True(cuts >= 3, $"minions attack out of a walk: {cuts}");
    }

    private static double Apart(Position2 a, Position2 b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Z - b.Z, 2));

    private static (RouteDrift Drift, Entity Unit, List<IReadOnlyList<Position2>> Sent) Walking()
    {
        var clock = new GameClock();
        clock.SetVirtual(0.0);
        var world = new WorldState(clock);
        var unit = world.Register(new Entity(0x40000001, EntityKind.Hero, UnitType.Hero, Team.Order, new Position2(1000.0, 1000.0))
        {
            Speed = 300.0,
            Waypoints = [new Position2(9000.0, 1000.0)],
        });
        var sent = new List<IReadOnlyList<Position2>>();
        RouteDrift? drift = null;
        drift = new RouteDrift(world, (moved, route) =>
        {
            sent.Add(route);
            drift!.Note(VisionPackets.WaypointList(moved.NetId, route, 2));
        }) { Enabled = true };
        drift.Note(VisionPackets.WaypointList(unit.NetId, [unit.Position, new Position2(9000.0, 1000.0)], 1));
        return (drift, unit, sent);
    }

    /// <summary>A Chaos player's client, and the first lane minion of its team it got.</summary>
    private static (WireCapture Capture, Entity Minion) FirstChaosMinion(Match match)
    {
        var capture = Observe(match, Team.Chaos, match.FarFoe);
        match.Advance(1.0);
        TestAssert.True(match.Runtime.Waves!.SpawnWaveNow(match.Runtime.Combat.CurrentTime), "a wave is due");
        for (var step = 0; step < 300; step++)
        {
            match.Advance(Step);
            if (match.Runtime.World.Entities.Values.FirstOrDefault(unit =>
                    unit.Kind == EntityKind.Minion && unit.Team == Team.Chaos && unit.Created) is { } minion) return (capture, minion);
        }
        throw new InvalidOperationException("no Chaos lane minion reached its team's client");
    }

    private static List<List<Position2>> Routes(WireCapture capture, int from, Entity unit)
    {
        var routes = new List<List<Position2>>();
        foreach (var (_, packet) in capture.Packets.Skip(from))
        {
            var span = packet.Plaintext.Span;
            if (span.Length < 17 || span[0] != VisionPackets.WaypointListOpcode || BinaryPrimitives.ReadUInt32LittleEndian(span[1..]) != unit.NetId) continue;
            var route = new List<Position2>();
            for (var at = 9; at + 8 <= span.Length; at += 8)
                route.Add(new(BinaryPrimitives.ReadSingleLittleEndian(span[at..]), BinaryPrimitives.ReadSingleLittleEndian(span[(at + 4)..])));
            routes.Add(route);
        }
        return routes;
    }
}
