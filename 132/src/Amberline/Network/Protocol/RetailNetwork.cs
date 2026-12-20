namespace Amberline.Network.Protocol;

/// <summary>
/// The 1.0.0.132 retail network shape, read from 264 LOLReplay recordings of that client (archive.org lrpkts_420.7z, client MD5
/// d00b5d31…, January 2012; analyses/replays-132/rapport.md in the project files):
/// <list type="bullet">
/// <item>channel 4 carried 0x65, 0x68 and 0xCD, every one of them unsequenced (ENet command 9): no acknowledgement, no resend;</item>
/// <item>no periodic resend of routes or replicated values (30 recordings: allied heroes walk more than 3.5 s with no new route, and an
/// unchanged value comes back at no fixed interval), so a lost packet lasts until the unit's next route or the field's next change;</item>
/// <item>channel 3 went in 0xFF batches (<see cref="PacketBatch"/>).</item>
/// </list>
/// This server sent all of them reliable, 0xCD on channel 3: every one held ENet's reliable window and was resent when lost, which under
/// loss delays everything behind it on the channel. <c>AMBERLINE_RETAIL_NET=0</c> turns the whole shape off (the previous behaviour).
/// </summary>
public static class RetailNetwork
{
    public const byte ReplicationOpcode = 0xCD;

    public static bool Enabled { get; } = Environment.GetEnvironmentVariable("AMBERLINE_RETAIL_NET") != "0";

    /// <summary>
    /// The packet as retail sent it: a route (0xC2, 0x65, 0x68) unsequenced, every 0xCD on channel 4 unsequenced, a unit's first one
    /// included (all 118,582 0xCD of 10 recordings, the first of each of 28,690 units too).
    /// </summary>
    public static PlaintextPacket Shape(PlaintextPacket packet)
    {
        if (!Enabled) return packet;
        var bytes = packet.Plaintext.Span;
        if (bytes.Length == 0) return packet;
        var opcode = bytes[0];
        // Basic attacks (0x0D, 0x1D) and damage (0x69): retail sent them reliable on channel 3, in its batches (rapport.md, R3).
        if (packet.Reliability == LeaguePacketReliability.Unreliable && packet.Channel == LeagueProtocolConstants.CombatChannel &&
            opcode is 0x0D or 0x1D or 0x69)
            return new PlaintextPacket(packet.Channel, packet.Plaintext.ToArray(), packet.Encrypt, LeaguePacketReliability.Reliable,
                packet.EntityReferences);
        if (packet.Reliability != LeaguePacketReliability.Reliable) return packet;
        if (opcode == ReplicationOpcode && packet.Channel == LeagueProtocolConstants.CombatChannel)
            return Unsequenced(packet);
        if (packet.Channel == LeagueProtocolConstants.LowPriorityChannel &&
            opcode is VisionPackets.WaypointListOpcode or VisionPackets.DashOpcode or VisionPackets.TeleportOpcode)
            return Unsequenced(packet);
        return packet;
    }

    private static PlaintextPacket Unsequenced(PlaintextPacket packet) =>
        new(LeagueProtocolConstants.LowPriorityChannel, packet.Plaintext.ToArray(), packet.Encrypt,
            LeaguePacketReliability.Unsequenced, packet.EntityReferences);
}
