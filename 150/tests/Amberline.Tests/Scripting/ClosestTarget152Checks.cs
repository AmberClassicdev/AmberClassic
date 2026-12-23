using Amberline.Core;
using Amberline.Simulation.Combat;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT 1.0.0.150, by the project owner's decision of 23 December 2026: camp monsters fight the closest enemy, the rule of 1.0.0.152's
/// Leashed.luaobj (LuaAiInstance.Leashed152.cs).
/// </summary>
public static class ClosestTarget152Checks
{
    private static readonly Position2 Far = new(1000, 1000);

    /// <summary>Two champions of one team by a blue golem that never dies; the hero stands 300 west of it, the ally out of the way.</summary>
    private static (Match Match, Entity Golem) Camp()
    {
        var match = new Match("Garen", allyChampion: "Garen", foeChampion: "Orianna");
        match.Runtime.Waves!.AutomaticSpawningEnabled = false;
        for (var tick = 0; tick < 800 && Golem(match) is null; tick++) match.Runtime.Tick(0.25);
        var golem = Golem(match)!;
        golem.MaxHealth = golem.Health = 1e6;
        foreach (var unit in new[] { match.Hero, match.Ally, match.Foe })
        {
            unit.MaxHealth = unit.Health = 1e6;
            unit.HeroAutoAcquire = false;
            unit.Waypoints.Clear();
            unit.Position = Far;
        }
        match.Hero.Position = golem.Position + new Position2(-300, 0);
        match.Advance(0.3);
        return (match, golem);
    }

    private static Entity? Golem(Match match) => match.Runtime.World.Entities.Values.FirstOrDefault(unit =>
        unit.Kind == EntityKind.Neutral && unit.Alive && unit.Name == "AncientGolem");

    private static void Hit(Match match, Entity from, Entity monster) => TestAssert.True(
        match.Runtime.Combat.ApplyHit(from.NetId, monster.NetId, 5.0, DamageType.Physical, DamageSourceKind.Basic), "the hit lands");

    [Check("neutral.closest152-a-hit-turns-the-monster-to-a-closer-enemy")]
    public static void AHitTurnsTheMonsterToACloserEnemy()
    {
        var (match, golem) = Camp();
        using var _ = match;
        Hit(match, match.Hero, golem);
        TestAssert.Equal(match.Hero.NetId, golem.AttackTarget, "alone, the hero is taken");
        // The ally comes closer without a hit: the target only changes when the monster is hurt.
        match.Hero.Position = golem.Position + new Position2(-300, 0);
        match.Ally.Position = golem.Position + new Position2(-150, 0);
        match.Runtime.Tick(1.0 / 30);
        TestAssert.Equal(match.Hero.NetId, golem.AttackTarget, "no hit, no change");
        Hit(match, match.Hero, golem);
        TestAssert.Equal(match.Ally.NetId, golem.AttackTarget, "a hit, by anyone, gives the closest enemy the monster's attacks");
        TestAssert.Equal(1, golem.NeutralLeashCounter, "a change of target counts as one leash replacement");
    }

    [Check("neutral.closest152-an-enemy-less-than-25-closer-does-not-take-the-target")]
    public static void AnEnemyLessThan25CloserDoesNotTakeTheTarget()
    {
        var (match, golem) = Camp();
        using var _ = match;
        Hit(match, match.Hero, golem);
        match.Hero.Position = golem.Position + new Position2(-200, 0);
        match.Ally.Position = golem.Position + new Position2(-180, 0);
        Hit(match, match.Ally, golem);
        TestAssert.Equal(match.Hero.NetId, golem.AttackTarget, "20 closer is not enough");
        match.Ally.Position = golem.Position + new Position2(-170, 0);
        Hit(match, match.Ally, golem);
        TestAssert.Equal(match.Ally.NetId, golem.AttackTarget, "30 closer is");
    }

    [Check("neutral.closest152-the-monster-goes-home-after-its-changes-of-target")]
    public static void TheMonsterGoesHomeAfterItsChangesOfTarget()
    {
        var (match, golem) = Camp();
        using var _ = match;
        Hit(match, match.Hero, golem);
        var pair = new[] { match.Hero, match.Ally };
        for (var change = 1; change <= 12; change++)
        {
            var closer = pair[change % 2];
            closer.Position = golem.Position + new Position2(-150, 0);
            pair[(change + 1) % 2].Position = golem.Position + new Position2(-300, 0);
            TestAssert.Equal("engage", golem.NeutralState, $"the monster fights before change {change}");
            Hit(match, closer, golem);
            if (change <= 11) TestAssert.Equal(closer.NetId, golem.AttackTarget, $"change {change}");
        }
        TestAssert.Equal("retreat", golem.NeutralState, "the count read by the twelfth change is past 10");
    }

    [Check("neutral.closest152-a-lost-target-gives-way-to-any-enemy-near-the-camp")]
    public static void ALostTargetGivesWayToAnyEnemyNearTheCamp()
    {
        var (match, golem) = Camp();
        using var _ = match;
        match.Ally.Position = golem.Position + new Position2(-400, 0);
        Hit(match, match.Hero, golem);
        TestAssert.Equal(match.Hero.NetId, golem.AttackTarget, "the hero is the closest");
        match.Runtime.Combat.ApplyHit(match.Foe.NetId, match.Hero.NetId, 1e9, DamageType.True, DamageSourceKind.Spell);
        TestAssert.False(match.Hero.Alive, "the hero died");
        match.Advance(0.2);
        TestAssert.Equal("engage", golem.NeutralState, "the camp still has an enemy in reach");
        TestAssert.Equal(match.Ally.NetId, golem.AttackTarget, "the ally is taken though it never hit the monster");
    }
}
