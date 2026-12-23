using System.Buffers.Binary;
using System.Numerics;
using Amberline.Core;
using Amberline.Network.Replication;
using Amberline.Simulation;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests.Pets;

/// <summary>
/// The pool of the units scripts spawn, their time bar, as one client reads it off the wire and as the recorded 1.0.0.132 games send it (136 games,
/// 22 December 2026): a ward starts at 180 of 180 and loses 1 a second, a mushroom starts at 600 and a Jack in the Box at 60, and both lose 0.5
/// every half second.
/// </summary>
public static class SpawnedUnitPoolChecks
{
    [Check("pets.p132-ward-pool-is-its-time-left")]
    public static void AWardShowsItsRemainingLife()
    {
        using var match = SpawnedUnitRegenChecks.Arena("Morgana");
        var wire = Observe(match, Team.Order, match.Hero);
        match.Hero.Inventory = [new InventorySlot(2044), null, null, null, null, null];
        TestAssert.True(UseItem(match, 1, new Position2(7200, 7000)), "the ward is placed");
        var ward = SpawnedUnitRegenChecks.Spawned(match, "SightWard");
        var placed = match.Now;
        match.Advance(10.0);
        var pool = Pool(wire, ward.NetId);
        TestAssert.Equal((180f, 180f), (pool[0].Mana, pool[0].Max), "the ward's first block");
        AssertSteps(pool, 1.0, 1.0);
        TestAssert.Near(180.0 - (match.Now - placed), pool[^1].Mana, 1.5, "the bar is the time left");
        TestAssert.True(pool.Count(step => step.Length == 23) >= pool.Count - 4, "a loss goes out as the pool alone (but where another field moved with it): " + string.Join(" ", pool.Select(step => $"{step.Mana}:{step.Length}")));
    }

    [Check("pets.p132-mushroom-and-box-pools-run-down")]
    public static void AMushroomAndABoxRunDown()
    {
        foreach (var (champion, slot, name, full) in new[] { ("Teemo", 3, "TeemoMushroom", 600f), ("Shaco", 1, "ShacoBox", 60f) })
        {
            using var match = SpawnedUnitRegenChecks.Arena(champion);
            var wire = Observe(match, Team.Order, match.Hero);
            TestAssert.True(match.Cast(slot, at: new Position2(7000, 7150)), name + " is placed");
            var unit = SpawnedUnitRegenChecks.Spawned(match, name);
            match.Advance(8.0);
            var pool = Pool(wire, unit.NetId);
            TestAssert.Equal((full, full), (pool[0].Mana, pool[0].Max), name + "'s first block");
            AssertSteps(pool, 0.5, 0.5);
            TestAssert.True(pool.Count(step => step.Length == 23) >= pool.Count - 4, name + ": a loss goes out as the pool alone (but where another field moved with it): " + string.Join(" ", pool.Select(step => $"{step.Mana}:{step.Length}")));
        }
    }

    /// <summary>A client that lost sight of a mushroom gets the pool it has when it comes back into view.</summary>
    [Check("pets.p132-pool-is-current-after-the-fog")]
    public static void AReentryCarriesThePool()
    {
        using var match = SpawnedUnitRegenChecks.Arena("Morgana");
        match.Hero.Inventory = [new InventorySlot(2044), null, null, null, null, null];
        match.Foe.Position = new Position2(7600, 7000);
        var wire = Observe(match, Team.Chaos, match.Foe);
        // An enemy sees a sight ward only with true sight of its own: its team's vision ward beside it.
        match.Foe.Inventory = [new InventorySlot(2043), null, null, null, null, null];
        TestAssert.True(UseItem(match, 3, new Position2(7400, 7000)), "the enemy's vision ward");
        TestAssert.True(UseItem(match, 1, new Position2(7200, 7000)), "the ward");
        match.Advance(2.0);
        var ward = match.Runtime.World.Entities.Values.Single(unit => unit.IsWard && unit.Team == Team.Order);
        TestAssert.True(Pool(wire, ward.NetId).Count > 0, "the enemy sees the ward");
        var eye = match.Runtime.World.Entities.Values.Single(unit => unit.IsWard && unit.Team == Team.Chaos);
        var spot = eye.Position;
        eye.Position = match.Foe.Position = new Position2(12000, 12000);
        match.Advance(5.0);
        var lost = Pool(wire, ward.NetId)[^1].Mana;
        eye.Position = match.Foe.Position = spot;
        match.Advance(0.3);
        var back = Pool(wire, ward.NetId)[^1].Mana;
        TestAssert.True(lost - back >= 4.0, $"the pool is the ward's present one ({lost} before the fog, {back} after)");
        TestAssert.Near(ward.Mana, back, 1.0, "and matches the server's");
    }

