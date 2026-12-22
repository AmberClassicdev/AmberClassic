using Amberline.Core;
using Amberline.Simulation;

namespace Amberline.Tests;

/// <summary>
/// Moves of the champions A to L measured on Riot's replays (0x61), length and speed taken from the start position of the packet, and the bone of Soul
/// Reaver Draven's impact. None of these champions is in a replay of 1.0.0.150 itself: the versions are named at each check.
/// </summary>
public static partial class ChampionLiveRegressionChecks
{
    // The longest forced move the unit makes in the time given: its length and its speed.
    private static (double Length, double Speed) LongestMove150(Match match, Entity unit, double seconds)
    {
        var (longest, speed) = (0.0, 0.0);
        for (var t = 0.0; t < seconds; t += 1.0 / 30.0)
        {
            var from = unit.Position;
            match.Runtime.Tick(1.0 / 30.0);
            if (unit.ForcedMove is not { } move) continue;
            var length = Dist150(from, move.Destination);
            if (length > longest) (longest, speed) = (length, move.Speed);
        }
        return (longest, speed);
    }

    // Annie away from the hero along the middle lane, on open ground.
    private static (Match Match, Entity Hero, Entity Annie) OpenGround150(string champion, double apart)
    {
        var (match, hero, annie) = Setup150(champion, apart);
        hero.Position = new Position2(6000.0, 6000.0);
        annie.Position = new Position2(6000.0 + apart / Math.Sqrt(2.0), 6000.0 + apart / Math.Sqrt(2.0));
        RealHealth150(match, annie);
        return (match, hero, annie);
    }

    // 1.0.0.149, 151 and 152: 23 Lunges sent with the bodies touching (Fiora 65 and Annie 55 here), all at 1200 + her move speed.
    [Check("scripting.authored150-fiora-lunge-in-contact-goes-at-1200-and-her-move-speed")]
    public static void FioraLungeSpeed()
    {
        var (match, fiora, annie) = OpenGround150("Fiora", 110.0);
        using var _ = match;
        match.Runtime.HeroStats.Refresh(fiora);
        var moveSpeed = fiora.Speed;
        TestAssert.True(Cast150(match, fiora, 0, annie.Position, annie), "Lunge casts");
        var (length, speed) = LongestMove150(match, fiora, 1.0);
        TestAssert.True(length > 30.0, $"Fiora dashes ({length:0})");
        TestAssert.Near(1200.0 + moveSpeed, speed, 1.0, $"1200 + her move speed ({moveSpeed:0})");
    }

    // 1.0.0.148, 149 and 151: 92 champions pushed, median 300.
    [Check("scripting.authored150-hecarim-charge-pushes-300-units")]
    public static void HecarimPushLength()
    {
        var (match, hecarim, annie) = OpenGround150("Hecarim", 200.0);
        using var _ = match;
        TestAssert.True(Cast150(match, hecarim, 2, hecarim.Position), "Devastating Charge casts");
        match.Runtime.Tick(0.5);
        Attack150(match, 0, annie);
        var (length, speed) = LongestMove150(match, annie, 2.0);
        TestAssert.Near(300.0, length, 6.0, "the push");
        TestAssert.Near(0.36, length / speed, 0.02, "its time");
    }

    // 1.0.0.147, 149 and 151: 80 champions knocked back, median 0.40 s, whatever the gap; they end 600 from Jayce.
    [Check("scripting.authored150-jayce-thundering-blow-lasts-0-40-s")]
    public static void JayceKnockBackTime()
    {
        foreach (var apart in new[] { 140.0, 230.0 })
        {
            var (match, jayce, annie) = OpenGround150("Jayce", apart);
            using var _ = match;
            TestAssert.True(Cast150(match, jayce, 2, annie.Position, annie), "Thundering Blow casts");
            var (length, speed) = LongestMove150(match, annie, 1.5);
            TestAssert.Near(600.0 - apart, length, 8.0, $"at {apart:0}: up to 600 from Jayce");
            TestAssert.Near(0.40, length / speed, 0.01, $"at {apart:0}: the time");
        }
    }

    // 1.0.0.148 and 151: 405 of 405 impacts of the skin without a bone; the base skin's impact is on the chest.
    [Check("authored150.draven-soul-reaver-attack-impact-has-no-bone")]
    public static void SoulReaverImpactBone()
    {
        foreach (var (skin, effect, bone) in new[] { (0, "Draven_BasicAttack_tar.troy", "C_BUFFBONE_GLB_CHEST_LOC"), (1, "Draven_BasicAttack_tar_shadow.troy", "") })
        {
            using var match = new BbM3.Match("Draven", foeChampion: "Ezreal");
            match.Hero.SkinId = skin;
            match.Hero.CritChance = 0.0;
            match.Hero.Position = new Position2(7000.0, 7000.0);
            match.Foe.Position = new Position2(7400.0, 7000.0);
            match.Hero.HeroAutoAcquire = true;
            match.Hero.AttackTarget = match.Foe.NetId;
            for (var i = 0; i < 60 && !match.Log.EffectCalls.Any(call => call.Name == effect); i++) match.Advance(0.05);
            var impacts = match.Log.EffectCalls.Where(call => call.Name == effect).ToList();
            TestAssert.True(impacts.Count > 0, $"skin {skin}: {effect} is drawn");
            TestAssert.True(impacts.All(call => (call.Bone ?? "") == bone), $"skin {skin}: on '{bone}' ({string.Join(", ", impacts.Select(call => call.Bone))})");
            TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
        }
    }
}
