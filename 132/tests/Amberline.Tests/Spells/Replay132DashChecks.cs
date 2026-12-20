using Amberline.Core;
using Amberline.Network.Protocol;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// Forced moves as the recorded 1.0.0.132 games show them (264 games of 17 to 24 January 2012, 70,678 forced moves;
/// analyses/replays-132/sauts-dashs.md in the project files).
/// </summary>
public static class Replay132DashChecks
{
    private const double Step = 1.0 / 30.0;

    // 0x68: opcode, net id, sync id, count (11 bytes), then the entry: header (4), net id (4), speed, gravity, start x, start z (16), facing.
    private const int FacingOffset = 35;

    private static List<(double At, byte[] Bytes)> Dashes(WireCapture capture) => capture.Packets
        .Where(item => item.Packet.Plaintext.Span[0] == VisionPackets.DashOpcode)
        .Select(item => (item.At, item.Packet.Plaintext.ToArray())).ToList();

    [Check("replays132-dash-facing-byte-is-one-for-keep-current-facing-moves")]
    public static void FacingByteFollowsTheScript()
    {
        // Valor (RivenFeint): MovementOrdersFacing = KEEP_CURRENT_FACING. Recorded: 1,090 of 1,097 dashes carry 1.
        using (var match = new Match("Riven"))
        {
            var capture = Observe(match, match.Hero.Team, match.Hero);
            match.Learn(5);
            match.Advance(0.2);
            match.Foe.Position = new Position2(9000, 9000);
            match.Ally.Position = new Position2(5000, 5000);
            TestAssert.True(match.Cast(2, at: new Position2(7400, 7000)), "Valor is accepted");
            match.Advance(0.5);
            var dashes = Dashes(capture);
            TestAssert.True(dashes.Count > 0, "Valor sends a dash");
            TestAssert.Equal((byte)1, dashes[0].Bytes[FacingOffset], "a KEEP_CURRENT_FACING move writes 1 in the facing byte");
        }

        // Rocket Jump: FACE_MOVEMENT_DIRECTION. Recorded: 0 of 774 dashes carry 1.
        using (var match = new Match("Tristana"))
        {
            var capture = Observe(match, match.Hero.Team, match.Hero);
            match.Learn(5);
            match.Advance(0.2);
            match.Foe.Position = new Position2(9000, 9000);
            match.Ally.Position = new Position2(5000, 5000);
            TestAssert.True(match.Cast(1, at: new Position2(7600, 7000)), "Rocket Jump is accepted");
            match.Advance(1.0);
            var dashes = Dashes(capture);
            TestAssert.True(dashes.Count > 0, "Rocket Jump sends a dash");
            TestAssert.Equal((byte)0, dashes[0].Bytes[FacingOffset], "a FACE_MOVEMENT_DIRECTION move writes 0 in the facing byte");
        }
    }
}
