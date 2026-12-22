using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation.Combat;
using Amberline.Simulation.Neutral;

namespace Amberline.Tests;

/// <summary>The times between two attacks of Riot's 1.0.0.150/151 replays (AttackTimer150), and the regeneration those replays replicate.</summary>
public static class AttackTimer150Checks
{
    [Check("combat.minions-and-monsters-attack-at-the-replays-period")]
    public static void MinionsAndMonstersAttackAtTheReplaysPeriod()
    {
        using var match = new BbM3.Match("Ryze");
        var world = match.Runtime.World;
        foreach (var (type, seconds) in new[]
                 {
                     (MinionType.Melee, 0.845), (MinionType.Siege, 1.040), (MinionType.Super, 1.495),
                 })
        {
            var minion = match.Runtime.Waves!.SpawnFixture(Team.Order, type, 0, "C", 0.0, 0.0);
            TestAssert.Near(seconds, AttackTimer150.Period(minion, minion.AttackPeriod, world), 1e-6, $"{minion.Name} (record {minion.AttackPeriod:0.000} s)");
        }
        foreach (var (name, seconds) in new[]
                 {
                     ("AncientGolem", 1.690), ("Golem", 1.690), ("SmallGolem", 1.690), ("LizardElder", 1.625), ("Wraith", 1.625),
                     ("LesserWraith", 1.625), ("wolf", 1.560), ("GiantWolf", 1.495), ("YoungLizard", 1.495),
                 })
        {
            var monster = new Entity(world.Allocate(UnitType.Monster), EntityKind.Neutral, UnitType.Monster, Team.Neutral, new Position2(7000, 7000)) { Name = name };
            var period = NeutralStatsCalculator.Calculate(GameData.Default, name).AttackPeriod;
            TestAssert.Near(seconds, AttackTimer150.Period(monster, period, world), 1e-6, $"{name} (record {period:0.000} s)");
        }
        foreach (var name in new[] { "Dragon", "Worm" })
        {
            var monster = new Entity(world.Allocate(UnitType.Monster), EntityKind.Neutral, UnitType.Monster, Team.Neutral, new Position2(7000, 7000)) { Name = name };
            TestAssert.Near(1.52, AttackTimer150.Period(monster, 1.52, world), 1e-9, $"{name} keeps its own period");
        }
        var caster = match.Runtime.Waves!.SpawnFixture(Team.Order, MinionType.Caster, 0, "C", 0.0, 0.0);
        TestAssert.Near(caster.AttackPeriod, AttackTimer150.Period(caster, caster.AttackPeriod, world), 1e-9, "a caster minion keeps its own period");
        var slowed = match.Runtime.Waves!.SpawnFixture(Team.Order, MinionType.Melee, 0, "C", 0.0, 0.0);
        slowed.AttackSpeedMod = 0.8;
        TestAssert.Near(1.0, AttackTimer150.Period(slowed, 1.0, world), 1e-9, "a minion whose attack speed is changed keeps its own period");
        TestAssert.Near(1.234, AttackTimer150.Period(match.Hero, 1.234, world), 1e-9, "a hero keeps its own period");
    }

    /// <summary>The lane turrets' period by the turrets standing: 24 on Summoner's Rift, one less for each that falls.</summary>
    [Check("combat.lane-turrets-fire-at-the-replays-period-for-the-turrets-standing")]
    public static void LaneTurretsFireAtTheReplaysPeriodForTheTurretsStanding()
    {
        using var match = new BbM3.Match("Ryze");
        var world = match.Runtime.World;
        var turrets = world.Entities.Values.Where(unit => unit.UnitType == UnitType.Turret).OrderBy(unit => unit.Name, StringComparer.Ordinal).ToList();
        TestAssert.Equal(24, turrets.Count, "Summoner's Rift has 24 turrets, as in the replays");
        var watched = turrets.First(TurretRules.IsLaneTurret);
        TestAssert.Near(1.2, watched.AttackPeriod, 1e-9, "the record's period");
        double[] medians = [1.299, 1.493, 1.428, 1.364, 1.299, 1.554, 1.462, 1.390, 1.300, 1.464, 1.366, 1.691, 1.561, 1.431, 1.630, 1.459, 1.300, 1.371, 1.371];
        var falling = turrets.Where(unit => unit != watched).ToList();
        for (var fallen = 0; fallen < medians.Length; fallen++)
        {
            if (fallen > 0) falling[fallen - 1].Alive = false;
            TestAssert.Near(medians[fallen], AttackTimer150.Period(watched, watched.AttackPeriod, world), 0.013, $"{24 - fallen} turrets standing");
        }
        falling[medians.Length - 1].Alive = false;
        TestAssert.Near(1.2, AttackTimer150.Period(watched, watched.AttackPeriod, world), 1e-9, "5 standing, not recorded: the record's period");
        var fountain = turrets.First(TurretRules.IsFountainTurret);
        TestAssert.Near(0.4, AttackTimer150.Period(fountain, 0.4, world), 1e-9, "a fountain keeps its own period");
    }

    /// <summary>mHPRegenRate = BaseStaticHPRegen + BaseFactorHPRegen x mMaxHP: a super minion 13.45 at 2 300, a Giant Wolf 0.5 + 0.0015 x its health.</summary>
    [Check("combat.super-minion-and-giant-wolf-regenerate-as-the-replays")]
    public static void SuperMinionAndGiantWolfRegenerateAsTheReplays()
    {
        using var match = new BbM3.Match("Ryze");
        var super = match.Runtime.Waves!.SpawnFixture(Team.Order, MinionType.Super, 0, "C", 0.0, 0.0);
        TestAssert.Near(10.0 + 0.0015 * super.MaxHealth, super.HealthRegen, 1e-6, $"a super minion of {super.MaxHealth:0} health");
        var melee = match.Runtime.Waves!.SpawnFixture(Team.Order, MinionType.Melee, 0, "C", 0.0, 0.0);
        TestAssert.Near(GameData.Default.Champion(melee.Name).HpRegen, melee.HealthRegen, 1e-9, "a melee minion has no factor");
        var wolf = NeutralStatsCalculator.Calculate(GameData.Default, "GiantWolf", healthBonus: 100.0);
        TestAssert.Near(0.5 + 0.0015 * wolf.Hp, wolf.HpRegen, 1e-6, $"a Giant Wolf of {wolf.Hp:0} health");
        var golem = NeutralStatsCalculator.Calculate(GameData.Default, "Golem");
        TestAssert.Near(0.0, golem.HpRegen, 1e-9, "a Golem has none");
    }
}
