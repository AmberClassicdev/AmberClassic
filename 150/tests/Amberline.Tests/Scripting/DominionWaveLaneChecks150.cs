using System.Reflection;
using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Scripting.BuildingBlocks.Runtime;
using Amberline.Simulation.Spells.Bb;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL (1.0.0.150): a Dominion wave unit that is stunned, rooted, feared or pushed on its way walks on along its lane. Its route was dropped,
/// and it walked across the map to the enemy base (bot match, 22 December 2026). In Riot's Dominion replay (1.0.0.152, 748 wave units) none is
/// sent across the map to it.
/// </summary>
public static partial class DominionGuardianChecks
{
    [Check("dominion.150-a-stunned-or-pushed-wave-unit-keeps-its-lane", TimeoutSeconds = 600)]
    public static void AStunnedOrPushedWaveUnitKeepsItsLane()
    {
        var failures = new List<string>();
        foreach (var kind in new[] { "stun", "snare", "fear", "push", "push that outlasts its stun" })
        {
            using var match = StartMatch();
            var runtime = match.Runtime;
            var sender = match.Quests.Context.PointGuardian(SendingPoint + 2) ?? throw new InvalidOperationException("point B has a guardian");
            match.Order.Position = Offset(sender, 300.0);
            TestAssert.True(runtime.Spells.BeginCaptureChannel(match.Order, sender), "Order starts the capture of point B");
            TestAssert.True(Until(runtime, () => match.Quests.CapturePointOwners.GetValueOrDefault(SendingPoint + 1) == Team.Order, 20.0),
                "point B becomes Order's");
            Until(runtime, () => runtime.Spells.CaptureChannelTarget(match.Order) is null, 1.0);
            match.Order.Position = match.OrderHome;
            Entity? unit = null;
            TestAssert.True(Until(runtime, () =>
            {
                SuppressChaosWaves(runtime);
                unit = runtime.World.Entities.Values.FirstOrDefault(other => other.Alive && other.Team == Team.Order && other.Name == "Odin_Blue_Minion_Caster");
                return unit is not null;
            }, 120.0), "point B sends a wave");
            for (var i = 0; i < 90; i++) { SuppressChaosWaves(runtime); runtime.Tick(Step); }
            var minion = unit!;
            TestAssert.True(minion.MinionState == MinionAiState.March && minion.Waypoints.Count > 2, $"{kind}: the unit marches");
            var laneEnd = minion.Waypoints[^1];
            if (kind != "push")
            {
                var type = kind == "snare" ? BuffType.Snare : kind == "fear" ? BuffType.Fear : BuffType.Stun;
                var payload = kind == "fear"
                    ? new BuffPayload { ActionDisabled = true, MoveSpeedMult = -.4, FearOrigin = minion.Position, NextWander = runtime.Combat.CurrentTime }
                    : new BuffPayload();
                TestAssert.True(runtime.Buffs.AddBuff(minion, "WaveLaneControl", type, kind == "push that outlasts its stun" ? 0.1 : 0.6,
                    match.Order.NetId, payload, canMitigateDuration: false) is not null, $"{kind}: the control is admitted");
            }
            if (kind.StartsWith("push", StringComparison.Ordinal))
            {
                var module = (BbChampionModule)runtime.Dependencies.ChampionDispatcher.FindModule("Annie")!;
                var host = (BbSpellHost)typeof(BbChampionModule).GetProperty("Host", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(module)!;
                TestAssert.True(host.Moves.Start(minion, minion.Position + new Position2(200.0, 60.0), 600.0, 0.0, BbQueryMode.FURTHEST_WITHIN_RANGE,
                    false, false) is not null, $"{kind}: the move starts");
            }
            for (var i = 0; i < 60; i++) { SuppressChaosWaves(runtime); runtime.Tick(Step); }
            var from = minion.Position;
            for (var i = 0; i < 60; i++) { SuppressChaosWaves(runtime); runtime.Tick(Step); }
            if (minion.LaneDone) failures.Add($"{kind}: a lane left in its middle is not finished");
            if (minion.Waypoints.Count == 0 || minion.Waypoints[^1] != laneEnd)
                failures.Add($"{kind}: the unit walks to {(minion.Waypoints.Count == 0 ? "nothing" : minion.Waypoints[^1])} instead of its lane's end {laneEnd}");
            if (Distance(from, minion.Position) < 300.0) failures.Add(FormattableString.Invariant($"{kind}: the unit walks {Distance(from, minion.Position):0} in 2 s"));
        }
        TestAssert.True(failures.Count == 0, string.Join("; ", failures));
    }
}
