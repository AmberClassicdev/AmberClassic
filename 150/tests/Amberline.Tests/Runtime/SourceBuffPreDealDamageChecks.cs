using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Data;
using Amberline.Simulation.Combat;
using Amberline.Simulation.Runtime;
using Amberline.Simulation.Spells.Bb;

namespace Amberline.Tests;

/// <summary>
/// Amber Classic (owner, 18 December 2026: "Garrison on an enemy turret does not nerf it"). BuffOnPreDealDamage reads the buffs the damage
/// source carries, so the combat hook hands every source to the script sinks: a hero, a bound turret, and a unit no character module binds
/// (a Crystal Scar point's guardian, spawned by an encounter). The sink here stands in for the router: it cuts a hit to a fifth when the
/// source carries SummonerOdinGarrisonDebuff, as Spells/SummonerOdinGarrisonDebuff.luaobj does. No game data is read.
/// </summary>
public static class SourceBuffPreDealDamageChecks
{
    private const string Debuff = "SummonerOdinGarrisonDebuff";

    [Check("runtime.source-buff-pre-deal-damage-runs-for-an-unbound-unit")]
    public static void SourceBuffPreDealDamageRunsForAnUnboundUnit()
    {
        var world = new WorldState();
        var hooks = new MatchGameplayHooks(world, GameData.Default, (_, _) => false) { UnitHooks = new GarrisonSink() };
        var guardian = new Entity(1, EntityKind.Turret, UnitType.Turret, Team.Order, new Position2(0.0, 0.0)) { Alive = true, Created = true };
        var hero = new Entity(2, EntityKind.Hero, UnitType.Hero, Team.Chaos, new Position2(500.0, 0.0)) { Alive = true, Created = true };
        world.Register(guardian);
        world.Register(hero);

        TestAssert.Near(100.0, hooks.ModifyDamageDealtAfterMitigation(guardian, hero, 100.0, DamageType.Physical, DamageSourceKind.Spell), 1e-9,
            "a point without the debuff deals its full hit");
        guardian.Buffs.Add(new BuffState(Debuff));
        TestAssert.Near(20.0, hooks.ModifyDamageDealtAfterMitigation(guardian, hero, 100.0, DamageType.Physical, DamageSourceKind.Spell), 1e-9,
            "an unbound point under the enemy Garrison deals a fifth of its hit");
        hero.Buffs.Add(new BuffState(Debuff));
        TestAssert.Near(20.0, hooks.ModifyDamageDealtAfterMitigation(hero, guardian, 100.0, DamageType.Physical, DamageSourceKind.Basic), 1e-9,
            "a hero's own source buff still runs");
    }

    /// <summary>Owns no unit, like the router for an encounter unit it never bound; answers BuffOnPreDealDamage from the source's buffs.</summary>
    private sealed class GarrisonSink : IBbHookSink
    {
        public double OnBuffPreDealDamage(Entity source, Entity target, double amount, DamageType type, DamageSourceKind? kind) =>
            source.Buffs.Any(buff => buff.Name == Debuff) && type != DamageType.True ? amount * 0.2 : amount;

        public void OnBuffTick(Entity unit, BuffState buff, double dt) { }
        public double OnPreDamage(Entity target, Entity? source, double amount, DamageType type, DamageSourceKind? kind) => amount;
        public void OnUnitDeath(Entity unit, uint killerNetId) { }
        public void OnLevelChanged(Entity hero) { }
        public void OnSpellCast(Entity hero, int slot, string spellName) { }
        public void OnNamedSpellCast(Entity hero, int slot, string spellName, Entity? target) { }
        public void OnBasicAttackStart(Entity attacker, Entity target) { }
        public void OnBasicAttackSent(Entity attacker, Entity target, uint missileNetId) { }
        public void OnBasicAttackHit(Entity attacker, Entity target, double rawDamage, bool attackOverride, BasicAttackOutcome outcome) { }
        public double OnPreDealDamage(Entity source, Entity target, double amount, DamageType type, DamageSourceKind? kind) => amount;
        public bool OnBeingSpellHit(Entity? source, Entity target, DamageSourceKind? kind) => true;
    }
}
