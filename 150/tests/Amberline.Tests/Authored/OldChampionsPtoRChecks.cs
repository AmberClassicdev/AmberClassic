using Amberline.Core;
using Amberline.Data;
using Amberline.Scripting.BuildingBlocks;
using Amberline.Simulation;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. Pantheon, Poppy, Renekton, Riven and Rumble on 1.0.0.150: the rows of BbScriptOverrides.Line150.OtoR.PtoR.cs and the patch files of
/// 150/scripts/Patches that put their 1.0.0.132 scripts to the 1.0.0.133-1.0.0.150 patch notes.
/// </summary>
public static class OldChampionsPtoRChecks
{
    private static readonly string[] PtoRScripts =
    [
        "RenektonSliceAndDice", "RenektonDice", "RumbleFlameThrowerSpray", "RumbleFlameThrowerSpraySuper", "RumbleGrenadeMissile", "RumbleShield",
    ];

    private static bool HoldsNumbers(BbValue? value, double[] numbers) => value switch
    {
        BbValue.Table table => table.Items.Count == numbers.Length &&
                               table.Items.Select((item, i) => item is BbValue.Number n && n.Value == numbers[i]).All(x => x),
        BbValue.Number number => numbers.Length == 1 && number.Value == numbers[0],
        _ => false,
    };

    /// <summary>Each row finds its table or literal in the loaded script: the 150 value is there and the 132 one is gone.</summary>
    [Check("authored150.old-champions-p-to-r-rows-replace-the-132-numbers")]
    public static void RowsReplaceThe132Numbers()
    {
        var rows = BbScriptOverrides.Rows.Where(row => PtoRScripts.Contains(row.Script)).ToList();
        TestAssert.Equal(10, rows.Count, "the Pantheon-Rumble rows");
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

    private static Match Arena(string champion, int rank = 1, string foe = "Ezreal")
    {
        var match = new Match(champion, foeChampion: foe);
        match.Learn(rank);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7150, 7000);
        match.FarFoe.Position = new Position2(12000, 12000);
        match.Foe.SpellBlock = 0.0;
        match.Hero.Facing = new Position2(1.0, 0.0);
        match.Refill();
        return match;
    }

    /// <summary>Rumble's heat and Renekton's fury are their mana pool.</summary>
    private static void SetPool(Match match, double value)
    {
        match.Hero.Mana = value;
        match.Runtime.Effects.SendStats(match.Hero);
    }

    private static string Hits(Match match) =>
        string.Join(" ", HitsOn(match, "Foe").Select(hit => $"{hit.At:0.00}:{hit.Dealt:0.##}/{hit.Raw:0.##}/{hit.Kind}"));

