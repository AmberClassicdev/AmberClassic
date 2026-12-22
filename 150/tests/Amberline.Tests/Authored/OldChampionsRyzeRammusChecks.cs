using Amberline.Core;
using Amberline.Data;
using Amberline.Scripting.BuildingBlocks;
using Amberline.Simulation.Spells.Bb;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. Ryze and Rammus on 1.0.0.150: the rows of BbScriptOverrides.Line150.OtoR.RyzeRammus.cs, the patch files of 150/scripts/Patches
/// (SpellFlux, DesperatePower, CharScriptRyze) and Spell Flux's 1.0.0.150 record under its 132 chain cast type (GameDataPaths.ScriptCastType).
/// The rest of Ryze's spells is checked in Scripting/BbRyzeChecks.cs, at the 150 values.
/// </summary>
public static class OldChampionsRyzeRammusChecks
{
    private static readonly string[] Scripts = ["Overload", "RunePrison", "CharScriptRyze", "DefensiveBallCurl", "CharScriptRammus"];

    private static BbScript Load(string name) =>
        name.StartsWith("CharScript", StringComparison.Ordinal) ? CharScript(name["CharScript".Length..]) : Script(name);

    private static bool HoldsNumbers(BbValue? value, double[] numbers) => value switch
    {
        BbValue.Table table => table.Items.Count == numbers.Length &&
                               table.Items.Select((item, i) => item is BbValue.Number n && n.Value == numbers[i]).All(x => x),
        BbValue.Number number => numbers.Length == 1 && number.Value == numbers[0],
        _ => false,
    };

    /// <summary>Each Ryze and Rammus row finds its table or literal in the loaded script: the 150 value is there and the 132 one is gone.</summary>
    [Check("authored150.ryze-rammus-rows-replace-the-132-numbers")]
    public static void RowsReplaceThe132Numbers()
    {
        var rows = BbScriptOverrides.Rows.Where(row => Scripts.Contains(row.Script)).ToList();
        TestAssert.Equal(11, rows.Count, "the Ryze and Rammus rows");
        foreach (var row in rows)
        {
            var blocks = Load(row.Script).Walk().Select(item => item.Block)
                .Where(block => row.DestVar is null || block.Text("DestVar") == row.DestVar).ToList();
            TestAssert.True(blocks.Any(block => HoldsNumbers(block.Param(row.Table), row.Wiki)),
                $"{row.Script} {row.Table} {row.DestVar} holds {string.Join("/", row.Wiki)}");
            // Overload's splash ratio goes from 0.1 to the 0.2 its hit had: that 0.2 is another row's new value.
            if (rows.Any(other => other.Script == row.Script && other.Table == row.Table && other.Wiki.SequenceEqual(row.Shipped))) continue;
            TestAssert.False(blocks.Any(block => HoldsNumbers(block.Param(row.Table), row.Shipped)),
                $"{row.Script} {row.Table} {row.DestVar} no longer holds {string.Join("/", row.Shipped)}");
        }
        // The numbers the 1.0.0.150 records carry for the same rows.
        var overload = GameData.Default.Spell("Overload", 5);
        var prison = GameData.Default.Spell("RunePrison", 5);
        var curl = GameData.Default.Spell("DefensiveBallCurl", 5);
        for (var rank = 1; rank <= 5; rank++)
        {
            TestAssert.Equal(35.0 + 25.0 * rank, overload.EffectNumber(1, rank), $"Overload Effect1 rank {rank}");
            TestAssert.Equal(0.5 + 0.25 * rank, prison.EffectNumber(1, rank), $"Rune Prison Effect1 rank {rank}");
            TestAssert.Equal(20.0 + 20.0 * rank, curl.EffectNumber(1, rank), $"Defensive Ball Curl Effect1 rank {rank}");
        }
    }

