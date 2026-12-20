namespace Amberline.Network.Protocol;

/// <summary>
/// The 1.0.0.132 retail network shape, read from 264 LOLReplay recordings of that client (archive.org lrpkts_420.7z, client MD5
/// d00b5d31…, January 2012; analyses/replays-132/rapport.md in the project files):
/// <list type="bullet">
/// <item>channel 4 carried 0x65, 0x68 and 0xCD, every one of them unsequenced (ENet command 9): no acknowledgement, no resend;</item>
/// <item>retail resent a moving unit's route every 3 to 4 seconds and a hero's changed replicated fields about every half second, so a
/// lost packet only lasted until the next one;</item>
/// <item>channel 3 went in 0xFF batches (<see cref="PacketBatch"/>).</item>
/// </list>
/// This server sent all of them reliable, 0xCD on channel 3: every one held ENet's reliable window and was resent when lost, which under
/// loss delays everything behind it on the channel. <c>AMBERLINE_RETAIL_NET=0</c> turns the whole shape off (the previous behaviour).
/// </summary>
public static class RetailNetwork
{
    public const byte ReplicationOpcode = 0xCD;

    /// <summary>Seconds between two route resends of a moving unit to one client, and between two full replication resends.</summary>
    public const double ResendSeconds = 3.0;

    public static bool Enabled { get; } = Environment.GetEnvironmentVariable("AMBERLINE_RETAIL_NET") != "0";

    /// <summary>
    /// The packet as retail sent it: a route (0xC2, 0x65, 0x68) unsequenced, a 0xCD on channel 4 unsequenced. A unit's first 0xCD for a
    /// client (<paramref name="firstReplication"/>) stays reliable on channel 3, after the creation packet, because the client needs those
    /// values and this server, unlike retail, does not put a new lane minion's stats in its creation packet.
    /// </summary>
    public static PlaintextPacket Shape(PlaintextPacket packet, bool firstReplication = false)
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
            return firstReplication ? packet : Unsequenced(packet);
        if (packet.Channel == LeagueProtocolConstants.LowPriorityChannel &&
            opcode is VisionPackets.WaypointListOpcode or VisionPackets.DashOpcode or VisionPackets.TeleportOpcode)
            return Unsequenced(packet);
        return packet;
    }

    private static PlaintextPacket Unsequenced(PlaintextPacket packet) =>
        new(LeagueProtocolConstants.LowPriorityChannel, packet.Plaintext.ToArray(), packet.Encrypt,
            LeaguePacketReliability.Unsequenced, packet.EntityReferences);
}
