using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Network.Sessions;

namespace Amberline.Tests.Network;

/// <summary>
/// Patch 150, spell evolution (Kha'Zix): the 150 client's NPC_UpgradeSpellReq (0x38, 132 0x3E) carries an evolve byte at 6; the
/// server spends an evolution point and replicates mEvolvePoints and mEvolveFlag (150 CLIENT_ONLY bits 3 and 4).
/// </summary>
public static class Patch150EvolveChecks
{
    [Check("protocol.150-evolve-replication")]
    public static void EvolveFieldsReachThe150Bits()
    {
        var units = new Patch150Units();
        const uint hero = 0x40000001;
        var create = new byte[200];
        create[0] = 0x50;
        BinaryPrimitives.WriteUInt32LittleEndian(create.AsSpan(5), hero);
        Patch150Wire.ToClient(3, create, units);
        var packet = CombatPackets.HeroEvolve(hero, 2, 0b0101);
        var wire = Patch150Wire.ToClient(packet.Channel, packet.Plaintext.Span, units)!;
        TestAssert.Equal(27, wire.Length);
        TestAssert.Equal((byte)0xC1, wire[0]);
        TestAssert.Equal((byte)0x01, wire[10], "CLIENT_ONLY");
        TestAssert.Equal(1u << 3 | 1u << 4, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(15)));
        TestAssert.Equal(2u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(19)), "mEvolvePoints");
        TestAssert.Equal(5u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(23)), "mEvolveFlag");
    }

    [Check("protocol.150-evolve-request")]
    public static void EvolveRequestSpendsAPoint()
    {
        var roster = new List<SessionParticipantDefinition>
        {
            new(1, 0, "Caster", "Annie", Team.Order), new(2, 1, "Enemy", "Ashe", Team.Chaos),
        };
        using var runtime = MatchRuntime.CreateProduction(NavigationGrid.LoadDefault(), GameData.Default, readySettleSeconds: 0, roster: roster);
        runtime.World.Clock.SetVirtual(0);
        var session = runtime.Session;
        session.CreateWorld();
        for (var id = 1; id <= 2; id++)
        {
            TestAssert.True(session.Authenticate(id, session.BuildKeyCheck((ulong)id)) is not null, "authenticate");
            session.Spawn(id);
            TestAssert.True(session.MarkReady(id), "ready");
        }
        TestAssert.True(session.Start(), "start");
        var hero = session.Participants[0].Hero!;
        // The 150 client's packet: 0x38, its net id, the slot, the evolve byte.
        byte[] Request(int slot, bool evolve)
        {
            var bytes = new byte[7];
            bytes[0] = 0x38;
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(1), hero.NetId);
            bytes[5] = (byte)slot;
            bytes[6] = (byte)(evolve ? 1 : 0);
            return bytes;
        }
        session.ClientWire150 = true;

        session.Receive(1, 1, Request(0, evolve: true), runtime.Dependencies.Gameplay);
        TestAssert.False(session.LastGameplayAccepted, "no evolution point: refused");
        TestAssert.Equal(0u, hero.EvolveFlags);

        runtime.Spells.AddEvolvePoints(hero, 2);
        var ranks = hero.SpellRanks.ToArray();
        var skillPoints = hero.SkillPoints;
        session.Receive(1, 1, Request(2, evolve: true), runtime.Dependencies.Gameplay);
        TestAssert.True(session.LastGameplayAccepted, "evolve E");
        TestAssert.Equal(0b100u, hero.EvolveFlags);
        TestAssert.Equal(1, hero.EvolvePoints);
        TestAssert.True(hero.IsEvolved(2));
        TestAssert.Equal(ranks, hero.SpellRanks.ToArray(), "an evolution is no skill-up");
        TestAssert.Equal(skillPoints, hero.SkillPoints);

        session.Receive(1, 1, Request(2, evolve: true), runtime.Dependencies.Gameplay);
        TestAssert.False(session.LastGameplayAccepted, "a slot evolves once");
        TestAssert.Equal(1, hero.EvolvePoints);

        session.Receive(1, 1, Request(4, evolve: true), runtime.Dependencies.Gameplay);
        TestAssert.False(session.LastGameplayAccepted, "champion slots 0-3 only");

        runtime.Spells.AddEvolvePoints(hero, -5);
        TestAssert.Equal(0, hero.EvolvePoints, "never below 0");

        // Byte 6 clear is the ordinary skill-up.
        hero.SkillPoints = 1;
        var before = hero.SpellRanks[0];
        session.Receive(1, 1, Request(0, evolve: false), runtime.Dependencies.Gameplay);
        TestAssert.Equal(before + 1, hero.SpellRanks[0], "skill-up");
        TestAssert.Equal(0b100u, hero.EvolveFlags);
    }
}
