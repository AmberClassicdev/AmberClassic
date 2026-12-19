#!/usr/bin/env python3
"""Checks a 150 wire capture against what the 1.0.0.150 client reads.

Capture: `Amberline.Tools match --seed 1 --minutes 3 --speed max --map-id <n> --wire150 <file>` (one line per packet:
game seconds, peer, channel, 132 opcode, 132 length, 150 bytes in hex or "-" when 150 has no such packet).

For each 150 opcode the table below gives the size the client's reader needs, with the address of the reader in the
1.0.0.150 exe (md5 36cc42353916738937185998666ca3ac) that was read to get it. A packet shorter than its reader needs is
an error: the client reads past the end. An opcode with no entry is listed as "no proven reader" and also fails the run,
so that nothing is taken as unchanged without a read.

Rules: an int is an exact size; ('min', n) a minimum; a function returns None or an error text.
Exit code 0 when every packet passes.

With GAME_DATA_ROOT set to the 150 game files, each FXCreateGroup effect name hash must also be a key of the client's
EffectHashMap (effect_names below); without it that part is skipped and the run says so.
"""
import os
import struct
import sys
from collections import defaultdict


def client_hash(text):
    # 0x7f41a0: lower-case, h = h * 16 + c, the top four bits folded back in.
    h = 0
    for c in text.lower().encode('latin-1'):
        h = ((h << 4) + c) & 0xFFFFFFFF
        high = h & 0xF0000000
        if high:
            h ^= (high >> 24) ^ high
    return h


def effect_names(root):
    # 0x4b70f0 fills the client's EffectHashMap from the listing of Data/Particles/*.troy and, for each folder of
    # Data/Characters/*, each folder of its Skins/*, of that folder's Particles/*.troy. The listing (0x7962a0, 0x795ae0)
    # reads the folder's troy.filelist and troybin.filelist (NUL separated names). 0x4b6e90 takes a trailing "bin" off
    # each name and keys the map by the hash of the rest whole, extension included ("abc.troy").
    def folder(path, parts):
        for part in parts:
            match = [n for n in os.listdir(path) if n.lower() == part.lower()] if os.path.isdir(path) else []
            if not match:
                return None
            path = os.path.join(path, match[0])
        return path

    def listed(path):
        names = set()
        for name in ('troy.filelist', 'troybin.filelist'):
            file = folder(path, [name])
            if file:
                with open(file, 'rb') as stream:
                    for entry in stream.read().decode('latin-1').split('\0'):
                        if entry:
                            names.add(client_hash(entry[:-3] if entry.lower().endswith('bin') else entry))
        return names

    data = folder(root, ['DATA'])
    if not data:
        return None
    names = set()
    particles = folder(data, ['Particles'])
    if particles:
        names |= listed(particles)
    characters = folder(data, ['Characters'])
    for character in sorted(os.listdir(characters)) if characters else []:
        skins = folder(characters, [character, 'Skins'])
        for skin in sorted(os.listdir(skins)) if skins else []:
            inner = folder(skins, [skin, 'Particles'])
            if inner:
                names |= listed(inner)
    return names


EFFECT_NAMES = effect_names(os.environ['GAME_DATA_ROOT']) if os.environ.get('GAME_DATA_ROOT') else None


def tooltip(b):
    # 0x826a2e: u16 count at 5, 17-byte entries.
    if len(b) < 7:
        return "shorter than its 7-byte header"
    n = struct.unpack_from('<H', b, 5)[0]
    return None if len(b) == 7 + 17 * n else f"{n} entries need {7 + 17 * n} bytes"


