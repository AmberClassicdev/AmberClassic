using Amberline.Core;
using Amberline.Data;
using Amberline.Scripting.BuildingBlocks;
using Amberline.Scripting.BuildingBlocks.Runtime;
using Amberline.Simulation;
using Amberline.Simulation.Combat;
using Amberline.Simulation.Spells.Bb;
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
        TestAssert.Equal(33, rows.Count, "the S-Z rows");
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

    /// <summary>Warwick's Eternal Thirst at 1.0.0.150 (Patches/CharScriptWarwick.lua): 3 magic damage and 3 health per stack at level 1, up to 3 stacks of EternalThirstBuff on Warwick, cast by the struck unit (Riot's 1.0.0.150 and 151 traffic: the BuffAdd2 is on Warwick).</summary>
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
        TestAssert.Equal(0, match.Foe.Buffs.Count(buff => buff.Name == "EternalThirstBuff"), "no EternalThirstBuff on the foe");
        var held = match.Hero.Buffs.Where(buff => buff.Name == "EternalThirstBuff").ToList();
        TestAssert.Equal(3, held.Sum(buff => buff.Stacks), "three stacks of EternalThirstBuff on Warwick");
        TestAssert.True(held.All(buff => buff.CasterNetId == match.Foe.NetId), "the struck unit is the buff's caster");
        var procs = HitsOn(match, "Foe").Where(hit => hit.Kind == "Proc").Select(hit => hit.Raw).ToList();
        TestAssert.Equal(3, procs.Count, $"one magic hit per attack ({string.Join(", ", HitsOn(match, "Foe").Select(hit => $"{hit.Kind} {hit.Raw}"))})");
        TestAssert.True(procs.Zip(new[] { 3.0, 6.0, 9.0 }).All(pair => Math.Abs(pair.First - pair.Second) < 0.01), $"3, 6 then 9 magic ({string.Join(", ", procs)})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }
    /// <summary>
    /// Eternal Thirst holds one EternalThirstBuff at a time (Riot's 1.0.0.151 replay 9a983d45: a hit on another unit sends BuffRemove2 then BuffAdd2 at
    /// one stack in the same frame): two hits on the foe, then one on a second unit, leave one stack cast by that unit and 3 magic damage on it.
    /// </summary>
    [Check("authored150.warwick-eternal-thirst-starts-again-on-another-target")]
    public static void EternalThirstStartsAgainOnAnotherTarget()
    {
        using var match = Arena("Warwick");
        match.Foe.Position = new Position2(7120, 7000);
        match.FarFoe.Position = new Position2(7000, 7120);
        match.FarFoe.SpellBlock = 0.0;
        match.Advance(0.5);
        void Attack(Entity target, string label)
        {
            var queued = false;
            for (var step = 0; step < 80 && !queued; step++)
            {
                queued = match.Runtime.Combat.QueueBasicAttack(match.Hero, target);
                if (!queued) match.Advance(0.05);
            }
            TestAssert.True(queued, $"Warwick attacks the {label}");
            var health = target.Health;
            for (var step = 0; step < 40 && target.Health >= health; step++) match.Advance(0.05);
            match.Advance(0.05);
        }
        Attack(match.Foe, "foe");
        Attack(match.Foe, "foe");
        var before = match.Hero.Buffs.Where(buff => buff.Name == "EternalThirstBuff").ToList();
        TestAssert.True(before.Count == 1 && before[0].Stacks == 2 && before[0].CasterNetId == match.Foe.NetId, "two stacks from the foe");
        Attack(match.FarFoe, "second unit");
        var after = match.Hero.Buffs.Where(buff => buff.Name == "EternalThirstBuff").ToList();
        TestAssert.True(after.Count == 1 && after[0].Stacks == 1 && after[0].CasterNetId == match.FarFoe.NetId,
            $"one stack from the second unit ({string.Join(", ", after.Select(buff => $"{buff.Stacks} from {buff.CasterNetId:X}"))})");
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
    /// <summary>
    /// Gravity Field acts 0.25 s after it lands (1.0.0.133, "Activation time reduced to 0.25 seconds from 0.5"): the first slow stack comes a
    /// quarter second after the field's buff goes on Viktor, then one every 0.5 s, so the third stack and the stun come at 1.25 s.
    /// </summary>
    [Check("authored150.viktor-gravity-field-acts-a-quarter-second-after-it-lands")]
    public static void GravityFieldActsAfterAQuarterSecond()
    {
        using var match = Arena("Viktor");
        match.Learn(1);
        match.Refill();
        match.Advance(0.2);
        TestAssert.True(match.Cast(1, at: match.Foe.Position), "W is cast on the foe");
        double? field = null, slowed = null, stunned = null;
        for (var waited = 0.0; stunned is null && waited < 4.0; waited += 0.01)
        {
            match.Advance(0.01);
            if (field is null && match.Hero.Buffs.Any(buff => buff.Name == "ViktorGravitonField")) field = match.Now;
            if (slowed is null && match.Foe.Buffs.Any(buff => buff.Name == "ViktorGravitonFieldDebuff")) slowed = match.Now;
            if (match.Foe.Buffs.Any(buff => buff.Name == "ViktorGravitonFieldStun")) stunned = match.Now;
        }
        TestAssert.True(field is not null && slowed is not null && stunned is not null, $"field {field}, slow {slowed}, stun {stunned}");
        // The field's period is tested on Viktor's quarter-second pass (the rule Riot's 150 replays show for every such hook; no replay
        // of Viktor himself exists), so each line comes on his first pass at or after it.
        var first = slowed!.Value - field!.Value;
        TestAssert.True(first is >= 0.25 - 0.035 and <= 0.52, $"the first slow on his first pass 0.25 s after the field ({first})");
        TestAssert.Near(1.0, stunned!.Value - slowed.Value, 0.27, "the stun at the third stack, two half seconds later");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    /// <summary>
    /// Augment: Power's movement speed comes when the Power Transfer missile is launched, not when the cast starts, and lasts 3 s (1.0.0.136).
    /// </summary>
    [Check("authored150.viktor-augment-power-haste-starts-at-the-launch-for-three-seconds")]
    public static void AugmentPowerHasteAtLaunch()
    {
        using var match = Arena("Viktor");
        match.Learn(1);
        match.Refill();
        match.Foe.Position = new Position2(7550, 7000);
        match.Module.Buffs!.Add(new BbBuffRequest(match.Hero, match.Hero, "ViktorAugmentQ", (int)BbBuffAddType.BUFF_REPLACE_EXISTING,
            (int)BbBuffType.BUFF_Internal, 1, 25000.0, 0.0, false, new BbTable(), 1, true));
        match.Advance(0.2);
        var castAt = match.Now;
        TestAssert.True(match.Cast(0, match.Foe), "Power Transfer is cast on the foe");
        double? hasted = null, gone = null;
        for (var waited = 0.0; gone is null && waited < 6.0; waited += 0.01)
        {
            match.Advance(0.01);
            var haste = match.Hero.Buffs.Any(buff => buff.Name == "Haste");
            if (hasted is null && haste) hasted = match.Now;
            if (hasted is not null && !haste) gone = match.Now;
        }
        TestAssert.True(hasted is not null && gone is not null, $"haste {hasted}, gone {gone}");
        TestAssert.True(hasted!.Value - castAt > 0.1, $"the haste waits for the launch, not the start of the cast ({hasted.Value - castAt:0.00} s after the order)");
        // A buff ends on its holder's next pass (0.267 s): Riot's 3 s Haste buffs of the 150 and 151 replays lasted 2.99 to 3.26 s (154 that ran out).
        var lasted = gone!.Value - hasted.Value;
        TestAssert.True(lasted is >= 3.0 - 0.02 and <= 3.0 + 0.267 + 0.02, $"the haste lasts 3 s and ends on Viktor's next pass ({lasted:0.000})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    /// <summary>
    /// The same with the item bought in the shop, as a player has it. Items/3196.luaobj puts ViktorAugmentQ on him, so the buff is the item module's
    /// and the missile his champion module's: from 19 to 23 December 2026 the launch never reached the buff and the item gave no movement speed.
    /// A basic attack, Gravity Field, Death Ray and Chaos Storm give none (1.0.0.136, "Fixed a bug where Viktor could gain the movement speed from
    /// Power Transfer without actually casting the spell"), and the bonus is there again after a death.
    /// </summary>
    [Check("authored150.viktor-augment-power-bought-in-the-shop-gives-its-haste")]
    public static void AugmentPowerBoughtInTheShop()
    {
        using var match = Arena("Viktor");
        match.Learn(1);
        match.Hero.SpellRanks[3] = 1;
        match.Advance(0.5);
        var capture = Observe(match, Team.Order, match.Hero);
        TestAssert.Equal(3200, match.Hero.Inventory[0]!.ItemId, "Viktor starts with the Hex Core");
        match.Hero.Position = MapDefinitions.ShopPosition(Team.Order);
        match.Hero.Gold = 1000;
        var order = new byte[9];
        order[0] = 0x88;
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(order.AsSpan(1), match.Hero.NetId);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(order.AsSpan(5), 3196u);
        TestAssert.True(match.Runtime.Dependencies.Shop.Dispatch(match.Runtime.Session.Participants[0], match.Hero, order), "Augment: Power is bought");
        TestAssert.Equal(3196, match.Hero.Inventory[0]!.ItemId, "it takes the Hex Core's place");
        bool Hasted() => match.Hero.Buffs.Any(buff => buff.Name == "Haste");

        void PowerTransfer(string when)
        {
            match.Hero.Position = new Position2(7000, 7000);
            match.Foe.Position = new Position2(7400, 7000);
            match.Foe.Health = match.Foe.MaxHealth;
            match.Refill();
            match.Advance(0.5);
            var speed = match.Hero.Speed;
            TestAssert.False(Hasted(), $"no haste before the cast ({when})");
            TestAssert.True(match.Cast(0, match.Foe), $"Power Transfer is cast ({when})");
            double? from = null, to = null;
            for (var step = 0; step < 180 && to is null; step++)
            {
                match.Advance(Step);
                if (from is null && Hasted())
                {
                    from = match.Now;
                    TestAssert.Near(speed * 1.3, match.Hero.Speed, 1.0, $"30% movement speed ({when})");
                }
                if (from is not null && !Hasted()) to = match.Now;
            }
            TestAssert.True(from is not null && to is not null, $"the haste comes and goes ({when}): {from} {to}");
            TestAssert.True(to!.Value - from!.Value is >= 3.0 - 0.04 and <= 3.0 + 0.267 + 0.04, $"it lasts 3 s ({when}): {to.Value - from.Value:0.000}");
            TestAssert.Near(speed, match.Hero.Speed, 1.0, $"the speed is his own again ({when})");
        }

        PowerTransfer("bought");
        var name = new byte[4];
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(name, Amberline.Network.Protocol.SpellPackets.BuffNameHash("Haste"));
        TestAssert.True(capture.Packets.Any(entry => entry.Packet.Plaintext.Span.IndexOf(name) >= 0), "the client is told of the Haste buff");

        void NoHaste(string what, Action act)
        {
            match.Refill();
            act();
            for (var step = 0; step < 60; step++)
            {
                match.Advance(Step);
                TestAssert.False(Hasted(), $"{what} gives no movement speed");
            }
        }
        NoHaste("a basic attack", () => match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe));
        NoHaste("Gravity Field", () => TestAssert.True(match.Cast(1, at: match.Foe.Position), "W is cast"));
        NoHaste("Death Ray", () => TestAssert.True(match.Runtime.Spells.HandleCastRequest(match.Hero,
            new SpellCastRequest(2, false, new Position3(7200, 0, 7000), new Position3(7900, 0, 7000), 0), match.Now), "E is cast"));
        NoHaste("Chaos Storm", () => TestAssert.True(match.Cast(3, at: match.Foe.Position), "R is cast"));

        match.Hero.Health = 1.0;
        match.Runtime.Combat.Kill(match.Hero, match.Foe.NetId);
        TestAssert.False(match.Hero.Alive, "Viktor is dead");
        match.Runtime.Combat.ScheduleRespawn(match.Hero);
        match.Advance(5.0);
        TestAssert.True(match.Runtime.Combat.RespawnImmediately(match.Hero), "he respawns");
        TestAssert.True(match.Hero.Alive, "he is back");
        match.Advance(3.5);
        PowerTransfer("after a death");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    /// <summary>Gravity Field stays when Viktor dies (1.0.0.136, "Fixed a bug where it disappeared when Viktor died"): it still slows the foe.</summary>
    [Check("authored150.viktor-gravity-field-outlives-viktor")]
    public static void GravityFieldOutlivesViktor()
    {
        using var match = Arena("Viktor");
        match.Learn(1);
        match.Refill();
        match.Advance(0.2);
        TestAssert.True(match.Cast(1, at: match.Foe.Position), "W is cast on the foe");
        for (var step = 0; step < 100 && !match.Hero.Buffs.Any(buff => buff.Name == "ViktorGravitonField"); step++) match.Advance(0.01);
        match.Hero.Health = 1.0;
        match.Runtime.Combat.Kill(match.Hero, match.Foe.NetId);
        match.Advance(0.05);
        TestAssert.False(match.Hero.Alive, "Viktor is dead");
        TestAssert.True(match.Hero.Buffs.Any(buff => buff.Name == "ViktorGravitonField"), "the field's buff is still on Viktor");
        var stunned = false;
        for (var step = 0; step < 300 && !stunned; step++)
        {
            match.Advance(0.01);
            stunned = match.Foe.Buffs.Any(buff => buff.Name == "ViktorGravitonFieldStun");
        }
        TestAssert.True(stunned, "the field still stuns the foe after Viktor's death");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    /// <summary>
    /// Chaos Storm stays when Viktor dies (1.0.0.136, "Fixed a bug where it disappeared when Viktor died"): two seconds after his death it is
    /// still there and still burns the foe beside it.
    /// </summary>
    [Check("authored150.viktor-chaos-storm-outlives-viktor")]
    public static void ChaosStormOutlivesViktor()
    {
        using var match = Arena("Viktor");
        match.Learn(1);
        match.Hero.SpellRanks[3] = 1;
        match.Refill();
        match.Advance(0.2);
        TestAssert.True(match.Cast(3, at: match.Foe.Position), "R is cast at the foe");
        match.Advance(1.0);
        var storm = match.Runtime.World.Entities.Values.FirstOrDefault(entity => entity.Alive && entity.Buffs.Any(buff => buff.Name == "ViktorChaosStormAOE"));
        TestAssert.True(storm is not null, "the storm is out");
        match.Hero.Health = 1.0;
        match.Runtime.Combat.Kill(match.Hero, match.Foe.NetId);
        var hitsAtDeath = HitsOn(match, "Foe").Count;
        match.Advance(2.0);
        TestAssert.False(match.Hero.Alive, "Viktor is still dead");
        TestAssert.True(storm!.Alive && storm.Buffs.Any(buff => buff.Name == "ViktorChaosStormAOE"), "the storm is still there two seconds after his death");
        TestAssert.True(HitsOn(match, "Foe").Count > hitsAtDeath, "it still hits the foe");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    /// <summary>
    /// The storm is a TempMovableChar, whose model is Maokai's sapling: ViktorExpirationTimer hides it, and kills it from its own OnBuffDeactivate.
    /// Its corpse stays hidden. Riot's word for it is 0x19007 (CanAttack, CanCast, CanMove, Ghosted, NoRender, ForceRenderParticles) from the
    /// creation to the end, for the 13 storms of a 1.0.0.148 replay. Before 23 December 2026 the corpse was sent with 7 and a sapling stood on the
    /// champion the storm followed.
    /// </summary>
    [Check("authored150.viktor-chaos-storm-stays-hidden-as-a-corpse")]
    public static void ChaosStormStaysHiddenAsACorpse()
    {
        using var match = Arena("Viktor");
        match.Learn(1);
        match.Hero.SpellRanks[3] = 1;
        match.Refill();
        match.Advance(0.2);
        var capture = Observe(match, Team.Chaos, match.Foe);
        TestAssert.True(match.Cast(3, at: match.Foe.Position), "R is cast at the foe");
        match.Advance(1.0);
        var storm = match.Runtime.World.Entities.Values.First(entity => entity.Alive && entity.Buffs.Any(buff => buff.Name == "ViktorChaosStormAOE"));
        match.Advance(8.0);
        TestAssert.False(storm.Alive, "the storm is over");
        TestAssert.Equal(0, storm.Buffs.Count, "its buffs went with it");

        var sinceDeath = 0;
        var died = false;
        var words = new List<uint>();
        foreach (var packet in capture.Packets.Select(entry => entry.Packet.Plaintext))
        {
            if (packet.Length >= 5 && packet.Span[0] == 0xA7 && System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(packet.Span[1..]) == storm.NetId)
                died = true;
            if (MinionActionWord(packet.Span, storm.NetId) is not { } word) continue;
            words.Add(Amberline.Network.Protocol.Patch150Wire.ActionState150(word));
            if (died) sinceDeath++;
        }
        TestAssert.True(died, "the client is told of the death");
        TestAssert.True(sinceDeath > 0, "the storm's state is sent again at its death (its deactivation writes Targetable and Invulnerable)");
        TestAssert.True(words.All(word => word == 0x19007u), "every ActionState of the storm is Riot's: " + string.Join(" ", words.Select(word => word.ToString("X"))));
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    /// <summary>The ActionState (132 layout, set 1 bit 4) of a one-unit minion replication block (0xCD), or null when the block carries none.</summary>
    private static uint? MinionActionWord(ReadOnlySpan<byte> packet, uint netId)
    {
        if (packet.Length < 19 || packet[0] != 0xCD || packet[9] != 1 || (packet[10] & 0x02) == 0 || (packet[10] & 0x01) != 0 ||
            System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(packet[11..]) != netId) return null;
        var mask = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(packet[15..]);
        if ((mask & 1u << 4) == 0) return null;
        return System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(packet[(19 + 4 * System.Numerics.BitOperations.PopCount(mask & 0xFu))..]);
    }

    /// <summary>Crushing Blow adds 125 attack range for the armed attack (1.0.0.147b); the range goes back once the attack is spent.</summary>
    [Check("authored150.wukong-crushing-blow-adds-125-attack-range")]
    public static void CrushingBlowAddsRange()
    {
        using var match = Arena("MonkeyKing");
        match.Advance(0.3);
        var range = match.Hero.AttackRange;
        TestAssert.True(match.Cast(0, match.Hero), "Crushing Blow");
        match.Advance(0.2);
        TestAssert.Near(range + 125.0, match.Hero.AttackRange, 1e-6, "125 more attack range while armed");
        match.Foe.Position = new Position2(match.Hero.Position.X + range + 100.0, match.Hero.Position.Z);
        var queued = false;
        for (var step = 0; step < 40 && !queued; step++) { queued = match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe); if (!queued) match.Advance(0.05); }
        TestAssert.True(queued, "the armed attack starts");
        for (var step = 0; step < 60 && match.Hero.Buffs.Any(buff => buff.Name == "MonkeyKingDoubleAttack"); step++) match.Advance(0.05);
        match.Advance(0.1);
        TestAssert.False(match.Hero.Buffs.Any(buff => buff.Name == "MonkeyKingDoubleAttack"), "the attack is spent");
        TestAssert.Near(range, match.Hero.AttackRange, 1e-6, "the range is back");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }
    /// <summary>
    /// Impale does not finish when the target escapes during the cast time (1.0.0.150 notes): a foe moved to 700 during the windup is neither
    /// suppressed nor hurt; a foe that stays, or that walks past the 350 of the cast range, is (Riot's 1.0.0.151 replays: 14 of 14, 357 to 466).
    /// </summary>
    [Check("authored150.skarner-impale-does-not-finish-on-an-escaped-target")]
    public static void ImpaleNeedsTheTargetInRange()
    {
        foreach (var end in new[] { 300.0, 460.0, 700.0 })
        {
            var escapes = end > 470.0;
            using var match = Arena("Skarner");
            match.Hero.SpellRanks[3] = 1;
            match.Refill();
            match.Foe.Position = new Position2(match.Hero.Position.X + 300.0, match.Hero.Position.Z);
            match.Advance(0.2);
            var hits = HitsOn(match, "Foe").Count;
            TestAssert.True(match.Cast(3, match.Foe), "Impale is cast at 300");
            match.Advance(0.05);
            match.Foe.Position = new Position2(match.Hero.Position.X + end, match.Hero.Position.Z);
            match.Advance(0.6);
            var suppressed = match.Foe.Buffs.Any(buff => buff.Name == "SkarnerImpale");
            var hurt = HitsOn(match, "Foe").Skip(hits).Any(hit => hit.Kind == "Spell");
            TestAssert.Equal(!escapes, suppressed, escapes ? "the escaped foe is not suppressed" : $"the foe at {end} is suppressed");
            TestAssert.Equal(!escapes, hurt, escapes ? "nor hurt" : "and hurt");
            TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
        }
    }
}
