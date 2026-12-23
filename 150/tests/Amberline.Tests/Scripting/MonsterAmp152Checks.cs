using Amberline.Core;
using Amberline.Simulation.Combat;
using Amberline.Simulation.Minions;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT 1.0.0.150, by the project owner's decision of 23 December 2026: monsters' attacks deal 50% more damage to anything but a champion,
/// the 1.0.0.152 rule (CombatRules.MonsterAmp152.cs).
/// </summary>
public static class MonsterAmp152Checks
{
    private static (Match Match, Entity Golem, Entity Minion) Fight()
    {
        var match = new Match("Garen", allyChampion: "Garen", foeChampion: "Orianna");
        match.Runtime.Waves!.AutomaticSpawningEnabled = false;
        Entity? golem = null;
        for (var tick = 0; tick < 800 && golem is null; tick++)
        {
            match.Runtime.Tick(0.25);
            golem = match.Runtime.World.Entities.Values.FirstOrDefault(unit =>
                unit.Kind == EntityKind.Neutral && unit.Alive && unit.Name == "AncientGolem");
        }
        TestAssert.True(golem is not null, "the golem spawned");
        var minion = match.Runtime.Waves.SpawnFixture(match.Hero.Team, MinionType.Melee, 0, "C", 0.0, 0.0);
        foreach (var unit in new[] { match.Hero, minion })
        {
            unit.MaxHealth = unit.Health = 1e6;
            unit.Armor = 0.0;
        }
        return (match, golem!, minion);
    }

    private static double Hit(Match match, Entity from, Entity target, DamageType type = DamageType.Physical,
        DamageSourceKind kind = DamageSourceKind.Basic)
    {
        target.Armor = 0.0;
        var before = target.Health;
        TestAssert.True(match.Runtime.Combat.ApplyHit(from.NetId, target.NetId, 100.0, type, kind), "the hit lands");
        return before - target.Health;
    }

    [Check("neutral.amp152-an-attack-deals-half-as-much-again-to-a-non-champion")]
    public static void AnAttackDealsHalfAsMuchAgainToANonChampion()
    {
        var (match, golem, minion) = Fight();
        using var _ = match;
        TestAssert.Near(150.0, Hit(match, golem, minion), 1e-6, "minion");
        TestAssert.Near(100.0, Hit(match, golem, match.Hero), 1e-6, "champion");
    }

    [Check("neutral.amp152-only-the-attack-of-a-living-monster-is-raised")]
    public static void OnlyTheAttackOfALivingMonsterIsRaised()
    {
        var (match, golem, minion) = Fight();
        using var _ = match;
        TestAssert.Near(100.0, Hit(match, golem, minion, DamageType.True, DamageSourceKind.SpellPersist), 1e-6, "the Dragon's burn is not an attack");
        TestAssert.Near(100.0, Hit(match, golem, minion, DamageType.True, DamageSourceKind.Spell), 1e-6, "nor is a spell");
        TestAssert.Near(1.0, CombatRules.MonsterAttackAmp152(match.Foe, minion), 1e-9, "a champion's attack is not raised");
        match.Runtime.Combat.ApplyHit(match.Hero.NetId, golem.NetId, 1e9, DamageType.True, DamageSourceKind.Spell);
        TestAssert.False(golem.Alive, "the golem died");
        TestAssert.Near(1.0, CombatRules.MonsterAttackAmp152(golem, minion), 1e-9, "a hit that lands after the monster died");
    }

    [Check("neutral.amp152-the-monsters-of-the-1.0.0.152-scripts-have-it")]
    public static void TheMonstersOfThe152ScriptsHaveIt()
    {
        var (match, golem, minion) = Fight();
        using var _ = match;
        foreach (var (name, amp) in new[]
                 {
                     ("LizardElder", 1.5), ("YoungLizard", 1.5), ("GiantWolf", 1.5), ("wolf", 1.5), ("Wraith", 1.5), ("LesserWraith", 1.5),
                     ("Golem", 1.5), ("SmallGolem", 1.5), ("Dragon", 1.5), ("Worm", 1.5),
                     ("TT_NWolf", 1.0), ("TT_NGolem", 1.0), ("TT_NWraith", 1.0), ("TT_Spiderboss", 1.0),
                 })
        {
            golem.Name = name;
            TestAssert.Near(amp, CombatRules.MonsterAttackAmp152(golem, minion), 1e-9, name);
        }
    }
}