def replication(b):
    # 0x971980: u32 sync id at 5, u8 count at 9; per unit u8 set mask and u32 net id; per set (order 01 02 04 08 20 10,
    # 0x971a99-0x971b1b) a u32 field mask and one u32 per bit (0x971890 skips 4 + 4 * popcount).
    if len(b) < 10:
        return "shorter than its 10-byte header"
    at = 10
    for _ in range(b[9]):
        if at + 5 > len(b):
            return "unit header past the end"
        sets = b[at]
        at += 5
        if sets & 0xC0:
            return f"set mask {sets:02X} has bits the client has no table for"
        for bit in (0x01, 0x02, 0x04, 0x08, 0x20, 0x10):
            if not sets & bit:
                continue
            if at + 4 > len(b):
                return "field mask past the end"
            at += 4 + 4 * bin(struct.unpack_from('<I', b, at)[0]).count('1')
    return None if at == len(b) else f"walk ends at {at}, packet is {len(b)}"


def waypoint_entry(b, at, with_speed):
    # MovementHelper::HandleWaypoint 0x4c0c90 (speed twin 0x4c0f80): u8 header, point count = header >> 1 (0x4c0cbe,
    # asserts "size > 0" and "size < 128"), teleport = bit 0 (0x4c0d96); u32 net id; u8 teleport id when flagged
    # (0x4c0da2); with speed 0x21 bytes of parameters (0x4c10cd); then the compressed points (0x998a80): for n > 1
    # ((n - 2) >> 2) + 1 flag bytes, the first point as two i16, then per coordinate an i8 when its flag bit is set,
    # else an i16. Returns (next offset, None) or (None, error); a count of 0 returns (offset after the byte, 'stop').
    if at >= len(b):
        return None, "entry header past the end"
    header = b[at]
    count = header >> 1
    at += 1
    if count == 0:
        return at, 'stop'
    at += 4 + (header & 1) + (0x21 if with_speed else 0)
    flag_bytes = ((count - 2) >> 2) + 1 if count > 1 else 0
    if at + flag_bytes + 4 > len(b):
        return None, f"entry of {count} points: flags and first point past the end"
    flags = b[at:at + flag_bytes]
    at += flag_bytes + 4
    for bit in range(2 * (count - 1)):
        at += 1 if flags[bit >> 3] & (1 << (bit & 7)) else 2
    if at > len(b):
        return None, f"entry of {count} points ends at {at}, packet is {len(b)}"
    return at, None


def waypoint_group(with_speed):
    # MovementHelper::HandleGroupPacketT 0x4c0910 (with speed 0x4c0ad0): u32 sync id at 5, i16 entry count at 9, entries
    # from 0xB; the loop stops at the first entry that fails and asserts "delta >= 0" (cursor not past the end).
    def rule(b):
        if len(b) < 11:
            return "shorter than its 11-byte header"
        at = 11
        for index in range(struct.unpack_from('<h', b, 9)[0]):
            at, error = waypoint_entry(b, at, with_speed)
            if error == 'stop':
                return f"entry {index} has no point (the client asserts size > 0)"
            if error:
                return f"entry {index}: {error}"
        return None if at == len(b) else f"entries end at {at}, packet is {len(b)}"
    return rule


def waypoint_list(b):
    # 0x81c000: u32 sync id at 5, then (size - 9) / 8 points of two floats (0x81c086 sub eax, 9).
    if len(b) < 9:
        return "shorter than its 9-byte header"
    return None if (len(b) - 9) % 8 == 0 else f"{len(b) - 9} bytes of points is not a multiple of 8"


def movement_data(b, at):
    # 0x8541b0: u8 type, u32 sync id, then type 1 the speed entry (0x854070 -> 0x4c0f80), type 2 the entry (0x8540e0 ->
    # 0x4c0c90), type 3 the stop (0x853780: position x, z at 0x8538ab and facing x, z at 0x853a74, 16 bytes); any other
    # type reads nothing more.
    if at == len(b):
        return None
    if at + 5 > len(b):
        return "movement type and sync id past the end"
    kind = b[at]
    at += 5
    if kind in (1, 2):
        at, error = waypoint_entry(b, at, kind == 1)
        if error == 'stop':
            return "movement entry has no point (the client asserts size > 0)"
        if error:
            return f"movement {error}"
    elif kind == 3:
        at += 16
    return None if at == len(b) else f"movement data (type {kind}) ends at {at}, packet is {len(b)}"


