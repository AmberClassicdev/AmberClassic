using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL, port 150. Patch notes V1.0.0.150: "Fixed: Mace of Spades now damages wards properly."
/// (150/scripts/Patches/MordekaiserMaceOfSpades.lua). A ward takes one point from a basic
/// attack and nothing from a spell; the 1.0.0.132 scripts turned these empowered swings into spell hits.
/// </summary>
public static class WardHitChecks150
{
    private static (Match Match, Entity Ward) Arena(string champion)
    {
        var match = new Match(champion, foeChampion: "Ezreal");
        match.Learn(1);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7400, 7000);
        match.FarFoe.Position = new Position2(12000, 12000);
        match.Hero.Facing = new Position2(1.0, 0.0);
        match.Refill();
        match.Foe.Inventory = [new InventorySlot(2044), null, null, null, null, null];
        match.Runtime.HeroStats.Refresh(match.Foe, push: false);
        match.Advance(0.3);
        TestAssert.True(CastGround(match, 2, match.Foe, 4, new Position2(7100, 7000)), "the foe places a sight ward");
        match.Advance(0.6);
        var ward = match.Runtime.World.Entities.Values.Single(unit => unit.IsWard);
        TestAssert.True(Buff(ward, "SharedWardBuff") is not null, "the ward carries SharedWardBuff");
        return (match, ward);
    }

    /// <summary>A ground cast through the production packet path (an item slot: a ward), as OldChampionsPtoRChecks does it.</summary>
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

    private static void Swing(Match match, Entity ward, string what)
    {
        var queued = false;
        for (var step = 0; step < 60 && !queued; step++)
        {
            queued = match.Runtime.Combat.QueueBasicAttack(match.Hero, ward);
            if (!queued) match.Advance(0.05);
        }
        TestAssert.True(queued, $"{what}: the swing at the ward is queued");
        match.Advance(1.5);
    }

    [Check("authored150.mordekaiser-mace-of-spades-damages-a-ward")]
    public static void MaceOfSpadesWard()
    {
        var (match, ward) = Arena("Mordekaiser");
        using var _ = match;
        var before = ward.Health;
        TestAssert.True(match.Cast(0), "Mace of Spades casts");
        match.Advance(0.2);
        Swing(match, ward, "Mace of Spades");
        TestAssert.Near(before - 1.0, ward.Health, 1e-6, $"the ward loses one point ({before} -> {ward.Health})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }
}
