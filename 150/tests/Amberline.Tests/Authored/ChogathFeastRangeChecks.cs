using Amberline.Core;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. Feast's attack range bonus (patch notes 1.0.0.144; figures from the wiki's Cho'Gath page of 30 October 2012), added by
/// 150/scripts/Patches/Feast_internal.lua: 23/37/50 at six stacks, one sixth of that per stack.
/// </summary>
public static class ChogathFeastRangeChecks
{
    [Check("authored150.chogath-feast-stack-adds-attack-range")]
    public static void FeastStackAddsAttackRange()
    {
        using var match = new Match("Chogath", foeChampion: "Ezreal");
        match.Learn(1);
        match.Refill();
        match.Hero.Position = new Position2(7000, 7000);
        var minion = Enemy(match, "ChogathProbeMinion", new Position2(7090, 7000));
        minion.Health = 250.0;
        var rangeBefore = match.Hero.AttackRange;
        TestAssert.True(match.Cast(3, minion), "Feast is accepted on a minion 90 away");
        match.Advance(1.0);
        TestAssert.True(Buff(match.Hero, "Feast") is { Stacks: 1 }, "one Feast stack after the kill");
        TestAssert.Near(23.0 / 6.0, match.Hero.AttackRange - rangeBefore, 0.05, "one stack at rank 1 adds 23/6 attack range");
    }
}