def enter_visibility(b):
    # 0x49a600: u16 at 5, bits 0-10 = bytes of nested packets; body by the unit's reader (0x81b5f0): u8 item count with
    # 7-byte items (0x921380), u8 look-at flag then 3 floats when set, u32 count of character stack entries (0x923d00:
    # u32 length, name, u8, u32 each). What follows is the movement data (0x8541b0, movement_data above).
    if len(b) < 7:
        return "shorter than 7 bytes"
    at = 7 + (struct.unpack_from('<H', b, 5)[0] & 0x7FF)
    if at >= len(b):
        return "nested block past the end"
    at += 1 + 7 * b[at]
    if at >= len(b):
        return "item list past the end"
    at += 1 + (12 if b[at] else 0)
    if at + 4 > len(b):
        return "character stack count past the end"
    count = struct.unpack_from('<I', b, at)[0]
    at += 4
    for _ in range(count):
        if at + 4 > len(b):
            return "character stack entry past the end"
        at += 4 + struct.unpack_from('<I', b, at)[0] + 5
    return movement_data(b, at) if at <= len(b) else "character stack past the end"


def respawn_point(b):
    # 0x89c440: command u8 at 5. Command 0 (0x89c4ab): index at 6, u32 at 7, three floats at 0xF (0x967b10), 27 bytes.
    # Command 1 (0x89c47d): u8 at 6, u32 at 0xB, 15 bytes.
    if len(b) < 6:
        return "shorter than 6 bytes"
    need = {0: 27, 1: 15}.get(b[5])
    if need is None:
        return f"command {b[5]} is not one the client has"
    return None if len(b) >= need else f"command {b[5]} needs {need} bytes"


def fx_group(b):
    # 0x824ae7 -> 0x98da10 / 0x98d930 / 0x98d6a0: u8 group count at 5; group header 19 bytes with the effect count in
    # its last byte... (see sorts-combat notes): header 19, effect 56.
    if len(b) < 6:
        return "shorter than 6 bytes"
    at = 6
    for _ in range(b[5]):
        if at + 19 > len(b):
            return "group header (19 bytes) past the end"
        effects = b[at + 18]
        # 0x9a0960: the name hash at 4 is looked up in the EffectHashMap (0x98d670 -> 0x4b6de0); a miss logs "Match not found"
        # and the effect is made under the name "0x%08lx", which no package holds.
        name = struct.unpack_from('<I', b, at + 4)[0]
        if EFFECT_NAMES is not None and name not in EFFECT_NAMES:
            return f"effect name hash 0x{name:08X} is not in the client's EffectHashMap"
        at += 19 + 56 * effects
    return None if at == len(b) else f"groups end at {at}, packet is {len(b)}"


def slot_spell_data(b):
    # 0x81aea0: slot u8 at 5 (bits 0-5 the slot, bit 6 the summoner book), type u8 at 6 (jump table 0x81af74, 0 to 4; above 4 is
    # ignored), data at 7. Type 1 is the spell's name, a C string (0x8eef60): /summoner of the practice tool sends it.
    if len(b) < 8:
        return f"{len(b)} bytes, the reader needs at least 8"
    if b[6] > 4:
        return f"type {b[6]} has no case"
    if b[6] == 1 and 0 not in b[7:]:
        return "the spell name at 7 has no end"
    return None


def change_character_data(b):
    # PKT_S2C_ChangeCharacterData_s (150 0x94, ONR 0x4e0da0; fields as 132, analysis150/out/cmpall.txt): stack id u32 at 5,
    # use-spells u8 at 9, character name as a C string at 10. /champ of the practice tool sends it.
    if len(b) < 11:
        return f"{len(b)} bytes, the reader needs at least 11"
    return None if 0 in b[10:] else "the character name at 10 has no end"


