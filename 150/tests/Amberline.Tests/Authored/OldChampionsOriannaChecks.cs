using Amberline.Core;
using Amberline.Data;
using Amberline.Scripting.BuildingBlocks;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. Orianna on 1.0.0.150: the rows of BbScriptOverrides.Line150.OtoR.Orianna.cs and the patch files of 150/scripts/Patches
/// (OrianaGhost, OrianaSpellSword, MoveAwayCollision) that put her 1.0.0.132 scripts to the 1.0.0.142 and 1.0.0.143 patch notes.
/// </summary>
public static class OldChampionsOriannaChecks
{
    private static readonly string[] OriannaScripts =
        ["OrianaSpellSword", "OrianaIzunaCommand", "OrianaIzuna", "OrianaDissonanceCommand", "OrianaGlobalCooldown"];

    private static bool HoldsNumbers(BbValue? value, double[] numbers) => value switch
    {
        BbValue.Table table => table.Items.Count == numbers.Length &&
                               table.Items.Select((item, i) => item is BbValue.Number n && n.Value == numbers[i]).All(x => x),
        BbValue.Number number => numbers.Length == 1 && number.Value == numbers[0],
        _ => false,
    };

    /// <summary>Each Orianna row finds its table or literal in the loaded script: the 150 value is there and the 132 one is gone.</summary>
    [Check("authored150.orianna-rows-replace-the-132-numbers")]
    public static void RowsReplaceThe132Numbers()
    {
        var rows = BbScriptOverrides.Rows.Where(row => OriannaScripts.Contains(row.Script)).ToList();
        TestAssert.Equal(11, rows.Count, "the Orianna rows");
        foreach (var row in rows)
        {
            var blocks = Script(row.Script).Walk().Select(item => item.Block)
                .Where(block => row.DestVar is null || block.Text("DestVar") == row.DestVar).ToList();
            TestAssert.True(blocks.Any(block => HoldsNumbers(block.Param(row.Table), row.Wiki)),
                $"{row.Script} {row.Table} {row.DestVar} holds {string.Join("/", row.Wiki)}");
            TestAssert.False(blocks.Any(block => HoldsNumbers(block.Param(row.Table), row.Shipped)),
                $"{row.Script} {row.Table} {row.DestVar} no longer holds {string.Join("/", row.Shipped)}");
        }
    }

