using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Simulation.Combat;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150 line: who keeps a champion as a target. Riot's 151 and 152 replays (same protocol as 150): under Kayle's Intervention (65
/// casts) minions, turrets and champions go on attacking her for no damage and Baron takes her as its target; in Vladimir's Sanguine Pool
/// (138 casts) nothing attacks him, a camp stops, heals 5% per half second (Leashed.luaobj) and takes him again when the pool ends.
/// </summary>
public static class BbTargetLoss150Checks
{
    [Check("scripting.150-kayle-intervention-keeps-the-dragon-on-her", TimeoutSeconds = 300)]
    public static void TheDragonKeepsAnInvulnerableKayle()
    {
        using var match = CampMatch("Kayle", "Dragon", out var dragon);
        var hero = match.Hero;
        TestAssert.Equal(hero.NetId, dragon.AttackTarget ?? 0u, "the dragon fights Kayle");
        match.Refill();
        TestAssert.True(match.Cast(3, hero), "R on herself");
        var health = hero.Health;
        var swings = Swings(match, dragon, 2.8, () =>
        {
            TestAssert.True(Buff(hero, "JudicatorIntervention") is not null, "Intervention holds");
            TestAssert.Equal(hero.NetId, dragon.AttackTarget ?? 0u, "the dragon keeps her as its target");
            TestAssert.Equal("engage", dragon.NeutralState, "and does not walk home");
            TestAssert.True(dragon.Health < dragon.MaxHealth * 0.52, "nor heals by its reset");
        });
        TestAssert.True(swings > 0, "it goes on attacking");
        TestAssert.True(hero.Health >= health, "for no damage");
    }

    [Check("scripting.150-kayle-intervention-keeps-minions-and-turrets-on-her", TimeoutSeconds = 300)]
    public static void AMinionAndATurretKeepAnInvulnerableKayle()
    {
        using var match = new Match("Kayle");
        match.Learn(3);
        match.Refill();
        var turret = match.ChaosLaneTurret;
        var hero = match.Hero;
        foreach (var other in new[] { match.Ally, match.Foe }) other.Position = new Position2(1000, 1000);
        match.Runtime.Waves!.AutomaticSpawningEnabled = false;
        hero.Position = turret.Position + new Position2(-400, -400);
        match.Advance(1.0);
        TestAssert.Equal(hero.NetId, turret.AttackTarget ?? 0u, "the turret fires at Kayle");
        TestAssert.True(match.Cast(3, hero), "R on herself");
        var combat = match.Runtime.Combat;
        TestAssert.True(combat.IsTargetable(hero, turret), "an invulnerable champion is a legal target");
        var health = hero.Health;
        match.Advance(0.5);
        health = hero.Health;
        for (var i = 0; i < 20; i++)
        {
            match.Advance(0.1);
            TestAssert.Equal(hero.NetId, turret.AttackTarget ?? 0u, "the turret keeps her");
            TestAssert.True(hero.Health >= health, "for no damage");
        }
    }

    [Check("scripting.150-vladimir-pool-resets-a-camp-until-it-ends", TimeoutSeconds = 300)]
    public static void ACampStopsAndHealsDuringSanguinePoolAndTakesHimAgain()
    {
        using var match = CampMatch("Vladimir", "Wolf", out var wolf, "GiantWolf");
        var hero = match.Hero;
        TestAssert.Equal(hero.NetId, wolf.AttackTarget ?? 0u, "the wolf fights Vladimir");
        match.Log.Name(wolf, "Wolf");
        match.Refill();
        TestAssert.True(match.Cast(1), "W");
        var cast = match.Now;
        double? again = null, ended = null;
        var heals = 0;
        for (var i = 0; i < 120; i++)
        {
            var health = wolf.Health;
            var hits = match.Log.Hits.Count;
            match.Runtime.Tick(Step);
            var pooled = Buff(hero, "VladimirSanguinePool") is not null;
            var dealt = match.Log.Hits.Count > hits ? HitsOn(match, "Wolf").Last().Dealt : 0.0;
            if (pooled && wolf.Health - health + dealt > wolf.MaxHealth * 0.04) heals++;
            if (pooled) TestAssert.True(wolf.AttackTarget is null, "no target during the pool");
            if (!pooled) ended ??= match.Now;
            if (ended is not null && wolf.AttackTarget == hero.NetId) again ??= match.Now;
        }
        TestAssert.True(wolf.Alive && ended - cast is > 1.9 and < 2.3, $"the pool lasts 2 s ({ended - cast:F2})");
        TestAssert.True(heals is 4 or 5, $"5% per half second from the start of the pool, not twice that ({heals} heals)");
        TestAssert.True(again - ended < 0.15, $"the wolf takes him again as the pool ends ({again - ended:F2} s)");
    }

    /// <summary>A champion fighting a camp's big monster, both in reach, the monster at half its health.</summary>
    private static Match CampMatch(string champion, string prefix, out Entity monster, string? other = null)
    {
        var match = new Match(champion);
        match.Learn(3);
        match.Refill();
        match.Runtime.Waves!.AutomaticSpawningEnabled = false;
        match.Ally.Position = match.Foe.Position = new Position2(1000, 1000);
        match.Runtime.Combat.RestoreClock(200.0);
        match.Runtime.Tick(0.1);
        match.Runtime.Tick(0.1);
        monster = match.Runtime.World.Entities.Values.First(unit => unit.Kind == EntityKind.Neutral && unit.Alive &&
            (unit.Name.Equals(prefix, StringComparison.OrdinalIgnoreCase) || unit.Name.Equals(other, StringComparison.OrdinalIgnoreCase)));
        var hero = match.Hero;
        hero.MaxHealth = hero.Health = 3000;
        hero.Position = monster.Position + new Position2(-150, 0);
        monster.MaxHealth = Math.Max(monster.MaxHealth, 5000.0);
        monster.Health = monster.MaxHealth * 0.5;
        TestAssert.True(match.Runtime.Combat.ApplyHit(hero.NetId, monster.NetId, 10.0, DamageType.True, DamageSourceKind.Spell), "a first hit");
        match.Advance(1.5);
        return match;
    }

    private static int Swings(Match match, Entity attacker, double seconds, Action each)
    {
        var count = 0;
        var cooldown = attacker.AttackCooldown;
        for (var elapsed = 0.0; elapsed < seconds; elapsed += Step)
        {
            match.Runtime.Tick(Step);
            if (attacker.AttackCooldown > cooldown + 0.1) count++;
            cooldown = attacker.AttackCooldown;
            each();
        }
        return count;
    }
}
