using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Data;
using Amberline.Network.Sessions;
using Amberline.Simulation;
using Amberline.Simulation.Buffs;
using Amberline.Simulation.Combat;
using Amberline.Simulation.Stats;
using Amberline.Tests.Spells;

namespace Amberline.Tests;

/// <summary>Armor and magic penetration and the percent reductions of 1.0.0.150, against figures of Riot's replays.</summary>
public static class PenetrationChecks150
{
    [Check("combat.penetration-does-nothing-to-buildings-150")]
    public static void PenetrationIsForUnitsOnly()
    {
        var world = new WorldState();
        var hero = Add(world, UnitType.Hero, EntityKind.Hero, Team.Order, 0, 0);
        hero.ArmorPenetrationFlat = 25;
        hero.ArmorPenetrationPercent = 0.46;
        hero.MagicPenetrationFlat = 28.5;
        hero.MagicPenetrationPercent = 0.1;
        var combat = new CombatService(world, new CombatChecks.TestHooks(), new CombatChecks.TestTransport(), new AnnieChecks.FixedRandomSource(0.5));
        double Taken(Entity target, DamageType type)
        {
            var before = target.Health;
            TestAssert.True(combat.ApplyHit(hero.NetId, target.NetId, 241.6, type, DamageSourceKind.Spell), "the hit lands");
            return before - target.Health;
        }

        foreach (var (type, kind) in new[]
                 {
                     (UnitType.Turret, EntityKind.Turret), (UnitType.Structure, EntityKind.Inhibitor), (UnitType.Structure, EntityKind.Nexus),
                 })
        {
            // A Riot Mordekaiser (151) with 28.5 flat and 10% magic penetration: 109.82 on a turret of 120 spell block, 65.3 on one of 270.
            var building = Add(world, type, kind, Team.Chaos, 120, 120);
            TestAssert.Near(109.82, Taken(building, DamageType.Magic), 0.01, $"{kind}: the whole spell block counts");
            TestAssert.Near(109.82, Taken(building, DamageType.Physical), 0.01, $"{kind}: the whole armor counts");
            building.SpellBlock = 270;
            TestAssert.Near(65.3, Taken(building, DamageType.Magic), 0.01, $"{kind}: at 270 too");
        }

        foreach (var (type, kind) in new[] { (UnitType.Hero, EntityKind.Hero), (UnitType.Minion, EntityKind.Minion), (UnitType.Monster, EntityKind.Monster) })
        {
            var unit = Add(world, type, kind, Team.Chaos, 120, 120);
            TestAssert.Near(241.6 * 100 / (100 + (120 - 28.5) * 0.9), Taken(unit, DamageType.Magic), 1e-8, $"{kind}: flat, then percent");
            TestAssert.Near(241.6 * 100 / (100 + (120 - 25) * 0.54), Taken(unit, DamageType.Physical), 1e-8, $"{kind}: flat, then percent");
            unit.Armor = 20;
            TestAssert.Near(241.6, Taken(unit, DamageType.Physical), 1e-8, $"{kind}: penetration stops at 0 armor");
        }
    }

    [Check("stats.percent-armor-reductions-multiply-150")]
    public static void PercentArmorReductionsMultiply()
    {
        var items = new ItemCatalog(GameData.Default.Paths);
        HeroStats Calculate(params double[] percents) => HeroStatCalculator.Calculate(GameData.Default, items,
            new HeroStatsInput("Irelia", 18, new InventorySlot?[] { null, null, null, null, null, null },
                percents.Select((value, index) => new BuffState($"shred-{index}",
                    new BuffPayload { ArmorMult = value, SpellBlockMult = value }, expiresAt: 100.0)).ToArray()));
        var whole = Calculate();
        // Riot (151): an Irelia already under Jayce's reduction goes from 147.73 to 125.57 armor when Xin Zhao's 15% lands, x 0.85.
        TestAssert.Near(whole.Armor * 0.9 * 0.85, Calculate(-0.1, -0.15).Armor, 1e-9, "two armor reductions multiply");
        TestAssert.Near(whole.SpellBlock * 0.75, Calculate(-0.1, -0.15).SpellBlock, 1e-9, "two spell block reductions add");
        TestAssert.Near(0.0, Calculate(-1.5).Armor, 1e-9, "no reduction passes the whole armor");

        var world = new WorldState();
        var monster = Add(world, UnitType.Monster, EntityKind.Monster, Team.Neutral, 100, 100);
        foreach (var (name, value) in new[] { ("first", -0.1), ("second", -0.15) })
            monster.Buffs.Add(new BuffState(name, new BuffPayload { ArmorMult = value, SpellBlockMult = value }, expiresAt: 100.0));
        BuffLifecycle.IncreaseNpcBaseResistances(monster, 0, 0);
        TestAssert.Near(76.5, monster.Armor, 1e-9, "the same on a monster's armor");
        TestAssert.Near(75.0, monster.SpellBlock, 1e-9, "and on its spell block");
    }

    private static Entity Add(WorldState world, UnitType type, EntityKind kind, Team team, double armor, double spellBlock) =>
        world.Register(new Entity(world.Allocate(type), kind, type, team, new(7000, 7000))
            { Health = 100000, MaxHealth = 100000, Armor = armor, SpellBlock = spellBlock });
}