    private static Match Arena(string foe = "Annie")
    {
        var match = new Match("Orianna", foeChampion: foe);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7300, 7000);
        match.Ally.Position = new Position2(6900, 7100);
        match.Foe.SpellBlock = 0.0;
        match.Foe.Armor = 0.0;
        match.Foe.MaxHealth = match.Foe.Health = 100000.0;
        match.Refill();
        return match;
    }

    /// <summary>
    /// Clockwork Windup at level one with no ability power (1.0.0.142): 10 magic damage, then 20% more per OrianaPowerDagger stack on the
    /// target, two stacks at most: 10, 12, 14, 14.
    /// </summary>
    [Check("authored150.orianna-clockwork-windup-ten-then-twenty-percent-a-stack-two-stacks")]
    public static void ClockworkWindupStacks()
    {
        using var match = Arena();
        match.Hero.AbilityPower = 0.0;
        match.Foe.Position = new Position2(7300, 7000);
        match.Advance(0.5);
        TestAssert.Equal(1, match.Hero.Level, "level one");
        for (var attack = 0; attack < 4; attack++)
        {
            var queued = false;
            for (var step = 0; step < 80 && !queued; step++)
            {
                queued = match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe);
                if (!queued) match.Advance(0.05);
            }
            TestAssert.True(queued, "Orianna attacks");
            var count = HitsOn(match, "Foe").Count;
            for (var step = 0; step < 60 && HitsOn(match, "Foe").Count == count; step++) match.Advance(0.05);
            match.Advance(0.05);
        }
        var procs = HitsOn(match, "Foe").Where(hit => hit.Kind == "Proc").Select(hit => hit.Raw).ToList();
        TestAssert.Equal(4, procs.Count, $"one magic hit per attack ({string.Join(", ", HitsOn(match, "Foe").Select(hit => $"{hit.Kind} {hit.Raw}"))})");
        TestAssert.True(procs.Zip(new[] { 10.0, 12.0, 14.0, 14.0 }).All(pair => Math.Abs(pair.First - pair.Second) < 0.01),
            $"10, 12, 14 then 14 magic ({string.Join(", ", procs)})");
        TestAssert.Equal(2, match.Foe.Buffs.Where(buff => buff.Name == "OrianaPowerDagger").Sum(buff => buff.Stacks), "two daggers on the foe at most");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    /// <summary>Command: Attack at rank five deals 180 plus 0.5 ability power to the first unit (1.0.0.142 base damage, 1.0.0.143 ratio).</summary>
    [Check("authored150.orianna-command-attack-deals-180-plus-half-ability-power-at-rank-five")]
    public static void CommandAttackDamage()
    {
        using var match = Arena();
        match.Learn(5);
        match.GiveAbilityPower();
        match.Refill();
        match.Advance(0.5);
        var ap = match.Hero.AbilityPower;
        TestAssert.True(match.Cast(0, at: new Position2(7300, 7000)), "Command: Attack casts on the foe");
        match.Advance(1.5);
        var hits = HitsOn(match, "Foe");
        TestAssert.Equal(1, hits.Count, $"one hit ({string.Join(", ", hits.Select(hit => $"{hit.Kind} {hit.Raw}"))})");
        NearF32(180.0 + 0.5 * ap, hits[0].Raw, $"180 + 0.5 x {ap} ability power");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    /// <summary>Command: Dissonance at rank one deals 70 plus 0.7 ability power around the ball (1.0.0.142).</summary>
    [Check("authored150.orianna-command-dissonance-deals-70-plus-seven-tenths-ability-power")]
    public static void CommandDissonanceDamage()
    {
        using var match = Arena();
        match.Learn(1);
        match.GiveAbilityPower();
        match.Refill();
        match.Foe.Position = new Position2(7150, 7000);
        match.Advance(0.5);
        var ap = match.Hero.AbilityPower;
        TestAssert.True(match.Cast(1), "Command: Dissonance casts with the ball on Orianna");
        match.Advance(0.5);
        var hits = HitsOn(match, "Foe");
        TestAssert.True(hits.Count >= 1, "the pulse hits the foe beside her");
        NearF32(70.0 + 0.7 * ap, hits[0].Raw, $"70 + 0.7 x {ap} ability power");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    /// <summary>
    /// The ball on an allied champion leashes back past 1225 (1.0.0.142: "Ball leash range increased by 100 when attached to an allied
    /// champion"), not 1125; the distance is the gap between the bodies (scripting.bb-orianna-pickup-and-leash-read-the-gap-between-the-bodies).
    /// </summary>
    [Check("authored150.orianna-ball-on-an-ally-leashes-at-1225")]
    public static void BallOnAnAllyLeashesAt1225()
    {
        using var match = Arena();
        match.Learn(1);
        match.Refill();
        match.Advance(0.5);
        TestAssert.True(match.Cast(2, match.Ally), "Command: Protect on the ally");
        match.Advance(1.0);
        TestAssert.True(match.Ally.Buffs.Any(buff => buff.Name == "OrianaGhost"), "the ball sits on the ally");
        var radii = match.Hero.CombatRadius + match.Ally.CombatRadius;
        void Stand(double gap)
        {
            match.Hero.Position = new Position2(match.Ally.Position.X - radii - gap, match.Ally.Position.Z);
            // 1.0.0.150: the leash is OrianaGhost's update, which runs on its holder's pass (0.26 s at Riot).
            match.Advance(0.1 + HolderPass150.Lag);
        }
        Stand(1200.0);
        TestAssert.True(match.Ally.Buffs.Any(buff => buff.Name == "OrianaGhost"), "a gap of 1200 (past the ground ball's 1125) keeps the ball on the ally");
        Stand(1224.0);
        TestAssert.True(match.Ally.Buffs.Any(buff => buff.Name == "OrianaGhost"), "a gap of 1224 keeps it");
        Stand(1226.0);
        TestAssert.False(match.Ally.Buffs.Any(buff => buff.Name == "OrianaGhost"), "a gap of 1226 sends it back");
        TestAssert.True(match.Hero.Buffs.Any(buff => buff.Name == "OrianaGhostSelf"), "to Orianna");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    /// <summary>
    /// Command: Shockwave's stun ends with its pull (1.0.0.142: "Shockwave no longer stuns units for longer than the duration of the movement"):
    /// the pull of about 365 units at 775 lasts about 0.47 s, the 0.75 s OrianaStun and MoveAwayCollision end with it (Patches/MoveAwayCollision.lua).
    /// </summary>
    [Check("authored150.orianna-shockwave-stun-ends-with-the-pull")]
    public static void ShockwaveStunEndsWithThePull()
    {
        using var match = Arena();
        match.Learn(3);
        match.Refill();
        match.Advance(0.5);
        TestAssert.True(match.Cast(3), "Command: Shockwave with the ball on Orianna");
        double? stunned = null, freed = null;
        for (var step = 0; step < 45 && freed is null; step++)
        {
            match.Advance(Step);
            var held = match.Foe.Buffs.Any(buff => buff.Name is "OrianaStun" or "MoveAwayCollision");
            if (held && stunned is null) stunned = match.Now;
            if (!held && stunned is not null) freed = match.Now;
        }
        TestAssert.True(stunned is not null && freed is not null, "the foe is stunned, then freed");
        var held2 = freed!.Value - stunned!.Value;
        TestAssert.True(held2 is > 0.4 and < 0.6, $"for the pull's time, about 0.47 s, not 0.75 s ({held2:0.000} s)");
        TestAssert.True(match.Foe.ForcedMove is null, "the pull is over when the stun ends");
        TestAssert.True(match.Foe.Position.X < 7000.0, $"the foe was pulled across the ball ({match.Foe.Position.X:0})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }
}
