using System.Buffers.Binary;
using Amberline.Network.Protocol;
using Amberline.Core;
using Amberline.Network.Sessions;
using Amberline.Server;

namespace Amberline.Tests.Network;

/// <summary>
/// The 1.0.0.150 client (150/tools/protocol/PROTOCOL-150.md): the server keeps building the 132 packets and Patch150Wire rewrites them
/// on the wire, opcodes and the layouts that changed, and rewrites what the 150 client sends back into the 132 layout.
/// </summary>
public static class Patch150WireChecks
{
    private const uint Hero = 0x40000001, Minion = 0x40000010, Turret = 0xFF000001;

    private static byte[] Wire(PlaintextPacket packet, Patch150Units units) =>
        Patch150Wire.ToClient(packet.Channel, packet.Plaintext.Span, units) ?? [];

    private static byte[] Bytes(params byte[] bytes) => bytes;

    private static byte[] WithNetId(byte opcode, uint netId, int length)
    {
        var bytes = new byte[length];
        bytes[0] = opcode;
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(1), netId);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(5), netId);
        return bytes;
    }

    [Check("protocol.150-opcode-table")]
    public static void OpcodesFollowThe150Enum()
    {
        (byte From, byte To)[] rows =
        [
            (0x00, 0x00), (0x0B, 0x0B), (0x0D, 0x0C), (0x15, 0x13), (0x17, 0x14), (0x38, 0x32), (0x41, 0x3A), (0x44, 0x3C),
            (0x50, 0x49), (0x58, 0x51), (0x81, 0x7A), (0x87, 0x7F), (0x9C, 0x91), (0xA6, 0x9A), (0xB6, 0xAB), (0xC3, 0xB7),
            (0xCD, 0xC1), (0xD3, 0xC6), (0xEF, 0xDD), (0xF5, 0xE2),
        ];
        foreach (var (from, to) in rows)
            TestAssert.Equal((byte?)to, Patch150Wire.Opcode150(from), $"132 0x{from:X2}");
        foreach (var gone in new byte[] { 0x0C, 0x14, 0x16, 0x43, 0x85, 0x86, 0x93, 0x96, 0x9B, 0x9D, 0xB2, 0xB7, 0xD2, 0xEA, 0xEE, 0xF4 })
            TestAssert.Equal((byte?)null, Patch150Wire.Opcode150(gone), $"132 0x{gone:X2} has no 150 packet");
        // The three ChangeSlot packets 0x35-0x37 become the one ChangeSlotSpellData (0x17), which reads back as 0x1A.
        TestAssert.Equal((byte?)0x17, Patch150Wire.Opcode150(0x35));
        TestAssert.Equal((byte?)0x1A, Patch150Wire.Opcode132(0x17));
        for (var opcode = 0; opcode < 256; opcode++)
            if (Patch150Wire.Opcode132((byte)opcode) is { } back && back is not 0x1A)
                TestAssert.Equal((byte?)opcode, Patch150Wire.Opcode150(back), $"150 0x{opcode:X2} round trip");
    }

    [Check("protocol.150-create-hero-death-state")]
    public static void CreateHeroCarriesTheDeathState()
    {
        // 150 CreateHero: deathDurationRemaining @0xBF, timeSinceDeath @0xC3, death state @0xC7 (0 alive, 1 zombie, 2 dead).
        const uint dead = 0x40000002, zombie = 0x40000003;
        var units = new Patch150Units
        {
            HeroDeath = netId => netId switch
            {
                dead => (2, 12.5f, 3.25f),
                zombie => (1, 0f, 0f),
                _ => null,
            },
        };
        byte[] Create(uint netId) => Patch150Wire.ToClient(3, WithNetId(0x50, netId, 0xBF), units)!;
        var alive = Create(Hero);
        TestAssert.Equal(200, alive.Length);
        TestAssert.Equal((byte)0x49, alive[0]);
        TestAssert.Equal((byte)0, alive[0xC7], "alive");
        TestAssert.Equal(0f, BinaryPrimitives.ReadSingleLittleEndian(alive.AsSpan(0xBF)));
        var corpse = Create(dead);
        TestAssert.Equal((byte)2, corpse[0xC7], "dead");
        TestAssert.Equal(12.5f, BinaryPrimitives.ReadSingleLittleEndian(corpse.AsSpan(0xBF)), "remaining");
        TestAssert.Equal(3.25f, BinaryPrimitives.ReadSingleLittleEndian(corpse.AsSpan(0xC3)), "since death");
        var undead = Create(zombie);
        TestAssert.Equal((byte)1, undead[0xC7], "zombie");
        TestAssert.Equal(0f, BinaryPrimitives.ReadSingleLittleEndian(undead.AsSpan(0xBF)));
    }

    [Check("protocol.150-missile-replication-fields")]
    public static void MissileReplicationCarriesAgeSpeedAndLife()
    {
        // 132: speed @0x59, lifePercentage @0x5D, bounced @0x61, cast info @0x62 (missile net ID at +19).
        // 150: timeFromCreation @0x59, speed @0x5D, lifePercentage @0x61, bitfield @0x65, cast info @0x66.
        const uint missile = 0x40000123;
        var packet = new byte[0x62 + 0x40];
        packet[0] = 0x41;
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(1), Hero);
        BinaryPrimitives.WriteSingleLittleEndian(packet.AsSpan(0x59), 1200f);
        BinaryPrimitives.WriteSingleLittleEndian(packet.AsSpan(0x5D), 0.25f);
        packet[0x61] = 1;
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(0x62 + 19), missile);
        packet[^1] = 0xEE;
        var units = new Patch150Units { MissileAge = netId => netId == missile ? 0.5f : 0f };
        var wire = Patch150Wire.ToClient(3, packet, units)!;
        TestAssert.Equal(packet.Length + 4, wire.Length);
        TestAssert.Equal((byte)0x3A, wire[0]);
        TestAssert.Equal(0.5f, BinaryPrimitives.ReadSingleLittleEndian(wire.AsSpan(0x59)), "timeFromCreation");
        TestAssert.Equal(1200f, BinaryPrimitives.ReadSingleLittleEndian(wire.AsSpan(0x5D)), "speed");
        TestAssert.Equal(0.25f, BinaryPrimitives.ReadSingleLittleEndian(wire.AsSpan(0x61)), "lifePercentage");
        TestAssert.Equal((byte)1, wire[0x65], "bounced");
        TestAssert.Equal(missile, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(0x66 + 19)), "cast info");
        TestAssert.Equal((byte)0xEE, wire[^1]);
        // A missile the delivery has not seen (or no delivery) is a fresh one: age 0, created at its launch point.
        var fresh = Patch150Wire.ToClient(3, packet, new Patch150Units())!;
        TestAssert.Equal(0f, BinaryPrimitives.ReadSingleLittleEndian(fresh.AsSpan(0x59)), "fresh age");
        TestAssert.Equal(1200f, BinaryPrimitives.ReadSingleLittleEndian(fresh.AsSpan(0x5D)), "fresh speed");
    }

    [Check("protocol.150-neutral-camp-empty-names-the-clearer")]
    public static void NeutralCampEmptyNamesTheChampionThatClearedTheCamp()
    {
        // Riot's 150 server (replays of October 2012): 0xC0, 14 bytes, the clearing champion's net id at 5, the camp at 9, the flag at 13.
        var packet = SpawnPackets.NeutralCampEmpty(7, 11);
        var units = new Patch150Units { CampKiller = camp => camp == 11 ? Hero : 0 };
        var wire = Wire(packet, units);
        TestAssert.Equal(14, wire.Length);
        TestAssert.Equal((byte)0xC0, wire[0]);
        TestAssert.Equal(Hero, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(5)), "the champion that cleared camp 11");
        TestAssert.Equal(11, BinaryPrimitives.ReadInt32LittleEndian(wire.AsSpan(9)), "camp");
        TestAssert.Equal((byte)0, wire[13], "flag");
        TestAssert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(Wire(SpawnPackets.NeutralCampEmpty(7, 12), units).AsSpan(5)),
            "a camp nobody cleared names no champion");
    }

    [Check("protocol.150-channels-outside-the-enum")]
    public static void ChannelZeroAndLoadingKeepTheirNumbers()
    {
        var units = new Patch150Units();
        TestAssert.Equal((byte)0x78, Patch150Wire.ToClient(0, Bytes(0x78, 1, 0, 0, 0), units)![0], "channel 0");
        TestAssert.Equal((byte)0x67, Patch150Wire.ToClient(LeagueProtocolConstants.LoadingChannel, Bytes(0x67, 1, 2), units)![0]);
        TestAssert.Equal((byte)0x64, Patch150Wire.FromClient(LeagueProtocolConstants.LoadingChannel, Bytes(0x64, 1, 2))[0]);
    }

    [Check("protocol.150-key-check")]
    public static void The150KeyCheckSeatsThePlayer()
    {
        // The 150 client's 32-byte key check (EnetClient connect, 0x7ae121): action and client id, the player id at 8, a 4-byte
        // field at 16, the Blowfish block of the player id at 20, 4 unwritten bytes. Built here from the 132 one.
        static byte[] KeyCheck150(byte[] keyCheck132)
        {
            var wire = new byte[Patch150Wire.KeyCheckLength150];
            wire.AsSpan().Fill(0xCC); // the client leaves bytes 1-3 and 28-31 unwritten
            wire[0] = 0;
            keyCheck132.AsSpan(4, 12).CopyTo(wire.AsSpan(4));
            BinaryPrimitives.WriteUInt32LittleEndian(wire.AsSpan(16), 0x12345678);
            keyCheck132.AsSpan(16, 8).CopyTo(wire.AsSpan(20));
            return wire;
        }

        var roster = new List<Amberline.Network.Sessions.SessionParticipantDefinition>
        {
            new(1000001, 0, "Player", "Annie", Amberline.Core.Team.Order),
        };
        using var runtime = Amberline.Network.Sessions.MatchRuntime.CreateProduction(
            Amberline.Data.NavigationGrid.LoadDefault(), Amberline.Data.GameData.Default, readySettleSeconds: 0, roster: roster);
        runtime.World.Clock.SetVirtual(0);
        var session = runtime.Session;
        session.CreateWorld();
        var keyCheck132 = session.BuildKeyCheck(1000001);
        var wire = KeyCheck150(keyCheck132);

        var converted = Patch150Wire.KeyCheckFromClient(wire);
        TestAssert.Equal(24, converted.Length);
        TestAssert.Equal(1000001ul, BinaryPrimitives.ReadUInt64LittleEndian(converted.AsSpan(8)), "player id");
        TestAssert.True(converted.AsSpan(16).SequenceEqual(keyCheck132.AsSpan(16)), "Blowfish block");
        TestAssert.True(Patch150Wire.FromClient(0, keyCheck132).AsSpan().SequenceEqual(keyCheck132), "a 132 key check passes unchanged");
        TestAssert.True(Amberline.Network.Sessions.SessionKeyCheck.TryReadPlayerId(converted, runtime.Cipher, out var playerId) &&
            playerId == 1000001, "the converted key check is valid");

        // Before the fix the 32 bytes failed the 24-byte check ("auth.rejected invalid") and the client timed out on its loading screen.
        TestAssert.False(Amberline.Network.Sessions.SessionKeyCheck.TryReadPlayerId(wire, runtime.Cipher, out _), "raw 150 bytes");

        session.ClientWire150 = true;
        var outputs = session.Receive(1, 0, wire, runtime.Dependencies.Gameplay);
        TestAssert.True(session.Participant(1) is not null, "the 150 key check seats the player");
        TestAssert.True(outputs.Count > 0, "the server answers the key check");

        // A wrong Blowfish block is still refused.
        var forged = (byte[])wire.Clone();
        forged[20] ^= 0xFF;
        TestAssert.False(Amberline.Network.Sessions.SessionKeyCheck.TryReadPlayerId(
            Patch150Wire.KeyCheckFromClient(forged), runtime.Cipher, out _), "forged");
    }

    [Check("protocol.150-loading-channel-packed")]
    public static void LoadingChannelPacketsArePacked()
    {
        // The 150 client's channel-6 switch (0x8c2da1) reads the roster and the reskin/rename packets without the 132 padding.
        var units = new Patch150Units();
        ulong[] order = [1000001, 1000002];
        ulong[] chaos = [1000003];
        var roster = Wire(LoadingPackets.TeamRosterUpdate(order, chaos), units);
        TestAssert.Equal(401, roster.Length);
        TestAssert.Equal((byte)0x67, roster[0]);
        TestAssert.Equal(6u, BinaryPrimitives.ReadUInt32LittleEndian(roster.AsSpan(1)), "order team size @1");
        TestAssert.Equal(6u, BinaryPrimitives.ReadUInt32LittleEndian(roster.AsSpan(5)), "chaos team size @5");
        TestAssert.Equal(1000001ul, BinaryPrimitives.ReadUInt64LittleEndian(roster.AsSpan(9)), "order[0] @9");
        TestAssert.Equal(1000002ul, BinaryPrimitives.ReadUInt64LittleEndian(roster.AsSpan(17)), "order[1]");
        TestAssert.Equal(1000003ul, BinaryPrimitives.ReadUInt64LittleEndian(roster.AsSpan(0xC9)), "chaos[0] @0xC9");
        TestAssert.Equal(2u, BinaryPrimitives.ReadUInt32LittleEndian(roster.AsSpan(0x189)), "order count @0x189");
        TestAssert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(roster.AsSpan(0x18D)), "chaos count @0x18D");

        var reskin = Wire(LoadingPackets.RequestReskin(1000001, "Darius", 3), units);
        TestAssert.Equal((byte)0x65, reskin[0]);
        TestAssert.Equal(1000001ul, BinaryPrimitives.ReadUInt64LittleEndian(reskin.AsSpan(1)), "reskin player id @1");
        TestAssert.Equal(3u, BinaryPrimitives.ReadUInt32LittleEndian(reskin.AsSpan(9)), "skin id @9");
        TestAssert.Equal("Darius", System.Text.Encoding.ASCII.GetString(reskin, 0x11, 6));
        TestAssert.Equal((byte)0, reskin[0x17], "C string ends");

        var rename = Wire(LoadingPackets.RequestRename(1000001, "Oracles"), units);
        TestAssert.Equal((byte)0x66, rename[0]);
        TestAssert.Equal(1000001ul, BinaryPrimitives.ReadUInt64LittleEndian(rename.AsSpan(1)), "rename player id @1");
        TestAssert.Equal("Oracles", System.Text.Encoding.ASCII.GetString(rename, 0x11, 7));
        TestAssert.Equal((byte)0, rename[0x18], "C string ends");
    }

    [Check("protocol.150-loading-packets")]
    public static void LoadingPacketsTakeThe150Layout()
    {
        var units = new Patch150Units();
        var synch = Wire(LoadingPackets.SynchVersionS2C(), units);
        TestAssert.Equal(4492, synch.Length, "SynchVersion 4417 -> 4492");
        TestAssert.Equal((byte)0x51, synch[0]);

        var ping = Wire(LoadingPackets.PingLoadInfo(1, 2, ping: 0x123, ready: true), units);
        TestAssert.Equal(29, ping.Length, "PingLoadInfo 30 -> 29");
        TestAssert.Equal((ushort)(0x123 | 0x8000), BinaryPrimitives.ReadUInt16LittleEndian(ping.AsSpan(27)));
        ping[0] = 0x16; // the client's PingLoadInfo (132 0x19) has the same layout
        var back = Patch150Wire.FromClient(4, ping);
        TestAssert.Equal((byte)0x19, back[0]);
        TestAssert.Equal(30, back.Length);
        TestAssert.Equal((ushort)0x123, BinaryPrimitives.ReadUInt16LittleEndian(back.AsSpan(27)));
        TestAssert.Equal((byte)1, back[29]);
    }

    /// <summary>
    /// The loading screen's Honor crest (client 0x883dcf): PlayerLiteInfo 0xA3 for the player's own team, 0xA4 for the other team and, when
    /// 0xA3 is 0, for everybody; ids 1 leader, 2 mentor, 4 teammate, 8 honorable opponent.
    /// </summary>
    [Check("protocol.150-loading-crests")]
    public static void LoadingScreenCarriesTheHonorCrests()
    {
        (int Worn, int Ally, int Enemy)[] rows = [(0, 0, 0), (8, 0, 8), (4, 4, 0), (12, 4, 8), (7, 1, 0), (6, 2, 0)];
        var champions = ServerOptions.SupportedChampions.ToArray();
        var players = rows.Select((row, index) => new MatchPlayer($"Seat {index + 1}", champions[index],
            index % 2 == 0 ? Team.Order : Team.Chaos, HonorBadges: row.Worn)).ToArray();
        byte[] Synch(MatchPlayer[] seats)
        {
            var roster = MatchRoster.ToParticipants(seats).Select(seat => new SessionParticipant(seat)).Select(seat => new LeagueLoadingPlayer(
                seat.PlayerId, seat.Name, seat.ChampionName, TeamMapping.ToNative(seat.Team), HonorBadges: seat.HonorBadges)).ToArray();
            return Wire(LoadingPackets.SynchVersionS2C(players: roster), new Patch150Units());
        }

        var worn = Synch(players);
        var plain = Synch([.. players.Select(player => player with { HonorBadges = 0 })]);
        TestAssert.Equal(4492, worn.Length, "the packet's size does not change");
        TestAssert.Equal(4492, plain.Length);
        for (var index = 0; index < 12; index++)
        {
            var at = 0x0A + index * 165;
            var (_, ally, enemy) = index < rows.Length ? rows[index] : default;
            TestAssert.Equal((byte)ally, worn[at + 0xA3], $"entry {index + 1}, own team");
            TestAssert.Equal((byte)enemy, worn[at + 0xA4], $"entry {index + 1}, other team");
            worn[at + 0xA3] = worn[at + 0xA4] = 0;
        }
        TestAssert.True(worn.AsSpan().SequenceEqual(plain), "nothing else changes");
        TestAssert.Throws<ArgumentException>(() => MatchRoster.Validate([players[0] with { HonorBadges = 16 }]));
    }

    [Check("protocol.150-changed-layouts")]
    public static void ChangedServerPacketsTakeThe150Layout()
    {
        var units = new Patch150Units();
        var dampener = Wire(CombatPackets.DampenerState(Turret, 42f, dead: false), units);
        TestAssert.Equal(7, dampener.Length, "Dampener 8 -> 7");
        TestAssert.Equal((ushort)(42 | 0x8000), BinaryPrimitives.ReadUInt16LittleEndian(dampener.AsSpan(5)));

        var minion = WithNetId(0x81, Minion, 171);
        BinaryPrimitives.WriteUInt32LittleEndian(minion.AsSpan(0x1E), 200);
        minion[0x22] = 0b011;
        minion[0x2B] = (byte)'M';
        var spawned = Patch150Wire.ToClient(3, minion, units)!;
        TestAssert.Equal(168, spawned.Length, "SpawnMinion 171 -> 168");
        TestAssert.Equal((ushort)(200 | 1 << 9 | 1 << 10 | 1 << 13), BinaryPrimitives.ReadUInt16LittleEndian(spawned.AsSpan(0x1E)));
        TestAssert.Equal((byte)'M', spawned[0x28], "name @0x28");

        var turret = WithNetId(0xA6, Turret, 79);
        TestAssert.Equal(79, Patch150Wire.ToClient(3, turret, units)!.Length, "CreateTurret keeps the 132's 79 bytes, as Riot's 150 server");

        var item = WithNetId(0x73, Hero, 12);
        item[5] = 3;
        BinaryPrimitives.WriteUInt32LittleEndian(item.AsSpan(6), 1001);
        var bought = Patch150Wire.ToClient(3, item, units)!;
        TestAssert.Equal(1001u, BinaryPrimitives.ReadUInt32LittleEndian(bought.AsSpan(5)), "item id @5");
        TestAssert.Equal((byte)3, bought[9], "slot @9");
        TestAssert.Equal((byte)0x40, bought[11], "item callout bit 6 (Patch150ShopChecks)");

        var ping = new byte[26];
        ping[0] = 0x47;
        BinaryPrimitives.WriteSingleLittleEndian(ping.AsSpan(5), 1f);
        BinaryPrimitives.WriteSingleLittleEndian(ping.AsSpan(9), 2f);
        BinaryPrimitives.WriteSingleLittleEndian(ping.AsSpan(13), 3f);
        var mapPing = Patch150Wire.ToClient(3, ping, units)!;
        TestAssert.Equal(22, mapPing.Length, "MapPing 26 -> 22");
        TestAssert.Equal(3f, BinaryPrimitives.ReadSingleLittleEndian(mapPing.AsSpan(9)), "z follows x");

        var slot = WithNetId(0x35, Hero, 10);
        slot[5] = 0x80 | 2;
        var data = Patch150Wire.ToClient(3, slot, units)!;
        TestAssert.Equal(11, data.Length);
        TestAssert.Equal((byte)0x17, data[0]);
        TestAssert.Equal((byte)(2 | 0x40), data[5], "summoner slot bit 6");
        TestAssert.Equal((byte)1, data[6], "type 1 = spell name");
    }

    [Check("protocol.150-spawn-pet")]
    public static void SpawnPetSwapsItsIdsAndFoldsTheMinimapFlag()
    {
        // 150 case 0x36 of the world switch: the pet's id at 1, the owner's at 5 (132: owner at 1, pet at 5); the minimap byte becomes
        // bit 2 of the flags at 0x10E.
        var units = new Patch150Units();
        var pet = new byte[304];
        pet[0] = 0x3C;
        BinaryPrimitives.WriteUInt32LittleEndian(pet.AsSpan(1), Hero);
        BinaryPrimitives.WriteUInt32LittleEndian(pet.AsSpan(5), Minion);
        pet[9] = 0x40;
        pet[0x10E] = 2;
        pet[0x12F] = 1;
        var wire = Patch150Wire.ToClient(3, pet, units)!;
        TestAssert.Equal((byte)0x36, wire[0]);
        TestAssert.Equal(Minion, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(1)), "pet @1");
        TestAssert.Equal(Hero, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(5)), "owner @5");
        TestAssert.Equal((byte)0x40, wire[9], "node @9");
        TestAssert.Equal((byte)6, wire[0x10E], "clear focus kept, minimap bit 2");
        TestAssert.Equal(303, wire.Length, "Riot's 150 server sent 303 bytes, no 132 minimap byte (LoLReplay replays)");
        pet[0x12F] = 0;
        TestAssert.Equal((byte)2, Patch150Wire.ToClient(3, pet, units)![0x10E], "no minimap bit");
    }

    [Check("protocol.150-create-neutral")]
    public static void CreateNeutralSendsNoRevealEvent()
    {
        // 150 case 0x60: 330 bytes read, 331 sent as Riot's 150 server did (LoLReplay replays), BuffSide @0x142 and RevealEvent @0x146 in place of the 132 behaviour-tree byte. RevealEvent 0x42 is the
        // client's "none"; 0 would be fired as event 0 when the camp empties.
        var units = new Patch150Units();
        var neutral = new byte[323];
        neutral[0] = 0x67;
        BinaryPrimitives.WriteUInt32LittleEndian(neutral.AsSpan(5), Minion);
        BinaryPrimitives.WriteInt32LittleEndian(neutral.AsSpan(0x13E), 7);
        neutral[0x142] = 1;
        var wire = Patch150Wire.ToClient(3, neutral, units)!;
        TestAssert.Equal(331, wire.Length);
        TestAssert.Equal((byte)0, wire[0x14A], "Riot's zero byte after RevealEvent");
        TestAssert.Equal((byte)0x60, wire[0]);
        TestAssert.Equal(7, BinaryPrimitives.ReadInt32LittleEndian(wire.AsSpan(0x13E)), "group number");
        TestAssert.Equal(0, BinaryPrimitives.ReadInt32LittleEndian(wire.AsSpan(0x142)), "buff side");
        TestAssert.Equal(0x42, BinaryPrimitives.ReadInt32LittleEndian(wire.AsSpan(0x146)), "reveal event");
    }

    [Check("protocol.150-spawn-level-prop")]
    public static void SpawnLevelPropHasAShortTeam()
    {
        // 150 case 0xCD: team u16 at 0x2E, create byte 0x31, branch 0x32, Name 0x33, PropName 0x73 (132: u32 team, 0x33, 0x34, 0x35, 0x75).
        var units = new Patch150Units();
        var prop = new byte[181];
        prop[0] = 0xDA;
        BinaryPrimitives.WriteUInt32LittleEndian(prop.AsSpan(5), Minion);
        BinaryPrimitives.WriteUInt32LittleEndian(prop.AsSpan(0x2E), 200);
        prop[0x33] = 9;
        prop[0x34] = 1;
        prop[0x35] = (byte)'A';
        prop[0x75] = (byte)'B';
        var wire = Patch150Wire.ToClient(3, prop, units)!;
        TestAssert.Equal(179, wire.Length);
        TestAssert.Equal((byte)0xCD, wire[0]);
        TestAssert.Equal(Minion, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(5)), "netid");
        TestAssert.Equal((ushort)200, BinaryPrimitives.ReadUInt16LittleEndian(wire.AsSpan(0x2E)), "team");
        TestAssert.Equal((byte)9, wire[0x31], "create byte");
        TestAssert.Equal((byte)1, wire[0x32], "branch");
        TestAssert.Equal((byte)'A', wire[0x33], "Name");
        TestAssert.Equal((byte)'B', wire[0x73], "PropName");
    }

    [Check("protocol.150-level-prop-clip-flags")]
    public static void LevelPropClipsPlayAtOnceAsRiotSentThem()
    {
        // 150 0x7a4ab0: flag 0x4 queues a clip behind one still playing, so the Crystal Scar fall's Death and Explode waited behind the
        // 10 000 000 s Raised_Idle hold and the nexus never shattered. Riot (1.0.0.152 Crystal Scar replay): 2 for a clip, 1 for an idle.
        var units = new Patch150Units();
        var death = Patch150Wire.ToClient(3, LevelPropPackets.Animation(0xFF02251F, "Death", 980.25f, 4.03f, 0x204).Plaintext.Span, units)!;
        TestAssert.Equal((byte)0xCE, death[0]);
        TestAssert.Equal(89, death.Length);
        TestAssert.Equal(2u, BinaryPrimitives.ReadUInt32LittleEndian(death.AsSpan(0x51)), "Death flags");
        TestAssert.Equal(0xFF02251Fu, BinaryPrimitives.ReadUInt32LittleEndian(death.AsSpan(0x4D)), "netid");
        TestAssert.Equal(980.25f, BinaryPrimitives.ReadSingleLittleEndian(death.AsSpan(0x45)), "start");
        foreach (var clip in new[] { "Explode", "Close1", "Close4", "Raise" })
        {
            var wire = Patch150Wire.ToClient(3, LevelPropPackets.Animation(1, clip, 1f, 2f, 0x204).Plaintext.Span, units)!;
            TestAssert.Equal(2u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(0x51)), clip);
        }
        foreach (var idle in new[] { "Raised_Idle", "Idle2", "PeckA", "Open" })
        {
            var wire = Patch150Wire.ToClient(3, LevelPropPackets.Animation(1, idle, 1f, 2f, 0x204).Plaintext.Span, units)!;
            TestAssert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(0x51)), idle);
        }
        // The other 89-byte 0xDB command (1, the capture flex value) keeps its bytes.
        var flex = DominionPackets.CapturePropFlexValue(0x40000010, 7).Plaintext.ToArray();
        var flexWire = Patch150Wire.ToClient(3, flex, units)!;
        TestAssert.Equal((byte)0xCE, flexWire[0]);
        TestAssert.Equal(Convert.ToHexString(flex.AsSpan(1)), Convert.ToHexString(flexWire.AsSpan(1)), "flex value unchanged");
    }

    [Check("protocol.150-floating-text-types")]
    public static void FloatingTextTypesFollowThe150Enum()
    {
        // 132 Score is 24, 150 Score is 13 (FLOATTEXT_ table order); a 132 type 150 no longer has (GoldKill 6) is not sent.
        var units = new Patch150Units();
        var text = DominionPackets.FloatingText(Hero, DominionPackets.ScoreFloatingText, 5, "+@IntParam1@").Plaintext.ToArray();
        var wire = Patch150Wire.ToClient(LeagueProtocolConstants.CombatChannel, text, units)!;
        TestAssert.Equal((byte)0x19, wire[0]);
        TestAssert.Equal((byte)13, wire[9], "Score");
        TestAssert.Equal(Hero, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(5)), "target");
        text[9] = 6;
        TestAssert.True(Patch150Wire.ToClient(LeagueProtocolConstants.CombatChannel, text, units) is null, "GoldKill dropped");
    }

    [Check("protocol.150-event-ids")]
    public static void EventIdsFollowThe150EventList()
    {
        // 150 put OnDelete first, added OnItemCallout and OnCapturePointFiveCap and dropped OnSurrenderCountDown.
        var units = new Patch150Units();
        foreach (var (from, to) in new (byte, byte)[] { (2, 3), (7, 8), (14, 15), (78, 80), (80, 81), (86, 87), (96, 97), (105, 106), (106, 108), (109, 111) })
        {
            var world = CombatPackets.OnEventWorld(from, Hero, 0, 8).Plaintext.ToArray();
            var wire = Patch150Wire.ToClient(LeagueProtocolConstants.CombatChannel, world, units)!;
            TestAssert.Equal((byte)0x43, wire[0]);
            TestAssert.Equal(to, wire[5], $"world event {from}");
            TestAssert.Equal(Hero, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(6)), "source");
        }
        var multiKill = CombatPackets.HeroMultiKill(Hero, Minion, 2).Plaintext.ToArray();
        var entity = Patch150Wire.ToClient(LeagueProtocolConstants.CombatChannel, multiKill, units)!;
        TestAssert.Equal((byte)0xA0, entity[0]);
        TestAssert.Equal((byte)8, entity[5], "OnChampionDoubleKill");
        var countDown = CombatPackets.OnEventWorld(79, Hero).Plaintext.ToArray();
        TestAssert.True(Patch150Wire.ToClient(LeagueProtocolConstants.CombatChannel, countDown, units) is null, "OnSurrenderCountDown dropped");
    }

    [Check("protocol.150-death-recap")]
    public static void DeathRecapTakesThe150ParamsDamage()
    {
        // 150 0x21: source type byte at 0xD, data at 0xE; records of 6 + 0x24 bytes, ParamsDamage with a byte event source and a u16 bitfield.
        var units = new Patch150Units();
        var origin = Amberline.Simulation.Combat.DeathRecapOrigin.BasicAttack(0, Amberline.Simulation.Combat.DeathRecapSourceType.Minion);
        var records = new[]
        {
            new Amberline.Simulation.Combat.DeathRecapRecord(1.0, Hero, Minion, 20.0, 5.0, 1.0, origin),
            new Amberline.Simulation.Combat.DeathRecapRecord(2.0, Hero, Minion, 30.0, 0.0, 0.0, origin),
        };
        var recap = CombatPackets.DeathRecap(new Amberline.Simulation.Combat.DeathRecapSnapshot(1, Hero, Minion, 15.0,
            Amberline.Simulation.Combat.DeathRecapSourceType.Minion, records), records).Plaintext.ToArray();
        var wire = Patch150Wire.ToClient(3, recap, units)!;
        TestAssert.Equal((byte)0x21, wire[0]);
        TestAssert.Equal(0x16 + 2 * 0x2A, wire.Length);
        TestAssert.Equal(recap[0xD], wire[0xD], "source type");
        TestAssert.Equal(2 * 0x2A, BinaryPrimitives.ReadInt32LittleEndian(wire.AsSpan(0xE)), "data bytes");
        TestAssert.Equal(2, BinaryPrimitives.ReadInt32LittleEndian(wire.AsSpan(0x12)), "count");
        for (var i = 0; i < 2; i++)
        {
            var from = recap.AsSpan(0x19 + i * 0x2F, 0x2F);
            var to = wire.AsSpan(0x16 + i * 0x2A, 0x2A);
            TestAssert.Equal((byte)15, to[6], "OnDamageGiven");
            TestAssert.True(from[..6].SequenceEqual(to[..6]), "time and count");
            TestAssert.True(from.Slice(7, 20).SequenceEqual(to.Slice(7, 20)), "source, other and the three amounts");
            TestAssert.Equal(from[0x1B], to[0x1B], "event source");
            TestAssert.True(from.Slice(0x1F, 12).SequenceEqual(to.Slice(0x1C, 12)), "hashes and parent caster");
            TestAssert.Equal((ushort)BinaryPrimitives.ReadUInt32LittleEndian(from[0x2B..]), BinaryPrimitives.ReadUInt16LittleEndian(to[0x28..]), "bitfield");
        }
    }

    [Check("protocol.150-create-neutral-camp-fields")]
    public static void CreateNeutralCarriesTheCampsBuffSideAndRevealEvent()
    {
        // The match's camps (level script GroupBuffSide / RevealEvent) decide 0x142 and 0x146 by the packet's group number.
        var units = new Patch150Units();
        units.UseCamps([(1, 100, ""), (6, 0, "VO_INTERACTIVE_REVEAL_ENEMY_DRAGON_KILL"), (12, 0, "VO_INTERACTIVE_REVEAL_ENEMY_NASHOR_KILL")]);
        foreach (var (group, side, reveal) in new[] { (1, 100, 0x42), (6, 0, 0x2B), (12, 0, 0x2A), (2, 0, 0x42) })
        {
            var neutral = new byte[323];
            neutral[0] = 0x67;
            BinaryPrimitives.WriteInt32LittleEndian(neutral.AsSpan(0x13E), group);
            var wire = Patch150Wire.ToClient(3, neutral, units)!;
            TestAssert.Equal(side, BinaryPrimitives.ReadInt32LittleEndian(wire.AsSpan(0x142)), $"buff side of camp {group}");
            TestAssert.Equal(reveal, BinaryPrimitives.ReadInt32LittleEndian(wire.AsSpan(0x146)), $"reveal event of camp {group}");
        }
    }

    [Check("protocol.150-level-script-camp-fields")]
    public static void TheMap1LevelScriptGivesTheBuffSidesAndRevealEvents()
    {
        // 150 LEVELS/Map1 NeutralMinionSpawn: GroupBuffSide on camps 1 and 4 (TEAM_ORDER) and 7 and 10 (TEAM_CHAOS), RevealEvent on 6 and 12.
        var camps = Amberline.Simulation.Neutral.NeutralDefinitions.CampsFor(Amberline.Data.GameData.Default.Paths);
        foreach (var (number, camp) in camps)
        {
            var side = number is 1 or 4 ? 100 : number is 7 or 10 ? 200 : 0;
            var reveal = number switch { 6 => "VO_INTERACTIVE_REVEAL_ENEMY_DRAGON_KILL", 12 => "VO_INTERACTIVE_REVEAL_ENEMY_NASHOR_KILL", _ => "" };
            TestAssert.Equal(side, camp.BuffSide, $"camp {number} buff side");
            TestAssert.Equal(reveal, camp.RevealEvent, $"camp {number} reveal event");
        }
        TestAssert.Equal(12, camps.Count, "Summoner's Rift camps");
    }

    [Check("protocol.150-attack-slots")]
    public static void AttackSlotsFollowThe150Spellbook()
    {
        // 150 has 0x41-0x43 ExtraAttack1-3, 0x44 CritAttack, 0x45-0x47 ExtraCritAttack1-3, and no miss or dodge slot.
        var units = new Patch150Units();
        foreach (var (from, to) in new (byte, byte)[] { (0, 0x40), (0x42, 0x42), (0x44, 0x44), (0x45, 0x40), (0x46, 0x40), (0x47, 0x45), (0x49, 0x47) })
        {
            var attack = WithNetId(0x0D, Hero, 15);
            attack[14] = from;
            var wire = Patch150Wire.ToClient(3, attack, units)!;
            TestAssert.Equal((byte)0x0C, wire[0]);
            TestAssert.Equal(to, wire[14], $"132 slot 0x{from:X2}");
        }
    }

    [Check("protocol.150-client-requests")]
    public static void ClientRequestsTakeThe132Layout()
    {
        var cast = new byte[26];
        cast[0] = 0x97;
        cast[5] = 0x40 | 5;
        BinaryPrimitives.WriteSingleLittleEndian(cast.AsSpan(6), 10f);
        BinaryPrimitives.WriteSingleLittleEndian(cast.AsSpan(10), 20f);
        BinaryPrimitives.WriteUInt32LittleEndian(cast.AsSpan(22), Minion);
        var request = Patch150Wire.FromClient(1, cast);
        TestAssert.Equal(34, request.Length, "cast 26 -> 34");
        TestAssert.Equal((byte)0xA3, request[0]);
        TestAssert.Equal((byte)(5 << 1 | 1), request[5]);
        TestAssert.Equal(10f, BinaryPrimitives.ReadSingleLittleEndian(request.AsSpan(6)));
        TestAssert.Equal(0f, BinaryPrimitives.ReadSingleLittleEndian(request.AsSpan(10)), "y is 0");
        TestAssert.Equal(20f, BinaryPrimitives.ReadSingleLittleEndian(request.AsSpan(14)));
        TestAssert.Equal(Minion, BinaryPrimitives.ReadUInt32LittleEndian(request.AsSpan(30)));

        var emote = Patch150Wire.FromClient(1, Bytes(0x45, 1, 0, 0, 0x40, 3));
        TestAssert.Equal(9, emote.Length, "emote 6 -> 9");
        TestAssert.Equal((byte)0x4D, emote[0]);
        TestAssert.Equal(3u, BinaryPrimitives.ReadUInt32LittleEndian(emote.AsSpan(5)));
    }

    [Check("protocol.150-move-order")]
    public static void MoveOrderGetsBackItsHeight()
    {
        // 150 move order (0x6F): [order @5][x @6][z @0xA][target @0xE], 18 bytes, then the client's waypoint trail.
        var move = new byte[18 + 3];
        move[0] = 0x6F;
        BinaryPrimitives.WriteUInt32LittleEndian(move.AsSpan(1), Hero);
        move[5] = 2;
        BinaryPrimitives.WriteSingleLittleEndian(move.AsSpan(6), 1234.5f);
        BinaryPrimitives.WriteSingleLittleEndian(move.AsSpan(10), 6789.25f);
        BinaryPrimitives.WriteUInt32LittleEndian(move.AsSpan(14), Minion);
        move[18] = 0xA1;
        move[19] = 0xB2;
        move[20] = 0xC3;
        var order = Patch150Wire.FromClient(1, move);
        TestAssert.Equal(28, order.Length, "18 + trail -> 22 + trail with the 132 4-byte trail header");
        TestAssert.Equal((byte)0x76, order[0]);
        TestAssert.Equal(Hero, BinaryPrimitives.ReadUInt32LittleEndian(order.AsSpan(1)));
        TestAssert.Equal((byte)2, order[5]);
        TestAssert.Equal(1234.5f, BinaryPrimitives.ReadSingleLittleEndian(order.AsSpan(6)), "x");
        TestAssert.Equal(0f, BinaryPrimitives.ReadSingleLittleEndian(order.AsSpan(10)), "y is 0");
        TestAssert.Equal(6789.25f, BinaryPrimitives.ReadSingleLittleEndian(order.AsSpan(14)), "z");
        TestAssert.Equal(Minion, BinaryPrimitives.ReadUInt32LittleEndian(order.AsSpan(18)), "target");
        // Trail header: 150 one byte (count << 1 | flag, 0x8f0c57) -> 132 four bytes (flag in byte 0, count in byte 2).
        TestAssert.Equal((byte)1, order[22], "trail flag");
        TestAssert.Equal((byte)0x50, order[24], "trail waypoint count");
        TestAssert.Equal((byte)0xB2, order[26], "the trail body follows the 132 header");
        TestAssert.Equal((byte)0xC3, order[27]);
    }

    [Check("protocol.150-chat-envelope")]
    public static void ChatEnvelopeHasNoOpcode()
    {
        // Channel 5 is the bare chat envelope: its first byte is the sender's client id, whatever its value.
        var units = new Patch150Units();
        foreach (byte clientId in new byte[] { 0, 9, 12, 13, 0x50, 0xC3, 0xFF })
        {
            var line = ChatPackets.Envelope(clientId, teamChat: true, "gg"u8);
            var wire = Patch150Wire.ToClient(ChatPackets.Channel, line.Plaintext.Span, units);
            TestAssert.True(wire is not null && wire.AsSpan().SequenceEqual(line.Plaintext.Span), $"server line of client {clientId}");
            var back = Patch150Wire.FromClient(ChatPackets.Channel, line.Plaintext.Span);
            TestAssert.True(back.AsSpan().SequenceEqual(line.Plaintext.Span), $"client line of client {clientId}");
        }
    }

    [Check("protocol.150-replication-tables")]
    public static void ReplicationFollowsThe150Tables()
    {
        var units = new Patch150Units();
        Patch150Wire.ToClient(3, WithNetId(0x50, Hero, 200), units);
        Patch150Wire.ToClient(3, WithNetId(0x81, Minion, 171), units);
        Patch150Wire.ToClient(3, WithNetId(0xA6, Turret, 120), units);

        // Hero mHP (map 3 bit 0) keeps its place.
        var heroHp = Wire(CombatPackets.ReplicationHp(Hero, 500f, isHero: true), units);
        TestAssert.Equal((byte)0xC1, heroHp[0]);
        TestAssert.Equal((byte)0x08, heroHp[10]);
        TestAssert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(heroHp.AsSpan(15)));
        TestAssert.Equal(500f, BinaryPrimitives.ReadSingleLittleEndian(heroHp.AsSpan(19)));

        // Turret mHP: 132 map 1 bit 8 -> 150 map 1 bit 0.
        var turretHp = Wire(CombatPackets.ReplicationHp(Turret, 900f, isTurret: true), units);
        TestAssert.Equal((byte)0x02, turretHp[10]);
        TestAssert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(turretHp.AsSpan(15)));

        // Minion mMaxMP stays at bit 3; a stat at 132 bit 4 moves to bit 7 behind the three lifetime fields.
        var minion = new byte[10 + 5 + 4 + 8];
        minion[0] = 0xCD;
        minion[9] = 1;
        minion[10] = 0x02;
        BinaryPrimitives.WriteUInt32LittleEndian(minion.AsSpan(11), Minion);
        BinaryPrimitives.WriteUInt32LittleEndian(minion.AsSpan(15), 1u << 3 | 1u << 4);
        var replicated = Patch150Wire.ToClient(3, minion, units)!;
        TestAssert.Equal(1u << 3 | 1u << 7, BinaryPrimitives.ReadUInt32LittleEndian(replicated.AsSpan(15)));

        // 0xF4 does not exist in 150: targetability is replicated (hero map 3 bits 15-16, turret map 5 bits 0-1).
        var targetable = Wire(CombatPackets.UnitTargetableStatus(Hero, true, 0x30), units);
        TestAssert.Equal((byte)0xC1, targetable[0]);
        TestAssert.Equal((byte)0x08, targetable[10]);
        TestAssert.Equal(1u << 15 | 1u << 16, BinaryPrimitives.ReadUInt32LittleEndian(targetable.AsSpan(15)));
        TestAssert.Equal(0x30u, BinaryPrimitives.ReadUInt32LittleEndian(targetable.AsSpan(23)));
        TestAssert.Equal((byte)0x20, Wire(CombatPackets.UnitTargetableStatus(Turret, false, 0), units)[10]);
        TestAssert.Equal(0, Wire(CombatPackets.UnitTargetableStatus(0x40000099, false, 0), units).Length, "unknown class: dropped");
    }

    [Check("protocol.150-fx-create-group")]
    public static void FxCreateGroupTakesThe150GroupAndEffectSizes()
    {
        // 150 reader 0x98da10: 19-byte group header (package hash first), 56-byte effect (a fourth net id @0xC).
        const uint effectHash = 0x11223344, effectNetId = 0x40000123, bone = 0x0B0B0B0B, targetBone = 0x0A0A0A0A;
        var packet = FxPackets.CreateGroup(effectHash, effectNetId, new(100, 200), new NavigationBounds(0, 14000, 0, 14000),
            (_, _) => 55f, targetNetId: Minion, bindNetId: Hero, flags: 0x20, targetBoneHash: targetBone, boneHash: bone,
            direction: new(1, 2, 3), timeSpent: 0.25f, headerNetId: Hero);
        var source = packet.Plaintext.ToArray();
        TestAssert.Equal(73, source.Length);
        var wire = Wire(packet, new Patch150Units());
        TestAssert.Equal(81, wire.Length, "one group, one effect: 6 + 19 + 56");
        TestAssert.Equal((byte)0x85, wire[0]);
        TestAssert.Equal(Hero, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(1)));
        TestAssert.Equal((byte)1, wire[5], "group count");
        TestAssert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(6)), "package hash");
        TestAssert.Equal(effectHash, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(10)), "effect hash");
        TestAssert.Equal((ushort)0x20, BinaryPrimitives.ReadUInt16LittleEndian(wire.AsSpan(14)), "flags");
        TestAssert.Equal(targetBone, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(16)), "target bone");
        TestAssert.Equal(bone, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(20)), "bone");
        TestAssert.Equal((byte)1, wire[24], "effect count");
        TestAssert.Equal(Minion, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(25)), "target");
        TestAssert.Equal(effectNetId, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(29)), "effect net id");
        TestAssert.Equal(Hero, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(33)), "bind");
        TestAssert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(37)), "fourth net id");
        // Positions, orientation and time follow unchanged: 132 @33..72 -> 150 @41..80.
        TestAssert.Equal(Convert.ToHexString(source.AsSpan(33)), Convert.ToHexString(wire.AsSpan(41)));
        TestAssert.Equal(0.25f, BinaryPrimitives.ReadSingleLittleEndian(wire.AsSpan(77)), "time");

        // Two groups (two effects, then none) keep their order; a packet whose counts do not match its length is dropped.
        var two = new byte[6 + 15 + 2 * 52 + 15];
        two[0] = 0x8D;
        two[5] = 2;
        BinaryPrimitives.WriteUInt32LittleEndian(two.AsSpan(6), 0xAAAAAAAA);
        two[6 + 14] = 2;
        BinaryPrimitives.WriteUInt32LittleEndian(two.AsSpan(6 + 15 + 52 + 4), 0x40000777);
        BinaryPrimitives.WriteUInt32LittleEndian(two.AsSpan(6 + 15 + 104), 0xBBBBBBBB);
        var both = Patch150Wire.ToClient(3, two, new Patch150Units())!;
        TestAssert.Equal(6 + 19 + 2 * 56 + 19, both.Length);
        TestAssert.Equal(0xAAAAAAAAu, BinaryPrimitives.ReadUInt32LittleEndian(both.AsSpan(10)));
        TestAssert.Equal((byte)2, both[24]);
        TestAssert.Equal(0x40000777u, BinaryPrimitives.ReadUInt32LittleEndian(both.AsSpan(25 + 56 + 4)));
        TestAssert.Equal(0xBBBBBBBBu, BinaryPrimitives.ReadUInt32LittleEndian(both.AsSpan(25 + 112 + 4)));
        TestAssert.Equal((byte)0, both[25 + 112 + 18]);
        TestAssert.True(Patch150Wire.ToClient(3, two.AsSpan(0, two.Length - 1), new Patch150Units()) is null, "truncated: dropped");
    }

    [Check("protocol.150-set-cooldown")]
    public static void SetCooldownPutsTheSummonerBookInBit6()
    {
        // 150 handler 0x91c450: bits 0-5 the slot, bit 6 the summoner book, bit 7 the "ready" voice line.
        var units = new Patch150Units();
        var champion = Wire(SpellPackets.SetCooldown(Hero, 3, 12.5f), units);
        TestAssert.Equal(10, champion.Length);
        TestAssert.Equal((byte)0x83, champion[0]);
        TestAssert.Equal((byte)3, champion[5]);
        TestAssert.Equal(12.5f, BinaryPrimitives.ReadSingleLittleEndian(champion.AsSpan(6)));
        TestAssert.Equal((byte)0x41, Wire(SpellPackets.SetCooldown(Hero, 1, 300f, isSummoner: true), units)[5], "summoner slot 1");
        TestAssert.Equal(0, Wire(SpellPackets.SetCooldown(Hero, 64, 1f), units).Length, "slot above 63: dropped");
        // A script's ultimate cooldown (Riot: 1 767 slot-3 SetCooldown with bit 7, all set by scripts): 10 bytes on the wire, bit 7 set.
        var voiced = Wire(SpellPackets.SetCooldown(Hero, 3, 40f, readyVoice: true), units);
        TestAssert.Equal(10, voiced.Length, "the server's 11th byte is not sent");
        TestAssert.Equal((byte)0x83, voiced[5], "slot 3 with the ready-voice bit");
        TestAssert.Equal(40f, BinaryPrimitives.ReadSingleLittleEndian(voiced.AsSpan(6)));
    }

    [Check("protocol.150-pop-all-character-data")]
    public static void PopAllCharacterDataHasItsOwnOpcode()
    {
        // 150 registers PKT_S2C_PopAllCharacterData_s on 0xC5; 0x64 is the 9-byte PopCharacterData only.
        var units = new Patch150Units();
        var all = Wire(SpellPackets.PopAllCharacterData(Hero), units);
        TestAssert.Equal(5, all.Length);
        TestAssert.Equal((byte)0xC5, all[0]);
        TestAssert.Equal(Hero, BinaryPrimitives.ReadUInt32LittleEndian(all.AsSpan(1)));
        var one = Wire(SpellPackets.PopCharacterData(Hero, 7), units);
        TestAssert.Equal(9, one.Length);
        TestAssert.Equal((byte)0x64, one[0]);
        TestAssert.Equal(7u, BinaryPrimitives.ReadUInt32LittleEndian(one.AsSpan(5)));
    }

    [Check("protocol.150-apply-damage-type")]
    public static void ApplyDamageCarriesTheDamageType()
    {
        // 150 handler 0x925900: bits 0-2 the hit result, bits 4-5 the damage type (0 physical, 1 magic, 2 true).
        TestAssert.Equal((byte)0x84, CombatPackets.WithDamageType(0x84, DamageType.Physical));
        TestAssert.Equal((byte)0x94, CombatPackets.WithDamageType(0x84, DamageType.Magic));
        TestAssert.Equal((byte)0xA4, CombatPackets.WithDamageType(0x84, DamageType.True));
        TestAssert.Equal((byte)0x93, CombatPackets.WithDamageType(0xB3, DamageType.Magic), "earlier type bits are replaced");
        var wire = Wire(CombatPackets.ApplyDamage(Hero, Minion, 42f, CombatPackets.WithDamageType(0x84, DamageType.Magic)), new Patch150Units());
        TestAssert.Equal(18, wire.Length);
        TestAssert.Equal((byte)0x62, wire[0]);
        // Riot's 150 server: the target in the header, bit 7 of the type byte never set (replays 1.0.0.150/151).
        TestAssert.Equal((byte)0x14, wire[5]);
        TestAssert.Equal(Minion, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(1)));
        TestAssert.Equal(Minion, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(6)));
        TestAssert.Equal(Hero, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(10)));
        TestAssert.Equal(42f, BinaryPrimitives.ReadSingleLittleEndian(wire.AsSpan(14)));
    }

    [Check("protocol.150-fx-character-package")]
    public static void FxCreateGroupNamesTheCharacterPackage()
    {
        // 150 package key (0x76a7a0): "[Character]" + name + two-digit skin, lower case, hash * 0x1003F + character.
        uint Key(string text)
        {
            uint hash = 0;
            foreach (var letter in text) hash = unchecked(hash * 65599u + letter);
            return hash;
        }
        TestAssert.Equal(Key("[character]ahri00"), Patch150Wire.CharacterPackageHash("Ahri", 0));
        TestAssert.Equal(Key("[character]nidalee_cougar05"), Patch150Wire.CharacterPackageHash("Nidalee_Cougar", 5));

        const uint shared = 0x1111, ahriBase = 0x2222, ahriSkin3 = 0x3333, spider = 0x4444, cougar = 0x5555;
        const uint ahri = 0x40000021, elise = 0x40000022, nidalee = 0x40000023;
        var units = new Patch150Units
        {
            FxOwners = hash => hash switch
            {
                ahriBase => [("Ahri", -1)],
                ahriSkin3 => [("Ahri", 3)],
                spider => [("EliseSpider", -1)],
                cougar => [("Nidalee_Cougar", -1)],
                _ => null,
            },
        };
        uint Package(uint effectHash)
        {
            var wire = Wire(FxPackets.CreateGroup(effectHash, 0x40000900, new(100, 200), new NavigationBounds(0, 14000, 0, 14000), (_, _) => 0f), units);
            TestAssert.Equal(effectHash, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(10)));
            return BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(6));
        }

        TestAssert.Equal(0u, Package(shared), "a particle of Data/Particles: the shared package");
        // Before the client was given the character: skin 0, or the folder's own number.
        TestAssert.Equal(Patch150Wire.CharacterPackageHash("Ahri", 0), Package(ahriBase));
        TestAssert.Equal(Patch150Wire.CharacterPackageHash("Ahri", 3), Package(ahriSkin3));

        // CreateHero gives the client Ahri with skin 3 and Elise with skin 1: their packages are Ahri03 and Elise01.
        Wire(SpawnPackets.CreateHero(ahri, 1, "Player", "Ahri", teamIsOrder: true, skinId: 3), units);
        Wire(SpawnPackets.CreateHero(elise, 2, "Other", "Elise", teamIsOrder: false, skinId: 1), units);
        Wire(SpawnPackets.CreateHero(nidalee, 3, "Third", "Nidalee", teamIsOrder: false, skinId: 0), units);
        TestAssert.Equal(Patch150Wire.CharacterPackageHash("Ahri", 3), Package(ahriBase), "Base particles through the skin the client holds");
        TestAssert.Equal(Patch150Wire.CharacterPackageHash("Ahri", 3), Package(ahriSkin3));
        // A pushed character takes the unit's skin number.
        TestAssert.Equal(Patch150Wire.CharacterPackageHash("EliseSpider", 0), Package(spider), "not pushed yet");
        var other = new Patch150Units { FxOwners = units.FxOwners };
        Wire(SpawnPackets.CreateHero(elise, 2, "Other", "Elise", teamIsOrder: false, skinId: 1), other);
        // Riot's 150 server ends ChangeCharacterData at the name's NUL: [0x94][net id][stack id][use spells]"EliseSpider"\0 = 22 bytes.
        var push = Wire(SpellPackets.PushCharacterData(elise, 1, "EliseSpider", useSpells: true), other);
        TestAssert.Equal(22, push.Length, "ChangeCharacterData ends at the name's NUL");
        TestAssert.Equal((byte)0x94, push[0]);
        TestAssert.Equal((byte)1, push[9], "use spells");
        TestAssert.Equal("EliseSpider", System.Text.Encoding.ASCII.GetString(push, 10, 11));
        TestAssert.Equal((byte)0, push[21]);
        // Riot's flags at 9: 2 for Lulu's Whimsy and Pulsefire Ezreal's upgrades, 0 for the other models without spells (1.0.0.150 to 154 replays).
        foreach (var (model, flags) in new[] { ("LuluSquill", 2), ("LuluKitty", 2), ("Ezreal_cyber_1", 2), ("Ezreal_cyber_3", 2), ("OriannaNoBall", 0), ("UdyrPhoenix", 0) })
            TestAssert.Equal((byte)flags, Wire(SpellPackets.PushCharacterData(elise, 2, model), new Patch150Units())[9], $"flags of {model}");
        var pushed = Wire(FxPackets.CreateGroup(spider, 0x40000901, new(100, 200), new NavigationBounds(0, 14000, 0, 14000), (_, _) => 0f), other);
        TestAssert.Equal(Patch150Wire.CharacterPackageHash("EliseSpider", 1), BinaryPrimitives.ReadUInt32LittleEndian(pushed.AsSpan(6)));
        Wire(SpellPackets.PushCharacterData(nidalee, 1, "Nidalee_Cougar", useSpells: true), units);
        TestAssert.Equal(Patch150Wire.CharacterPackageHash("Nidalee_Cougar", 0), Package(cougar));
    }


    [Check("protocol.150-same-champion-in-two-skins-keeps-each-package")]
    public static void SameChampionInTwoSkinsKeepsEachPackage()
    {
        // Riot's 1.0.0.150/151 server keyed every effect of a skin 1 Kha'Zix under Khazix01 (4 609 effects in 6 replays): the caster's skin decides.
        const uint first = 0x40000021, second = 0x40000022, leap = 0x2222, firstLeap = 0x40000900, secondLeap = 0x40000901, foreign = 0x40000902;
        var buff = SpellPackets.BuffNameHash("KhazixPDamage");
        uint Key(string character, int skin) => Patch150Wire.CharacterPackageHash(character, skin);
        var units = new Patch150Units
        {
            FxOwners = hash => hash == leap ? [("Khazix", -1)] : null,
            BuffOwners = hash => hash == buff ? ["Khazix"] : null,
            FxPackageOfEffect = id => id switch { firstLeap => Key("Khazix", 0), secondLeap => Key("Khazix", 1), foreign => Key("Ahri", 3), _ => 0 },
            BuffPackageOfAdd = (holder, _) => holder == second ? Key("Khazix", 1) : Key("Khazix", 0),
        };
        Wire(SpawnPackets.CreateHero(first, 1, "Player", "Khazix", teamIsOrder: true, skinId: 0), units);
        Wire(SpawnPackets.CreateHero(second, 2, "Other", "Khazix", teamIsOrder: false, skinId: 1), units);
        uint Effect(uint id) => BinaryPrimitives.ReadUInt32LittleEndian(Wire(FxPackets.CreateGroup(leap, id, new(100, 200),
            new NavigationBounds(0, 14000, 0, 14000), (_, _) => 0f), units).AsSpan(6));
        uint Added(uint holder) => BinaryPrimitives.ReadUInt32LittleEndian(
            Wire(SpellPackets.AddBuff(new BuffAdd(holder, 3, 5, buff, 0f, holder, 1, 0, 2f)), units).AsSpan(13));
        TestAssert.Equal(Key("Khazix", 0), Effect(firstLeap), "the base Kha'Zix's leap");
        TestAssert.Equal(Key("Khazix", 1), Effect(secondLeap), "the Mecha Kha'Zix's leap");
        TestAssert.Equal(Key("Khazix", 0), Effect(foreign), "another character's key: the folder's package, in the first skin given");
        TestAssert.Equal(Key("Khazix", 0), Added(first), "the base Kha'Zix's buff");
        TestAssert.Equal(Key("Khazix", 1), Added(second), "the Mecha Kha'Zix's buff");
    }

    [Check("protocol.150-fx-script-origin-package")]
    public static void FxCreateGroupNamesTheScriptOriginPackage()
    {
        // Riot's 150 replays: every effect names a package, the one of what made it ([Item]3003 = 0x7ccd13af, [Shared] = 0xd553ffbd,
        // [Mastery]414 = 0xbc837ef6). A particle of Data/Particles takes the key the server noted for the effect; a character-folder
        // particle keeps its folder's key.
        TestAssert.Equal(0x7ccd13afu, Patch150Wire.PackageHash("[Item]3003"));
        TestAssert.Equal(0xd553ffbdu, Patch150Wire.PackageHash("[Shared]"));
        TestAssert.Equal(0xbc837ef6u, Patch150Wire.PackageHash("[Mastery]414"));
        const uint shared = 0x1111, ahriBase = 0x2222, noted = 0x40000900, unnoted = 0x40000901;
        var units = new Patch150Units
        {
            FxOwners = hash => hash == ahriBase ? [("Ahri", -1)] : null,
            FxPackageOfEffect = id => id == noted ? 0xd553ffbdu : 0,
        };
        uint Package(uint effectHash, uint effect) =>
            BinaryPrimitives.ReadUInt32LittleEndian(Wire(FxPackets.CreateGroup(effectHash, effect, new(100, 200),
                new NavigationBounds(0, 14000, 0, 14000), (_, _) => 0f), units).AsSpan(6));
        TestAssert.Equal(0xd553ffbdu, Package(shared, noted));
        TestAssert.Equal(0u, Package(shared, unnoted));
        TestAssert.Equal(Patch150Wire.CharacterPackageHash("Ahri", 0), Package(ahriBase, noted), "the folder's package wins");

        // A spell's hit effect names the attacker as its fourth net id (@0xC of the effect); the 0.01 s the server's create carries goes out as 0.
        const uint attacker = 0x40000021;
        units.FxFourthOfEffect = id => id == noted ? attacker : 0;
        var hit = Wire(FxPackets.CreateGroup(shared, noted, new(100, 200), new NavigationBounds(0, 14000, 0, 14000), (_, _) => 0f), units);
        TestAssert.Equal(attacker, BinaryPrimitives.ReadUInt32LittleEndian(hit.AsSpan(6 + 19 + 12)));
        TestAssert.Equal(0f, BinaryPrimitives.ReadSingleLittleEndian(hit.AsSpan(6 + 19 + 0x34)));
        var plainHit = Wire(FxPackets.CreateGroup(shared, unnoted, new(100, 200), new NavigationBounds(0, 14000, 0, 14000), (_, _) => 0f), units);
        TestAssert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(plainHit.AsSpan(6 + 19 + 12)));

        // The sink notes the key set around a create and forgets it with the kill.
        uint next = 0x40000A00;
        var sink = new Amberline.Simulation.Spells.ProtocolSpellEffectSink(new NullCombatQueue(), new Amberline.Simulation.Combat.ReplicationSyncCounter(),
            new NavigationBounds(0, 14000, 0, 14000), (_, _) => 0.0, _ => next++, _ => { });
        sink.EffectPackage = 0xd553ffbdu;
        var made = sink.CreateEffect("Summoner_Cast.troy", new(100, 200));
        sink.EffectPackage = 0;
        var plain = sink.CreateEffect("Summoner_Cast.troy", new(100, 200));
        TestAssert.Equal(0xd553ffbdu, sink.PackageOf(made));
        TestAssert.Equal(0u, sink.PackageOf(plain));
        sink.KillEffect(made);
        TestAssert.Equal(0u, sink.PackageOf(made), "forgotten with the kill");
    }

    [Check("protocol.150-fx-name-hash-keeps-the-troy-extension")]
    public static void FxCreateGroupHashesTheListedName()
    {
        // The 150 client keys its effect map by the hash of the listed name with ".troy" (0x4b6e90), the 132 one by the name cut at the dot.
        const uint name132 = 0x1111, name150 = 0x9999, unlisted = 0x7777;
        var units = new Patch150Units
        {
            FxOwners = hash => hash == name132 ? [("Elise", -1)] : null,
            FxNameHash = hash => hash == name132 ? name150 : null,
        };
        byte[] Sent(uint effectHash) =>
            Wire(FxPackets.CreateGroup(effectHash, 0x40000900, new(100, 200), new NavigationBounds(0, 14000, 0, 14000), (_, _) => 0f), units);
        var wire = Sent(name132);
        TestAssert.Equal(name150, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(10)), "the 150 hash of the name");
        TestAssert.Equal(Patch150Wire.CharacterPackageHash("Elise", 0), BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(6)),
            "the package is still found by the 132 hash");
        TestAssert.Equal(unlisted, BinaryPrimitives.ReadUInt32LittleEndian(Sent(unlisted).AsSpan(10)), "a name outside the lists is left as it is");

        // The shipped lists: the values are the client's hash (0x7f41a0) of the name without and with ".troy".
        var hashes = Amberline.Data.GameData.Default.Paths.ParticleNameHashes150();
        TestAssert.Equal(0x0A13D5D9u, hashes[0x0E66CBACu], "tt_speedplat_well (Data/Particles)");
        TestAssert.Equal(0x07E0D8F9u, hashes[0x0956F972u], "Elise_human_Q_tar (Characters/Elise/Skins/Base/Particles)");
        TestAssert.Equal(0x0A36DA49u, hashes[0x013612A1u], "darius_hemo_counter_01 (Data/Particles)");
        TestAssert.Equal(hashes[0x0E66CBACu], SpellPackets.BuffNameHash("TT_SpeedPlat_Well.troy"));
    }
    [Check("protocol.150-set-spell-data-folder-spell-goes-by-name")]
    public static void SetSpellDataOfAFolderSpellGoesByName()
    {
        // The 150 spell map (0x90bea0, filled by 0x90b7b0) holds Data/Spells/ini.filelist only: a spell kept in a character's Spells folder
        // goes out as ChangeSlotSpellData type 1 (its name), the same setter 0x90d810 on the same book and slot.
        var elise = SpellPackets.BuffNameHash("EliseHumanQ");
        var units = new Patch150Units
        {
            CharacterFolderSpell = hash => hash == elise ? "EliseHumanQ" : null,
            ClientHasSpell = _ => true,
        };
        var wire = Wire(SpellPackets.SetSpellData(0x40000001, elise, 2), units);
        TestAssert.Equal(0x17, wire[0], "ChangeSlotSpellData");
        TestAssert.Equal(0x40000001u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(1)), "the unit");
        TestAssert.Equal(2, wire[5], "the slot, champion book");
        TestAssert.Equal(1, wire[6], "type 1, the name");
        TestAssert.Equal("EliseHumanQ\0", System.Text.Encoding.ASCII.GetString(wire.AsSpan(7)), "the name");
        var flash = Wire(SpellPackets.SetSpellData(0x40000001, SpellPackets.BuffNameHash("SummonerFlash"), 4), units);
        TestAssert.Equal(0x6D, flash[0], "a Data/Spells spell keeps SetSpellData");
        TestAssert.Equal(14, flash.Length, "SetSpellData's 14 bytes");
        TestAssert.Equal(0, Wire(SpellPackets.SetSpellData(0x40000001, elise, 64), units).Length, "a slot past the type 1 byte is not sent");

        // The shipped lists: Elise, Kha'Zix, Ahri and Nidalee keep their spells in their own folders; the summoner spells do not.
        var folder = Amberline.Data.GameData.Default.Paths.CharacterFolderSpells();
        foreach (var name in new[] { "EliseHumanQ", "EliseSpiderW", "KhazixQ", "AhriOrbofDeception", "JavelinToss", "Takedown" })
            TestAssert.Equal(name, folder.GetValueOrDefault(SpellPackets.BuffNameHash(name)), name);
        TestAssert.True(!folder.ContainsKey(SpellPackets.BuffNameHash("SummonerFlash")), "SummonerFlash is in Data/Spells/ini.filelist");
        TestAssert.True(Amberline.Data.GameData.Default.Paths.ClientSpellListHashes().Contains(SpellPackets.BuffNameHash("Recall")), "Recall listed");
    }

    [Check("protocol.150-buff-add-names-the-folder-package")]
    public static void BuffAddNamesThePackageOfItsFolder()
    {
        // 0x4b57c0: the BuffAdd2 key at 13 picks the package the buff's script is loaded from (0x949d50, 0x90b6a0); 0 is the shared one.
        var cocoon = SpellPackets.BuffNameHash("EliseHumanE");
        var units = new Patch150Units
        {
            FxOwners = _ => null,
            BuffOwners = hash => hash == cocoon ? ["Elise"] : null,
        };
        byte[] Sent(uint hash) => Wire(SpellPackets.AddBuff(new BuffAdd(0x40000002, 3, 5, hash, 0f, 0x40000001, 1, 0, 2f)), units);
        TestAssert.Equal(29, Sent(cocoon).Length, "BuffAdd2's 29 bytes");
        TestAssert.Equal(Patch150Wire.CharacterPackageHash("Elise", 0), BinaryPrimitives.ReadUInt32LittleEndian(Sent(cocoon).AsSpan(13)),
            "a character that was not given: skin 0");
        TestAssert.Equal(cocoon, BinaryPrimitives.ReadUInt32LittleEndian(Sent(cocoon).AsSpan(9)), "the name hash stays at 9");
        // An add no script run made (Stun, Taunt, Fear of a native): Riot's server names the shared package, never 0 (0 of 88 197 adds).
        TestAssert.Equal(0xd553ffbdu, Patch150Wire.PackageHash("[Shared]"));
        TestAssert.Equal(0xd553ffbdu, BinaryPrimitives.ReadUInt32LittleEndian(Sent(SpellPackets.BuffNameHash("Recall")).AsSpan(13)),
            "a Data/Spells buff with no adding script: [Shared]");
        // Riot's 150 server names, on a Data/Spells buff, the package of the script run that added it (MissFortunePassiveStack under
        // [Character]MissFortune00 in the replays): the sink's key for the holder's slot.
        var stack = SpellPackets.BuffNameHash("MissFortunePassiveStack");
        var missFortune = Patch150Wire.CharacterPackageHash("MissFortune", 0);
        units.BuffPackageOfAdd = (holder, slot) => holder == 0x40000002 && slot == 3 ? missFortune : 0;
        TestAssert.Equal(missFortune, BinaryPrimitives.ReadUInt32LittleEndian(Sent(stack).AsSpan(13)), "the adding script's package");
        units.BuffPackageOfAdd = (_, _) => missFortune;
        TestAssert.Equal(0xd553ffbdu, BinaryPrimitives.ReadUInt32LittleEndian(Sent(SpellPackets.BuffNameHash("Stun")).AsSpan(13)),
            "a common control stays under [Shared] whoever adds it");
        TestAssert.Equal(Patch150Wire.CharacterPackageHash("Elise", 0), BinaryPrimitives.ReadUInt32LittleEndian(Sent(cocoon).AsSpan(13)),
            "a folder buff keeps its folder's package");
        units.BuffPackageOfAdd = null;

        // The shipped lists.
        var owners = Amberline.Data.GameData.Default.Paths.CharacterFolderBuffOwners();
        TestAssert.Equal("Elise", owners[SpellPackets.BuffNameHash("EliseSpiderlingFade")].Single(), "an Elise buff");
        TestAssert.Equal("Khazix", owners[SpellPackets.BuffNameHash("KhazixPDamage")].Single(), "a Kha'Zix buff");
        TestAssert.True(!owners.ContainsKey(SpellPackets.BuffNameHash("Recall")), "Recall is shared");
    }

    [Check("protocol.150-slot-spell-name-known-to-the-client")]
    public static void ASlotSpellNameTheClientLacksIsNotSent()
    {
        // 150 0x90d810 throws for a ChangeSlotSpellData name with no spell record.
        var dropped = new List<string>();
        var units = new Patch150Units
        {
            ClientHasSpell = name => name.Equals("GoldCardLock", StringComparison.OrdinalIgnoreCase),
            SpellNameDropped = (_, name) => dropped.Add(name),
        };
        var known = Wire(SpellPackets.ChangeSlotSpellName(Hero, 1, "GoldCardLock", isSummoner: false), units);
        TestAssert.Equal((byte)0x17, known[0]);
        TestAssert.Equal((byte)1, known[6], "type 1 = spell name");
        TestAssert.Equal(0, Wire(SpellPackets.ChangeSlotSpellName(Hero, 1, "NotIn150", isSummoner: false), units).Length);
        TestAssert.Equal("NotIn150", string.Join(",", dropped));
        // Without the client's list (tests, tools) every name is sent.
        TestAssert.Equal((byte)0x17, Wire(SpellPackets.ChangeSlotSpellName(Hero, 1, "NotIn150", isSummoner: false), new Patch150Units())[0]);
    }

    [Check("protocol.150-apply-damage-only-to-its-two-heroes")]
    public static void ApplyDamageReachesOnlyTheHeroesItNames()
    {
        // Riot's 150 replays: every ApplyDamage a player client got named its hero as source or target (3 228 of 3 228).
        var store = new Amberline.Network.Replication.ClientReplicationStore(_ => false);
        TestAssert.True(store.Process(CombatPackets.ApplyDamage(Hero, Minion, 10f), Hero) is not null, "own hero hits");
        TestAssert.True(store.Process(CombatPackets.ApplyDamage(Minion, Hero, 10f), Hero) is not null, "own hero is hit");
        TestAssert.True(store.Process(CombatPackets.ApplyDamage(Minion, Turret, 10f), Hero) is null, "another unit's hit");
        TestAssert.True(store.Process(CombatPackets.ApplyDamage(Minion, Turret, 10f), 0) is not null, "a spectator gets every hit");
    }

    [Check("protocol.150-replication-batches")]
    public static void ReplicationBlocksGoOutAsOnePacketPerPeriod()
    {
        // Riot's 150 replays: one OnReplication about every 0.13 s naming every changed unit, not one per unit and change.
        var store = new Amberline.Network.Replication.ClientReplicationStore(_ => false);
        TestAssert.Equal(0, store.TakeBatch(0.0).Count, "nothing held, nothing sent");
        foreach (var block in new[]
                 {
                     CombatPackets.HeroGold(Hero, 100f, syncId: 3),
                     CombatPackets.HeroGoldExp(Hero + 1, 50f, 20f, syncId: 9),
                     CombatPackets.HeroGoldExp(Hero, 120f, 30f, syncId: 4),
                 })
        {
            var processed = store.Process(block, Hero);
            TestAssert.True(processed is not null);
            TestAssert.Equal(0, store.Batch(processed!).Count, "a block is held while the client plays");
        }
        TestAssert.Equal(0, store.TakeBatch(0.1).Count, "the period has not passed");
        var sent = store.TakeBatch(0.13);
        TestAssert.Equal(1, sent.Count);
        var bytes = sent[0].Plaintext.Span;
        TestAssert.Equal((byte)0xCD, bytes[0]);
        TestAssert.Equal(9u, BinaryPrimitives.ReadUInt32LittleEndian(bytes[5..]), "the highest sync id of the blocks");
        TestAssert.Equal((byte)2, bytes[9], "two units, the hero's two blocks merged");
        // Hero: CLIENT_ONLY gold 120 (the later value) and MAP mExp 30; the other hero: its gold is the owner's only, mExp 20.
        TestAssert.Equal((byte)0x09, bytes[10]);
        TestAssert.Equal(Hero, BinaryPrimitives.ReadUInt32LittleEndian(bytes[11..]));
        TestAssert.Equal(120f, BinaryPrimitives.ReadSingleLittleEndian(bytes[19..]));
        TestAssert.Equal(30f, BinaryPrimitives.ReadSingleLittleEndian(bytes[27..]));
        TestAssert.Equal((byte)0x08, bytes[31]);
        TestAssert.Equal(Hero + 1, BinaryPrimitives.ReadUInt32LittleEndian(bytes[32..]));
        TestAssert.Equal(20f, BinaryPrimitives.ReadSingleLittleEndian(bytes[40..]));
        TestAssert.Equal(44, bytes.Length);
        TestAssert.Equal(LeaguePacketReliability.Unsequenced, sent[0].Reliability, "Riot: unsequenced");
        TestAssert.Equal(LeagueProtocolConstants.LowPriorityChannel, sent[0].Channel, "Riot: channel 4");
        // A client that is not playing yet gets the held blocks, then the packet, at once.
        var held = store.Process(CombatPackets.HeroGold(Hero, 140f, syncId: 10), Hero)!;
        TestAssert.Equal(0, store.Batch(held).Count);
        var other = SpawnPackets.GameClock(1f);
        var now = store.Batch(other, hold: false);
        TestAssert.Equal(2, now.Count);
        TestAssert.Equal((byte)0xCD, now[0].Plaintext.Span[0]);
        TestAssert.True(ReferenceEquals(other, now[1]));
    }

    [Check("protocol.150-buff-tooltips-on-change")]
    public static void BuffTooltipValuesGoOutWhenTheyChange()
    {
        // Riot's 150 replays: a buff's tooltip values go out when they change, or again after a buff packet for that slot.
        var store = new Amberline.Network.Replication.ClientReplicationStore(_ => false);
        TestAssert.True(store.Process(SpellPackets.BuffTooltipVariables(Hero, 3, 1f, 2f, 3f), Hero) is not null, "first values");
        TestAssert.True(store.Process(SpellPackets.BuffTooltipVariables(Hero, 3, 1f, 2f, 3f), Hero) is null, "the same values");
        TestAssert.True(store.Process(SpellPackets.BuffTooltipVariables(Hero, 4, 1f, 2f, 3f), Hero) is not null, "another slot");
        TestAssert.True(store.Process(SpellPackets.BuffTooltipVariables(Hero, 3, 1f, 2f, 4f), Hero) is not null, "a changed value");
        store.Process(SpellPackets.RenewBuff(Hero, 3, 5f, 0), Hero);
        TestAssert.True(store.Process(SpellPackets.BuffTooltipVariables(Hero, 3, 1f, 2f, 4f), Hero) is not null, "after a buff packet");
        TestAssert.True(store.Process(SpellPackets.BuffTooltipVariables(Hero, 3, 1f, 2f, 4f), Hero) is null);
        store.Clear();
        TestAssert.True(store.Process(SpellPackets.BuffTooltipVariables(Hero, 3, 1f, 2f, 4f), Hero) is not null, "a new connection");
    }

    [Check("protocol.150-ai-target-hero-only-for-the-own-hero")]
    public static void AiSetTargetHeroReachesOnlyTheTargetedHero()
    {
        // Riot's 150 replays: a player client got AiSetTargetHero only with its own hero as the target, or 0 when the unit let it go.
        var store = new Amberline.Network.Replication.ClientReplicationStore(_ => false);
        TestAssert.True(store.Process(CombatPackets.AiSetTargetHero(Minion, Minion + 1), Hero) is null, "another target");
        TestAssert.True(store.Process(CombatPackets.AiSetTargetHero(Minion, Hero), Hero) is not null, "the own hero");
        var cleared = store.Process(CombatPackets.AiSetTargetHero(Minion, Minion + 1), Hero);
        TestAssert.True(cleared is not null, "the unit turns away: a clear");
        TestAssert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(cleared!.Plaintext.Span[5..]));
        TestAssert.True(store.Process(CombatPackets.AiSetTargetHero(Minion, 0), Hero) is null, "already cleared");
        TestAssert.True(store.Process(CombatPackets.AiSetTargetHero(Minion, Minion + 1), 0) is not null, "a spectator gets every one");
    }

    [Check("protocol.150-routes-as-waypoint-groups")]
    public static void RoutesInARowGoOutAsOneWaypointGroup()
    {
        // Riot's 150 replays: no WaypointList at all; routes come as WaypointGroup entries on channel 4, unsequenced.
        var store = new Amberline.Network.Replication.ClientReplicationStore(_ => false)
        {
            RouteBounds = new NavigationBounds(0, 14000, 0, 14000),
        };
        PlaintextPacket Route(uint unit, uint sync, double x) =>
            VisionPackets.WaypointList(unit, [new Position2(x, 1000), new Position2(x + 300, 1200)], sync);
        TestAssert.Equal(0, store.Batch(Route(Hero, 10, 1000)).Count);
        TestAssert.Equal(0, store.Batch(Route(Minion, 12, 2000)).Count);
        TestAssert.Equal(0, store.Batch(Route(Hero, 13, 3000)).Count, "the hero's later route replaces its first");
        var clock = SpawnPackets.GameClock(1f);
        var sent = store.Batch(clock);
        TestAssert.Equal(2, sent.Count, "the group, then the packet that ended the run");
        TestAssert.True(ReferenceEquals(clock, sent[1]));
        var group = sent[0];
        TestAssert.Equal(LeagueProtocolConstants.LowPriorityChannel, group.Channel);
        TestAssert.Equal(LeaguePacketReliability.Unsequenced, group.Reliability);
        var bytes = group.Plaintext.Span;
        TestAssert.Equal(VisionPackets.TeleportOpcode, bytes[0]);
        TestAssert.Equal(13u, BinaryPrimitives.ReadUInt32LittleEndian(bytes[5..]), "the highest sync id");
        TestAssert.Equal((short)2, BinaryPrimitives.ReadInt16LittleEndian(bytes[9..]));
        TestAssert.Equal(Minion, BinaryPrimitives.ReadUInt32LittleEndian(bytes[15..]), "first entry: the minion");
        var wire = Wire(group, new Patch150Units());
        TestAssert.Equal((byte)0x5E, wire[0]);
        // A route the group cannot carry (sync id 1) goes out as it was built; nothing is held after a step.
        TestAssert.Equal(1, store.Batch(Route(Hero, 1, 1000)).Count);
        TestAssert.Equal(0, store.Batch(Route(Hero, 20, 1000)).Count);
        TestAssert.Equal(1, store.TakeBatch(5.0).Count, "the step ends: the group goes");
    }

    [Check("protocol.150-reliable-routes-switch", Serial = true)]
    public static void ReliableRoutesSwitchSendsTheGroupReliable()
    {
        // The owner's test switch (AMBERLINE_RELIABLE_ROUTES): the same group, reliable on channel 4; off, unsequenced as Riot's.
        var before = Amberline.Network.Replication.ClientReplicationStore.ReliableRoutes;
        try
        {
            foreach (var reliable in new[] { true, false })
            {
                Amberline.Network.Replication.ClientReplicationStore.ReliableRoutes = reliable;
                var store = new Amberline.Network.Replication.ClientReplicationStore(_ => false)
                {
                    RouteBounds = new NavigationBounds(0, 14000, 0, 14000),
                };
                TestAssert.Equal(0, store.Batch(VisionPackets.WaypointList(Hero, [new Position2(1000, 1000), new Position2(1300, 1200)], 10)).Count);
                var group = store.TakeBatch(1.0).Single();
                TestAssert.Equal(VisionPackets.TeleportOpcode, group.Plaintext.Span[0]);
                TestAssert.Equal(LeagueProtocolConstants.LowPriorityChannel, group.Channel);
                TestAssert.Equal(reliable ? LeaguePacketReliability.Reliable : LeaguePacketReliability.Unsequenced, group.Reliability);
            }
        }
        finally
        {
            Amberline.Network.Replication.ClientReplicationStore.ReliableRoutes = before;
        }
    }

    [Check("protocol.150-batches-walk-back-to-their-packets")]
    public static void BatchesHoldTheirPacketsInOrder()
    {
        // Riot's layout (150/tools/protocol/replaycap.py): a batch reads back to the same packets, in order.
        byte[] Packet(byte opcode, uint netId, int body)
        {
            var bytes = new byte[5 + body];
            bytes[0] = opcode;
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(1), netId);
            for (var index = 5; index < bytes.Length; index++) bytes[index] = (byte)(index * 7 + opcode);
            return bytes;
        }
        var packets = new List<byte[]>
        {
            Packet(0x85, Hero, 60), Packet(0x85, Hero + 3, 10), Packet(0x33, Hero - 100, 1), Packet(0x33, 0xFF000001, 0),
            Packet(0xC1, Minion, 63), Packet(0xC1, Minion + 1, 250),
        };
        for (var index = 0; index < 40; index++) packets.Add(Packet(0x1C, Minion + (uint)index, 14));
        var sent = Patch150Batch.Build(packets);
        TestAssert.True(sent.Count > 1, "more than 512 bytes: several batches");
        var read = new List<byte[]>();
        foreach (var bytes in sent)
        {
            TestAssert.True(bytes.Length <= Patch150Batch.MaxBytes || bytes[0] != Patch150Batch.Opcode);
            if (bytes[0] != Patch150Batch.Opcode) { read.Add(bytes); continue; }
            var split = Patch150Batch.Split(bytes);
            TestAssert.True(split is not null, "the batch walks to its exact end");
            read.AddRange(split!);
        }
        TestAssert.Equal(packets.Count, read.Count);
        for (var index = 0; index < packets.Count; index++)
            TestAssert.True(packets[index].AsSpan().SequenceEqual(read[index]), $"packet {index}");
        // One packet stays as it is.
        var alone = Patch150Batch.Build([packets[0]]);
        TestAssert.True(ReferenceEquals(packets[0], alone[0]));
        TestAssert.False(Patch150Batch.Fits(new byte[256]), "a size byte holds 255 at most");
    }

    [Check("protocol.150-spawn-minion-nested-in-its-enter-visibility")]
    public static void SpawnMinionGoesInsideItsEnterVisibility()
    {
        // Riot's 150 replays: 0xB7 {u16 nested size} {u16 size, 0x7A ...} then the 0xB7 body (an EliseSpiderling: 204 = 5 + 2 + 170 + 27).
        byte[] Packet(byte opcode, uint netId, int body)
        {
            var bytes = new byte[5 + body];
            bytes[0] = opcode;
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(1), netId);
            for (var index = 5; index < bytes.Length; index++) bytes[index] = (byte)(index * 3 + opcode);
            return bytes;
        }
        byte[] Visibility(uint netId)
        {
            var bytes = Packet(0xB7, netId, 29);
            bytes[5] = 0; bytes[6] = 0;
            return bytes;
        }
        var spawn = Packet(0x7A, 0x40030002, 163);
        var visibility = Visibility(0x40030002);
        var unseen = Packet(0x7A, 0x40030003, 163);
        var other = Visibility(0x40030004);
        var replication = Packet(0xC1, 0, 22);
        var packets = new List<byte[]> { spawn, replication, visibility, Packet(0xAB, 0x40030002, 10), unseen, other };
        var read = new List<byte[]>();
        foreach (var bytes in Patch150Batch.Build(packets))
            read.AddRange(bytes[0] == Patch150Batch.Opcode ? Patch150Batch.Split(bytes)! : [bytes]);
        TestAssert.Equal(5, read.Count, "the creation went inside its visibility");
        var nested = read[0];
        TestAssert.Equal((byte)0xB7, nested[0]);
        TestAssert.Equal(visibility.Length + 2 + spawn.Length, nested.Length);
        TestAssert.Equal(2 + spawn.Length, BinaryPrimitives.ReadUInt16LittleEndian(nested.AsSpan(5)) & 0x7FF, "the nested block's size");
        TestAssert.Equal(spawn.Length, (int)BinaryPrimitives.ReadUInt16LittleEndian(nested.AsSpan(7)));
        TestAssert.True(nested.AsSpan(9, spawn.Length).SequenceEqual(spawn), "the 0x7A whole");
        TestAssert.True(nested.AsSpan(9 + spawn.Length).SequenceEqual(visibility.AsSpan(7)), "then the 0xB7's own body");
        TestAssert.True(read[1].AsSpan().SequenceEqual(replication), "the replication between them follows");
        TestAssert.Equal((byte)0xAB, read[2][0]);
        TestAssert.True(read[3].AsSpan().SequenceEqual(unseen), "a creation with no visibility after it stays alone");
        TestAssert.True(read[4].AsSpan().SequenceEqual(other), "another unit's visibility stays as it is");
    }

    [Check("protocol.150-chain-missile-sync-as-riot")]
    public static void ChainMissileSyncCarriesItsTargetsOnly()
    {
        // Riot's 150 replays: 0x69 is 13 + 4 x count bytes (Sivir's Ricochet 37 with 6, Master Yi's Alpha Strike 29 with 4).
        var wire = Wire(SpellPackets.ChainMissileSync(0x40003000, Hero, [Minion, Minion + 1, Minion + 2]), new Patch150Units());
        TestAssert.Equal((byte)0x69, wire[0]);
        TestAssert.Equal(25, wire.Length);
        TestAssert.Equal(3u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(5)));
        TestAssert.Equal(Hero, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(9)));
        TestAssert.Equal(Minion + 2, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(21)));
    }

    private sealed class NullCombatQueue : Amberline.Simulation.Combat.ICombatPacketQueue
    {
        public void Enqueue(PlaintextPacket packet, bool global = false) { }
        public void EnqueueLifecycle(uint victimNetId, uint killerNetId, Func<uint, PlaintextPacket> buildPacket) { }
    }
}