    /// <summary>
    /// Spell Flux reads its 1.0.0.150 record (V1.0.0.139: mana, projectile speed, the 1% mana ratio) and keeps the chain cast type of its 1.0.0.132
    /// script; Desperate Power gives no maximum mana by rank any more and the 150 tooltip numbers of the three spells are filled.
    /// </summary>
    [Check("authored150.ryze-spell-flux-reads-its-150-record-and-bounces-with-spell-flux-missile")]
    public static void SpellFluxReadsIts150RecordAndBouncesWithSpellFluxMissile()
    {
        var flux = GameData.Default.Spell("SpellFlux", 5);
        // Port 150 (Spells/SpellFlux.lua): the 1.0.0.150 cast type, a plain missile; the bounces are SpellFluxMissile casts, Ryze's ExtraSpell2.
        TestAssert.Equal(1, BbChampionModule.CastType(flux), "the 1.0.0.150 cast type (a plain missile)");
        TestAssert.Equal(1, BbChampionModule.CastType(GameData.Default.Spell("SpellFluxMissile", 5)), "SpellFluxMissile is a plain missile too");
        TestAssert.True(Script("SpellFluxMissile").Walk().Any(item => item.Block.Function == "BBSpellCast" && item.Block.Number("SlotNumber") == 1),
            "a bounce casts the next bounce (ExtraSlots 1)");
        TestAssert.Equal([60.0, 70.0, 80.0, 90.0, 100.0], flux.ManaCosts.ToArray(), "the 1.0.0.150 mana costs");
        TestAssert.Near(1000.0, flux.MissileSpeed, 1e-6, "the 1.0.0.150 projectile speed");
        TestAssert.Near(1.0, flux.EffectNumber(3, 1), 1e-9, "Effect3: 1% of maximum mana");
        var blocks = Script("SpellFlux").Walk().Select(item => item.Block).ToList();
        TestAssert.True(blocks.Any(block => block.Function == "BBMath" && block.Text("DestVar") == "ManaDamage" && block.Number("Src2Value") == 0.01),
            "Spells/SpellFlux.lua: 1% of maximum mana");
        var character = CharScript("Ryze").Walk().Select(item => item.Block).ToList();
        TestAssert.False(character.Any(block => block.Function == "BBIncPermanentFlatPARPoolMod"), "no mana by ultimate rank");
    }

    /// <summary>Defensive Ball Curl gives 40 armor and 40 magic resist at rank one (1.0.0.134), and costs the 1.0.0.150 record's 40 mana (1.0.0.142).</summary>
    [Check("authored150.rammus-defensive-ball-curl-gives-forty-at-rank-one")]
    public static void DefensiveBallCurlGivesFortyAtRankOne()
    {
        using var match = new Match("Rammus");
        match.Learn(1);
        match.Advance(0.5);
        match.Refill();
        var armor = match.Hero.Armor;
        var resist = match.Hero.SpellBlock;
        var mana = match.Hero.Mana;
        TestAssert.True(match.Cast(1), "Defensive Ball Curl");
        match.Advance(0.2);
        TestAssert.True(Buff(match.Hero, "DefensiveBallCurl") is not null, "the buff is on: " + Names(match.Hero));
        TestAssert.Near(armor + 40.0, match.Hero.Armor, 1e-6, "40 armor");
        TestAssert.Near(resist + 40.0, match.Hero.SpellBlock, 1e-6, "40 magic resist");
        TestAssert.Near(mana - 40.0, match.Hero.Mana, 1.0, "40 mana");
        TestAssert.Equal([70.0, 80.0, 90.0, 100.0, 110.0], GameData.Default.Spell("PowerBall", 5).ManaCosts.ToArray(), "Powerball's 1.0.0.150 mana costs");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    /// <summary>Powerball's impact is one effect on Rammus whatever the number of units hit: 207 of 207 hits of Riot's 1.0.0.151/152 replays.</summary>
    [Check("authored150.rammus-powerball-shows-one-impact-for-all-the-units-it-hits")]
    public static void PowerballShowsOneImpact()
    {
        using var match = new Match("Rammus");
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7300, 7000);
        match.Ally.Position = new Position2(3000, 3000);
        match.Learn(1);
        match.Refill();
        var minions = new[] { LaneMinion(match, new Position2(7350, 7100)), LaneMinion(match, new Position2(7350, 6900)) };
        TestAssert.True(match.Cast(0, match.Hero), "Powerball");
        match.Advance(0.3);
        match.Hero.Position = new Position2(7260, 7000);
        match.Advance(0.4);
        TestAssert.True(Buff(match.Foe, "PowerBallSlow") is not null, "the foe is hit: " + Names(match.Foe));
        TestAssert.True(minions.All(minion => Buff(minion, "PowerBallSlow") is not null), "the two minions are hit");
        TestAssert.Equal(1, match.Log.EffectCalls.Count(call => string.Equals(call.Name, "PowerballHit.troy", StringComparison.OrdinalIgnoreCase)), "one impact");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }
}
