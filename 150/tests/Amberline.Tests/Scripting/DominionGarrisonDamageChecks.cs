using Amberline.Core;
using Amberline.Simulation.Spells;

namespace Amberline.Tests;

/// <summary>Garrison on an enemy point: the point's hits are cut (owner's report, 18 December 2026).</summary>
public static partial class DominionGuardianChecks
{
    /// <summary>
    /// Report (owner, 18 December 2026): "Garrison on an enemy turret does not nerf it". The 1.0.0.132 tooltip: "Enemy Turret: Reduces damage
    /// dealt by 80% for 8 seconds". Spells/SummonerOdinGarrisonDebuff.luaobj does it in its BuffOnPreDealDamage (DamageAmount x 0.2 unless the
    /// damage is true damage), a hook the engine runs for the unit that deals the damage. The point's guardian deals its hits through its
    /// Spell1 (OdinGuardianSpellAttackCast), so its hit on a Chaos champion before and after Chaos garrisons the point must fall to a fifth.
    /// Written without the Crystal Scar data at hand: compiled, not yet run. The gate itself is runtime.source-buff-pre-deal-damage-runs-for-an-unbound-unit.
    /// </summary>
    [Check("dominion.garrison-on-an-enemy-point-cuts-its-hits-by-80-percent", TimeoutSeconds = 300)]
    public static void GarrisonOnAnEnemyPointCutsItsHitsBy80Percent()
    {
        using var match = StartMatch();
        Capture(match, match.Order);
        var (runtime, guardian, chaos) = (match.Runtime, match.Guardian, match.Chaos);
        match.Order.Position = match.OrderHome;
        chaos.HeroAutoAcquire = false;
        chaos.MaxHealth = chaos.Health = 1e6;

        double NextHit()
        {
            for (var tick = 0; tick < (int)Math.Round(3.0 / Step); tick++)
            {
                var before = chaos.Health;
                runtime.Tick(Step);
                if (chaos.Health < before - 1e-6) return before - chaos.Health;
            }
            return 0.0;
        }

        chaos.Position = Offset(guardian, -EnemyDistance);
        var plain = NextHit();
        TestAssert.True(plain > 1.0, $"the Order point hits the Chaos champion ({plain:F1})");

        chaos.SummonerSpells[0] = "SummonerOdinGarrison";
        chaos.SummonerCooldowns[0] = 0.0;
        var at = new Position3(guardian.Position.X, 0.0, guardian.Position.Z);
        TestAssert.True(runtime.Spells.HandleCastRequest(chaos, new SpellCastRequest(0, true, at, at, guardian.NetId), runtime.Combat.CurrentTime),
            "Chaos casts Garrison on Order's point");
        TestAssert.True(Until(runtime, () => guardian.Buffs.Any(b => b.Name == "SummonerOdinGarrisonDebuff"), 1.0), "the point holds the debuff");
        var cut = NextHit();
        TestAssert.True(cut > 0.0, "the garrisoned point still hits");
        TestAssert.Near(0.2, cut / plain, 0.02, $"the garrisoned point deals a fifth of its hit ({plain:F1} before, {cut:F1} after)");
    }
}
