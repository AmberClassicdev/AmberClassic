using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. The spells 1.0.0.150 changed on old champions, written in 150/scripts: Swain's Decrepify, Olaf's Undertow cast and its hit,
/// Twitch's Venom Cask. Expected numbers are read from the player's spell data, as the scripts read them.
/// </summary>
public static class ChangedSpellChecks
{
    private static double Effect(string spell, int effect, int rank) => GameData.Default.Spell(spell, 3).EffectNumber(effect, rank);

    private static Match Arena(string champion)
    {
        var match = new Match(champion, foeChampion: "Orianna");
        match.Learn(1);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7400, 7000);
        match.Foe.SpellBlock = 0.0;
        match.Foe.Armor = 0.0;
        return match;
    }

    [Check("authored150.swain-decrepify-binds-the-raven-damages-and-slows")]
    public static void SwainDecrepify()
    {
        using var match = Arena("Swain");
        match.Foe.Position = new Position2(7600, 7000);
        TestAssert.True(match.Cast(0, match.Foe), "Q casts at 600 (the 150 range is longer than 132's 550)");
        match.Advance(1.0);
        TestAssert.True(Buff(match.Foe, "SwainBeamDamage") is not null, "the champion carries the 132 damage buff");
        TestAssert.True(Buff(match.Foe, "Slow") is not null, "and a slow");
        match.Advance(3.0);
        // Old Decrepify: Effect1 (+0.3 AP) each second for 3 s. The 132 buff ticks once a second (its 0 damage activate hit is skipped).
        var hits = HitsOn(match, "Foe").Where(h => h.Raw > 0).ToList();
        TestAssert.True(hits.Count == 3, $"it deals damage once a second for 3 s ({hits.Count} hits)");
        TestAssert.Near(Effect("SwainDecrepify", 1, 1), hits[0].Raw, 0.05, "each tick is Effect1 before ability power (no AP here)");
    }

    [Check("authored150.olaf-undertow-cast-throws-the-axe-that-hits-slows-and-lands")]
    public static void OlafUndertow()
    {
        using var match = Arena("Olaf");
        var baseAD = match.Hero.AttackDamage;
        match.Hero.Inventory = [new InventorySlot(1038), null, null, null, null, null];
        match.Runtime.HeroStats.Refresh(match.Hero, push: false);
        var bonusAD = match.Hero.AttackDamage - baseAD;
        TestAssert.True(bonusAD > 40, $"B. F. Sword gives bonus attack damage ({bonusAD})");
        TestAssert.True(match.Cast(0, at: new Position2(7700, 7000)), "Q casts at a point past the foe");
        match.Advance(1.5);
        var hits = HitsOn(match, "Foe");
        TestAssert.Equal(1, hits.Count, "the axe hits the foe on its way");
        var expected = Effect("OlafAxeThrow", 1, 1) + bonusAD;
        TestAssert.Near(expected, hits[0].Raw, 0.5, "Effect1 + 100% bonus attack damage (1.0.0.135 notes)");
        TestAssert.True(Buff(match.Foe, "olafSlow") is not null, "the foe is slowed");
        TestAssert.True(match.Runtime.World.Entities.Values.Any(e => e.Name == "HiddenMinion" || e.ChampionName == "OlafAxe"), "the axe lies where it landed");
    }

    // Riot's 1.0.0.150/151 servers: the axe (OlafAxeThrow, cast with the force-casting bit, 0.25 s designer cast time) leaves after Olaf's windup,
    // not at the click (OlafAxeThrowCast is an Instacast), and a unit the axe passes through and lands beside carries one olafSlow, renewed
    // (count 1 on all 929 adds and 87 updates in the replays), not two stacked slows.
    [Check("authored150.olaf-undertow-axe-leaves-after-the-windup-and-slows-once")]
    public static void OlafUndertowWindupAndOneSlow()
    {
        using var match = Arena("Olaf");
        match.Runtime.HeroStats.Refresh(match.Foe, push: false);
        var speed = match.Foe.Speed;
        TestAssert.True(match.Cast(0, at: match.Foe.Position), "Q casts at the foe, the axe lands 50 past it");
        match.Advance(0.2);
        TestAssert.True(Buff(match.Foe, "olafSlow") is null, "0.2 s after the click the axe has not left yet (0.25 s windup)");
        match.Advance(0.8);
        var slows = match.Foe.Buffs.Where(b => b.Name == "olafSlow").ToList();
        TestAssert.Equal(1, slows.Count, "one olafSlow on the foe");
        TestAssert.Equal(1, slows[0].Stacks, "the landing renews the axe's slow instead of stacking a second one");
        TestAssert.Near(speed * (1 - Effect("OlafAxeThrow", 2, 1) / 100.0), match.Foe.Speed, 0.5, "one slow of Effect2 percent");
        match.Advance(2.5);
        TestAssert.True(Buff(match.Foe, "olafSlow") is null, "the slow ends 2.5 s after the renewal");
        TestAssert.Near(speed, match.Foe.Speed, 0.5, "and the foe's speed is back");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed: " + string.Join(" | ", match.Module.ScriptFailures.Select(f => f.Message)));
    }

    [Check("authored150.olaf-picking-up-the-axe-takes-four-and-a-half-seconds-off-undertow")]
    public static void OlafAxePickup()
    {
        using var match = Arena("Olaf");
        match.Foe.Position = new Position2(9000, 9000);
        TestAssert.True(match.Cast(0, at: new Position2(7600, 7000)), "Q casts");
        match.Advance(1.5);
        var axe = match.Runtime.World.Entities.Values.FirstOrDefault(e => e.Buffs.Any(b => b.Name == "OlafAxeExpirationTimer"))
                  ?? throw new InvalidOperationException("the axe lies on the ground");
        var before = match.Hero.SpellCooldowns[0];
        match.Hero.Position = axe.Position;
        match.Advance(0.5);
        TestAssert.Near(before - 0.5 - 4.5, match.Hero.SpellCooldowns[0], 0.3, $"4.5 s off the cooldown (1.0.0.135 notes; {before} before)");
    }

    [Check("authored150.twitch-venom-cask-slows-and-poisons-twice-around-the-point")]
    public static void TwitchVenomCask()
    {
        using var match = Arena("Twitch");
        var near = Enemy(match, "Near", new Position2(7550, 7000));
        var far = Enemy(match, "Far", new Position2(8100, 7000));
        TestAssert.True(match.Cast(1, at: new Position2(7450, 7000)), "W casts at a point by the foe");
        match.Advance(1.0);
        TestAssert.True(Buff(match.Foe, "TwitchVenomCaskDebuff") is not null && Buff(near, "TwitchVenomCaskDebuff") is not null, "both units by the point are slowed");
        TestAssert.True(Buff(far, "TwitchVenomCaskDebuff") is null, "a unit 650 away is not");
        TestAssert.Equal(2, Buff(match.Foe, "DeadlyVenom")?.Stacks ?? 0, "two stacks of Deadly Venom");
        match.Advance(2.5);
        TestAssert.True(HitsOn(match, "Foe").Count >= 2, "the venom ticks");
        match.Advance(1.0);
        TestAssert.True(Buff(match.Foe, "TwitchVenomCaskDebuff") is null, "the slow is over after Effect3 seconds");
    }
}