    /// <summary>The seat's use of its first item slot on the ground, as its client asks for it (0xA3).</summary>
    internal static bool UseItem(Match match, int seat, Position2 at)
    {
        var request = new byte[34];
        request[0] = 0xA3;
        request[5] = 4 << 1;
        BinaryPrimitives.WriteUInt32LittleEndian(request.AsSpan(1), match.Runtime.Session.Participants[seat - 1].Hero!.NetId);
        foreach (var offset in new[] { 6, 18 })
        {
            BinaryPrimitives.WriteSingleLittleEndian(request.AsSpan(offset), (float)at.X);
            BinaryPrimitives.WriteSingleLittleEndian(request.AsSpan(offset + 8), (float)at.Z);
        }
        var accepted = false;
        match.Runtime.Session.Receive(seat, 1, match.Runtime.Cipher.Encrypt(request), context => accepted = match.Runtime.Dependencies.Gameplay(context));
        return accepted;
    }

    private static void AssertSteps(List<(double At, float Mana, float Max, int Length)> pool, double amount, double seconds)
    {
        TestAssert.True(pool.Count >= 6, $"the pool runs down on the wire ({pool.Count} values)");
        for (var index = 1; index < pool.Count; index++)
        {
            TestAssert.Near(amount, pool[index - 1].Mana - pool[index].Mana, 1e-3, $"loss {index}");
            if (index > 1) TestAssert.Near(seconds, pool[index].At - pool[index - 1].At, 0.1, $"time between losses {index}");
        }
    }

    /// <summary>The mMP values (LOCAL1 bit 1, with the last mMaxMP, bit 3) one client was sent for a unit, and the length of the block each came in.</summary>
    private static List<(double At, float Mana, float Max, int Length)> Pool(WireCapture wire, uint netId)
    {
        var values = new List<(double, float, float, int)>();
        var max = 0f;
        // The capture stands before the connection's own store, which drops the fields its client already holds.
        var store = new ClientReplicationStore();
        foreach (var (at, captured) in wire.Packets)
        {
            if (store.Process(captured) is not { } packet) continue;
            var bytes = packet.Plaintext.Span;
            if (bytes.Length < 19 || bytes[0] != 0xCD || (bytes[10] & 0x02) == 0 || BinaryPrimitives.ReadUInt32LittleEndian(bytes[11..]) != netId) continue;
            var from = 15;
            if ((bytes[10] & 0x01) != 0) from += 4 + 4 * BitOperations.PopCount(BinaryPrimitives.ReadUInt32LittleEndian(bytes[from..]));
            var mask = BinaryPrimitives.ReadUInt32LittleEndian(bytes[from..]);
            if ((mask & 0x08) != 0) max = BinaryPrimitives.ReadSingleLittleEndian(bytes[(from + 4 + 4 * BitOperations.PopCount(mask & 0x07))..]);
            if ((mask & 0x02) == 0) continue;
            var mana = BinaryPrimitives.ReadSingleLittleEndian(bytes[(from + 4 + 4 * BitOperations.PopCount(mask & 0x01))..]);
            // The creation burst repeats the full block.
            if (values.Count == 0 || values[^1].Item2 != mana) values.Add((at, mana, max, bytes.Length));
        }
        return values;
    }
}
