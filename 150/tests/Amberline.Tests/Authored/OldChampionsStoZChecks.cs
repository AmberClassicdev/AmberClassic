using Amberline.Core;
using Amberline.Data;
using Amberline.Scripting.BuildingBlocks;
using Amberline.Simulation;
using Amberline.Simulation.Combat;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. Old champions S to Z on 1.0.0.150: the rows of BbScriptOverrides.Line150.StoZ.cs and the patch files of 150/scripts/Patches that
/// put their 1.0.0.132 scripts to the 1.0.0.133-1.0.0.150 patch notes.
/// </summary>
public static class OldChampionsStoZChecks
{
    private static readonly string[] StoZScripts =
    [
        "TwoShivPoison", "SpiralBladeMissile", "OnTheHunt", "AstralBlessing", "Infuse", "StarcallDamage", "ShyvanaDragonScales", "SwainMetamorphism",
        "UdyrTurtleStance", "UrgotTerrorCapacitorActive2", "UrgotSwap2", "VladimirTidesofBloodNuke", "VladimirHemoplagueMissile", "InfiniteDuress",
        "HungeringStrike", "XerathMageChains", "XerathMageChainsExtended", "BantamTrap", "ToxicShotParticle", "ShenFeint", "ShenStandUnited",
    ];

    private static IEnumerable<BbBlock> AllBlocks(BbScript script) =>
        script.Walk().Select(item => item.Block);

    private static bool HoldsNumbers(BbValue? value, double[] numbers) => value switch
    {
        BbValue.Table table => table.Items.Count == numbers.Length &&
                               table.Items.Select((item, i) => item is BbValue.Number n && n.Value == numbers[i]).All(x => x),
        BbValue.Number number => numbers.Length == 1 && number.Value == numbers[0],
        _ => false,
    };

    /// <summary>Each S-Z row finds its table or literal in the loaded script: the 150 value is there and the 132 one is gone.</summary>
    [Check("authored150.old-champions-s-to-z-rows-replace-the-132-numbers")]
    public static void RowsReplaceThe132Numbers()
    {
        var rows = BbScriptOverrides.Rows.Where(row => StoZScripts.Contains(row.Script)).ToList();
        TestAssert.Equal(32, rows.Count, "the S-Z rows");
        foreach (var row in rows)
        {
            var blocks = AllBlocks(Script(row.Script)).Where(block => row.DestVar is null || block.Text("DestVar") == row.DestVar).ToList();
            TestAssert.True(blocks.Any(block => HoldsNumbers(block.Param(row.Table), row.Wiki)),
                $"{row.Script} {row.Table} {row.DestVar} holds {string.Join("/", row.Wiki)}");
            TestAssert.False(blocks.Any(block => HoldsNumbers(block.Param(row.Table), row.Shipped)),
                $"{row.Script} {row.Table} {row.DestVar} no longer holds {string.Join("/", row.Shipped)}");
        }
    }

    [Check("authored150.old-champions-s-to-z-patches-read-bonus-attack-damage")]
    public static void PatchesReadBonusAttackDamage()
    {
        foreach (var (script, variable) in new[] { ("TwoShivPoison", "AttackDamage"), ("InfiniteDuress", "totalAD") })
        {
            var blocks = AllBlocks(Script(script)).ToList();
            TestAssert.False(blocks.Any(block => block.Function == "BBGetTotalAttackDamage"), $"{script} no longer reads the total attack damage");
            TestAssert.True(blocks.Any(block => block.Function == "BBGetStat" && block.Text("DestVar") == variable &&
                                                block.Param("Stat") is BbValue.Reference { Name: "GetFlatPhysicalDamageMod" } or BbValue.Text { Value: "GetFlatPhysicalDamageMod" }),
                $"{script} reads the bonus attack damage into {variable}");
        }
    }

