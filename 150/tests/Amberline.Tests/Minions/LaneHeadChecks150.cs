using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Sessions;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL (1.0.0.150): after a fight a minion takes its lane up again even when no path reaches the lane point it left for. On the Twisted
/// Treeline a red minion that lost its target at the foot of Turret_T2_L_02 stood there for 24 s (bot match, 22 December 2026). It only
/// shows with the client's movement code (AMBERLINE_EXEHOST): on the fallback engine this check passes without the fix too.
/// </summary>
public static class LaneHeadChecks150
{
    [Check("minions.150-an-unreachable-lane-head-is-passed-over", Serial = true, TimeoutSeconds = 300)] // Serial: it sets the process's map.
    public static void AnUnreachableLaneHeadIsPassedOver()
    {
        const double step = 1.0 / 30.0;
        var map10 = GameDataPaths.Default.ForMap(GameMaps.TwistedTreeline2012);
        GameData.ConfigureDefault(map10);
        try
        {
            using var runtime = MatchRuntime.CreateProduction(NavigationGrid.Load(map10), GameData.Default, readySettleSeconds: 0.0,
                random: new SeededRandomSource(150), roster: [new(1, 0, "Enemy", "Annie", Team.Order), new(2, 1, "Ally", "Annie", Team.Chaos)],
                mapId: GameMaps.TwistedTreeline2012);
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
            var minion = runtime.Waves.SpawnFixture(Team.Chaos, MinionType.Caster, 0, "L", 0.0, 0.0);
            minion.Health = minion.MaxHealth = 100000.0;
            var enemy = runtime.Session.Participants[0].Hero!;
            enemy.Health = enemy.MaxHealth = 1000000.0;
            for (var i = 0; i < 90; i++) runtime.Tick(step);
            var head = minion.Waypoints.FindIndex(point => Math.Abs(point.X - 11084.0) < 1.0 && Math.Abs(point.Z - 9583.0) < 1.0);
            TestAssert.True(head >= 0, "the lane passes the point at the turret's foot");
            var laneEnd = minion.Waypoints[^1];

            // Where the minion of the bot match lost its target: a fight there, then the enemy leaves.
            var foot = new Position2(11106.0, 9609.0);
            minion.Position = foot;
            enemy.Position = new Position2(foot.X + 250.0, foot.Z + 60.0);
            for (var i = 0; i < 40; i++) runtime.Tick(step);
            TestAssert.True(minion.AttackTarget is not null, "the minion fights the enemy champion");
            enemy.Position = new Position2(1000.0, 7000.0);
            minion.Position = foot;
            head = minion.LaneWaypoints.FindIndex(point => Math.Abs(point.X - 11084.0) < 1.0 && Math.Abs(point.Z - 9583.0) < 1.0);
            TestAssert.True(head >= 0, "the saved lane still holds that point");
            minion.LaneWaypoints = minion.LaneWaypoints.Skip(head).ToList();
            for (var i = 0; i < 120; i++) runtime.Tick(step);

            var walked = Math.Sqrt(Math.Pow(minion.Position.X - foot.X, 2) + Math.Pow(minion.Position.Z - foot.Z, 2));
            TestAssert.True(minion.MinionState == MinionAiState.March && walked > 600.0,
                FormattableString.Invariant($"the minion is {walked:0} units on, 4 s after its target left ({minion.MinionState})"));
            TestAssert.True(minion.Waypoints.Count > 0 && minion.Waypoints[^1] == laneEnd, "the minion keeps the rest of its lane");
        }
        finally { GameData.ConfigureDefault(GameDataPaths.Default); }
    }
}
