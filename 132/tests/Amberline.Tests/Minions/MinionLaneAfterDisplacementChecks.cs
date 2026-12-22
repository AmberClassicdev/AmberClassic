using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Simulation.Spells;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL: a lane minion pushed by a spell walks its lane again. Its AI decides as soon as the displacement's status ends, which can
/// be inside the move; the stop at the end of the move dropped that route and the minion stood in the middle of the lane (ARAM, 22 December 2026).
/// </summary>
public static partial class ChampionLiveRegressionChecks
{
    [Check("minions.a-pushed-lane-minion-walks-its-lane-again")]
    public static void PushedMinionKeepsItsLane()
    {
        const double frame = 1.0 / 30.0;
        foreach (var (champion, slot, range) in new[] { ("Janna", 3, 200.0), ("Orianna", 3, 200.0), ("Alistar", 0, 150.0), ("Alistar", 1, 300.0), ("Vayne", 2, 300.0) })
        {
            var label = $"{champion} slot {slot}";
            using var match = new Match(champion, Team.Order, enemyChampion: "Annie");
            var runtime = match.Runtime;
            runtime.Waves!.AutomaticSpawningEnabled = false;
            var hero = match.Hero(0);
            match.Hero(1).Position = new Position2(1000, 13000);
            var minion = runtime.Waves.SpawnFixture(Team.Chaos, MinionType.Melee, 0, "C", 0.0, 0.0);
            minion.Health = minion.MaxHealth = 100_000.0;
            for (var i = 0; i < 300; i++) runtime.Tick(frame);
            // It fights an enemy minion in its lane, so its lane route is saved.
            var target = runtime.Waves.SpawnFixture(Team.Order, MinionType.Melee, 1, "C", 0.0, 0.0);
            target.Health = target.MaxHealth = 100_000.0;
            target.Position = minion.Position + new Position2(-60, -60);
            hero.Position = new Position2(minion.Position.X - range, minion.Position.Z);
            for (var i = 0; i < 15; i++) runtime.Tick(frame);
            TestAssert.True(minion.AttackTarget == target.NetId && minion.LaneWaypoints.Count > 0, $"{label}: the minion fights with its lane saved");
            hero.Mana = hero.MaxMana;
            TestAssert.True(CastAt(match, hero, slot, minion.Position, minion), $"{label}: the spell casts");
            var routedInside = false;
            for (var i = 0; i < 90; i++)
            {
                runtime.Tick(frame);
                if (minion.ForcedMove is not null && target.Alive)
                {
                    // Nothing is left to fight and the status ends before the move: the minion turns back to its lane inside the move.
                    target.Health = 0;
                    target.Alive = false;
                    hero.Position = new Position2(1000, 1000);
                    foreach (var status in minion.Buffs.Where(buff => buff.Type is BuffType.Stun).ToArray()) runtime.Buffs.RemoveBuff(minion, status.Slot);
                }
                routedInside |= minion.ForcedMove is not null && minion.Waypoints.Count > 0;
            }
            TestAssert.True(routedInside, $"{label}: the minion takes its lane route inside the move");
            TestAssert.True(minion.ForcedMove is null, $"{label}: the move ended");
            TestAssert.False(minion.LaneDone, $"{label}: a lane left in its middle is not finished");
            var from = minion.Position;
            for (var i = 0; i < 60; i++) runtime.Tick(frame);
            TestAssert.True(Between(from, minion.Position) > 300.0, $"{label}: the minion walks on ({Between(from, minion.Position):0} units in 2 s)");
        }
    }

    private static bool CastAt(Match match, Entity hero, int slot, Position2 point, Entity target)
    {
        var at = new Position3(point.X, 0.0, point.Z);
        return match.Runtime.Spells.HandleCastRequest(hero, new SpellCastRequest(slot, false, at, at, target.NetId), match.Runtime.Spells.CurrentTime);
    }
}
