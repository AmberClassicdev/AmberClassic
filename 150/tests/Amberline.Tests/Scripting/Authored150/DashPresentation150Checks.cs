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

    [Check("scripting.150-ultimate-ready-voice-only-on-a-computed-cooldown")]
    public static void ReadyVoiceOnlyOnComputedCooldowns()
    {
        // Riot's 1.0.0.151 replays: Riven's 0.5 and 0 s never carry the ready-voice bit (48 packets), her cooldown at the end always does (39);
        // Nidalee's form swap never does (1178).
        List<(float Seconds, bool Voice)> Sent(WireCapture capture, Entity hero) => capture.Packets
            .Select(item => Patch150Wire.ToClient(item.Packet.Channel, item.Packet.Plaintext.Span))
            .Where(p => p is { Length: 10 } && p[0] == 0x83 && BinaryPrimitives.ReadUInt32LittleEndian(p.AsSpan(1)) == hero.NetId && (p[5] & 0x7F) == 3)
            .Select(p => (BinaryPrimitives.ReadSingleLittleEndian(p.AsSpan(6)), (p![5] & 0x80) != 0)).ToList();
        foreach (var champion in new[] { "Riven", "Nidalee" })
        {
            using var match = new Match(champion);
            match.Learn(3);
            var capture = Observe(match, Team.Order, match.Hero);
            match.Advance(0.2);
            TestAssert.True(match.Cast(3, at: new Position2(7500, 7000)), $"{champion} casts R");
            match.Advance(16.0);
            var sent = Sent(capture, match.Hero);
            var trace = string.Join(" ", sent);
            if (champion == "Riven")
            {
                TestAssert.True(sent.Any(s => Math.Abs(s.Seconds - 0.5f) < 1e-3 && !s.Voice), $"the lockout has no voice ({trace})");
                TestAssert.True(sent.Any(s => s.Seconds > 10 && s.Voice), $"the cooldown at the end has it ({trace})");
                TestAssert.True(sent.All(s => s.Voice == s.Seconds > 10), trace);
            }
            else TestAssert.True(sent.Count > 0 && sent.All(s => !s.Voice), $"no voice on a form swap ({trace})");
        }
    }

    [Check("scripting.150-a-spell-in-the-swings-place-comes-with-a-stop")]
    public static void ReplacedSwingStops()
    {
        // Riot's 1.0.0.151 replays: a 0x33 with 0x11 in the step of every spell a pre-attack hook casts instead of the swing, before its answer (after it for an instacast).
        foreach (var (champion, slot, before) in new[] { ("Garen", 0, true), ("Leona", 0, true), ("Renekton", 1, true), ("XinZhao", 0, true), ("Trundle", 0, false) })
        {
            using var match = new Match(champion);
            match.Learn(3);
            match.Hero.Position = new Position2(7000, 7000);
            match.Foe.Position = new Position2(7120, 7000);
            match.Foe.MaxHealth = match.Foe.Health = 5000;
            var capture = Observe(match, Team.Order, match.Hero);
            match.Advance(0.3);
            TestAssert.True(match.Cast(slot, match.Hero), $"{champion} casts slot {slot}");
            match.Advance(0.1);
            var from = capture.Packets.Count;
            match.Hero.AttackCooldown = 0;
            TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe), $"{champion} attacks");
            match.Advance(1.0);
            var wire = capture.Packets.Skip(from).Select(p => (p.At, Bytes: Patch150Wire.ToClient(p.Packet.Channel, p.Packet.Plaintext.Span)))
                .Where(p => p.Bytes is { Length: > 5 } b && BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(1)) == match.Hero.NetId && b[0] is 0x33 or 0xB2)
                .Select(p => (p.At, Op: p.Bytes![0], Flags: p.Bytes[5])).ToList();
            var trace = string.Join(" ", wire.Select(p => $"{p.At:0.000}:{p.Op:X2}" + (p.Op == 0x33 ? $"/{p.Flags:X2}" : "")));
            var cast = wire.FindIndex(p => p.Op == 0xB2);
            TestAssert.True(cast >= 0, $"{champion}'s swing is replaced ({trace})");
            var stop = before ? cast - 1 : cast + 1;
            TestAssert.True(stop >= 0 && stop < wire.Count && wire[stop].Op == 0x33 && wire[stop].Flags == 0x11 && Math.Abs(wire[stop].At - wire[cast].At) < 1e-6,
                $"{champion}: 0x33/11 {(before ? "before" : "after")} the answer ({trace})");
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
