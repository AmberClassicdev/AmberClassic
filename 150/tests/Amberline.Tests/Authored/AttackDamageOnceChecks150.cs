using Amberline.Core;
using Amberline.Data;
using Amberline.Core.Buffs;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// Attack damage counted once: Akali's Crescent Slash and Miss Fortune's Bullet Time (scripts/Patches) add their attack damage in the script, so the
/// call's own ratio must not add it again; Yorick's ghouls and revenant hit champions with their whole attack damage, without the class ratio.
/// Measured on Riot's 1.0.0.150/151 replays (damage packets divided by the target's resistance).
/// </summary>
public static class AttackDamageOnceChecks150
{
    private const double Bonus = 100.0;

    private static Match Open(string champion)
    {
        var match = new Match(champion, foeChampion: "Orianna");
        match.Hero.Level = 11;
        match.Learn(3);
        match.Refill();
        match.Hero.Position = new Position2(7000, 7000);
        match.Hero.Facing = new Position2(1.0, 0.0);
        match.Foe.Position = new Position2(7150, 7000);
        match.Runtime.SpellBuffs.Add(match.Hero, "TestAttackDamage", BuffType.Internal, 999, match.Hero.NetId, new BuffPayload { AttackDamage = Bonus });
        match.Advance(0.1);
        match.Foe.Health = match.Foe.MaxHealth = 9000.0;
        return match;
    }

    private static double BaseAttack(Entity hero) => GameData.Default.StatsAtLevel(GameData.Default.Champion(hero.StatCharacterName), hero.Level).AttackDamage;

    [Check("authored150.akali-crescent-slash-takes-her-attack-damage-once")]
    public static void CrescentSlash()
    {
        using var match = Open("Akali");
        var hero = match.Hero;
        TestAssert.Near(Bonus, hero.AttackDamage - BaseAttack(hero), 0.5, "the test bonus is on her");
        TestAssert.True(match.Cast(2), "E accepted");
        match.Advance(0.6);
        var slash = HitsOn(match, "Foe").Single(hit => hit.Kind == "SpellAoe");
        TestAssert.Near(80.0 + 0.6 * hero.AttackDamage + 0.3 * hero.AbilityPower, slash.Raw, 0.5, "80 at rank 3 + 0.6 total attack damage + 0.3 ability power");
    }

    [Check("authored150.missfortune-bullet-time-takes-her-bonus-attack-damage-once")]
    public static void BulletTime()
    {
        using var match = Open("MissFortune");
        var hero = match.Hero;
        TestAssert.Near(Bonus, hero.AttackDamage - BaseAttack(hero), 0.5, "the test bonus is on her");
        TestAssert.True(match.Cast(3, at: match.Foe.Position), "R accepted");
        match.Advance(1.2);
        var waves = HitsOn(match, "Foe").Where(hit => hit.Kind == "SpellAoe").ToList();
        TestAssert.True(waves.Count >= 2, $"waves reach the foe: {waves.Count}");
        TestAssert.True(waves.All(hit => Math.Abs(hit.Raw - (125.0 + 0.45 * Bonus + 0.2 * hero.AbilityPower)) < 0.5),
            $"125 at rank 3 + 0.45 bonus attack damage + 0.2 ability power: {string.Join(", ", waves.Select(hit => R(hit.Raw)))}");
    }

    [Check("authored150.yorick-ghouls-and-revenant-hit-champions-with-their-whole-attack-damage")]
    public static void YorickPets()
    {
        using (var match = Open("Yorick"))
        {
            TestAssert.True(match.Cast(2, match.Foe), "Omen of Famine");
            var ghoul = Pet(match, EntityKind.YorickGhoul);
            match.Advance(3 * Step);
            TestAssert.Near(0.35 * match.Hero.AttackDamage, ghoul.AttackDamage, 0.01, "the Ravenous Ghoul has 0.35 of his attack damage");
            var swings = Swings(match, 3.5);
            TestAssert.True(swings.Count >= 1 && swings.All(raw => Math.Abs(raw - ghoul.AttackDamage) < 0.5 || Math.Abs(raw - 1.05 * ghoul.AttackDamage) < 0.5),
                $"each swing deals the ghoul's {R(ghoul.AttackDamage)} (x 1.05 when Yorick's passive counts it): {string.Join(", ", swings.Select(R))}");
        }
        using (var match = Open("Yorick"))
        {
            TestAssert.True(match.Cast(3, match.Hero), "Omen of Death on himself");
            var revenant = Pet(match, EntityKind.YorickRevenant);
            match.Advance(3 * Step);
            var swings = Swings(match, 4.0);
            var expected = 0.75 * revenant.AttackDamage; // rank 3
            TestAssert.True(swings.Count >= 1 && swings.All(raw => Math.Abs(raw - expected) < 0.5 || Math.Abs(raw - 1.05 * expected) < 0.5),
                $"each swing deals 0.75 of the revenant's {R(revenant.AttackDamage)}: {string.Join(", ", swings.Select(R))}");
        }
    }

    private static Entity Pet(Match match, EntityKind kind)
    {
        for (var tick = 0; tick < 90; tick++)
        {
            if (match.Runtime.World.Entities.Values.FirstOrDefault(unit => unit.Kind == kind && unit.Alive) is { } pet) return pet;
            match.Advance(Step);
        }
        throw new InvalidOperationException($"no {kind}");
    }

    private static List<double> Swings(Match match, double seconds)
    {
        var before = HitsOn(match, "Foe").Count;
        match.Advance(seconds);
        return HitsOn(match, "Foe").Skip(before).Where(hit => hit.Kind == "Proc").Select(hit => hit.Raw).ToList();
    }
}