    /// <summary>Slice and Dice at rank five, fifty fury: Dice cuts the target's armour by 35 percent (1.0.0.140b; 132: 25).</summary>
    [Check("authored150.renekton-dice-fifty-fury-cuts-armour-by-thirty-five-percent-at-rank-five")]
    public static void RenektonDiceRankFive()
    {
        using var match = Arena("Renekton", rank: 5);
        var start = match.Hero.Position;
        match.Foe.Position = new Position2(start.X + 260.0, start.Z);
        SetPool(match, 0.0);
        TestAssert.True(match.Cast(2, at: match.Foe.Position), "Slice casts");
        match.Advance(1.0);
        SetPool(match, 50.0);
        var armourBefore = match.Foe.Armor;
        TestAssert.True(match.Cast(2, at: start), "the empowered Dice casts");
        match.Advance(1.0);
        TestAssert.True(match.Foe.Buffs.Any(buff => buff.Name == "RenektonSliceAndDiceDebuff"), "the armour cut is on the foe");
        TestAssert.Near(armourBefore * 0.65, match.Foe.Armor, 0.01, $"the armour is 35 percent less ({armourBefore:0.##} -> {match.Foe.Armor:0.##})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    /// <summary>Flamespitter at ranks two and five: six sprays, 160 and 370 magic damage in all (1.0.0.144; 132: 180 and 450), the Effect1 of the 150 data.</summary>
    [Check("authored150.rumble-flamespitter-deals-the-144-total-in-six-sprays")]
    public static void RumbleFlamespitterTotal()
    {
        foreach (var rank in new[] { 2, 5 })
        {
            using var match = Arena("Rumble", rank);
            SetPool(match, 0.0);
            match.Advance(0.8);
            TestAssert.True(match.Cast(0, match.Hero), "Flamespitter is cast");
            match.Advance(4.0);
            var hits = HitsOn(match, "Foe");
            var total = GameData.Default.Spell("RumbleFlameThrower", 5).EffectNumber(1, rank);
            TestAssert.Near(new[] { 90.0, 160.0, 230.0, 300.0, 370.0 }[rank - 1], total, 1e-6, "the 150 data's Effect1 is the 1.0.0.144 total");
            TestAssert.Equal(6, hits.Count, $"six sprays (hits {Hits(match)})");
            TestAssert.Near(total, hits.Sum(hit => hit.Raw), 0.01, $"rank {rank}: {total} in all (hits {Hits(match)})");
            TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
        }
    }

    /// <summary>In the Danger Zone, Flamespitter's sprays are a quarter stronger (1.25, 1.0.0.144; 132: 1.3).</summary>
    [Check("authored150.rumble-danger-zone-flamespitter-is-a-quarter-stronger")]
    public static void RumbleDangerZoneFlamespitter()
    {
        using var match = Arena("Rumble", rank: 2);
        SetPool(match, 50.0);
        match.Advance(0.6);
        SetPool(match, 50.0);
        TestAssert.True(match.Cast(0, match.Hero), "Flamespitter is cast at fifty heat");
        match.Advance(0.4);
        TestAssert.True(Buff(match.Hero, "RumbleFlameThrowerBuff") is not null, "the Danger Zone cast fires the super sprays");
        match.Advance(3.6);
        var hits = HitsOn(match, "Foe");
        TestAssert.Equal(6, hits.Count, $"six sprays (hits {Hits(match)})");
        TestAssert.Near(160.0 * 1.25, hits.Sum(hit => hit.Raw), 0.01, $"160 x 1.25 in all (hits {Hits(match)})");
    }

    /// <summary>Scrap Shield in the Danger Zone: the speed boost is a quarter larger (rank one: 10% -> 12.5%; 132: 13%).</summary>
    [Check("authored150.rumble-danger-zone-scrap-shield-is-a-quarter-larger")]
    public static void RumbleDangerZoneScrapShield()
    {
        using var match = Arena("Rumble");
        var baseSpeed = match.Hero.Speed;
        SetPool(match, 50.0);
        match.Advance(0.6);
        SetPool(match, 50.0);
        TestAssert.True(match.Cast(1, match.Hero), "Scrap Shield is cast at fifty heat");
        match.Advance(0.4);
        TestAssert.Near(baseSpeed * 1.125, match.Hero.Speed, 0.5, $"the boost is 12.5 percent ({baseSpeed:0.#} -> {match.Hero.Speed:0.#})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    /// <summary>Electro Harpoon in the Danger Zone: 55 x 1.25 at rank one (132: 55 x 1.3).</summary>
    [Check("authored150.rumble-danger-zone-harpoon-is-a-quarter-stronger")]
    public static void RumbleDangerZoneHarpoon()
    {
        using var match = Arena("Rumble");
        SetPool(match, 50.0);
        match.Advance(0.6);
        SetPool(match, 50.0);
        TestAssert.True(match.Cast(2, at: match.Foe.Position), "the harpoon is cast at fifty heat");
        match.Advance(1.5);
        TestAssert.True(HitsOn(match, "Foe").Any(hit => Math.Abs(hit.Raw - 55.0 * 1.25) < 0.01), $"the harpoon deals 68.75 (hits {Hits(match)})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    /// <summary>A ground cast through the production packet path (an item slot: a ward), as ChampionLiveRegressionChecks' TryCastGround.</summary>
    private static bool CastGround(Match match, int seat, Entity caster, int slot, Position2 point)
    {
        var request = new byte[34]; request[0] = 0xA3; request[5] = (byte)(slot << 1);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(request.AsSpan(1), caster.NetId);
        foreach (var offset in new[] { 6, 18 })
        {
            System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(request.AsSpan(offset), (float)point.X);
            System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(request.AsSpan(offset + 8), (float)point.Z);
        }
        var accepted = false;
        match.Runtime.Session.Receive(seat + 1, 1, match.Runtime.Cipher.Encrypt(request), context => accepted = match.Runtime.Dependencies.Gameplay(context));
        match.Runtime.Delivery.Flush();
        return accepted;
    }

    /// <summary>
    /// Devastating Blow's swing on an enemy sight ward takes one of its three points, as a plain swing does (1.0.0.150 notes: "Devastating Blow
    /// now damages wards properly"; the 132 script zeroed the swing and the ward refused the spell hit), and still strikes a champion afterwards.
    /// </summary>
    [Check("authored150.poppy-devastating-blow-damages-a-ward")]
    public static void PoppyDevastatingBlowWard()
    {
        using var match = Arena("Poppy");
        match.Foe.Position = new Position2(7300, 7000);
        match.Foe.Inventory = [new InventorySlot(2044), null, null, null, null, null];
        match.Runtime.HeroStats.Refresh(match.Foe, push: false);
        match.Advance(0.3);
        TestAssert.True(CastGround(match, 2, match.Foe, 4, new Position2(7100, 7000)), "the foe places a sight ward");
        match.Advance(0.6);
        var ward = match.Runtime.World.Entities.Values.Single(unit => unit.IsWard);
        TestAssert.True(Buff(ward, "SharedWardBuff") is not null, "the ward carries SharedWardBuff");
        var before = ward.Health;
        TestAssert.True(match.Cast(0), "Devastating Blow casts");
        match.Advance(0.2);
        var queued = false;
        for (var step = 0; step < 60 && !queued; step++)
        {
            queued = match.Runtime.Combat.QueueBasicAttack(match.Hero, ward);
            if (!queued) match.Advance(0.05);
        }
        TestAssert.True(queued, "Poppy swings at the ward");
        match.Advance(1.5);
        TestAssert.Near(before - 1.0, ward.Health, 1e-6, $"the ward loses one point ({before} -> {ward.Health})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }
}
