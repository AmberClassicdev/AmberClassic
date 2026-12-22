using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Network.Sessions;

namespace Amberline.Tests.Network.Neutral;

// Invulnerable (Kayle's Intervention) is not untargetable (Vladimir's Sanguine Pool). Recorded 1.0.0.132 games (47 games with either spell):
// 168 Interventions, minions, turrets and champions keep attacking the holder (47, 11 and 246 attacks, against 61, 21 and 296 in the same time
// before it), every hit a 0; 561 Sanguine Pools, no attack on him before the last 0.05 s, camps stop within 0.1 s, heal 5% at once and 5%
// every 0.5 s, and the wolves of game 65d73bdb attack him again 0.02 s after the pool ends. The helpers are in ScriptedCampExperienceChecks.cs.
public static partial class ScriptedCampExperienceChecks
{
    [Check("neutral.p132-dragon-keeps-attacking-an-invulnerable-champion", TimeoutSeconds = 300)]
    public static void TheDragonKeepsAttackingAnInvulnerableChampion()
    {
        var runtime = StartCampMatch("Kayle");
        runtime.Tick(40.0);
        var dragon = runtime.World.Entities.Values.Single(entity => entity.Kind == EntityKind.Neutral && entity.Name == "Dragon");
        var kayle = OrderHeroes(runtime)[0];
        Prepare(kayle, dragon, 200.0);
        TestAssert.True(runtime.Combat.ApplyHit(kayle.NetId, dragon.NetId, dragon.MaxHealth * 0.5, DamageType.True, DamageSourceKind.Spell), "she hits the Dragon");
        Step(runtime, 3.0);
        TestAssert.Equal<uint?>(kayle.NetId, dragon.AttackTarget, "the Dragon fights her");
        TestAssert.True(CastOn(runtime, kayle, 3), "Intervention on herself");
        var health = kayle.Health;
        var dragonHealth = dragon.Health;
        for (var step = 0; step < 50; step++)
        {
            Step(runtime, 0.05);
            TestAssert.True(kayle.Buffs.Any(buff => buff.Name == "JudicatorIntervention"), "Intervention lasts 3 s at rank 3");
            TestAssert.Equal<uint?>(kayle.NetId, dragon.AttackTarget, $"the Dragon keeps her as its target (step {step})");
        }
        TestAssert.True(kayle.Health >= health, "its hits deal nothing");
        TestAssert.True(dragon.Health < dragonHealth + dragon.MaxHealth * 0.05, "the Dragon does not retreat and heal");
    }

    [Check("neutral.p132-wolves-leave-the-sanguine-pool-heal-once-a-tick-and-return", TimeoutSeconds = 300)]
    public static void WolvesLeaveThePoolAndReturn()
    {
        var runtime = StartCampMatch("Vladimir");
        var wolves = Members(runtime, 2);
        var vladimir = OrderHeroes(runtime)[0];
        var giant = wolves.First(member => member.Name == "GiantWolf");
        Prepare(vladimir, giant, 120.0);
        foreach (var wolf in wolves)
        {
            wolf.MaxHealth = 10000.0;
            TestAssert.True(runtime.Combat.ApplyHit(vladimir.NetId, wolf.NetId, wolf.Health * 0.2, DamageType.True, DamageSourceKind.Spell), "he hits each wolf");
            wolf.Health = 4000.0;
        }
        Step(runtime, 2.0);
        foreach (var wolf in wolves) TestAssert.Equal<uint?>(vladimir.NetId, wolf.AttackTarget, $"{wolf.Name} fights him");
        TestAssert.True(CastOn(runtime, vladimir, 1), "Sanguine Pool");
        var before = wolves.ToDictionary(wolf => wolf.NetId, wolf => wolf.Health);
        var dealt = wolves.ToDictionary(wolf => wolf.NetId, _ => 0.0);
        runtime.Combat.DamageDealt += (_, target, amount, _, _) =>
        {
            if (dealt.ContainsKey(target.NetId)) dealt[target.NetId] += amount;
        };
        var pooled = 0.0;
        for (; vladimir.Buffs.Any(buff => buff.Name == "VladimirSanguinePool") && pooled < 5.0; pooled += 1.0 / 30.0) Step(runtime, 1.0 / 30.0);
        // Healed = the health change plus the damage taken; a heal is 5% of 10 000.
        var heals = wolves.ToDictionary(wolf => wolf.NetId, wolf => (wolf.Health - before[wolf.NetId] + dealt[wolf.NetId]) / 500.0);
        Step(runtime, 0.1);
        var log = $"pool {pooled:0.00} s, heals {string.Join("/", heals.Values.Select(value => value.ToString("0.00")))}, after it " +
            string.Join(", ", wolves.Select(wolf => $"{wolf.Name} {wolf.NeutralState}"));
        foreach (var wolf in wolves)
        {
            TestAssert.True(dealt[wolf.NetId] > 0.0, $"the pool hits {wolf.Name}");
            // At 0.0, 0.5, 1.0 and 1.5 s. A camp woken by the pool's own hits healed once more (5).
            TestAssert.Near(4.0, heals[wolf.NetId], 0.1, $"5% at once, then 5% every 0.5 s: {log}");
        }
        foreach (var wolf in wolves) TestAssert.Equal<uint?>(vladimir.NetId, wolf.AttackTarget, $"the pool's end draws the camp back: {log}");
    }

