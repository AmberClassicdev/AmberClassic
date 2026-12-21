using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Network.Protocol;

namespace Amberline.Tests.Network;

/// <summary>
/// Patch 150, vision, clock and end-of-game packets: every handler read in both exes (132 world switch 0x7fafba, 150 0x82344e; ONR
/// handlers by name). Only the opcode changes except AddPerceptionBubble / AddUnitPerceptionBubble (shorter), SurrenderStatus (status
/// u8) and PlayerExited (one more byte).
/// </summary>
public static class Patch150VisionEndGameChecks
{
    private const uint Hero = 0x40000001, Building = 0xFF000010;

    private static byte[] Wire(PlaintextPacket packet) =>
        Patch150Wire.ToClient(packet.Channel, packet.Plaintext.Span, new Patch150Units()) ?? [];

    // 132 packet -> 150 opcode, same length and same bytes after the opcode. Handlers (132 / 150): world cases unless "ONR".
    private static (string Name, PlaintextPacket Packet, byte Opcode)[] SameLayout() =>
    [
        ("LeaveVisibility ONR 0x41d940 / 0x499d50", VisionPackets.LeaveVisibility(Hero)[0], 0x4E),
        ("LeaveLocalVisibility ONR 0x41d990 / 0x499d80", VisionPackets.LeaveLocalVisibility(Hero), 0x34),
        ("EnterTeamVisibility ONR 0x41d9c0 / 0x499db0, team u8 @5", VisionPackets.EnterTeamVisibility(Hero, 1), 0xDD),
        ("LeaveTeamVisibility ONR 0x41da10 / 0x499e00, team u8 @5", VisionPackets.LeaveTeamVisibility(Hero, 1), 0xDE),
        ("RemovePerceptionBubble 0x7fcda1 / 0x8258bf, id @5", SpawnPackets.RemovePerceptionBubble(77), 0x32),
        ("ToggleFoW 0x7fd8a9 / 0x826028", SpawnPackets.ToggleFow(), 0x7C),
        ("SetFoWStatus 0x82603e", SpawnPackets.SetFowStatus(true), 0xA8),
        ("SetFrequency 0x826334", SpawnPackets.SetFrequency(2f), 0x12),
        ("UnitSetMinimapIcon 0x7fce94 / 0x825a49, unit @5, name @9", SpawnPackets.UnitSetMinimapIcon(Hero, "Relic"), 0xD5),
        ("UnitChangeTeam 0x7fce5b / 0x825a07, unit @5, team @9", SpawnPackets.UnitChangeTeam(Hero, Team.Chaos), 0xD4),
        ("GameClock 0x7fb0b6 / 0x823672, f32 @5", SpawnPackets.GameClock(12.5f), 0xBE),
        ("SyncSimTimeFinal 0x7fb15c / 0x823763, f32 @5 @9", SpawnPackets.SyncSimTimeFinal(3f, 0.1f), 0x73),
        ("SyncMissionStartTime 0x7fb1bb / 0x8237d9, f32 @5", SpawnPackets.SyncMissionStartTime(1.5f), 0xBF),
        ("StartGame 0x7fba62 / 0x82425d, bit 0 @5", SpawnPackets.StartGame(), 0x59),
        ("Pause 0x7fdadf / 0x82638b, client @5, i32 @9, bit 0 @0xD", PausePackets.Pause(1, 60), 0x9E),
        ("Resume 0x7fdb3c / 0x8263fd, client @5, bit 0 @9", PausePackets.Resume(1, true), 0x0A),
        ("SetGreyscaleEnabledWhenDead ONR 0x77e9a0 / 0x80efa0, bit 0 @5", CombatPackets.SetGreyscaleEnabledWhenDead(Hero, true), 0xA6),
        ("OpenAFKWarningMessage 0x7fdc17 / 0x8264d8", AfkPackets.OpenWarningMessage(), 0xB5),
        ("SetInputLockingFlag 0x7fd883 / 0x825fe9, flag u32 @5, bit 0 @9", CombatPackets.SetInputLockingFlag(32, true), 0x82),
        ("QueryStatusAns 0x7fb1d0 / 0x82380f, u8 @5", LoadingPackets.QueryStatusAns(), 0x86),
        ("ReconnectAck 0x7fd554 / 0x825dab, client @5", LoadingPackets.PlayerReconnected(1), 0x0F),
        ("DisableHUDForEndOfGame 0x7fe349 / 0x826bcd", CombatPackets.DisableHudForEndOfGame(), 0xB9),
        ("EndOfGameEvent 0x7fbf2d / 0x824904, bit @5", CombatPackets.EndOfGameEvent(true), 0xC2),
        ("EndGame 0x7fbd45 / 0x8246d0, bit 0 @5", CombatPackets.EndGame(false, true), 0xC3),
        ("SurrenderVote 0x7fde87 / 0x826721, bits @5, voter @6, @0xA-0xC, team @0xD, f32 @0x11",
            SurrenderPackets.Vote(Team.Order, Hero, true, true, 1, 0, 5, 50.0), 0xC6),
        ("BuildingDie ONR 0x872b10 / 0x939c20, killer @5", CombatPackets.BuildingDie(Building, Hero), 0x87),
        ("FadeMinions 0x7fe410 / 0x826c6e, team u8 @5, f32 @6 @0xA", CombatPackets.FadeMinions(Team.Order, 0.5f, 2f), 0xC8),
        ("SetGameScore 0x7fcc18 / 0x825720, team @5, score @9", DominionPackets.SetGameScore(Team.Chaos, 300), 0xD1),
        ("IncrementPlayerStat 0x7fe6ee / 0x826fc5, stat u8 @9 (same 10 names, 0xad48ac / 0xbba0dc)",
            DominionPackets.IncrementPlayerStat(Hero, DominionPackets.NodeCaptureStat), 0xD7),
        ("MusicCueCommand ONR 0x77ed60 / 0x80f360, command u8 @5, cue u32 @6", CombatPackets.MusicCueCommand(Hero, MusicCueAction.Begin, 7), 0xD9),
        ("FadeOutMainSfx 0x7fe4ac / 0x826ce6, f32 @5", CombatPackets.FadeOutMainSfx(1f), 0x5C),
        ("SwitchNexusesToIdleParticles 0x7fe394 / 0x826c23", SpawnPackets.SwitchNexusesToIdleParticles(), 0x04),
        ("SetNexusSkin 0x7fe2b1 / 0x826b65, team u8 @5, skin u32 @6", CombatPackets.SetNexusSkin(Team.Order, 1), 0x71),
        ("ColorRemapFX 0x7fc145 / 0x824b76, @5 @6 @0xA @0xE @0x12", SpellPackets.ColorRemapFx(true, 1f, 100, 0x80FF0000, 0.5f), 0xD8),
        ("HandleQuestUpdate 0x7fcbaa / 0x8256b8, texts @5 @0x85 @0x105, @0x185-0x187, id @0x188",
            DominionPackets.QuestUpdate(3, DominionPackets.PrimaryQuest, DominionPackets.QuestAdd, true, "a", "b", "c"), 0x89),
    ];

