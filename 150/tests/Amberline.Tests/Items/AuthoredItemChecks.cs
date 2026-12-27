using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Network.Replication;
using Amberline.Network.Sessions;
using Amberline.Simulation;
using Amberline.Simulation.Buffs;
using Amberline.Simulation.Combat;
using Amberline.Simulation.Items;
using Amberline.Simulation.Movement;
using Amberline.Simulation.Neutral;
using Amberline.Simulation.Spells;
using Amberline.Simulation.Stats;

namespace Amberline.Tests.Items;

/// <summary>
/// The 1.0.0.150 items written for Amberline (150/scripts/Items): the release ships them with no script and none of the older releases has
/// one. These drive the production graph the way the item runtime checks do and read what each written script is meant to do.
/// </summary>
public static class AuthoredItemChecks
{
    private static (ItemAcceptanceFollowupChecks.ProductionFixture Fixture, Entity Holder, Entity Other) Duel(int holderItem, int otherItem = 0)
    {
        var fixture = ItemAcceptanceFollowupChecks.StartProduction(
        [
            new SessionParticipantDefinition(1, 0, "Holder", "Annie", Team.Order),
            new SessionParticipantDefinition(2, 1, "Other", "Orianna", Team.Chaos),
        ], random: new FixedRandomSource(0.0));
        var holder = fixture.Hero(0);
        var other = fixture.Hero(1);
        holder.HeroAutoAcquire = other.HeroAutoAcquire = false;
        holder.Position = new Position2(7000, 7000);
        other.Position = new Position2(7100, 7000);
        if (holderItem != 0) holder.Inventory = [new InventorySlot(holderItem), null, null, null, null, null];
        if (otherItem != 0) other.Inventory = [new InventorySlot(otherItem), null, null, null, null, null];
        // The copies bind to their slots and open their windows on the next spell update (BbItemModule.SyncInventory).
        fixture.Runtime.Tick(0.01);
        return (fixture, holder, other);
    }

    private static void Bare(Entity unit, double health)
    {
        unit.MaxHealth = 1000;
        unit.Health = health;
        unit.Armor = 0;
        unit.SpellBlock = 0;
    }

    [Check("items.authored150.unique-passive-windows")]
    public static void UniquePassivesOpenTheirBuffs()
    {
        foreach (var (item, buff) in new[] { (3090, "Witchcap"), (3104, "Pulverizer"), (3156, "PhaseBladeBuff"), (3174, "ChaliceOfDiscord"), (3159, "MadredsRazors"), (3190, "IronStylusParticle") })
        {
            var (fixture, holder, _) = Duel(item);
            using var production = fixture.Runtime;
            // Nine seconds after the purchase for Athene's Unholy Grail (Items/3174.lua), one for the Locket's aura (Items/3190.lua).
            for (var t = 0.0; item is 3174 or 3190 && t < 9.5; t += 0.05) production.Tick(0.05);
            TestAssert.True(holder.Buffs.Any(b => b.Name == buff), $"{item} keeps {buff} on its holder");
        }
    }

    // the owner, 20/12 (0.1.20): "check heart of gold et si il marche, le tooltip s'update pas". The 1.0.0.150 tooltips of the four gold items
    // count "Gold Earned: @f1@"; the 132 scripts never set it (Patches/3093, 3096, 3098, 3132). Riot 150 (replay 5f6e5c45): +1 about every 2 s.
    [Check("items.gold-per-ten-items-pay-and-count-their-gold")]
    public static void GoldItemsPayAndCount()
    {
        foreach (var item in new[] { 3132, 3093, 3096, 3098 })
        {
            var (fixture, holder, other) = Duel(item);
            using var production = fixture.Runtime;
            void Run(double seconds) { for (var t = 0.0; t < seconds - 1e-9; t += 0.05) production.Tick(0.05); }
            Run(100.0);
            var tooltip = holder.ScriptSpellTooltips.TryGetValue(4, out var row) ? row[0] : double.NaN;
            TestAssert.True(Math.Abs(tooltip - 50.0) <= 1.0, $"{item}: Gold Earned counts 0.5 a second (100 s -> {tooltip})");
            var (holderGold, otherGold) = (holder.Gold, other.Gold);
            Run(20.0);
            var extra = (holder.Gold - holderGold) - (other.Gold - otherGold);
            TestAssert.Near(10.0, extra, 0.6, $"{item}: the item pays 5 gold per 10 s beside the ambient income");
            var after = holder.ScriptSpellTooltips[4][0];
            TestAssert.True(Math.Abs(after - tooltip - 10.0) <= 1.0, $"{item}: the counter follows ({tooltip} -> {after})");
            TestAssert.Equal(after, Math.Floor(after), $"{item}: the counter is a whole number");
        }
    }

