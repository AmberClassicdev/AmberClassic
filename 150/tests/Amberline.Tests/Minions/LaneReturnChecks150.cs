using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Sessions;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL (1.0.0.150): a lane minion that has fought off its lane takes its lane up again where it stands. It walked back to points it had left
/// behind, up to several thousand units, before it came forward again (27 December 2026).
/// </summary>
public static class LaneReturnChecks150
{
    private const double Step = 1.0 / 30.0;
    // How far behind the minion on its lane a way back may lead: the way round a turret or an ally.
    private const double Behind = 300.0;

    [Check("minions.150-a-second-return-to-the-lane-does-not-go-back-to-the-first", Serial = true, TimeoutSeconds = 120)] // Serial: it sets the process's map.
    public static void ASecondReturnDoesNotGoBackToTheFirst() => WithLane(GameMaps.Normal, Team.Chaos, "L", (runtime, minion, bait) =>
    {
        // Drawn off beside its lane, let go, and drawn on down the lane before it has walked its way back.
        PutOnLane(runtime, minion, new Position2(8100, 13496));
        DrawOffAndLetGo(runtime, minion, bait, new Position2(7587, 13039));
        for (var x = 7387.0; x > 5400.0; x -= 200.0) DrawTo(runtime, minion, bait, new Position2(x, 13035));
        DrawOffAndLetGo(runtime, minion, bait, new Position2(5409, 13035));
        ExpectWayForward(runtime, minion);
    });

    // The places at which a minion stands to hit the turret.
    [Check("minions.150-a-fallen-turret-does-not-send-its-attackers-back", Serial = true, TimeoutSeconds = 120)] // Serial: it sets the process's map.
    public static void AFallenTurretDoesNotSendItsAttackersBack() => WithLane(GameMaps.Normal, Team.Chaos, "C", (runtime, minion, _) =>
        FellTurret(runtime, minion, "Turret_T1_C_05", new Position2(5589, 6367)));

    [Check("minions.150-a-fallen-treeline-turret-does-not-send-its-attackers-back", Serial = true, TimeoutSeconds = 120)] // Serial: it sets the process's map.
    public static void AFallenTreelineTurretDoesNotSendItsAttackersBack() => WithLane(GameMaps.TwistedTreeline2012, Team.Order, "R", (runtime, minion, _) =>
        FellTurret(runtime, minion, "Turret_T2_R_02", new Position2(10544, 4785)));

    private static void FellTurret(MatchRuntime runtime, Entity minion, string name, Position2 at)
    {
        var turret = runtime.World.Entities.Values.Single(unit => unit.UnitType is UnitType.Turret && unit.Name.StartsWith(name, StringComparison.Ordinal));
        PutOnLane(runtime, minion, at);
        for (var i = 0; i < 30 && minion.AttackTarget != turret.NetId; i++) runtime.Tick(Step);
        TestAssert.True(minion.AttackTarget == turret.NetId, $"the minion turns on {name}");
        minion.Position = at;
        minion.Waypoints = [];
        turret.Health = 1.0;
        for (var i = 0; i < 300 && minion.MinionState != MinionAiState.March; i++) runtime.Tick(Step);
        TestAssert.True(!turret.Alive && minion.MinionState == MinionAiState.March && minion.Waypoints.Count > 1, $"the minion marches on once {name} is down");
        ExpectWayForward(runtime, minion);
    }