    [Check("protocol.150-vision-endgame-same-layout")]
    public static void UnchangedPacketsOnlyChangeTheirOpcode()
    {
        foreach (var (name, packet, opcode) in SameLayout())
        {
            var source = packet.Plaintext.ToArray();
            var wire = Wire(packet);
            TestAssert.Equal(opcode, wire.Length > 0 ? wire[0] : (byte)0, name);
            TestAssert.Equal(source.Length, wire.Length, name + " length");
            TestAssert.True(source.AsSpan(1).SequenceEqual(wire.AsSpan(1)), name + " body");
        }
    }

    [Check("protocol.150-increment-player-score")]
    public static void IncrementPlayerScoreHasRiotsTwentyBytes()
    {
        // 0x7fe655 / 0x826f39: @9 @0xA, bit 0 @0xB, f32 @0xC, the same offsets; Riot's 150 server sent 20 bytes, the last 4 zero
        // (LoLReplay replays of October 2012).
        var packet = DominionPackets.IncrementPlayerScore(Hero, DominionPackets.ObjectiveScore, 45, true, 10f);
        var source = packet.Plaintext.ToArray();
        var wire = Wire(packet);
        TestAssert.Equal((byte)0xD6, wire[0]);
        TestAssert.Equal(20, wire.Length);
        TestAssert.True(source.AsSpan(1).SequenceEqual(wire.AsSpan(1, source.Length - 1)), "body at the 132 offsets");
        TestAssert.True(wire.AsSpan(16).IndexOfAnyExcept((byte)0) < 0, "zero tail");
    }

