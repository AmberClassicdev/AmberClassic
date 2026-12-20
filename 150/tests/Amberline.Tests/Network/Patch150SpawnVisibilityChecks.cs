using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Network.Protocol;

namespace Amberline.Tests.Network;

/// <summary>
/// Patch 150, the spawn burst's visibility packets. EnterVisibility 0xB7 (handler 0x49a600) takes an empty nested block (u16 0 at 5)
/// and, after the look-at flag, a u32 count of character stack entries (0x81b5f0 -> 0x923d00) before the movement data (0x8541b0).
/// EnterLocalVisibility 0xAB (0x49a700, hero body 0x811130) takes the same nested block, then max health and health.
/// </summary>
public static class Patch150SpawnVisibilityChecks
{
    [Check("protocol.150-enter-visibility-stack")]
    public static void EnterVisibilityGetsAnEmptyCharacterStack()
    {
        const uint hero = 0x40000001;
        var packet = VisionPackets.EnterVisibilityClient(hero, position: new Position2(35.9, 273.55), facing: new Position2(0.766, 0.643),
            isHero: true);
        TestAssert.Equal(28, packet.Plaintext.Length, "132 size");
        var wire = Patch150Wire.ToClient(packet.Channel, packet.Plaintext.Span)!;
        TestAssert.Equal(34, wire.Length);
        TestAssert.Equal((byte)0xB7, wire[0]);
        TestAssert.Equal(hero, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(1)));
        TestAssert.Equal((ushort)0, BinaryPrimitives.ReadUInt16LittleEndian(wire.AsSpan(5)), "nested block length");
        TestAssert.Equal((byte)0, wire[7], "item count");
        TestAssert.Equal((byte)0, wire[8], "look-at flag");
        TestAssert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(9)), "character stack count");
        TestAssert.Equal(VisionPackets.MovementDataStop, wire[13], "movement type");
        TestAssert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(14)), "movement sync id");
        TestAssert.True(packet.Plaintext.Span[8..].SequenceEqual(wire.AsSpan(14)), "movement data unchanged");
    }

    [Check("protocol.150-enter-local-visibility")]
    public static void EnterLocalVisibilityKeepsTheHealthBody()
    {
        const uint hero = 0x40000001;
        var packet = VisionPackets.EnterLocalVisibility(hero, 518.0f, 518.0f);
        var wire = Patch150Wire.ToClient(packet.Channel, packet.Plaintext.Span)!;
        TestAssert.Equal(15, wire.Length);
        TestAssert.Equal((byte)0xAB, wire[0]);
        TestAssert.Equal((ushort)0, BinaryPrimitives.ReadUInt16LittleEndian(wire.AsSpan(5)), "nested block length");
        TestAssert.Equal(518.0f, BinaryPrimitives.ReadSingleLittleEndian(wire.AsSpan(7)), "max health");
        TestAssert.Equal(518.0f, BinaryPrimitives.ReadSingleLittleEndian(wire.AsSpan(11)), "health");
    }

    [Check("protocol.150-building-visibility")]
    public static void ABuildingsVisibilityHasRiotsSizes()
    {
        // LoLReplay replays of October 2012: Riot's 150 server sent an inhibitor's or nexus's EnterVisibility as 8 bytes (header, empty
        // nested block, item count 0) and its EnterLocalVisibility as 7 (header and empty nested block, no health).
        const uint inhibitor = 0xFFD23C3E;
        var enter = VisionPackets.EnterVisibilityClient(inhibitor, position: new Position2(1171, 3571), facing: new Position2(0, 1));
        var wire = Patch150Wire.ToClient(enter.Channel, enter.Plaintext.Span)!;
        TestAssert.Equal(8, wire.Length);
        TestAssert.Equal((byte)0xB7, wire[0]);
        TestAssert.Equal(inhibitor, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(1)));
        TestAssert.True(wire.AsSpan(5).IndexOfAnyExcept((byte)0) < 0, "empty nested block and item list");
        var local = VisionPackets.EnterLocalVisibility(inhibitor, 4000f, 4000f);
        wire = Patch150Wire.ToClient(local.Channel, local.Plaintext.Span)!;
        TestAssert.Equal(7, wire.Length);
        TestAssert.Equal((byte)0xAB, wire[0]);
        TestAssert.Equal((ushort)0, BinaryPrimitives.ReadUInt16LittleEndian(wire.AsSpan(5)));
    }
}