    [Check("items.authored150.ruined-king-on-hit")]
    public static void RuinedKingDealsFourPercentOfCurrentHealth()
    {
        var (fixture, holder, victim) = Duel(3153);
        using var production = fixture.Runtime;
        Bare(victim, 1000);
        TestAssert.True(production.Combat.ApplyHit(holder.NetId, victim.NetId, 10, DamageType.Physical, DamageSourceKind.Basic), "the hit lands");
        // 10 from the hit, then 4 % of the current health as magic damage (39.6 of 990, or 40 of 1000 if read before the hit).
        TestAssert.True(victim.Health is > 949.9 and < 950.5, $"the proc takes 4 % of the current health: {victim.Health}");
    }

    [Check("items.authored150.wicked-hatchet-grievous-wounds")]
    public static void WickedHatchetWoundsChampions()
    {
        var (fixture, holder, victim) = Duel(3122);
        using var production = fixture.Runtime;
        Bare(victim, 1000);
        TestAssert.True(production.Combat.ApplyHit(holder.NetId, victim.NetId, 10, DamageType.Physical, DamageSourceKind.Basic), "the hit lands");
        TestAssert.True(victim.Buffs.Any(b => b.Name == "GrievousWound"), "the champion is wounded");
        TestAssert.True(victim.Buffs.Any(b => b.Name == "Internal_50MS"), "the heal is halved while the marker lasts");
    }

    [Check("items.authored150.maw-shield-below-thirty-percent")]
    public static void MawShieldsTheHitThatWouldLeaveUnderThirtyPercent()
    {
        var (fixture, attacker, holder) = Duel(0, 3156);
        using var production = fixture.Runtime;
        Bare(holder, 400);
        TestAssert.True(production.Combat.ApplyHit(attacker.NetId, holder.NetId, 200, DamageType.Magic, DamageSourceKind.Spell), "the hit lands");
        TestAssert.Near(400, holder.Health, 1e-9, "the 400 shield takes the whole 200");
        TestAssert.True(holder.Buffs.Any(b => b.Name == "HexdrinkerTimer"), "the 60 second cooldown starts");
    }

    [Check("items.authored150.blackfire-torch-burns-on-spell")]
    public static void BlackfireTorchBurnsOnSpellDamageOnly()
    {
        var (fixture, holder, victim) = Duel(3188);
        using var production = fixture.Runtime;
        Bare(victim, 1000);
        TestAssert.True(production.Combat.ApplyHit(holder.NetId, victim.NetId, 10, DamageType.Physical, DamageSourceKind.Basic), "the attack lands");
        TestAssert.False(victim.Buffs.Any(b => b.Name == "KitaesAphoticOrb2"), "a basic attack starts no burn");
        TestAssert.True(production.Combat.ApplyHit(holder.NetId, victim.NetId, 10, DamageType.Magic, DamageSourceKind.Spell), "the spell lands");
        TestAssert.True(victim.Buffs.Any(b => b.Name == "KitaesAphoticOrb2"), "a spell starts the burn");
        var before = victim.Health;
        for (var i = 0; i < 40; i++) production.Tick(0.1);
        var burnt = before - victim.Health;
        TestAssert.False(victim.Buffs.Any(b => b.Name == "KitaesAphoticOrb2"), "the burn is over");
        // The same four seconds again without a burn: the victim's own regeneration, which the first window also had.
        var rested = victim.Health;
        for (var i = 0; i < 40; i++) production.Tick(0.1);
        var regenerated = victim.Health - rested;
        // 5 % of 980 over three ticks: 49 in all.
        TestAssert.Near(49, burnt + regenerated, 0.5, "the burn deals 5 % of the health it found");
    }

    private sealed class FixedRandomSource(double value) : IRandomSource
    {
        public double NextDouble() => value;
    }
}