    [Check("protocol.150-perception-bubbles")]
    public static void PerceptionBubblesLoseTheTwoIds()
    {
        // 150 AddPerceptionBubble (case 0x825987 -> 0x9c3620): type @5, client @9, radius @0xD, position @0x11, lifetime @0x1D, id @0x21,
        // bit 0 of @0x25; the 132 revealSpecific / unitThatCanSee ids (@0x29, @0x2D) are no longer read: 41 bytes.
        var bubble = SpawnPackets.AddPerceptionBubble(new PerceptionBubble(0, new Position3(1, 2, 3), 250f, 5f, 99, Flags: 1));
        var wire = Wire(bubble);
        TestAssert.Equal((byte)0x75, wire[0]);
        TestAssert.Equal(41, wire.Length);
        TestAssert.True(bubble.Plaintext.Span[1..41].SequenceEqual(wire.AsSpan(1)), "first 41 bytes kept");
        TestAssert.Equal(99u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(0x21)), "id");
        TestAssert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(0x25)), "flags");
        // 150 AddUnitPerceptionBubble (case 0x8258d8): type @5, client @9, radius @0xD, unit @0x11, lifetime @0x15, id @0x19, bit 0 of @0x1D.
        var unit = SpawnPackets.AddUnitPerceptionBubble(Hero, 300f, 2f, 98, flags: 1);
        wire = Wire(unit);
        TestAssert.Equal((byte)0x23, wire[0]);
        TestAssert.Equal(33, wire.Length);
        TestAssert.Equal(Hero, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(0x11)), "unit");
        TestAssert.Equal(98u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(0x19)), "id");
        TestAssert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(0x1D)), "flags");
    }

    [Check("protocol.150-surrender-status")]
    public static void SurrenderStatusIsPacked()
    {
        // 150 case 0x8267dc: status u8 @5 (same values 0-4: event ids 0x51/0x52/0x54/0x50/0x53 = 132 0x50/0x51/0x53/0x4E/0x52 by name),
        // yes @6, no @7, team @8.
        var wire = Wire(SurrenderPackets.Status(Team.Chaos, SurrenderStatus.Agreed, 4, 1));
        TestAssert.Equal(12, wire.Length);
        TestAssert.Equal((byte)0xA2, wire[0]);
        TestAssert.Equal((byte)4, wire[5], "status");
        TestAssert.Equal((byte)4, wire[6], "yes");
        TestAssert.Equal((byte)1, wire[7], "no");
        TestAssert.Equal(200u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(8)), "team");
    }

    [Check("protocol.150-player-exited")]
    public static void PlayerExitedGetsItsTeamBit()
    {
        // 150 case 0x825d30 reads a byte at 9 (bit 0) that 132 does not have; the 9-byte packet made it read past the end.
        var wire = Wire(LoadingPackets.PlayerExited(3));
        TestAssert.Equal((byte)0x95, wire[0]);
        TestAssert.Equal(10, wire.Length);
        TestAssert.Equal(3u, BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(5)), "client id");
        TestAssert.Equal((byte)0, wire[9], "bit 0 clear: allies of the quitter see the notice");
    }
}
