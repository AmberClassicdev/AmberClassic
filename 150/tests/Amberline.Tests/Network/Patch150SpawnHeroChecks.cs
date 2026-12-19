using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Amberline.Data;
using Amberline.Network.Protocol;

namespace Amberline.Tests.Network;

/// <summary>
/// Patch 150, the hero part of the spawn burst, checked against the fields the 150 handlers read (lol150.exe 0F830C64...3BA1F0):
/// CreateHero 0x49 (world switch case 0x823842), AvatarInfo 0x29 (0x4b96d0) and HeroStats 0x44 (0x80f4c0 -> 0x97ee20). None of
/// them carries a count or length beyond HeroStats' byte count and its u16 string lengths.
/// </summary>
public static class Patch150SpawnHeroChecks
{
    [Check("protocol.150-spawn-create-hero")]
    public static void CreateHeroMatchesThe150Handler()
    {
        var packet = SpawnPackets.CreateHero(0x40000001, 7, "Darius", "Darius", teamIsOrder: true, skinId: 3,
            skillLevel: 1, spawnPositionIndex: 2, netNodeId: 0x40);
        var wire = Patch150Wire.ToClient(packet.Channel, packet.Plaintext.Span, new Patch150Units())!;
        TestAssert.Equal(200, wire.Length);
        TestAssert.Equal((byte)0x49, wire[0]);
        TestAssert.Equal(0x40000001u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(5)), "netId @5");
        TestAssert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(9)), "clientId @9");
        TestAssert.Equal((byte)0x40, wire[0x0D], "netNodeId @0xD");
        TestAssert.Equal((byte)1, wire[0x0F], "teamIsOrder @0xF");
        TestAssert.Equal((byte)0, wire[0x10], "isBot @0x10");
        TestAssert.Equal((byte)2, wire[0x12], "spawnPosIndex @0x12");
        TestAssert.Equal(3u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(0x13)), "skin @0x13");
        TestAssert.Equal("Darius", CString(wire.AsSpan(0x17, 128)), "name @0x17");
        TestAssert.Equal("Darius", CString(wire.AsSpan(0x97, 40)), "skin name @0x97");
        TestAssert.Equal((byte)0, wire[0xC7], "death state @0xC7 (alive: the floats are not read)");
    }

    [Check("protocol.150-spawn-avatar-info")]
    public static void AvatarInfoIs535Bytes()
    {
        var packet = VisionPackets.AvatarInfo(0x40000001);
        var wire = Patch150Wire.ToClient(packet.Channel, packet.Plaintext.Span, new Patch150Units())!;
        // 0x4b96d0 reads 0x78 runes, two u32 summoner spells, 0x190 talents, two bytes: 5 + 0x212 bytes.
        TestAssert.Equal(5 + 0x212, wire.Length);
        TestAssert.Equal((byte)0x29, wire[0]);
        TestAssert.True(packet.Plaintext.Span[1..].SequenceEqual(wire.AsSpan(1, packet.Plaintext.Length - 1)), "body kept");
    }

    [Check("protocol.150-spawn-hero-stats")]
    public static void HeroStatsWalksLikeThe150Reader()
    {
        var schema = ClassicHeroStatsSchema.Load(GameDataPaths.Default);
        var values = schema.Definitions.ToDictionary(definition => definition.Name, definition => definition.Kind switch
        {
            ClassicHeroStatKind.String => ClassicHeroStatValue.FromString(definition.Name),
            ClassicHeroStatKind.Float => ClassicHeroStatValue.FromFloat(1.5f),
            ClassicHeroStatKind.LongLong => ClassicHeroStatValue.FromLongLong(7),
            _ => ClassicHeroStatValue.FromInt(3),
        }, StringComparer.Ordinal);
        var packet = ClassicHeroStatsPackets.HeroStats(0x40000001, schema, values);
        var wire = Patch150Wire.ToClient(packet.Channel, packet.Plaintext.Span, new Patch150Units())!;
        TestAssert.Equal((byte)0x44, wire[0]);
        TestAssert.Equal(packet.Plaintext.Length, wire.Length);
        // 0x97ee20 walks its std::map<std::string, holder> in key order (ordinal): INT and LONGLONG (holder<int>) and FLOAT take 4
        // bytes, STRING a u16 length below 0xFF then the bytes; it then compares the bytes used with the count @5.
        var count = (int)BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(5));
        var cursor = 4;
        foreach (var definition in schema.Definitions.OrderBy(definition => definition.Name, StringComparer.Ordinal))
        {
            if (definition.Kind == ClassicHeroStatKind.String)
            {
                var length = BinaryPrimitives.ReadUInt16LittleEndian(wire.AsSpan(5 + cursor));
                TestAssert.True(length < 0xFF, "string length below 0xFF");
                cursor += 2 + length;
            }
            else cursor += 4;
        }
        TestAssert.Equal(count, cursor, "bytes used = count");
        TestAssert.Equal(wire.Length - 5, count);
    }

    private static string CString(ReadOnlySpan<byte> bytes)
    {
        var end = bytes.IndexOf((byte)0);
        return Encoding.ASCII.GetString(end < 0 ? bytes : bytes[..end]);
    }
}