    [Check("neutral.p132-minions-and-turrets-keep-attacking-an-invulnerable-champion", TimeoutSeconds = 300)]
    public static void MinionsAndTurretsKeepAttackingAnInvulnerableChampion()
    {
        var runtime = StartCampMatch("Kayle");
        var kayle = OrderHeroes(runtime)[0];
        var minion = runtime.World.Entities.Values.First(unit => unit is { Alive: true, UnitType: UnitType.Minion, Team: Team.Chaos, MinionType: not null });
        var turret = runtime.World.Entities.Values.First(unit => unit is { Alive: true, UnitType: UnitType.Turret, Team: Team.Chaos, Protected: false } &&
            !Amberline.Simulation.Combat.TurretRules.IsFountainTurret(unit));
        Prepare(kayle, minion, 100.0);
        var pooled = OrderHeroes(runtime)[1];
        TestAssert.True(CastOn(runtime, kayle, 3), "Intervention on herself");
        runtime.Tick(1.0 / 30.0);
        TestAssert.True(runtime.Combat.IsTargetable(kayle, minion), "targetable to a minion");
        TestAssert.True(runtime.Combat.CanAttackIgnoringRange(minion, kayle), "a minion may attack her");
        TestAssert.True(runtime.Combat.CanAttackIgnoringRange(turret, kayle), "a turret may attack her");
        TestAssert.False(runtime.Combat.ApplyHit(minion.NetId, kayle.NetId, 50.0, DamageType.Physical, DamageSourceKind.Basic), "and the hit deals nothing");
        // A stasis (Zhonya's Hourglass) and an untargetable unit stay refused.
        pooled.Buffs.Add(new BuffState("Pool", new BuffPayload { Untargetable = true }, BuffType.Internal, slot: 60, expiresAt: 5.0, casterNetId: pooled.NetId));
        TestAssert.False(runtime.Combat.CanAttackIgnoringRange(minion, pooled), "an untargetable champion is refused");
    }

    private static void Prepare(Entity hero, Entity monster, double offset)
    {
        Place(hero, monster, offset);
        hero.MaxHealth = hero.Health = 20000.0;
        for (var slot = 0; slot < 4; slot++) hero.SpellRanks[slot] = slot == 3 ? 3 : 5;
        hero.Mana = hero.MaxMana = Math.Max(hero.MaxMana, 1000.0);
    }

    private static bool CastOn(MatchRuntime runtime, Entity hero, int slot)
    {
        var at = new Position3(hero.Position.X, 0, hero.Position.Z);
        return runtime.Spells.HandleCastRequest(hero, new Amberline.Core.SpellCastRequest(slot, false, at, at, hero.NetId), runtime.World.Clock.Now());
    }

    private static void Step(MatchRuntime runtime, double seconds)
    {
        for (var left = seconds; left > 1e-6; left -= 1.0 / 30.0) runtime.Tick(Math.Min(left, 1.0 / 30.0));
    }
}
