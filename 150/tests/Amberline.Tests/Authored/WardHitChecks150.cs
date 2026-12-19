using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL, port 150. Patch notes V1.0.0.150: "Fixed: Mace of Spades now damages wards properly." and "Fixed: Pick a Card now damages wards
/// properly." (150/scripts/Patches MordekaiserMaceOfSpades, BlueCardAttack, RedCardAttack, goldcardattack). A ward takes one point from a basic
/// attack and nothing from a spell; the 1.0.0.132 scripts turned these empowered swings into spell hits.
/// </summary>
public static class WardHitChecks150
{
    private static (Match Match, Entity Ward) Arena(string champion)
    {
        var match = new Match(champion, foeChampion: "Ezreal");
        match.Learn(1);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7400, 7000);
        match.FarFoe.Position = new Position2(12000, 12000);
        match.Hero.Facing = new Position2(1.0, 0.0);
        match.Refill();
        match.Foe.Inventory = [new InventorySlot(2044), null, null, null, null, null];
        match.Runtime.HeroStats.Refresh(match.Foe, push: false);
        match.Advance(0.3);
        TestAssert.True(CastGround(match, 2, match.Foe, 4, new Position2(7100, 7000)), "the foe places a sight ward");
        match.Advance(0.6);
        var ward = match.Runtime.World.Entities.Values.Single(unit => unit.IsWard);
        TestAssert.True(Buff(ward, "SharedWardBuff") is not null, "the ward carries SharedWardBuff");
        return (match, ward);
    }

    /// <summary>A ground cast through the production packet path (an item slot: a ward), as OldChampionsPtoRChecks does it.</summary>
    private static bool CastGround(Match match, int seat, Entity caster, int slot, Position2 point)
    {
        var request = new byte[34]; request[0] = 0xA3; request[5] = (byte)(slot << 1);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(request.AsSpan(1), caster.NetId);
        foreach (var offset in new[] { 6, 18 })
        {
            System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(request.AsSpan(offset), (float)point.X);
            System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(request.AsSpan(offset + 8), (float)point.Z);
        }
        var accepted = false;
        match.Runtime.Session.Receive(seat + 1, 1, match.Runtime.Cipher.Encrypt(request), context => accepted = match.Runtime.Dependencies.Gameplay(context));
        match.Runtime.Delivery.Flush();
        return accepted;
    }

    private static void Swing(Match match, Entity ward, string what)
    {
        var queued = false;
        for (var step = 0; step < 60 && !queued; step++)
        {
            queued = match.Runtime.Combat.QueueBasicAttack(match.Hero, ward);
            if (!queued) match.Advance(0.05);
        }
        TestAssert.True(queued, $"{what}: the swing at the ward is queued");
        match.Advance(1.5);
    }

    [Check("authored150.mordekaiser-mace-of-spades-damages-a-ward")]
    public static void MaceOfSpadesWard()
    {
        var (match, ward) = Arena("Mordekaiser");
        using var _ = match;
        var before = ward.Health;
        TestAssert.True(match.Cast(0), "Mace of Spades casts");
        match.Advance(0.2);
        Swing(match, ward, "Mace of Spades");
        TestAssert.Near(before - 1.0, ward.Health, 1e-6, $"the ward loses one point ({before} -> {ward.Health})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    [Check("authored150.twisted-fate-pick-a-card-damages-a-ward")]
    public static void PickACardWard()
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var delay in new[] { 0.1, 0.3, 0.5, 0.7, 0.9, 1.1, 1.3, 1.5, 1.7, 1.9, 2.1, 2.3 })
        {
            var (match, ward) = Arena("TwistedFate");
            using var _ = match;
            var before = ward.Health;
            TestAssert.True(match.Cast(1), "Pick a Card casts");
            match.Advance(delay);
            TestAssert.True(match.Cast(1), "the card is locked");
            match.Advance(0.1);
            var card = new[] { "BlueCardPreAttack", "RedCardPreAttack", "GoldCardPreAttack" }.FirstOrDefault(name => Buff(match.Hero, name) is not null);
            TestAssert.True(card is not null, $"a card is held after {delay} s");
            if (!seen.Add(card!)) continue;
            Swing(match, ward, card!);
            TestAssert.Near(before - 1.0, ward.Health, 1e-6, $"{card}: the ward loses one point ({before} -> {ward.Health})");
            TestAssert.True(Buff(match.Hero, card!) is null, $"{card}: the card is spent");
            TestAssert.Equal(0, match.Module.ScriptFailures.Count, $"{card}: no script failed");
        }
        TestAssert.Equal(3, seen.Count, "the three cards were tried");
    }

    /// <summary>
    /// Each locked card fires its own attack on the 1.0.0.150 record, whose extra spells are in another order than the 132 scripts' slot
    /// numbers (150/scripts/Patches PickACard, GoldCardPreAttack, RedCardPreAttack): gold stuns, red slows, blue gives mana back.
    /// </summary>
    [Check("authored150.twisted-fate-each-card-fires-its-own-attack")]
    public static void PickACardSlots()
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var delay in new[] { 0.1, 0.3, 0.5, 0.7, 0.9, 1.1, 1.3, 1.5, 1.7, 1.9, 2.1, 2.3 })
        {
            var (match, _) = Arena("TwistedFate");
            using var __ = match;
            match.Foe.Position = new Position2(7300, 7000);
            match.Foe.Health = match.Foe.MaxHealth;
            match.Hero.Mana = match.Hero.MaxMana * 0.5;
            TestAssert.True(match.Cast(1), "Pick a Card casts");
            match.Advance(delay);
            TestAssert.True(match.Cast(1), "the card is locked");
            match.Advance(0.1);
            var card = new[] { "BlueCardPreAttack", "RedCardPreAttack", "GoldCardPreAttack" }.FirstOrDefault(name => Buff(match.Hero, name) is not null);
            TestAssert.True(card is not null, $"a card is held after {delay} s");
            if (!seen.Add(card!)) continue;
            var mana = match.Hero.Mana;
            var queued = false;
            for (var step = 0; step < 60 && !queued; step++)
            {
                queued = match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe);
                if (!queued) match.Advance(0.05);
            }
            TestAssert.True(queued, $"{card}: the swing is queued");
            match.Advance(0.9);
            var buffs = string.Join(",", match.Foe.Buffs.Select(state => state.Name));
            TestAssert.True(Buff(match.Hero, card!) is null, $"{card}: the card is spent");
            TestAssert.True(match.Foe.Health < match.Foe.MaxHealth, $"{card}: the foe is hurt");
            if (card == "GoldCardPreAttack") TestAssert.True(Buff(match.Foe, "Stun") is not null, $"gold stuns ({buffs})");
            if (card == "RedCardPreAttack") TestAssert.True(Buff(match.Foe, "CardmasterSlow") is not null, $"red slows ({buffs})");
            if (card == "BlueCardPreAttack") TestAssert.True(match.Hero.Mana > mana + 20.0, $"blue gives mana back ({mana} -> {match.Hero.Mana}; {buffs})");
            if (card != "GoldCardPreAttack") TestAssert.True(Buff(match.Foe, "Stun") is null, $"{card}: no stun ({buffs})");
            if (card != "RedCardPreAttack") TestAssert.True(Buff(match.Foe, "CardmasterSlow") is null, $"{card}: no slow ({buffs})");
            TestAssert.Equal(0, match.Module.ScriptFailures.Count, $"{card}: no script failed");
        }
        TestAssert.Equal(3, seen.Count, "the three cards were tried");
    }
}
