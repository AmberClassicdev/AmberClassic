using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation.Combat;
using Amberline.Simulation.Stats;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>A crit's missile flies at its own attack spell's speed (<see cref="HeroAttackTimings.MissileSpeedForSwing"/>).</summary>
public static class CritMissileSpeedChecks
{
    [Check("attacks.a-crit-flies-at-its-own-spells-speed")]
    public static void CritFliesAtItsOwnSpeed()
    {
        using var match = new Match("Graves", foeChampion: "Orianna");
        var hero = match.Hero;
        match.Foe.MaxHealth = match.Foe.Health = 50000.0;
        match.Foe.Position = new Position2(hero.Position.X + 500.0, hero.Position.Z);
        match.Advance(Step);
        double Flight(double crit)
        {
            hero.CritChance = 0.5;
            hero.AttackCooldown = 0.0;
            TestAssert.True(match.Runtime.Combat.QueueBasicAttack(hero, match.Foe, new AttackRolls(crit, 1.0, 1.0)), "the swing starts");
            var speed = match.Runtime.Combat.PendingHits.Single(hit => hit.SourceNetId == hero.NetId).MissileSpeed;
            match.Advance(2.0);
            return speed;
        }
        TestAssert.Equal(3000.0, Flight(1.0), "a normal shot");
        TestAssert.Equal(3400.0, Flight(0.0), "a crit");
        hero.MissileSpeed = 2500.0;
        TestAssert.Equal(2500.0, Flight(0.0), "a script's speed is kept");
    }

    /// <summary>The recordings show a sooner crit for Graves alone: every other champion's crit keeps the speed of the unit.</summary>
    [Check("attacks.only-graves-has-a-crit-speed-of-his-own")]
    public static void OnlyGravesDiffers()
    {
        var data = GameData.Default;
        var differing = new List<string>();
        foreach (var name in ChampionCatalog.PlayableNames.Order(StringComparer.Ordinal))
        {
            if (!data.HasSpell(name + "BasicAttack")) continue;
            var hero = new Entity(1, EntityKind.Hero, UnitType.Hero, Team.Order, new Position2(0, 0)) { ChampionName = name, AttackSpeedMod = 1.0 };
            HeroAttackTimings.Apply(hero, data);
            TestAssert.Equal(hero.MissileSpeed, HeroAttackTimings.MissileSpeedForSwing(hero, data, 0), name + " base attack");
            if (HeroAttackTimings.MissileSpeedForSwing(hero, data, 4) != hero.MissileSpeed) differing.Add(name);
        }
        TestAssert.Equal("Graves", string.Join(",", differing));
    }
}
