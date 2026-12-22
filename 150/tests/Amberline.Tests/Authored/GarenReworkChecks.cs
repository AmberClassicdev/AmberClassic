using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Data;
using Amberline.Simulation;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. Garen's 1.0.0.145 rework on his 1.0.0.132 scripts (150/scripts/Patches/Garen*.lua and the BbScriptOverridesLine rows): Decisive
/// Strike, Courage and Judgment. Expected numbers are the patch notes' (1.0.0.145), which the 150 spell data and tooltip also carry.
/// </summary>
public static class GarenReworkChecks
{
    private static Match Arena()
    {
        var match = new Match("Garen", foeChampion: "Orianna");
        match.Learn(1);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7150, 7000);
        match.Foe.SpellBlock = 0.0;
        match.Foe.Armor = 0.0;
        match.Foe.Health = match.Foe.MaxHealth = 5000.0;
        return match;
    }

    [Check("authored150.garen-decisive-strike-frees-him-from-slows-hastes-and-silences-by-rank")]
    public static void DecisiveStrike()
    {
        using var match = Arena();
        var speed = match.Hero.Speed;
        TestAssert.True(match.Runtime.Buffs.AddBuff(match.Hero, "Slow", BuffType.Slow, 5.0, match.Foe.NetId) is not null, "a slow on Garen");
        TestAssert.True(match.Cast(0), "Q accepted");
        match.Advance(0.1);
        TestAssert.True(Buff(match.Hero, "Slow") is null, "Decisive Strike removes the slow (1.0.0.145)");
        var haste = Buff(match.Hero, "GarenFastMove");
        TestAssert.True(haste is not null, "the haste buff");
        TestAssert.Near(1.5, haste!.ExpiresAt, 0.2, "1.5 s of haste at rank one (132: 4 s)");
        TestAssert.Near(speed * 1.35, match.Hero.Speed, speed * 0.02, "35% movement speed at rank one (132: 15%)");
        TestAssert.Near(4.5, Buff(match.Hero, "GarenSlash3")!.ExpiresAt, 0.2, "the empowered attack waits 4.5 s (132: 6)");

        match.Hero.AttackCooldown = 0.0;
        TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe), "swing");
        match.Advance(1.0);
        var silence = Buff(match.Foe, "Silence");
        TestAssert.True(silence is not null, "the hit silences");
        TestAssert.True(silence!.ExpiresAt < 1.5, $"for 1.5 s at rank one (132: 2.5; {silence.ExpiresAt:0.00} left)");
        var hit = HitsOn(match, "Foe").First(h => h.Raw > 0);
        TestAssert.Near(30.0 + 1.4 * match.Hero.AttackDamage, hit.Raw, 1.0, "30 plus 1.4 total attack damage at rank one");
        TestAssert.Near(8.0, match.Hero.SpellCooldowns[0], 1.1, "an 8 s cooldown from the hit");
    }

    [Check("authored150.garen-courage-gives-twenty-percent-resists-and-a-thirty-percent-shield-that-shortens-disables")]
    public static void Courage()
    {
        using var match = Arena();
        // The passive: CharScriptGaren adds GarenCommandKill when Courage is learned (match.Learn has no level-up event, so the buff is added here).
        var armor = match.Hero.Armor;
        TestAssert.True(ScriptBuff(match.Runtime, match.Hero, "GarenCommandKill", 25000.0) is not null, "the passive buff");
        match.Advance(0.1);
        TestAssert.Near(armor * 1.2, match.Hero.Armor, 0.5, "20% more armor (1.0.0.145)");

        TestAssert.True(match.Cast(1), "W accepted");
        match.Advance(0.1);
        var shield = Buff(match.Hero, "GarenCommand");
        TestAssert.True(shield is not null, "the shield buff");
        TestAssert.Near(2.0, shield!.ExpiresAt, 0.2, "2 s at rank one (132: 3)");
        var stun = match.Runtime.Buffs.AddBuff(match.Hero, "Stun", BuffType.Stun, 1.0, match.Foe.NetId);
        TestAssert.True(stun is not null, "a 1 s stun from the foe");
        TestAssert.Near(0.7, stun!.ExpiresAt, 0.05, "lasts 0.7 s (30% crowd control reduction)");
    }

    [Check("authored150.garen-judgment-scales-with-total-attack-damage-and-keeps-slows")]
    public static void Judgment()
    {
        using var match = Arena();
        TestAssert.True(match.Runtime.Buffs.AddBuff(match.Hero, "Slow", BuffType.Slow, 5.0, match.Foe.NetId) is not null, "a slow on Garen");
        match.Hero.Inventory = [new InventorySlot(1038), null, null, null, null, null];
        match.Runtime.HeroStats.Refresh(match.Hero, push: false);
        TestAssert.True(match.Cast(2), "E accepted");
        match.Advance(0.2);
        TestAssert.True(Buff(match.Hero, "Slow") is not null, "Judgment no longer removes slows (1.0.0.145)");
        match.Advance(1.0);
        var hits = HitsOn(match, "Foe").Where(h => h.Raw > 0).ToList();
        TestAssert.True(hits.Count >= 2, "the spin ticks");
        // Each 0.5 s tick: half of 20 + 0.7 x total attack damage at rank one.
        TestAssert.Near((20.0 + 0.7 * match.Hero.AttackDamage) / 2.0, hits[0].Raw, 0.5, "half of 20 + 70% total attack damage per tick");
    }

    [Check("authored150.garen-judgment-is-slower-through-minions")]
    public static void JudgmentThroughMinions()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(9000, 7000);
        TestAssert.True(match.Cast(2), "E accepted");
        match.Advance(0.3);
        var spinning = match.Hero.Speed;
        var minion = LaneMinion(match, new Position2(7050, 7000));
        // The spin's update hook, which looks for the minion, runs on his quarter-second pass (Riot 150 replays, BbBuffRuntime.OnTick).
        match.Advance(0.3);
        // 1.0.0.145: "takes a 20% movement speed penalty when spinning through minions" (within 100: a choice, see the patch).
        TestAssert.Near(spinning * 0.8, match.Hero.Speed, spinning * 0.02, "20% slower with a minion inside him");
        minion.Position = new Position2(7600, 7000);
        match.Advance(0.3);
        TestAssert.Near(spinning, match.Hero.Speed, spinning * 0.02, "full speed again once the minion is away");
    }

    // Two clear cases in Riot's replays (1.0.0.151, one game): 0.8 of the speed with a bonus on him, not 0.2 taken off the sum of his bonuses.
    [Check("authored150.garen-judgment-through-minions-is-a-multiplicative-slow")]
    public static void JudgmentThroughMinionsWithABonus()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(9000, 7000);
        var plain = match.Hero.Speed;
        match.Hero.Inventory = [new(3086), null, null, null, null, null];
        match.Runtime.HeroStats.Refresh(match.Hero);
        match.Advance(0.3);
        TestAssert.True(match.Hero.Speed > plain * 1.04, "Zeal's movement speed is on him");
        TestAssert.True(match.Cast(2), "E accepted");
        match.Advance(0.3);
        var spinning = match.Hero.Speed;
        LaneMinion(match, new Position2(7050, 7000));
        match.Advance(0.3);
        TestAssert.Near(spinning * 0.8, match.Hero.Speed, 0.2, "0.8 of his speed, bonuses included");
    }
}