# (channel, 150 opcode) -> (name, rule, reader in the 150 exe)
READERS = {
    (3, 0x04): ("SwitchNexusesToIdleParticles", 5, "case 0x826c23, no field"),
    (3, 0x0B): ("RemoveItemAns", 7, "0x920df0"),
    (3, 0x0C): ("BasicAttack", 15, "0x81a520"),
    (3, 0x11): ("EndSpawn", 5, "case 0x824130, no field"),
    (3, 0x15): ("UpgradeSpellAns", 8, "ONR exact, relu (7d37285)"),
    (3, 0x17): ("ChangeSlotSpellData", slot_spell_data, "0x81aea0"),
    (3, 0x19): ("DisplayFloatingText", ('min', 15), "text at 0xE"),
    (3, 0x1A): ("BasicAttackPos", 23, "0x81a2f0"),
    (3, 0x1C): ("BuffUpdateCount", 19, "0x4b5bb0"),
    (3, 0x21): ("DeathRecap", ('min', 22), "0x819e00"),
    (3, 0x22): ("UnitAddGold", 17, "case 0x8249c6"),
    (3, 0x23): ("AddUnitPerceptionBubble", 33, "case 0x8258d8"),
    (3, 0x24): ("MoveCameraToPoint", 34, "0x80f2b0 (132 0x77eb30): bit 0 of 5, target at 0x12, time at 0x1E"),
    (3, 0x25): ("LineMissileHitList", ('min', 7), "0x901180"),
    (3, 0x28): ("StopAnimation", ('min', 7), "flags at 5, name at 6"),
    (3, 0x29): ("AvatarInfo", 535, "0x4b96d0"),
    (3, 0x2F): ("BuffReplace", 18, "0x4b5590"),
    (3, 0x31): ("PopCharacterFade", 7, "combat notes"),
    (3, 0x32): ("RemovePerceptionBubble", 9, "case 0x8258bf"),
    (3, 0x33): ("InstantStopAttack", 6, "combat notes"),
    (3, 0x34): ("LeaveLocalVisibility", 5, "0x499d80, no field"),
    (3, 0x37): ("FXKill", 9, "combat notes"),
    (3, 0x3A): ("MissileReplication", ('min', 0x66), "0x82581e, 0x8fd2c0"),
    (3, 0x3E): ("LevelUp", 7, "combat notes"),
    (3, 0x3F): ("MapPing", 22, "case 0x824922: flags at 0x15"),
    (3, 0x43): ("OnEventWorld", ('min', 18), "event at 5, source at 6, parameters at 0xA"),
    (3, 0x44): ("ClassicHeroStats", ('min', 9), "ONR exact, relu (7d37285)"),
    (3, 0x47): ("HeroReincarnate", 21, "0x917370"),
    (3, 0x49): ("CreateHero", 200, "0x80f760"),
    (3, 0x4D): ("FaceDirection", 22, "combat notes"),
    (3, 0x4E): ("LeaveVisibility", 5, "0x499d50, no field"),
    (3, 0x50): ("SetItem", 12, "0x9214a0 -> 0x921310"),
    (3, 0x51): ("SynchVersion", 4492, "PROTOCOL-150.md"),
    (3, 0x57): ("DestroyClientMissile", 5, "0x8fc270"),
    (3, 0xEB): ("ChangeMissileTarget", 21, "0x8fcc90"),
    (3, 0x59): ("StartGame", 6, "case 0x82425d"),
    (3, 0x5B): ("NpcDie (hero)", 17, "0x91b6a0"),
    (3, 0x5E): ("WaypointGroup", waypoint_group(False), "0x4c0910 -> 0x4c0c90"),
    (4, 0x5E): ("WaypointGroup", waypoint_group(False), "0x4c0910 -> 0x4c0c90"),
    (3, 0x5F): ("StartSpawn", 7, "case 0x82408d: bytes 5 and 6"),
    (3, 0x60): ("CreateNeutral", 330, "case 0x823bb2"),
    (3, 0x61): ("WaypointGroupWithSpeed", waypoint_group(True), "0x4c0ad0 -> 0x4c0f80"),
    (4, 0x61): ("WaypointGroupWithSpeed", waypoint_group(True), "0x4c0ad0 -> 0x4c0f80"),
    (3, 0x62): ("ApplyDamage", 18, "0x925900"),
    (3, 0x63): ("ModifyShield", 10, "0x9241a0"),
    (3, 0x64): ("PopCharacterData", 9, "combat notes"),
    (3, 0x67): ("AiSetTarget", 9, "combat notes"),
    (3, 0x68): ("SetAnimStates", ('min', 6), "0x812b70"),
    (3, 0x6C): ("BuyItemAns", 12, "0x921510"),
    (3, 0x6D): ("SetSpellData", 14, "case 0x8255ad"),
    (3, 0x75): ("AddPerceptionBubble", 41, "case 0x825987"),
    (3, 0x79): ("BuffRemove2", 14, "0x4b5320"),
    (3, 0x7A): ("SpawnMinion", 168, "case 0x824c1f: name at 0x28, skin at 0x68"),
    (3, 0x7C): ("ToggleFoW", 5, "case 0x826028, no field"),
    (3, 0x7D): ("ToolTipVars", tooltip, "case 0x826a2e"),
    (3, 0x82): ("SetInputLockingFlag", 10, "case 0x825fe9: flags at 5, bit at 9"),
    (3, 0x83): ("SetCooldown", 10, "0x91c450 -> 0x8eec60"),
    (3, 0x85): ("FXCreateGroup", fx_group, "case 0x824ae7 -> 0x98da10"),
    (3, 0x86): ("QueryStatusAns", 6, "case 0x82380f"),
    (3, 0x8F): ("WorldSendGameNumber", 46, "case 0x825cda: string at 0x2D"),
    (3, 0x9A): ("CreateTurret", 74, "relu (7d37285)"),
    (3, 0x9B): ("NpcDie", 17, "0x91b6a0"),
    (3, 0xA0): ("OnEntityEvent", ('min', 10), "event at 5, parameters at 6 (handed raw to the listeners; BaseParams: other net id)"),
    (3, 0x58): ("LevelUpSpell", 9, "0x90f850"),
    (3, 0x26): ("MuteVolumeCategory", 7, "case 0x826b40: category at 5, bit 0 of 6"),
    (3, 0xAB): ("EnterLocalVisibility", 15, "0x49a700 -> 0x811130"),
    (3, 0xAD): ("PlayAnimation", ('min', 19), "combat notes"),
    (3, 0xAF): ("PushCharacterFade", 15, "combat notes"),
    (3, 0xB2): ("CastSpellAns", ('min', 10 + 0x30 + 0x26), "0x8146c0, 0x97ceb0"),
    (3, 0xB4): ("BuffAdd2", 29, "0x4b57c0"),
    (3, 0xB7): ("EnterVisibility", enter_visibility, "0x49a600 -> 0x81b5f0"),
    (3, 0xBD): ("AiSetTargetHero", 9, "combat notes"),
    (3, 0xBE): ("GameClock", 9, "case 0x823672"),
    (3, 0xC1): ("OnReplication", replication, "case 0x823661 -> 0x971980"),
    (3, 0xC5): ("PopAllCharacterData", 5, "0x814a20"),
    (3, 0xCB): ("ShowHealthBar", 11, "0x815700"),
    (3, 0xCD): ("SpawnLevelProp", 179, "case 0x824d7a: prop name at 0x73"),
    (3, 0xCE): ("UpdateLevelProp", 89, "case 0x8251ca: net id at 0x4D, command at 0x55"),
    (3, 0xCF): ("CapturePointEvent", 12, "case 0x825088: command at 0xB"),
    (3, 0xD0): ("CapturePointValue", 16, "case 0x825614: command at 0xF"),
    (3, 0xD1): ("SetGameScore", 13, "case 0x825720"),
    (3, 0xD2): ("RespawnPointCommand", respawn_point, "case 0x825707 -> 0x89c440"),
    (3, 0xD4): ("UnitChangeTeam", 13, "case 0x825a07"),
    (3, 0xD6): ("IncrementPlayerScore", 16, "case 0x826f39"),
    (3, 0xD7): ("IncrementPlayerStat", 10, "case 0x826fc5"),
    (3, 0xDD): ("EnterTeamVisibility", 6, "0x499db0"),
    (3, 0xDE): ("LeaveTeamVisibility", 6, "0x499e00"),
    (3, 0xB6): ("WaypointList", waypoint_list, "0x81c000"),
    (4, 0xB6): ("WaypointList", waypoint_list, "0x81c000"),
    # Tutorial and mid-game packets (19/12, second pass: handlers read in the 150 exe, 132 case beside it).
    (3, 0x0E): ("tutorial 132 0x0F", 5, "case 0x82650a, no field (132 0x7fdc44)"),
    (3, 0x1F): ("SetAutocast", 7, "0x9106c0: slot at 5, crit slot at 6"),
    (3, 0x2A): ("DampenerState", 7, "0x940a50 (obj_BarracksDampener): u16 at 5"),
    (3, 0x35): ("tutorial text 132 0x3B", 133, "case 0x826549: char[128] at 5"),
    (3, 0x36): ("SpawnPet", 304, "case 0x8235a8 -> 0x91e6c0: pet at 1, owner at 5, flags at 0x10E"),
    (3, 0x4C): ("tutorial 132 0x53", 10, "case 0x826942: bytes 5, 6 and 9"),
    (3, 0x56): ("tutorial 132 0x5D", 9, "case 0x826440: u32 at 5"),
    (3, 0x70): ("SetCameraPosition", 17, "0x80f0a0 (132 0x77ea90): three floats at 5"),
    (3, 0x76): ("LockCamera", 6, "case 0x8260b2: u8 at 5"),
    (3, 0x77): ("PlayVOAudioEvent", 139, "case 0x8260d8: type at 0x86, net id at 0x87"),
    (3, 0x87): ("BuildingDie", 9, "0x939c20, 0x93fd20: killer at 5"),
    (3, 0x98): ("ToggleInputLockingFlag", 9, "case 0x825fcd: u32 at 5"),
    (3, 0x9D): ("tutorial text 132 0xA9", 133, "case 0x826620 -> 0x86a570: char[128] at 5"),
    (3, 0x9F): ("tutorial 132 0xAB", 5, "case 0x826595, no field"),
    (3, 0xA4): ("tutorial 132 0xB0", 5, "case 0x82663d, no field"),
    (3, 0xB0): ("tutorial text 132 0xBC", 133, "case 0x8264ad: char[128] at 5"),
    (3, 0xB1): ("tutorial 132 0xBD", 9, "case 0x82646b: u32 at 5"),
    # End of game, Dominion and long games (handlers read by the vision audit, wip/paquets-150-audit/vision-rapport.md).
    (3, 0x5C): ("FadeOutMainSfx", 9, "case 0x826ce6: float at 5"),
    (3, 0x71): ("SetNexusSkin", 10, "case 0x826b65: team u8 at 5, skin u32 at 6"),
    (3, 0x89): ("HandleQuestUpdate", 396, "case 0x8256b8: texts at 5, 0x85, 0x105, id at 0x188"),
    (3, 0x94): ("ChangeCharacterData", change_character_data, "ONR 0x4e0da0"),
    (3, 0xA6): ("SetGreyscaleEnabledWhenDead", 6, "0x80efa0: bit 0 of 5"),
    (3, 0xB9): ("DisableHUDForEndOfGame", 5, "case 0x826bcd, no field"),
    (3, 0xC2): ("EndOfGameEvent", 6, "case 0x824904: byte 5"),
    (3, 0xC3): ("EndGame", 6, "case 0x8246d0: bit 0 of 5"),
    (3, 0xC8): ("FadeMinions", 14, "case 0x826c6e: team at 5, floats at 6 and 0xA"),
    (3, 0xD5): ("UnitSetMinimapIcon", ('min', 10), "case 0x825a49: unit at 5, name at 9"),
    (3, 0xD9): ("MusicCueCommand", 10, "0x80f360 -> 0x8294a0: command at 5, id at 6"),
    # Packets only a person's client brings out (match --inject150 with humans150.inj, and --reconnect-seat).
    (3, 0x0A): ("Resume", 10, "case 0x8263fd: client at 5, bit 0 of 9"),
    (3, 0x0F): ("ReconnectAck", 9, "case 0x825dab: client id at 5"),
    (3, 0x3D): ("SwapItemAns", 7, "0x920190: source at 5, destination at 6"),
    (3, 0x41): ("PlayEmote", 6, "0x80f590: emote u8 at 5"),
    (3, 0x9E): ("Pause", 14, "case 0x82638b: client at 5, i32 at 9, bit 0 of 0xD"),
    (3, 0xA2): ("SurrenderStatus", 12, "case 0x8267dc: reason at 5, votes at 6 and 7, team at 8"),
    (3, 0xBF): ("SyncMissionStartTime", 9, "case 0x8237d9: float at 5"),
    (3, 0xC6): ("SurrenderVote", 21, "case 0x826721: float at 0x11"),
    (4, 0x92): ("PingLoadInfo", 29, "relu (c2ec941)"),
    (6, 0x67): ("TeamRosterUpdate", 401, "switch 0x8c2da1"),
}