    private static void WithLane(int mapId, Team team, string lane, Action<MatchRuntime, Entity, Entity> play)
    {
        var map = GameDataPaths.Default.ForMap(mapId);
        GameData.ConfigureDefault(map);
        try
        {
            using var runtime = MatchRuntime.CreateProduction(NavigationGrid.Load(map), GameData.Default, readySettleSeconds: 0.0,
                random: new SeededRandomSource(150), roster: [new(1, 0, "Order", "Annie", Team.Order), new(2, 1, "Chaos", "Annie", Team.Chaos)], mapId: mapId);
            runtime.World.Clock.SetVirtual(0.0);
            runtime.Session.CreateWorld();
            for (var id = 1; id <= 2; id++)
            {
                TestAssert.True(runtime.Session.Authenticate(id, runtime.Session.BuildKeyCheck((ulong)id)) is not null, "authenticate");
                runtime.Session.Spawn(id);
                TestAssert.True(runtime.Session.MarkReady(id), "ready");
                runtime.Session.Participants[id - 1].Hero!.HeroAutoAcquire = false;
            }
            TestAssert.True(runtime.Session.Start(), "start");
            runtime.Waves!.AutomaticSpawningEnabled = false;
            var bait = runtime.Session.Participants[team == Team.Order ? 1 : 0].Hero!;
            var minion = runtime.Waves.SpawnFixture(team, MinionType.Melee, 0, lane, 0.0, 0.0);
            minion.Health = minion.MaxHealth = bait.Health = bait.MaxHealth = 100_000.0;
            for (var i = 0; i < 30; i++) runtime.Tick(Step);
            TestAssert.True(minion.MinionState == MinionAiState.March && minion.Waypoints.Count > 2, "the minion marches");
            play(runtime, minion, bait);
        }
        finally
        {
            GameData.ConfigureDefault(GameDataPaths.Default);
        }
    }

    private static void PutOnLane(MatchRuntime runtime, Entity minion, Position2 at)
    {
        var route = runtime.Waves!.LaneRoute(minion.Team, minion.MinionLane!);
        var here = Along(route, at);
        minion.Position = at;
        minion.Waypoints = route.Where(point => Along(route, point) > here + 1.0).ToList();
        minion.AnchorPath = minion.Waypoints.Prepend(at).ToList();
    }

    /// <summary>The minion fights the champion at a point off its route.</summary>
    private static void DrawTo(MatchRuntime runtime, Entity minion, Entity bait, Position2 at)
    {
        bait.Position = new Position2(at.X, at.Z + 60.0);
        minion.Position = at;
        for (var i = 0; i < 30 && minion.AttackTarget != bait.NetId; i++) runtime.Tick(Step);
        TestAssert.True(minion.AttackTarget == bait.NetId, $"the minion turns on the champion at {at}");
        minion.Position = at;
    }

    private static void DrawOffAndLetGo(MatchRuntime runtime, Entity minion, Entity bait, Position2 at)
    {
        DrawTo(runtime, minion, bait, at);
        // The champion is gone: the minion takes its lane up again.
        bait.Position = new Position2(-20_000, -20_000);
        for (var i = 0; i < 150 && minion.MinionState != MinionAiState.March; i++) runtime.Tick(Step);
        TestAssert.True(minion.MinionState == MinionAiState.March && minion.Waypoints.Count > 1, $"the minion let go at {at} marches again");
    }

    private static void ExpectWayForward(MatchRuntime runtime, Entity minion)
    {
        var route = runtime.Waves!.LaneRoute(minion.Team, minion.MinionLane!);
        var here = Along(route, minion.Position);
        var back = here - minion.Waypoints.Min(point => Along(route, point));
        TestAssert.True(back < Behind, FormattableString.Invariant($"the way back to the lane leads {back:0} units behind the minion"));
        TestAssert.True(minion.Waypoints[^1] == route[^1], "the way back keeps the rest of the lane");
        for (var i = 0; i < 180; i++)
        {
            runtime.Tick(Step);
            var lost = here - Along(route, minion.Position);
            TestAssert.True(lost < Behind, FormattableString.Invariant($"the minion walks {lost:0} units back"));
        }
        var walked = Along(route, minion.Position) - here;
        TestAssert.True(walked > 1000.0, FormattableString.Invariant($"the minion is {walked:0} units on after 6 s"));
    }

    /// <summary>How far along the lane its point nearest to a position lies.</summary>
    private static double Along(IReadOnlyList<Position2> route, Position2 position)
    {
        var (nearest, along, walked) = (double.MaxValue, 0.0, 0.0);
        for (var i = 1; i < route.Count; i++)
        {
            var (leg, to) = (route[i] - route[i - 1], position - route[i - 1]);
            var length = Math.Sqrt(leg.X * leg.X + leg.Z * leg.Z);
            if (length < 1e-6) continue;
            var part = Math.Clamp((to.X * leg.X + to.Z * leg.Z) / (length * length), 0.0, 1.0);
            var (x, z) = (to.X - part * leg.X, to.Z - part * leg.Z);
            if (x * x + z * z < nearest) (nearest, along) = (x * x + z * z, walked + part * length);
            walked += length;
        }
        return along;
    }
}
