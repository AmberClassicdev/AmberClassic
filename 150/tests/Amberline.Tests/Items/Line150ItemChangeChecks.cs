using System.Linq;
using Amberline.Core;
using Amberline.Network.Sessions;
using Amberline.Simulation;
using Amberline.Simulation.Combat;

namespace Amberline.Tests.Items;

/// <summary>
/// The 1.0.0.132 item scripts that still run on 1.0.0.150, at the figures of the V1.0.0.150 patch notes (150/scripts/Patches/3022, 3044, 3078,
/// DeathfireGrasp, and the written Spells/ItemSlow with its 25% row). Each case is driven through the production graph.
/// </summary>
public static class Line150ItemChangeChecks
{
    private static (ItemAcceptanceFollowupChecks.ProductionFixture Fixture, Entity Holder, Entity Other) Duel(string champion, int item)
    {
        var fixture = ItemAcceptanceFollowupChecks.StartProduction(
        [
            new SessionParticipantDefinition(1, 0, "Holder", champion, Team.Order),
            new SessionParticipantDefinition(2, 1, "Other", "Orianna", Team.Chaos),
        ], random: new FixedRandomSource(0.0));
        var holder = fixture.Hero(0);
        var other = fixture.Hero(1);
        holder.HeroAutoAcquire = other.HeroAutoAcquire = false;
        holder.Position = new Position2(7000, 7000);
        other.Position = new Position2(7100, 7000);
        holder.Inventory = [new InventorySlot(item), null, null, null, null, null];
        fixture.Runtime.Tick(0.01);
        other.MaxHealth = other.Health = 100000;
        return (fixture, holder, other);
    }

    private static void Slow(string champion, int item, string row, double amount, double seconds)
    {
        var (fixture, holder, victim) = Duel(champion, item);
        using var production = fixture.Runtime;
        // The 25% roll of Phage and Trinity Force is a BuildingBlocks roll on the match's Lua stream: the next draw is 0.1.
        LuaRollSeam.Next(production.World.LuaRandom, 0.1);
        TestAssert.True(production.Combat.ApplyHit(holder.NetId, victim.NetId, 10, DamageType.Physical, DamageSourceKind.Basic), "the hit lands");
        var rows = victim.Buffs.Where(buff => buff.Name.StartsWith("Internal_") && buff.Name.EndsWith("Slow")).Select(buff => buff.Name).ToArray();
        TestAssert.Equal(row, string.Join(",", rows), $"{item} on {champion} adds {row}");
        var marker = victim.Buffs.Single(buff => buff.Name == "ItemSlow");
        TestAssert.Near(amount, marker.Payload.MoveSpeedMult, 1e-9, $"{item} on {champion} slows by {amount}");
        TestAssert.Near(seconds, marker.ExpiresAt, 0.1, $"{item} on {champion}: the marker lasts {seconds} s");
        TestAssert.Near(seconds, victim.Buffs.Single(buff => buff.Name == row).ExpiresAt, 0.1, $"{item} on {champion}: the row lasts {seconds} s");
    }

    [Check("items.line150.phage-two-seconds-and-twenty-percent-at-range")]
    public static void Phage()
    {
        Slow("Garen", 3044, "Internal_30Slow", -0.30, 2.0);
        Slow("Annie", 3044, "Internal_20Slow", -0.20, 2.0);
    }

    [Check("items.line150.trinity-force-twenty-five-percent-at-range")]
    public static void TrinityForce()
    {
        Slow("Garen", 3078, "Internal_35Slow", -0.35, 2.5);
        Slow("Annie", 3078, "Internal_25Slow", -0.25, 2.5);
    }

    [Check("items.line150.frozen-mallet-two-and-a-half-seconds")]
    public static void FrozenMallet()
    {
        Slow("Garen", 3022, "Internal_40Slow", -0.40, 2.5);
        Slow("Annie", 3022, "Internal_30Slow", -0.30, 2.5);
    }

    [Check("items.line150.deathfire-grasp-gives-no-cooldown-reduction")]
    public static void DeathfireGraspGivesNoCooldownReduction()
    {
        var (fixture, holder, _) = Duel("Annie", 3128);
        using var production = fixture.Runtime;
        TestAssert.True(holder.Buffs.Any(buff => buff.Name == "DeathfireGrasp"), "the item keeps its window buff");
        production.HeroStats.Refresh(holder);
        TestAssert.Near(0.0, holder.CooldownMod, 1e-9, "Deathfire Grasp gives no cooldown reduction in 1.0.0.150");
    }

    private sealed class FixedRandomSource(double value) : IRandomSource
    {
        public double NextDouble() => value;
    }
}