# Read elsewhere: named here so that they are not reported as unknown, with who checks them.
ELSEWHERE = {
    (0, 0x00): "key check answer (16 bytes), analysis-150 notes",
    (0, 0x01): "registry packet of a reconnect (16 bytes, same record as 0x00)",
    (6, 0x65): "loading screen name (c2ec941)",
    (6, 0x66): "loading screen name (c2ec941)",
}


def check(rule, data):
    if callable(rule):
        return rule(data)
    if isinstance(rule, tuple):
        return None if len(data) >= rule[1] else f"{len(data)} bytes, the reader needs at least {rule[1]}"
    return None if len(data) == rule else f"{len(data)} bytes, the reader needs {rule}"


def main(paths):
    seen = defaultdict(lambda: [0, 10 ** 9, 0])
    errors = defaultdict(lambda: [0, None])
    unknown = defaultdict(int)
    dropped = defaultdict(int)
    for path in paths:
        with open(path) as lines:
            for line in lines:
                parts = line.split()
                if len(parts) != 6:
                    continue
                channel = int(parts[2])
                if parts[5] == '-':
                    dropped[(channel, parts[3])] += 1
                    continue
                data = bytes.fromhex(parts[5])
                if not data:
                    continue
                # Channel 5 is the chat envelope: it starts with a client id, not an opcode.
                key = (channel, data[0]) if channel != 5 else (5, 0)
                entry = seen[key]
                entry[0] += 1
                entry[1] = min(entry[1], len(data))
                entry[2] = max(entry[2], len(data))
                if key in READERS:
                    error = check(READERS[key][1], data)
                    if error:
                        errors[key][0] += 1
                        errors[key][1] = errors[key][1] or f"{error} (at {parts[0]} s: {parts[5][:48]})"
                elif key not in ELSEWHERE and channel != 5:
                    unknown[key] += 1
    for key in sorted(seen):
        count, low, high = seen[key]
        name = READERS[key][0] if key in READERS else ELSEWHERE.get(key, "chat" if key[0] == 5 else "?")
        state = "FAIL" if key in errors else "no proven reader" if key in unknown else "ok"
        print(f"ch{key[0]} 0x{key[1]:02X} {name}: {count} packets, {low}-{high} bytes, {state}")
    for key in sorted(dropped):
        print(f"ch{key[0]} 132 opcode 0x{key[1]}: {dropped[key]} packets not sent (150 has no such packet)")
    for key in sorted(errors):
        count, first = errors[key]
        print(f"FAIL ch{key[0]} 0x{key[1]:02X} {READERS[key][0]} [{READERS[key][2]}]: {count} packets, first: {first}")
    for key in sorted(unknown):
        print(f"NO PROVEN READER ch{key[0]} 0x{key[1]:02X}: {unknown[key]} packets")
    if EFFECT_NAMES is None:
        print("GAME_DATA_ROOT not set: effect name hashes not checked against the client's lists")
    return 1 if errors or unknown else 0


if __name__ == '__main__':
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    sys.exit(main(sys.argv[1:]))
