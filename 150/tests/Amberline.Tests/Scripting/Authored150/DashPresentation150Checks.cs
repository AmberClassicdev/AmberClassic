using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Network.Protocol;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150 script dashes as Riot's 1.0.0.150/151 servers send them (owner, 20 December 2026: "the jump animations look a bit jerky"):
/// the dash's facing flag follows the script's MovementOrdersFacing, and a dash that lands where its packet said is not followed by a stop.
/// </summary>
public static class DashPresentation150Checks
{
    private static readonly NavigationBounds Bounds = new(0, 14000, 0, 14000);

    // The 132-layout dash (0x68): [op][u32][sync u32][count i16][entry header u32 @11][net id @15][speed @19][gravity @23]
    // [start x @27][start z @31][facing u8 @35].
    private const int FacingAt132 = 35;

    [Check("protocol.150-dash-keeps-facing-flag")]
    public static void FacingFlagOnTheWire()
    {
        foreach (var keep in new[] { false, true })
        {
            var packet = VisionPackets.Dash(0x40000001, new Position2(1000, 2000), new Position2(1400, 2300), 1000.0f, Bounds, syncId: 3,
                gravity: 3.0f, keepFacing: keep);
            var wire = Patch150Wire.ToClient(packet.Channel, packet.Plaintext.Span)!;
            // 150: one-byte entry header @11, net id @12, speed parameters @16, facing at +0x10.
            TestAssert.Equal((byte)(keep ? 1 : 0), wire[16 + 0x10], $"facing byte with keepFacing {keep}");
            var reveal = VisionPackets.DashMovementData(0x40000001, new Position2(1000, 2000), new Position2(1400, 2300), 1000.0f, Bounds,
                syncId: 3, keepFacing: keep);
            // [type u8][sync u32][entry header u32][net id][speed parameters]: facing at 13 + 0x10 in the 132 layout.
            TestAssert.Equal((byte)(keep ? 1 : 0), reveal[13 + 0x10], $"reveal facing byte with keepFacing {keep}");
        }
    }

    private static List<byte[]> Dashes(WireCapture capture, Entity hero) => capture.Packets
        .Select(item => item.Packet.Plaintext.ToArray())
        .Where(p => p[0] == VisionPackets.DashOpcode && BinaryPrimitives.ReadUInt32LittleEndian(p.AsSpan(15)) == hero.NetId)
        .ToList();

    [Check("scripting.150-dash-facing-follows-the-script")]
    public static void FacingFollowsTheScript()
    {
        // Caitlyn's 90 Caliber Net jumps back with KEEP_CURRENT_FACING (Riot: facing 1, 168 of 168); Tristana's Rocket Jump faces the move (0).
        foreach (var (champion, slot, keep) in new[] { ("Caitlyn", 2, true), ("Tristana", 1, false) })
        {
            using var match = new Match(champion);
            match.Learn(5);
            match.Foe.Position = new Position2(7600, 7000);
            var capture = Observe(match, Team.Order, match.Hero);
            match.Advance(0.2);
            TestAssert.True(match.Cast(slot, at: new Position2(7500, 7000)), $"{champion} casts slot {slot}");
            match.Advance(1.0);
            var dashes = Dashes(capture, match.Hero);
            TestAssert.True(dashes.Count >= 1, $"{champion} dashes");
            TestAssert.Equal((byte)(keep ? 1 : 0), dashes[0][FacingAt132], $"{champion} facing flag");
        }
    }

    [Check("scripting.150-dash-landing-on-its-end-sends-no-stop")]
    public static void LandingSendsNoStop()
    {
        using var match = new Match("Tristana");
        match.Learn(5);
        match.Foe.Position = new Position2(9000, 9000);
        var capture = Observe(match, Team.Order, match.Hero);
        match.Advance(0.2);
        TestAssert.True(match.Cast(1, at: new Position2(7500, 7000)), "Rocket Jump casts");
        match.Advance(1.5);
        var packets = capture.Packets.Select(item => item.Packet.Plaintext.ToArray()).ToList();
        var dash = packets.FindIndex(p => p[0] == VisionPackets.DashOpcode && BinaryPrimitives.ReadUInt32LittleEndian(p.AsSpan(15)) == match.Hero.NetId);
        TestAssert.True(dash >= 0, "the jump's dash goes out");
        TestAssert.True(match.Hero.ForcedMove is null, "the jump is over");
        var after = packets.Skip(dash + 1).Where(p => p[0] == VisionPackets.WaypointListOpcode && p.Length >= 5 &&
            BinaryPrimitives.ReadUInt32LittleEndian(p.AsSpan(1)) == match.Hero.NetId).ToList();
        TestAssert.Equal(0, after.Count, "no waypoint list for Tristana after a jump that lands on its announced end");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }
}