    private static Match Arena(string champion, string foe = "Orianna")
    {
        var match = new Match(champion, foeChampion: foe);
        match.Learn(1);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7300, 7000);
        match.Ally.Position = new Position2(6900, 7100);
        match.Foe.SpellBlock = 0.0;
        match.Foe.Armor = 0.0;
        match.Refill();
        return match;
    }

    /// <summary>
    /// Infuse on an ally gives the ally Effect5 mana and Soraka none (1.0.0.134); it cannot be cast on herself (NotAffectSelf in the 150 data) nor on
    /// an allied minion (1.0.0.139, flag bit 0x10000000).
    /// </summary>
    [Check("authored150.soraka-infuse-restores-only-the-allys-mana")]
    public static void InfuseRestoresOnlyTheAllysMana()
    {
        using var match = Arena("Soraka");
        match.Advance(0.5);
        match.Ally.Mana = 0.0;
        match.Hero.Mana = match.Hero.MaxMana * 0.5;
        var heroMana = match.Hero.Mana;
        TestAssert.True(match.Cast(2, match.Ally), "Infuse casts on the allied champion");
        match.Advance(0.5);
        var restored = GameData.Default.Spell("Infuse", 5).EffectNumber(5, 1);
        TestAssert.Near(restored, match.Ally.Mana, 3.0, $"the ally gets Effect5 mana ({restored}) at rank one");
        TestAssert.True(match.Hero.Mana <= heroMana + 3.0, $"Soraka gets none of it (before {heroMana:0.#}, after {match.Hero.Mana:0.#})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");

        using var self = Arena("Soraka");
        self.Advance(0.5);
        TestAssert.False(self.Cast(2, self.Hero), "Infuse is refused on Soraka herself");
        var minion = LaneMinion(self, new Position2(7000, 7100), Team.Order);
        TestAssert.False(self.Cast(2, minion), "Infuse is refused on an allied minion");
        var enemy = LaneMinion(self, new Position2(7100, 7000), Team.Chaos);
        TestAssert.True(self.Cast(2, enemy), "Infuse still takes an enemy minion");
    }

    /// <summary>Tides of Blood raises Vladimir's healing by Effect4 percent per stack at its rank (1.0.0.134: 4 / 5 / 6 / 7 / 8), not 8 at every rank.</summary>
    [Check("authored150.vladimir-tides-of-blood-heal-bonus-follows-its-rank")]
    public static void TidesHealBonusFollowsTheRank()
    {
        var blocks = AllBlocks(Script("VladimirTidesofBloodNuke")).ToList();
        TestAssert.True(blocks.Any(block => block.Function == "BBGetSpellEffect" && block.Text("SpellName") == "VladimirTidesofBlood"),
            "the heal hook reads VladimirTidesofBlood's effect");
        using var match = Arena("Vladimir");
        match.Advance(0.5);
        match.Hero.Health = match.Hero.MaxHealth * 0.5;
        TestAssert.True(match.Cast(2), "Tides of Blood casts");
        match.Advance(0.3);
        var stacks = match.Hero.Buffs.Count(buff => buff.Name == "VladimirTidesofBloodCost");
        TestAssert.True(stacks >= 1, "one stack of the cost buff");
        var percent = GameData.Default.Spell("VladimirTidesofBlood", 5).EffectNumber(4, 1);
        TestAssert.Near(1.0 + stacks * percent / 100.0, match.Runtime.Combat.HealingReceivedMultiplier(match.Hero), 1e-6,
            $"heals are raised by {percent}% per stack ({stacks} stacks)");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    /// <summary>Warwick's Eternal Thirst at 1.0.0.150 (Patches/CharScriptWarwick.lua): 3 magic damage and 3 health per stack at level 1, up to 3 stacks of EternalThirstBuff on the struck unit.</summary>
    [Check("authored150.warwick-eternal-thirst-deals-and-heals-three-per-stack-at-level-one")]
    public static void EternalThirstDealsAndHeals()
    {
        using var match = Arena("Warwick");
        match.Foe.Position = new Position2(7120, 7000);
        match.Advance(0.5);
        TestAssert.Equal(1, match.Hero.Level, "level one");
        for (var attack = 0; attack < 3; attack++)
        {
            var queued = false;
            for (var step = 0; step < 80 && !queued; step++)
            {
                queued = match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe);
                if (!queued) match.Advance(0.05);
            }
            TestAssert.True(queued, "Warwick attacks");
            var count = HitsOn(match, "Foe").Count;
            for (var step = 0; step < 40 && HitsOn(match, "Foe").Count == count; step++) match.Advance(0.05);
            match.Advance(0.05);
        }
        TestAssert.Equal(3, match.Foe.Buffs.Where(buff => buff.Name == "EternalThirstBuff").Sum(buff => buff.Stacks), "three stacks of EternalThirstBuff on the foe");
        var procs = HitsOn(match, "Foe").Where(hit => hit.Kind == "Proc").Select(hit => hit.Raw).ToList();
        TestAssert.Equal(3, procs.Count, $"one magic hit per attack ({string.Join(", ", HitsOn(match, "Foe").Select(hit => $"{hit.Kind} {hit.Raw}"))})");
        TestAssert.True(procs.Zip(new[] { 3.0, 6.0, 9.0 }).All(pair => Math.Abs(pair.First - pair.Second) < 0.01), $"3, 6 then 9 magic ({string.Join(", ", procs)})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }
    /// <summary>
    /// Explosive Shot's reach is Tristana's attack range, Draw a Bead's growth included (1.0.0.150): 550 at level one, 595 at level six
    /// (550 + 9 a level, scripting.bb-tristana-draw-a-bead-widens-the-attack-range-by-nine-a-level).
    /// </summary>
    [Check("authored150.tristana-explosive-shot-reach-is-her-attack-range")]
    public static void ExplosiveShotReachIsTheAttackRange()
    {
        using var match = new Match("Tristana");
        match.Learn(1);
        match.Refill();
        match.Advance(0.5);
        TestAssert.Near(match.Hero.AttackRange, match.Module.CastRange(match.Hero, 2)!.Value, 1e-6, "the reach at level one is the attack range");
        TestAssert.Near(550.0, match.Module.CastRange(match.Hero, 2)!.Value, 1e-6, "550 at level one");
        var required = ProgressionRules.ExperienceThreshold(6) - match.Hero.Experience;
        if (required > 0.0) match.Runtime.Combat.AwardHeroProgress(match.Hero, experience: required);
        match.Advance(1.0);
        TestAssert.Near(595.0, match.Hero.AttackRange, 1e-6, "the attack range at level six");
        TestAssert.Near(595.0, match.Module.CastRange(match.Hero, 2)!.Value, 1e-6, "the reach follows it at level six");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    /// <summary>Buster Shot on a champion leaves Tristana attacking that champion (1.0.0.138), as Explosive Shot already did.</summary>
    [Check("authored150.tristana-buster-shot-turns-her-on-the-champion-hit")]
    public static void BusterShotTurnsHerOnTheChampion()
    {
        using var match = new Match("Tristana");
        match.Learn(5);
        match.Refill();
        match.Advance(0.5);
        match.Foe.Position = new Position2(match.Hero.Position.X + 500.0, match.Hero.Position.Z);
        TestAssert.True(match.Hero.AttackTarget != match.Foe.NetId, "not attacking the foe before the cast");
        TestAssert.True(match.Cast(3, match.Foe), "Buster Shot is accepted");
        var turned = false;
        for (var step = 0; step < 30 && !turned; step++)
        {
            match.Advance(0.05);
            turned = match.Hero.AttackTarget == match.Foe.NetId;
        }
        TestAssert.True(turned, "Tristana attacks the champion she shot");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }
}
