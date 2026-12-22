using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL, port 150: Xin Zhao after the 1.0.0.143 rework (150/scripts/Spells XenZhaoPuncture, XenZhaoIntimidate, XenZhaoBattleCry,
/// XenZhaoBattleCryPassive, XenZhaoParry; Patches XenZhaoThrust*, XenZhaoCombo*, XenZhaoSweep). Numbers: the player's 150 spell data and the
/// 150 tooltips; Xin Zhao's patch history on the League of Legends wiki and his wiki page of October 2012.
/// </summary>
public static class XinZhaoChecks150
{
    private static Match Arena()
    {
        var match = new Match("XinZhao");
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7120, 7000);
        match.Ally.Position = new Position2(6600, 7400);
        foreach (var unit in new[] { match.Hero, match.Foe, match.Ally }) unit.SpellBlock = 0.0;
        return match;
    }

    private static void Attack(Match match, Entity target)
    {
        var queued = false;
        for (var step = 0; step < 80 && !queued; step++)
        {
            queued = match.Runtime.Combat.QueueBasicAttack(match.Hero, target);
            if (!queued) match.Advance(0.05);
        }
        TestAssert.True(queued, "Xin Zhao attacks");
        var count = match.Log.Hits.Count;
        for (var step = 0; step < 40 && match.Log.Hits.Count == count; step++) match.Advance(0.05);
        match.Advance(0.05);
    }

    [Check("authored150.xin-zhao-challenge-cuts-armor-of-one-target")]
    public static void Challenge()
    {
        using var match = Arena();
        match.Advance(0.5);
        var armor = match.Foe.Armor;
        Attack(match, match.Foe);
        TestAssert.True(Buff(match.Foe, "XenZhaoIntimidate") is not null, "the attacked foe is challenged");
        match.Advance(0.1);
        TestAssert.Near(armor * 0.85, match.Foe.Armor, 0.5, $"its armor is cut by 15% ({armor} -> {match.Foe.Armor})");
        var minion = LaneMinion(match, new Position2(7000, 7120));
        Attack(match, minion);
        TestAssert.True(Buff(minion, "XenZhaoIntimidate") is not null, "the minion is challenged");
        TestAssert.True(Buff(match.Foe, "XenZhaoIntimidate") is null, "the foe's challenge ended: one target at a time");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    [Check("authored150.xin-zhao-battle-cry-heals-every-third-attack-and-raises-attack-speed")]
    public static void BattleCry()
    {
        using var match = Arena();
        match.Learn(1);
        match.Refill();
        match.Advance(0.5);
        // The harness sets ranks without the level-up event that makes CharScriptXinZhao add the passive.
        if (Buff(match.Hero, "XenZhaoBattleCryPassive") is null) ScriptBuff(match.Runtime, match.Hero, "XenZhaoBattleCryPassive", 25000);
        match.Hero.Health = match.Hero.MaxHealth * 0.5;
        var heal = GameData.Default.Spell("XenZhaoBattleCry", 5).EffectNumber(1, 1);
        var healed = new List<double>();
        for (var attack = 0; attack < 3; attack++)
        {
            var before = match.Hero.Health;
            Attack(match, match.Foe);
            healed.Add(match.Hero.Health - before);
        }
        TestAssert.True(healed[0] < heal * 0.5 && healed[1] < heal * 0.5, $"no heal on the first two attacks ({string.Join(", ", healed)})");
        TestAssert.True(healed[2] >= heal - 1.0, $"the third attack heals {heal} (+0.7 AP) ({string.Join(", ", healed)})");

        var speed = match.Hero.AttackSpeedMod;
        TestAssert.True(match.Cast(1, match.Hero), "W casts");
        match.Advance(0.3);
        TestAssert.True(Buff(match.Hero, "XenZhaoBattleCry") is not null, "the active is on");
        TestAssert.Near(speed + 0.4, match.Hero.AttackSpeedMod, 0.01, "attack speed +40% at rank one");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    [Check("authored150.xin-zhao-three-talon-strike-adds-twenty-percent-ad-and-refunds-cooldowns")]
    public static void ThreeTalonStrike()
    {
        using var match = Arena();
        match.Learn(1);
        match.Refill();
        match.Advance(0.5);
        match.Foe.Armor = 0.0;
        TestAssert.True(match.Cast(2, match.Foe), "E casts");
        match.Advance(1.0);
        var eCooldown = match.Hero.SpellCooldowns[2];
        TestAssert.True(eCooldown > 5.0, $"E is on cooldown ({eCooldown})");
        TestAssert.True(match.Cast(0, match.Hero), "Q casts");
        match.Advance(0.1);
        var ad = match.Hero.AttackDamage;
        var flat = GameData.Default.Spell("XenZhaoComboTarget", 5).EffectNumber(1, 1);
        var start = match.Now;
        var hits = HitsOn(match, "Foe").Count;
        // The charge left him attacking the foe (AI_ATTACKTO); the next attack is the first strike.
        if (match.Hero.AttackTarget is null) TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe), "Xin Zhao attacks");
        for (var step = 0; step < 60 && !HitsOn(match, "Foe").Skip(hits).Any(hit => hit.Kind == "Basic"); step++) match.Advance(0.05);
        var strike = HitsOn(match, "Foe").Skip(hits).Where(hit => hit.Kind == "Basic").ToList();
        TestAssert.True(strike.Count >= 1, "the first strike lands");
        TestAssert.Near(ad * 1.2 + flat, strike[0].Raw, 1.0, $"the strike deals 120% AD + {flat} (AD {ad})");
        var elapsed = match.Now - start;
        TestAssert.Near(eCooldown - elapsed - 1.0, match.Hero.SpellCooldowns[2], 0.15, "the strike takes 1 second off E");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    [Check("authored150.xin-zhao-audacious-charge-slows-two-seconds-and-challenges")]
    public static void AudaciousCharge()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7400, 7000);
        match.Learn(1);
        match.Refill();
        match.Advance(0.5);
        var health = match.Foe.Health;
        TestAssert.True(match.Cast(2, match.Foe), "E casts");
        for (var step = 0; step < 40 && Buff(match.Foe, "Slow") is null; step++) match.Advance(0.05);
        TestAssert.True(Buff(match.Foe, "Slow") is not null, "the foe is slowed");
        var slowed = match.Now;
        TestAssert.True(Buff(match.Foe, "XenZhaoIntimidate") is not null, "the charge challenges its target");
        var damage = GameData.Default.Spell("XenZhaoSweep", 5).EffectNumber(1, 1);
        TestAssert.True(health - match.Foe.Health >= damage - 1.0, $"at least {damage} magic ({health - match.Foe.Health})");
        while (match.Now < slowed + 3.0 && Buff(match.Foe, "Slow") is not null) match.Advance(0.05);
        TestAssert.True(match.Now - slowed is > 1.9 and < 2.35, $"the slow lasts 2 seconds and ends on the holder's next pass ({match.Now - slowed:0.00})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    [Check("authored150.xin-zhao-audacious-charge-leaves-no-mark-on-the-unit-it-kills")]
    public static void AudaciousChargeKills()
    {
        // Riot's servers added the challenge and the slow before the damage (422 charges in the 1.0.0.151/152 replays): both end with the death.
        using var match = Arena();
        match.Learn(1);
        match.Refill();
        match.Advance(0.5);
        var minion = LaneMinion(match, new Position2(7400, 7000));
        minion.Health = 1.0;
        TestAssert.True(match.Cast(2, minion), "E casts");
        for (var step = 0; step < 40 && minion.Alive; step++) match.Advance(0.05);
        TestAssert.False(minion.Alive, "the charge kills it");
        match.Advance(0.1);
        TestAssert.True(Buff(minion, "XenZhaoIntimidate") is null, "no challenge stays on the corpse");
        TestAssert.True(Buff(minion, "Slow") is null, "nor the slow");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    [Check("authored150.xin-zhao-crescent-sweep-spares-the-challenged-and-gives-resists-per-champion")]
    public static void CrescentSweep()
    {
        using var match = Arena();
        match.Learn(1);
        match.Refill();
        match.Advance(0.5);
        Attack(match, match.Foe);
        TestAssert.True(Buff(match.Foe, "XenZhaoIntimidate") is not null, "the foe is challenged");
        var minion = LaneMinion(match, new Position2(6900, 7000));
        match.Advance(0.1);
        var foeHealth = match.Foe.Health;
        var minionHealth = minion.Health;
        var armor = match.Hero.Armor;
        TestAssert.True(match.Cast(3, match.Hero), "R casts");
        for (var step = 0; step < 30 && Buff(match.Hero, "XenZhaoParry") is null; step++) match.Advance(0.05);
        TestAssert.True(Buff(match.Hero, "XenZhaoParry") is not null, "the resist buff is on after hitting a champion");
        TestAssert.True(match.Foe.Health < foeHealth && minion.Health < minionHealth, "both are hit");
        TestAssert.True(Buff(minion, "MoveAway") is not null, "the minion is knocked back");
        TestAssert.True(Buff(match.Foe, "MoveAway") is null, "the challenged foe is not");
        match.Advance(0.1);
        var perChampion = GameData.Default.Spell("XenZhaoParry", 3).EffectNumber(3, 1);
        TestAssert.Near(armor + perChampion, match.Hero.Armor, 0.5, $"+{perChampion} armor for one champion hit");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    // Riot's server (1.0.0.151 replays, 9 games): Battle Cry's passive buff is added at Battle Cry's first rank, replaced at each rank of another
    // spell while Battle Cry is at rank 1, and left alone from Battle Cry's rank 2 on (Patches/CharScriptXinZhao.lua).
    [Check("authored150.xin-zhao-battle-cry-passive-is-replaced-at-rank-ups-while-battle-cry-is-rank-one")]
    public static void BattleCryPassiveAtRankUps()
    {
        using var match = Arena();
        match.Advance(0.5);
        void Rank(int slot, int rank)
        {
            match.Hero.SpellRanks[slot] = rank;
            match.Module.OnRankUp(match.Runtime.Spells, match.Hero, slot, rank);
            match.Advance(0.1);
        }
        Rank(0, 1);
        TestAssert.True(Buff(match.Hero, "XenZhaoBattleCryPassive") is null, "no passive before Battle Cry is learned");
        Rank(1, 1);
        var first = Buff(match.Hero, "XenZhaoBattleCryPassive");
        TestAssert.True(first is not null, "Battle Cry's first rank adds the passive");
        Rank(2, 1);
        var second = Buff(match.Hero, "XenZhaoBattleCryPassive");
        TestAssert.True(second is not null && !ReferenceEquals(first, second), "a rank of another spell replaces it while Battle Cry is at rank 1");
        Rank(1, 2);
        TestAssert.True(ReferenceEquals(second, Buff(match.Hero, "XenZhaoBattleCryPassive")), "Battle Cry's second rank leaves it");
        Rank(0, 2);
        TestAssert.True(ReferenceEquals(second, Buff(match.Hero, "XenZhaoBattleCryPassive")), "so does a rank of another spell after that");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }
}
