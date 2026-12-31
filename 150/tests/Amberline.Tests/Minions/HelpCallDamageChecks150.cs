using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Simulation;
using Amberline.Simulation.Spells;

namespace Amberline.Tests;

/// <summary>
/// Which damage calls lane minions for help, with the real scripts. 1.0.0.150/151 replays (31 December 2026): area hits and damage
/// repeated over time, Ignite included, do not move minions. Item effects are not measured and keep calling.
/// </summary>
public static class HelpCallDamageChecks150
{
    private static BbM3.Match Duel(string foe)
    {
        var match = new BbM3.Match("Annie", foeChampion: foe);
        match.Foe.Position = match.Hero.Position + new Position2(150, 0);
        match.Ally.Position = new Position2(2000, 2000);
        for (var slot = 0; slot < 4; slot++) match.Foe.SpellRanks[slot] = 1;
        return match;
    }

    /// <summary>Runs the match for a while and says whether a later hit on the hero called the lane.</summary>
    private static bool CallsDuring(BbM3.Match match, double seconds, Entity? victim = null)
    {
        victim ??= match.Hero;
        var called = false;
        for (var time = 0.0; time < seconds; time += BbM3.Step)
        {
            match.Runtime.Tick(BbM3.Step);
            called |= victim.LaneHelpCallRemaining > 0.0;
        }
        return called;
    }

    [Check("minions.150-ignite-does-not-call-for-help")]
    public static void Ignite()
    {
        using var match = Duel("Annie");
        match.Foe.SummonerSpells = ["SummonerDot", "SummonerFlash"];
        var position = new Position3(match.Hero.Position.X, 0, match.Hero.Position.Z);
        TestAssert.True(match.Runtime.Spells.HandleCastRequest(match.Foe,
            new SpellCastRequest(0, true, position, position, match.Hero.NetId), match.Now), "Ignite cast");
        var health = match.Hero.Health;
        var called = CallsDuring(match, 4.0);
        TestAssert.True(match.Hero.Health < health - 50, "Ignite ticked");
        TestAssert.False(called, "Ignite ticks call no lane help");
    }

    [Check("minions.150-poison-ticks-do-not-call-for-help")]
    public static void Poison()
    {
        using var match = Duel("Teemo");
        match.Runtime.Tick(1.0); // Toxic Shot's aura goes on once E is ranked
        TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Foe, match.Hero), "Teemo attacks");
        var buffed = false;
        for (var i = 0; i < 90 && !buffed; i++)
        {
            match.Runtime.Tick(BbM3.Step);
            buffed = match.Hero.LaneHelpCallRemaining > 0.0;
        }
        TestAssert.True(buffed, "the attack itself calls");
        match.Foe.AttackTarget = null;
        match.Foe.Position = match.Hero.Position + new Position2(2000, 0);
        match.Runtime.Tick(.3);
        match.Hero.LaneHelpCallRemaining = 0.0;
        var health = match.Hero.Health;
        var called = CallsDuring(match, 3.0);
        TestAssert.True(match.Hero.Health < health, "the poison ticked");
        TestAssert.False(called, "poison ticks call no lane help");
    }

    [Check("minions.150-area-spell-does-not-call-for-help")]
    public static void AreaSpell()
    {
        using var match = Duel("Annie");
        var position = new Position3(match.Hero.Position.X, 0, match.Hero.Position.Z);
        TestAssert.True(match.Runtime.Spells.HandleCastRequest(match.Foe,
            new SpellCastRequest(1, false, position, position, match.Hero.NetId), match.Now), "Incinerate cast");
        var health = match.Hero.Health;
        var called = CallsDuring(match, 1.0);
        TestAssert.True(match.Hero.Health < health, "Incinerate hit");
        TestAssert.False(called, "an area spell calls no lane help");
    }

    [Check("minions.150-item-effects-still-call-for-help")]
    public static void ItemEffects()
    {
        // Sunfire Cape: periodic damage of an item, left as it was.
        using var match = Duel("Annie");
        match.Foe.Inventory = [new InventorySlot(3068), null, null, null, null, null];
        match.Runtime.HeroStats.Refresh(match.Foe, push: false);
        var health = match.Hero.Health;
        var called = CallsDuring(match, 3.0);
        TestAssert.True(match.Hero.Health < health, "Sunfire ticked");
        TestAssert.True(called, "an item effect still calls lane help");
    }

    [Check("minions.150-item-damage-over-time-still-calls-for-help")]
    public static void ItemDamageOverTime()
    {
        // Executioner's Calling: an item's poison.
        using var match = Duel("Annie");
        match.Foe.Inventory = [new InventorySlot(3123), null, null, null, null, null];
        match.Runtime.Tick(.01);
        TestAssert.True(match.Runtime.Combat.ApplyHit(match.Foe.NetId, match.Hero.NetId, 1,
            DamageType.Physical, DamageSourceKind.Basic), "the hit that poisons");
        match.Runtime.Tick(.3);
        match.Hero.LaneHelpCallRemaining = 0.0;
        var health = match.Hero.Health;
        var called = CallsDuring(match, 3.0);
        TestAssert.True(match.Hero.Health < health, "the item poison ticked");
        TestAssert.True(called, "an item effect still calls lane help");
    }

    [Check("minions.150-item-area-damage-still-calls-for-help")]
    public static void ItemArea()
    {
        // Odyn's Veil's active: an item's area damage.
        using var match = Duel("Annie");
        match.Hero.Inventory = [new InventorySlot(3180), null, null, null, null, null];
        match.Advance(1.0);
        var health = match.Foe.Health;
        TestAssert.True(match.Runtime.Session.DispatchGameplay(1, 1, ItemUse(match.Hero, 4),
            match.Runtime.Dependencies.Gameplay), "Odyn's Veil use");
        var called = CallsDuring(match, 1.0, match.Foe);
        TestAssert.True(match.Foe.Health < health, "Odyn's Veil hit");
        TestAssert.True(called, "an item effect still calls lane help");
    }

    /// <summary>The client's cast order for an item slot, on the caster itself.</summary>
    private static byte[] ItemUse(Entity caster, int slot)
    {
        var packet = new byte[34];
        packet[0] = 0xA3;
        packet[5] = (byte)(slot << 1);
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(1), caster.NetId);
        foreach (var offset in new[] { 6, 18 })
        {
            BinaryPrimitives.WriteSingleLittleEndian(packet.AsSpan(offset), (float)caster.Position.X);
            BinaryPrimitives.WriteSingleLittleEndian(packet.AsSpan(offset + 8), (float)caster.Position.Z);
        }
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(30), caster.NetId);
        return packet;
    }
}
