using System.Buffers.Binary;

namespace Amberline.Network.Protocol;

/// <summary>
/// Wire translation between the server's packet builders and parsers, which keep the 1.0.0.132 numbering and layouts, and the
/// 1.0.0.150 client. Every packet to a client passes <see cref="ToClient"/> (PlaintextPacket.ToWireBytes) and every packet from a
/// client passes <see cref="FromClient"/> right after its decryption, so the rest of the server, its tests and its diagnostics keep
/// reading 132 opcodes and offsets.
/// <para>
/// Evidence: 150/tools/protocol/PROTOCOL-150.md (static comparison of the two client executables). The opcode table is the
/// 132 -> 150 alignment of the shared packet enum: exact where the client registers an <c>OnNetworkRegister&lt;PKT_X_s&gt;</c>
/// for the name, from the world-event switch elsewhere.
/// </para>
/// </summary>
public static class Patch150Wire
{
    private const byte None = 0xFF;

    // 132 opcode -> 150 opcode (0xFF: no 150 packet). Channels 0 and 6 are outside the enum and are not translated.
    private static readonly byte[] To150 = BuildTable();
    private static readonly byte[] From150 = Invert(To150);

    public static byte? Opcode150(byte opcode132) => To150[opcode132] == None ? null : To150[opcode132];

    public static byte? Opcode132(byte opcode150) => From150[opcode150] == None ? null : From150[opcode150];

    private static byte[] BuildTable()
    {
        var table = new byte[256];
        Array.Fill(table, None);
        // Positional runs of the enum: (first 132 opcode, last 132 opcode, 150 opcode of the first).
        (int From, int To, int First)[] runs =
        [
            (0x00, 0x0B, 0x00), (0x0D, 0x13, 0x0C), (0x15, 0x15, 0x13), (0x17, 0x34, 0x14), (0x38, 0x3F, 0x32),
            (0x41, 0x42, 0x3A), (0x44, 0x4D, 0x3C), (0x4E, 0x84, 0x47), (0x87, 0x92, 0x7F), (0x94, 0x95, 0x8B),
            (0x97, 0x9A, 0x8D), (0x9C, 0x9C, 0x91), (0x9E, 0xB1, 0x92), (0xB3, 0xB5, 0xA6), (0xB6, 0xB6, 0xAB),
            (0xB8, 0xD1, 0xAC), (0xD3, 0xE9, 0xC6), (0xEF, 0xF3, 0xDD), (0xF5, 0xF5, 0xE2),
        ];
        foreach (var (from, to, first) in runs)
            for (var opcode = from; opcode <= to; opcode++)
                table[opcode] = (byte)(first + opcode - from);
        // The four slot packets became one ChangeSlotSpellData (0x17); the conversion picks its type.
        table[0x35] = table[0x36] = table[0x37] = 0x17;
        return table;
    }

    private static byte[] Invert(byte[] to150)
    {
        var table = new byte[256];
        Array.Fill(table, None);
        for (var opcode = 0; opcode < 256; opcode++)
            if (to150[opcode] != None && opcode is not (0x35 or 0x36 or 0x37))
                table[to150[opcode]] = (byte)opcode;
        return table;
    }

    // Channel 5 carries the bare chat envelope ([sender client id u32][type u32: 1 team][length u32][text, NUL]; 132 0x81760a, 150
    // 0x8c2d67), which has no opcode: its first byte is the low byte of the sender's client id and must not be renumbered.
    private static bool OutsideEnum(byte channel, ReadOnlySpan<byte> payload) =>
        channel == 0 || channel == ChatPackets.Channel ||
        channel == LeagueProtocolConstants.LoadingChannel && payload[0] is >= 0x64 and <= 0x67;

    /// <summary>Length of the 1.0.0.150 client's channel-0 key check.</summary>
    public const int KeyCheckLength150 = 32;

    /// <summary>
    /// The 24-byte 132 key check (action, padding and client id; player id; Blowfish block of the player id) from the 32-byte one
    /// the 1.0.0.150 client sends. Other lengths pass unchanged, so a 132-shaped key check (tests, headless tools) still works.
    /// <para>
    /// Evidence: 1.0.0.150 "League of Legends.exe" (SHA-256 0F830C64...3BA1F0), NetCore::EnetClient connect event at 0x7ae121. It
    /// fills a 0x20-byte block on its stack: byte 0 = 0 (action), bytes 4-7 = 0 (client id), bytes 8-15 = the player id
    /// ([client+0x98]), bytes 16-19 = [client+0xec] (set only by the connect call's last argument; meaning not recovered, not
    /// read here), bytes 20-27 = the player id encrypted in place with the session key's Blowfish ([client+0xe4], 0x987b00, 8
    /// bytes); bytes 1-3 and 28-31 are never written. It sends the 0x20 bytes reliably on channel 0 (0x7ad300, 0x7adae0). The
    /// 132 client sends 24 bytes with the Blowfish block at byte 16; a 150 client's key check was rejected as "invalid" and the
    /// client stopped after "Timeout while waiting for client ID" (the owner's game of 19/12/2026). The client's answer (registry
    /// entry, action byte, client id at 4, player id at 8) is read as in 132.
    /// </para>
    /// </summary>
    public static byte[] KeyCheckFromClient(ReadOnlySpan<byte> p)
    {
        if (p.Length != KeyCheckLength150) return p.ToArray();
        var output = new byte[24];
        p[..16].CopyTo(output);
        p[20..28].CopyTo(output.AsSpan(16));
        return output;
    }

    /// <summary>The 150 bytes of a packet built in the 132 layout; null when the 150 client has no such packet.</summary>
    public static byte[]? ToClient(byte channel, ReadOnlySpan<byte> p, Patch150Units? units = null)
    {
        units ??= Patch150Units.Shared;
        if (channel == LeagueProtocolConstants.LoadingChannel && p.Length > 0 && p[0] is >= 0x65 and <= 0x67)
            return LoadingToClient(p);
        if (p.Length == 0 || OutsideEnum(channel, p)) return p.ToArray();
        var opcode = p[0];
        if (opcode is 0x50 or 0x81 or 0x3C or 0x67 or 0xA6 && p.Length >= 9)
            units.Remember(BinaryPrimitives.ReadUInt32LittleEndian(p[5..]), opcode switch
            {
                0x50 => UnitKind.Hero,
                0xA6 => UnitKind.Turret,
                _ => UnitKind.Minion,
            });
        units.RememberCharacter(p);
        // ChangeSlotSpellData type 1 (the spell name): the 150 client throws a C++ exception for a name it has no spell record for
        // (0x90d810: 0x90c620 finds none, then _CxxThrowException), so such a name is not sent and the slot keeps its spell.
        if (opcode == 0x35 && units.ClientLacksSpell(p)) return null;
        if (opcode == 0x74 && SetSpellDataByName(p, units) is { } byName) return byName.Length == 0 ? null : byName;
        // SpawnLevelProp branch 0 (132 byte 0x34, 150 0x32) creates a LevelPropAI (150 case 0x824d7a -> 0x81b8b0), whose tables differ.
        if (opcode == 0xDA && p.Length > 0x34 && p[0x34] == 0)
            units.Remember(BinaryPrimitives.ReadUInt32LittleEndian(p[5..]), UnitKind.LevelProp);
        // ChainMissileSync (132 0x70 -> 150 0x69): Riot's 150 replays send it as [op][missile][count u32 @5][owner @9][count net ids @13],
        // 13 + 4 x count bytes (Sivir's Ricochet 37 bytes with 6, Master Yi's Alpha Strike 29 with 4), not padded to the 32 slots built here.
        if (opcode == SpellPackets.ChainMissileSyncOpcode && p.Length == 13 + 4 * SpellPackets.ChainMissileTargetSlots)
        {
            var targets = BinaryPrimitives.ReadInt32LittleEndian(p[5..]);
            if (targets is >= 0 and <= SpellPackets.ChainMissileTargetSlots)
            {
                var chain = p[..(13 + 4 * targets)].ToArray();
                chain[0] = 0x69;
                return chain;
            }
        }
        if (opcode == 0xCD) return Replication(p, units);
        if (opcode == 0xF4) return Targetable(p, units);
        // PopAllCharacterData: 132 sends it as the 5-byte 0x6B; 150 registers it on its own opcode 0xC5 (PKT_S2C_PopAllCharacterData_s,
        // handler 0x814a20, reads nothing past the header). As 0x64 (PopCharacterData, 0x814a60) the client read the stack id @5 past the packet.
        if (opcode == 0x6B && p.Length == 5)
        {
            var all = p.ToArray();
            all[0] = 0xC5;
            return all;
        }
        // NeutralCampEmpty (132 0xCC, 150 0xC0, 0x865590): Riot's 150 server named at 5 the champion that cleared the camp, a net id (any team's;
        // replays of October 2012), and the client looks that hero up (0x984960) to play its "camp cleared" voice. The server's packet carries the
        // recipient's client id there, which names no hero.
        if (opcode == 0xCC && p.Length == 14 && units.CampKiller is { } campKiller)
        {
            var empty = p.ToArray();
            BinaryPrimitives.WriteUInt32LittleEndian(empty.AsSpan(5), campKiller(BinaryPrimitives.ReadInt32LittleEndian(p[9..])));
            empty[0] = 0xC0;
            return empty;
        }
        // The monster camp packet has no 132 packet either: the server's number becomes the 150 opcode 0xE6 (SpawnPackets.CreateMonsterCamp).
        if (opcode == SpawnPackets.CreateMonsterCampOpcode && p.Length == 84)
        {
            var camp = p.ToArray();
            camp[0] = 0xE6;
            return camp;
        }
        // ChangeMissileTarget has no 132 packet: the server's own number becomes the 150 opcode 0xEB (SpellPackets.ChangeMissileTarget).
        if (opcode == SpellPackets.ChangeMissileTargetOpcode && p.Length == 21)
        {
            var retarget = p.ToArray();
            retarget[0] = 0xEB;
            return retarget;
        }
        // The end of a charged cast has no 132 packet: the server's number becomes the 150 CastSpellAns 0xB2 with isEndCharge (bit 0 @9) set.
        if (opcode == SpellPackets.EndChargeCastAnswerOpcode && p.Length > 9)
        {
            var end = Insert(p, 9, 1);
            end[0] = 0xB2;
            end[9] = 1;
            return end;
        }
        // SetShopEnabled has no 132 packet either: the server's number becomes the 150 opcode 0xED (ItemsPackets.SetShopEnabled).
        if (opcode == ItemsPackets.SetShopEnabledOpcode && p.Length == 6)
        {
            var shop = p.ToArray();
            shop[0] = 0xED;
            return shop;
        }
        var target = To150[opcode];
        if (target == None) return null;
        var output = opcode switch
        {
            0x58 => SynchVersion(p),
            0x99 => WorldSendGameNumber(p),
            0x50 => CreateHero(p, units),
            // CreateTurret: the 150 case (0x823eac) reads the net id at 5, the node at 9 and the name at 0xA only, but Riot's 150 server
            // still sent the 132's 79 bytes (targetable byte at 0x4A, IsTargetableToTeam at 0x4B; replays of October 2012): unchanged.
            0x3C => SpawnPet(p),
            0x81 => SpawnMinion(p),
            0x67 when p.Length == 323 => CreateNeutral(p, units),
            0xDA => SpawnLevelProp(p),
            0xDB when p.Length == LevelPropPackets.AnimationLength && p[0x55] == 0 => LevelPropAnimation(p),
            0xDF when p.Length == 11 && p[5] == 0 => RespawnPointCreate(p),
            0x7E when p.Length == 138 => PlayVoAudioEvent(p),
            0x1C => FloatingText(p),
            0x4B or 0xAC => EventPacket(p),
            0x24 => DeathRecap(p),
            0x7C => Cut(p, 41),
            0x26 => Cut(p, 33),
            // A building's (net id 0xFF......: inhibitors, nexus) visibility packets as Riot's 150 server sent them (LoLReplay replays of
            // October 2012): EnterVisibility the 7-byte header and an empty item list, 8 bytes; EnterLocalVisibility the header alone, 7.
            // The server's unit layout (look-at, character stack, movement, health) is not sent for them.
            0xC3 when IsBuilding(p) && Patch150Movement.EnterVisibility(p) is { Length: >= 7 } building
                && (BinaryPrimitives.ReadUInt16LittleEndian(building.AsSpan(5)) & 0x7FF) == 0 => Pad(Cut(building, 7), 8),
            0xB6 when IsBuilding(p) => Pad(Cut(p, 5), 7),
            0xC3 => EnterVisibility(Patch150Movement.EnterVisibility(p)),
            0x65 => Patch150Movement.Group(p, withSpeed: false),
            0x68 => Patch150Movement.Group(p, withSpeed: true),
            0xB6 => Insert(p, 5, 2),
            0x41 when p.Length >= 98 => MissileReplication(p, units),
            0x2D => Dampener(p),
            0x2B => Pad(p, p.Length + 1),
            0x22 => SetAutocast(p),
            // ChangeCharacterData (132 0xA0, 150 0x94): Riot's 150 server ends the packet at the character name's NUL (Udyr's stances 20 to
            // 22 bytes, EliseSpider 22, ZedShadow 20: 1 763 of 1 763 in the 1.0.0.151 replays); the server's 132 form pads the name to 64.
            0xA0 when p.Length > 11 && p[10..].IndexOf((byte)0) is >= 0 and var nameEnd => CharacterData(p, nameEnd),
            0x49 => Cut(p, 6),
            0x54 => Pad(p, 22),
            0x57 => ItemAnswer(p),
            0x73 => Patch150Shop.BuyItemAnswer(p),
            0x62 or 0xA7 => Pad(p, 17),
            0x69 when p.Length == 18 => ApplyDamage(p),
            0xBE => Insert(p, 9, 1),
            0xC0 => BuffAdd(p, units),
            0x80 => Pad(p, 14),
            // ShowHealthBar: 0x815700 reads bit 0 of the byte at 5 (show) and, only with bit 1 set, a bar type at 6 and a net id at 7. Riot's
            // 150 server sent 7 bytes (replays of October 2012); the server's 132 packet (show at 5, 0 or 1) never sets bit 1.
            0xD8 => Pad(p, 7),
            // IncrementPlayerScore: the 150 case (0x826f39) reads to the float at 0xC; Riot's 150 server sent 20 bytes, the last 4 zero.
            0xE3 => Pad(p, 20),
            0x2C => Pad(p, p.Length + 1),
            0x1A or 0x35 or 0x36 or 0x37 => SlotSpellData(p, opcode),
            0x47 => MapPingToClient(p),
            0xAE => SurrenderStatus(p),
            // PlayerExited (132 0xA1, 9 bytes; 150 0x95, 10 bytes): 150 case 0x825d30 also reads bit 0 of a byte at 9 and shows the quit
            // notice only when (quitter on the local team) != bit (132 case 0x7fd27b reads only @5 and shows it to everyone). 0 = allies.
            // The 150 case looks the quitter up by the hero's net id at 5 (0x9848e0 compares each hero's net id; "Attempting to show
            // disconnect for player with NetID=%d"). LoadingPackets.PlayerExited writes a client id there, which is not converted: the 150
            // client then finds no hero, logs that line and shows nothing. The server sends it to the spectator stream only
            // (DuelSession.Presence).
            0xA1 => Pad(p, 10),
            0x9E => PingLoadInfoToClient(p),
            0x8B => SetCooldown(p),
            0x8D => FxCreateGroup(p, units),
            0x0D or 0x1D when p.Length >= 15 => AttackSlot(p),
            _ => p.ToArray(),
        };
        if (output is null) return null;
        output[0] = target;
        return output;
    }

    /// <summary>
    /// The 132 layout of a decrypted 150 client packet (channel 0 becomes the 132 key check, see <see cref="KeyCheckFromClient"/>;
    /// the loading channel's 0x64-0x67 pass unchanged).
    /// </summary>
    public static byte[] FromClient(byte channel, ReadOnlySpan<byte> p)
    {
        if (channel == 0) return KeyCheckFromClient(p);
        if (p.Length > 0 && Patch150ClientPackets.FromClient(channel, p) is { } converted) return converted;
        if (p.Length == 0 || OutsideEnum(channel, p)) return p.ToArray();
        // The charged-cast update has no 132 packet: it gets the server's own number (ChargePackets).
        if (p[0] == ChargePackets.ClientOpcode150)
        {
            var charge = p.ToArray();
            charge[0] = ChargePackets.ClientOpcode;
            return charge;
        }
        var source = From150[p[0]];
        if (source == None) return p.ToArray();
        var output = source switch
        {
            0xA3 when p.Length >= 26 => CastRequest(p),
            0x5B when p.Length >= 18 => MapPingFromClient(p),
            0x4D when p.Length >= 6 => Pad(p, 9),
            0x56 when p.Length > 5 => Cut(p, 5),
            0x19 when p.Length >= 29 => PingLoadInfoFromClient(p),
            0x54 when p.Length > 17 => Cut(p, 17),
            _ => p.ToArray(),
        };
        output[0] = source;
        return output;
    }

    // CHAR_SetCooldown (132 0x8B, 150 0x83; 150 handler 0x91c450 -> 0x8eec60): the 150 client reads byte 5 as bits 0-5 the slot, bit 6
    // the summoner spellbook (the book the unit's vtable +0x270 returns, as in ChangeSlotSpellData) and bit 7 "play the ready VO"
    // (0x90d7b0); the cooldown float stays at 6 (10 bytes). The server puts the summoner flag in bit 7, so a summoner cooldown landed on
    // the champion book's slot 0/1 with the VO flag.
    // A slot above 63 has no place in the 150 byte: the packet is dropped, not sent to another slot.
    // Bit 7 (Riot's 150/151 replays, 1 767 of them): only on the champion book's slot 3, and only when a script sets that cooldown
    // to a computed time (BBSetSlotSpellCooldownTime and its Ver2, whatever their BroadcastEvent; ProtocolSpellEffectSink.SendScriptCooldown): Ezreal's and Ryze's cooldown cuts, Skarner, Zilean's
    // Rewind, the end of Irelia's, Twisted Fate's, Wukong's, Talon's, Riven's, Ahri's, Katarina's, Jarvan's ultimates. The engine's own
    // R cooldowns (cast, form swap, ammo: Nidalee, Elise, Jayce, Teemo...) leave it clear. It comes as the server's 11th byte.
    private static byte[]? SetCooldown(ReadOnlySpan<byte> p)
    {
        if (p.Length < 10 || (p[5] & 0x40) != 0) return null;
        var output = p[..10].ToArray();
        output[5] = (byte)((p[5] & 0x3F) | ((p[5] & 0x80) != 0 ? 0x40 : 0) | (p.Length > 10 && p[10] != 0 ? 0x80 : 0));
        return output;
    }

    // SetSpellData (132 0x74, 150 0x6D, 14 bytes: [netid][netid @5][spell hash @9][slot @13]; case 0x8255ad -> 0x8eedb0). The 150 client
    // turns the hash back into a name through its spell map (0x90bea0), which holds Data/Spells/ini.filelist only
    // (GameDataPaths.ClientNames150): a spell kept in a character's folder (Ahri, Elise, Kha'Zix, Nidalee) is not there, the client logs
    // "PKT_S2C_SetSpellData cannot unhash spell name!" and the slot keeps its spell. Such a spell goes out by name instead, as
    // ChangeSlotSpellData type 1 (0x81aea0 -> 0x8eef60): same spell book (the unit's +0x1248 for a slot without the summoner bit), same slot
    // record (the book's vtable +0xC), same setter 0x90d810. The difference, read in the two callers: SetSpellData skips a slot that already
    // holds that name and passes 1 where type 1 passes the slot record's +8. Null: not such a spell, the packet goes out as it is. Empty: a
    // slot above 63 (no place in the type 1 slot byte), not sent.
    private static byte[]? SetSpellDataByName(ReadOnlySpan<byte> p, Patch150Units units)
    {
        if (p.Length < 14 || units.CharacterFolderSpell?.Invoke(BinaryPrimitives.ReadUInt32LittleEndian(p[9..])) is not { } name ||
            units.ClientHasSpell?.Invoke(name) == false) return null;
        if (p[13] > 0x3F) return [];
        var output = new byte[7 + name.Length + 1];
        output[0] = 0x17;
        p.Slice(1, 4).CopyTo(output.AsSpan(1));
        output[5] = p[13];
        output[6] = 1;
        System.Text.Encoding.ASCII.GetBytes(name).CopyTo(output.AsSpan(7));
        return output;
    }

    // BuffAdd2 (132 0xC0, 25 bytes; 150 0xB4, 29 bytes: the package key u32 inserted at 13; 0x4b57c0). The client loads the buff's script
    // from that package (0x949d50, then 0x90b6a0): 0 is the shared package, which does not list a character's Spells folder, so a buff kept
    // there (Ahri, Elise, Kha'Zix, Nidalee) was not made ("script" assert, BuffManager_Client.cpp line 128). Patch150Units.BuffPackage picks
    // the key. BuffRemove2 carries none: its handler (0x4b5320) looks the script up in the holder's own package and removes the slot
    // (0x9056e0) whether that finds it or not.
    private static byte[] BuffAdd(ReadOnlySpan<byte> p, Patch150Units units)
    {
        var output = Insert(p, 13, 4);
        if (p.Length >= 13)
            BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(13), units.BuffPackage(BinaryPrimitives.ReadUInt32LittleEndian(p[9..]),
                BinaryPrimitives.ReadUInt32LittleEndian(p[1..]), p[5]));
        return output;
    }

    /// <summary>
    /// The key of a character's resource package in the 1.0.0.150 client: the hash of "[Character]", the character's name and its
    /// skin number as two digits, lower case, <c>hash = hash * 0x1003F + character</c> (the CharacterPackage's fill routine 0x769ff0
    /// ends with it, 0x76a7a0: 0x7f4030 over "[Character]", 0x7f3ff0 over the name and over the "%02d" skin number; both run each
    /// byte through tolower). The package manager keeps its packages by this key (0x53f15e).
    /// </summary>
    public static uint CharacterPackageHash(string character, int skin) => PackageHash($"[Character]{character}{skin:00}");

    /// <summary>The 150 client's key of a resource package by its name (0x76a7a0), e.g. "[Item]3003", "[Shared]", "[Mastery]414".</summary>
    public static uint PackageHash(string name)
    {
        uint hash = 0;
        foreach (var letter in name)
            hash = unchecked(hash * 0x1003Fu + char.ToLowerInvariant(letter));
        return hash;
    }

    // FXCreateGroup (132 0x8D, 150 0x85; world switch case 0x824ae7 -> 0x98da10). 150 reads [op][netid][group count u8 @5], then per group
    // a 19-byte header (0x98da10 copies 0x13 bytes; read by 0x98d6a0): package hash u32 @0, effect name hash @4, flags u16 @8, target bone
    // hash @0xA, bone hash @0xE, FX count u8 @0x12; then per FX 56 bytes (0x98d930 copies 0x38): target @0, assigned net id @4, bind @8
    // (0x9a0360 attaches the effect to it at the bone), a fourth net id @0xC (attached without a bone when not 0 and not the bind,
    // 0x9a08f4), position @0x10, target position @0x18, owner position @0x20 ({short x, f32 y, short z}), orientation @0x28, time f32 @0x34.
    // The server's 132 layout has no package hash (15-byte header) and no fourth id (52-byte FX). Without this conversion the 150 client
    // took the effect hash for the package and the target id's top byte (0x40) for the FX count, and read 64 effects past the packet.
    //
    // The package hash picks the resource package the particle's file name is looked up in (0x98d842: the manager's map at +0x30, an
    // unknown key gives the shared package at +0x50). The shared package lists Data/Particles (0x76ae30); a character's package lists its
    // Data/Characters/<name>/Skins/Base and Skins/Skin<NN> Particles folders (0x769ff0) and falls back to the shared one (0x53f12a). So an
    // effect whose file is in a character's folder (Ahri, Elise and her spiders, Kha'Zix, Nidalee in release 0.0.0.133) needs that
    // character's key; every other effect is found with any key. Riot's replays of 1.0.0.150 never send 0: the key is the package of
    // what created the effect ([Character]<caster><skin>, [Item]<id>, [Shared] for summoner spells, [Mastery]<id>), which the server
    // notes per effect (ProtocolSpellEffectSink.PackageOf). Patch150Units.FxPackage picks the key.
    //
    // The effect name hash is not the 132 one either: the 150 client's map is keyed by the hash of the listed name with its ".troy"
    // (0x4b6e90), the 132 one by the name cut at the dot (0x4eb6e0). Every effect sent with the 132 hash was unknown to the 150 client
    // ("EffectHashMap::HashToName - Match not found", then nothing drawn). Patch150Units.FxNameHash gives the 150 hash; the package
    // key is still looked up by the 132 hash, which is the one the server's tables hold.
    private static byte[]? FxCreateGroup(ReadOnlySpan<byte> p, Patch150Units units)
    {
        const int group132 = 15, fx132 = 52, group150 = 19, fx150 = 56;
        if (p.Length < 6) return null;
        int groups = p[5], at = 6, effects = 0;
        for (var g = 0; g < groups; g++)
        {
            if (at + group132 > p.Length) return null;
            var count = p[at + group132 - 1];
            at += group132 + count * fx132;
            effects += count;
        }
        if (at != p.Length) return null;
        var output = new byte[6 + groups * group150 + effects * fx150];
        p[..6].CopyTo(output);
        int from = 6, to = 6;
        for (var g = 0; g < groups; g++)
        {
            var name132 = BinaryPrimitives.ReadUInt32LittleEndian(p[from..]);
            var count0 = p[from + group132 - 1];
            var assigned = count0 > 0 ? BinaryPrimitives.ReadUInt32LittleEndian(p[(from + group132 + 4)..]) : 0;
            BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(to), units.FxPackage(name132, assigned));
            p.Slice(from, group132).CopyTo(output.AsSpan(to + 4));
            BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(to + 4), units.FxNameHash?.Invoke(name132) ?? name132);
            var count = p[from + group132 - 1];
            from += group132;
            to += group150;
            for (var i = 0; i < count; i++)
            {
                p.Slice(from, 12).CopyTo(output.AsSpan(to));
                if (units.FxFourthOfEffect?.Invoke(BinaryPrimitives.ReadUInt32LittleEndian(p[(from + 4)..])) is { } fourth and not 0)
                    BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(to + 12), fourth);
                p.Slice(from + 12, fx132 - 12).CopyTo(output.AsSpan(to + 16));
                // The server's create carries 0.01 s spent (FxPackets.CreateGroup's default); Riot's 150 replays send 0 on 10 826 of the
                // 11 069 first creates (the rest are effects already running when the spectator stream joined).
                if (BinaryPrimitives.ReadSingleLittleEndian(output.AsSpan(to + 0x34)) == 0.01f)
                    BinaryPrimitives.WriteSingleLittleEndian(output.AsSpan(to + 0x34), 0f);
                from += fx132;
                to += fx150;
            }
        }
        return output;
    }

    // ApplyDamage (132 0x69, 150 0x62, handler 0x925900: result = byte 5 & 7, damage type = (byte 5 >> 4) & 3, target @6, source @0xA,
    // damage @0xE; it reads neither the header's net id nor bits 3 and 7 of byte 5). Riot's 150 server put the target in the header and
    // never set bit 7 (replays 1.0.0.150/151: 3 228 of 3 228 packets of one 150 game for the header, no bit 7 in 446 000 packets). The
    // server's packet carries the source in the header and the 132's bit 7. Riot's bit 3 on the damage of basic attacks (0x0C, 0x0B
    // critical) is set by CombatService.BasicAttackBit, which knows the hit's source kind.
    private static byte[] ApplyDamage(ReadOnlySpan<byte> p)
    {
        var output = p.ToArray();
        p.Slice(6, 4).CopyTo(output.AsSpan(1));
        output[5] &= 0x7F;
        return output;
    }

    private static bool IsBuilding(ReadOnlySpan<byte> p) => p.Length >= 5 && p[4] == 0xFF;

    private static byte[] Pad(ReadOnlySpan<byte> p, int length)
    {
        var output = new byte[Math.Max(length, p.Length)];
        p.CopyTo(output);
        return output;
    }

    /// <summary>
    /// ChangeCharacterData. The byte at 9 is useSpells in 132 and a set of flags in 150 (0x814c7c reads bit 0 and bit 1 apart). Bit 1 goes to the unit's
    /// skin change with the model's name (0x923c60, 0x923ab0); no 150 file names it. Riot's server sets it for the models of Lulu's Whimsy (80 of 80)
    /// and of Pulsefire Ezreal's upgrades (25 of 25), and for none of Udyr, Orianna, Rammus, Shyvana, Swain, Kog'Maw, Anivia, Cassiopeia (0),
    /// Nidalee, Elise and Heimerdinger's turrets (1). Cupcake Lulu has no replay: her model is read as the other two of the same spell.
    /// </summary>
    private static byte[] CharacterData(ReadOnlySpan<byte> p, int nameEnd)
    {
        var packet = Cut(p, 11 + nameEnd);
        if (System.Text.Encoding.ASCII.GetString(p.Slice(10, nameEnd)).ToLowerInvariant() is "lulusquill" or "lulukitty" or "lulucupcake" or
            "ezreal_cyber_1" or "ezreal_cyber_2" or "ezreal_cyber_3")
            packet[9] |= 2;
        return packet;
    }

    private static byte[] Cut(ReadOnlySpan<byte> p, int length) => p[..Math.Min(length, p.Length)].ToArray();

    // CreateHero (132 0x50, 191 bytes; 150 0x49, 200 bytes): 150 adds deathDurationRemaining f32 @0xBF, timeSinceDeath f32 @0xC3 and a
    // bitfield @0xC7 whose bits 0-2 are the death state (names: RiotZed 4.17 types.hpp). The 150 handler (world switch case 0x823842,
    // 0x823a57): 2 calls the hero's ForceDeath (0x80f760: DoForceDead 0x916790 sets the dead byte +0x12, the time of death +0x18C = now -
    // timeSinceDeath, the respawn countdown +0x2E9C = deathDurationRemaining, then the Death animation); 1 sets the zombie byte +0x13; 0
    // reads neither float. The reconnect burst's NpcDie that follows (MatchRuntimeNetwork) then changes nothing: the 150 hero die handler
    // (0x91b6a0 -> 0x91af20) returns at once on a hero whose +0x12 is set. The state comes from the world (Patch150Units.HeroDeath).
    private static byte[] CreateHero(ReadOnlySpan<byte> p, Patch150Units units)
    {
        var output = Pad(p, p.Length + 9);
        if (p.Length != 0xBF || units.HeroDeath is not { } deathOf) return output;
        if (deathOf(BinaryPrimitives.ReadUInt32LittleEndian(p[5..])) is not { } death) return output;
        output[0xC7] = (byte)(death.State & 7);
        if (death.State == 2)
        {
            BinaryPrimitives.WriteSingleLittleEndian(output.AsSpan(0xBF), Finite(death.Remaining));
            BinaryPrimitives.WriteSingleLittleEndian(output.AsSpan(0xC3), Finite(death.Age));
        }
        return output;
    }

    private static float Finite(float value) => float.IsFinite(value) && value > 0f ? value : 0f;

    // MissileReplication (132 0x41, 150 0x3A). 132: speed f32 @0x59, lifePercentage f32 @0x5D, bounced u8 @0x61, cast info @0x62. The
    // 132 shared handler (0x862c50) stores @0x5D in the field after the start point (+0x300) and never reads @0x59; only
    // obj_SpellLineMissile's override (0x864750, its second vtable) stores @0x59 as the line's current speed (+0x38C) first.
    // 150: timeFromCreation f32 @0x59 (new), speed @0x5D, lifePercentage @0x61, bitfield @0x65 (bit 0 bounced), cast info @0x66.
    // The shared handler (0x8fd2c0, the line missile's slot jumps to it) stores @0x5D at +0x314 for every missile and @0x61 in the
    // field after the start point (+0x30C). @0x59: the world switch (0x825878) creates the missile at the packet's position only when it
    // is not 0, and the handler moves an existing missile there and runs its placement (vfunc +0xA0) only when it is above 0; the age
    // also advances the missile's effect clock (0x850880) and comes off its lifetime (+0x378, 0x902e39). RiotZed 4.17 names the same
    // three fields (layouts.hpp: timeFromCreation 89, speed 93, lifePercentage 97). The age is the delivery's (ReplicationDelivery.MissileAge),
    // by the missile net ID of the cast info (@0x62 + 19).
    private static byte[] MissileReplication(ReadOnlySpan<byte> p, Patch150Units units)
    {
        var output = Insert(p, 0x59, 4);
        var missileNetId = p.Length >= 0x62 + 23 ? BinaryPrimitives.ReadUInt32LittleEndian(p[(0x62 + 19)..]) : 0u;
        var age = missileNetId != 0 && units.MissileAge is { } ageOf ? ageOf(missileNetId) : 0f;
        BinaryPrimitives.WriteSingleLittleEndian(output.AsSpan(0x59), float.IsFinite(age) && age > 0f ? age : 0f);
        // Riot's 150 replays name the missile in the packet's net id (716 of 721 packets; the server names the caster). The world switch
        // case (0x82581e) reads the packet from @5 on. Not changed: the cast info's spell net id (@0x6C), which Riot's server allocated
        // as the missile's id + 1 on every cast; what the client does with it (cast struct +0x290) is not read yet.
        if (missileNetId != 0) BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(1), missileNetId);
        return output;
    }

    /// <summary>
    /// 132 EnterVisibility (0xC3) to 150 0xB7. The 150 handler (0x49a600) reads a u16 at 5 whose bits 0-10 give the length of a nested
    /// packet block, so an empty block (0) goes in after the net id. The body is read by the unit's NetVisibilityDataI entry 7
    /// (obj_AI_Hero 0x918220, obj_AI_Minion 0x80eef0, obj_AI_Base 0x81b680, all through 0x81b5f0): item count u8 with 7-byte items
    /// (0x921380), look-at u8 followed by three floats when not 0, then a u32 count of character stack entries
    /// ({u32 length, skin name, u8 flags, u32}, 0x923d00 / 0x923970 / 0x90ea40) that 132 does not have, then the movement data
    /// (0x8541b0, hero and minion only). The server keeps no stack overrides, so the count is 0. Without it the client read the
    /// movement type 3 as the count and the next bytes as a string length of about 250 MB.
    /// </summary>
    private static byte[] EnterVisibility(ReadOnlySpan<byte> p)
    {
        const int body = 5;
        if (p.Length < body + 2) return Insert(p, 5, 2);
        var lookAt = body + 1 + p[body] * 7;
        if (lookAt >= p.Length) return Insert(p, 5, 2);
        var stack = lookAt + 1 + (p[lookAt] != 0 ? 12 : 0);
        if (stack > p.Length) return Insert(p, 5, 2);
        var output = new byte[p.Length + 2 + 4];
        p[..body].CopyTo(output);
        p[body..stack].CopyTo(output.AsSpan(body + 2));
        p[stack..].CopyTo(output.AsSpan(stack + 2 + 4));
        return output;
    }

    // RespawnPointCommand (132 0xDF, 150 0xD2), command 0. Both clients read three floats at 0xF after the index at 6 and the u32 at 7
    // (132 0x7c51d4: lea esi, [ebx+0xf] then 0x8d5af0; 150 0x89c4ab then 0x967b10, which stores them at the start of the point's
    // record), so the packet is 27 bytes; RiotZed 4.17 names the field pos (PKT_S2C_HandleRespawnPointUpdate_s, 27 bytes). The server's
    // builder (DominionPackets.CreateRespawnPoint, shared with the 132 server) stops at 11 bytes and the client reads past the packet.
    // Reconstruction: no source gives the position the retail server sent, so it is sent as zero; the 16 bytes are there so that the
    // client reads the packet and nothing else.
    private static byte[] RespawnPointCreate(ReadOnlySpan<byte> p) => Pad(p, 27);

    // PlayVOAudioEvent (132 0x7E, 150 0x77; the Basic Tutorial's voice lines). 132 (case 0x7fd93d): folder char[64] at 5, event char[64]
    // at 0x45, callback type u8 at 0x85 (0x7fd9e7), the event's net id u32 at 0x86 (0x7fda09), 138 bytes. 150 (case 0x8260d8): a new
    // byte at 0x86, the audio event type (0 plays the folder's event as 132 did, 0x8261f9; 1 is a new kind played on the unit named at
    // 0x87, 0x826121; any other value is the hard assert "Unsupported audio event type sent from server"), and the net id at 0x87
    // (0x8262a6), 139 bytes; RiotZed 4.17 has the same layout (PKT_S2C_PlayVOAudioEvent_s: audioEventType at 134, audioEventNetworkID at
    // 135). Sent as 132 bytes the low byte of the event's id was read as the type. The type sent is 0, the 132 behaviour.
    private static byte[] PlayVoAudioEvent(ReadOnlySpan<byte> p) => Insert(p, 0x86, 1);

    private static byte[] Insert(ReadOnlySpan<byte> p, int offset, int count)
    {
        if (offset > p.Length) return Pad(p, p.Length + count);
        var output = new byte[p.Length + count];
        p[..offset].CopyTo(output);
        p[offset..].CopyTo(output.AsSpan(offset + count));
        return output;
    }

    // 132 4417 bytes -> 150 4492: each 159-byte PlayerLiteInfo gains an int at 0x97 and two bytes at its end (165 bytes), the
    // stats endpoint's last byte becomes four.
    // The two bytes are the loading screen's Honor crest (reader 0x883dcf): 0xA3 is drawn for the player's own team and for spectators,
    // and when it is 0 the client draws 0xA4 instead; for the other team it draws 0xA4. The ids are Badge0_ID to Badge3_ID of
    // DATA/LoadingScreen/DefaultSettings.inibin: 1 leader, 2 mentor, 4 teammate, 8 honorable opponent, the values of
    // GameParticipant.badges. Riot's 1.0.0.150 replays carry 0, 8 (honorable opponent) and once 4, 8 there, never 8 at 0xA3.
    // Several crests of the first three: the first one, champion select's order.
    private static byte[] SynchVersion(ReadOnlySpan<byte> p)
    {
        var badges = p.Length == LoadingPackets.SynchVersionLength + LoadingPackets.SynchVersionBadgesLength
            ? p[LoadingPackets.SynchVersionLength..] : default;
        if (badges.IsEmpty && p.Length != LoadingPackets.SynchVersionLength) return p.ToArray();
        var output = new byte[4492];
        p[..0x0A].CopyTo(output);
        for (var index = 0; index < 12; index++)
        {
            var from = p.Slice(0x0A + index * 159, 159);
            var to = output.AsSpan(0x0A + index * 165, 165);
            from[..0x97].CopyTo(to);
            from[0x97..].CopyTo(to[0x9B..]);
            if (badges.IsEmpty) continue;
            var ally = badges[index] & 0b0111;
            to[0xA3] = (byte)(ally & -ally);
            to[0xA4] = (byte)(badges[index] & 0b1000);
        }
        p[0x77E..0x1140].CopyTo(output.AsSpan(0x7C6));
        output[0x1188] = p[0x1140];
        return output;
    }

    // 132 171 bytes -> 150 168: the team u32, flags byte and IsTargetableToTeam become one u16 (bits 0-8 team, 9 ignore collision,
    // 10 ward, 12 behaviour-tree creation); targetability is replicated in 150.
    // Riot's 1.0.0.150/151 traffic (150/replays: 1 860 spawns of 22 characters, wards, traps, pets, cubes, alone or inside EnterVisibility):
    // the packet's sender id is the unit's own net id (132: 0), bit 13 of the u16 is always set, and the u32 at 0x20 is always 0x02000000
    // (TargetableToAll, the cubes and traps included); the rest is the 132 layout.
    private static byte[]? SpawnMinion(ReadOnlySpan<byte> p)
    {
        if (p.Length != 171) return p.ToArray();
        var output = new byte[168];
        p[..0x1E].CopyTo(output);
        p.Slice(5, 4).CopyTo(output.AsSpan(1));
        var team = BinaryPrimitives.ReadUInt32LittleEndian(p[0x1E..]) & 0x1FF;
        var flags = p[0x22];
        var bits = team | ((flags & 1u) << 9) | (((flags >> 1) & 1u) << 10) | (((flags >> 2) & 1u) << 12) | (1u << 13);
        BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(0x1E), (ushort)bits);
        BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(0x20), CombatPackets.SFlagTargetableToAll);
        p.Slice(0x27, 4).CopyTo(output.AsSpan(0x24));
        p.Slice(0x2B, 128).CopyTo(output.AsSpan(0x28));
        return output;
    }

    // 132 [netid][seconds u16][alive u8] -> 150 [netid][seconds:15 | alive:1].
    private static byte[] Dampener(ReadOnlySpan<byte> p)
    {
        if (p.Length < 8) return p.ToArray();
        var output = p[..7].ToArray();
        var seconds = BinaryPrimitives.ReadUInt16LittleEndian(p[5..]) & 0x7FFF;
        BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(5), (ushort)(seconds | ((p[7] & 1) << 15)));
        return output;
    }

    // Event ids (EventDetailsList, 20 bytes per id; 132 table 0xadf7b0, 150 table 0xbbc4f8, the dispatcher 0x97cc40 indexes it).
    // 150 put OnDelete in front (OnDie is 1), added OnItemCallout after OnItemPurchased and OnCapturePointFiveCap before
    // OnVictoryPointThreshold1, and dropped OnSurrenderCountDown (132 id 79). The id of the same name, by the two initializers'
    // name tables; -1 for the dropped one. The params kinds follow the names (Die 132 0 -> 150 1, Damage 13/14 -> 14/15).
    // 150 cartes (Forêt Torturée): the 150 list's tail after OnVictoryPointThreshold4 (112 OnReplayFastForwardStart to 123
    // OnCaptureAltar_Spectator, initializer 0xa05824 to 0xa05dba) has no 132 name; the server numbers it on from 110 (CombatPackets.KillSpiderBoss).
    private static readonly sbyte[] EventIds =
    [
        1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16,
        17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32,
        33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47, 48,
        49, 50, 51, 52, 53, 54, 55, 56, 57, 58, 59, 60, 61, 62, 63, 64,
        65, 66, 67, 68, 69, 70, 71, 72, 73, 74, 75, 76, 78, 79, 80, -1,
        81, 82, 83, 84, 85, 86, 87, 88, 89, 90, 91, 92, 93, 94, 95, 96,
        97, 98, 99, 100, 101, 102, 103, 104, 105, 106, 108, 109, 110, 111,
        112, 113, 114, 115, 116, 117, 118, 119, 120, 121, 122, 123,
    ];

    private static int EventId150(byte id132) => id132 < EventIds.Length ? EventIds[id132] : -1;

    // OnEventWorld (132 0x4B, 150 0x43; 132 case 0x7fafc1, 150 case 0x823637) and OnEvent (132 0xAC, 150 0xA0; handler 132 0x8e8480,
    // 150 0x97ccf0): event id at 5 in both, the rest at the same offsets (BaseParams serializes 9 bytes in both, ParamsDie 0x41).
    private static byte[]? EventPacket(ReadOnlySpan<byte> p)
    {
        if (p.Length < 6) return p.ToArray();
        var id = EventId150(p[5]);
        if (id < 0) return null;
        var output = p.ToArray();
        output[5] = (byte)id;
        return output;
    }

    // NPC_Die_EventHistory, the death recap (132 0x24, 150 0x21; handler 132 0x7889a0, 150 0x819e00). 150 reads the killer source type
    // as a byte at 0xD (132: 4 bits of a u32), so the event data starts at 0xE (132: 0x11): [u32 bytes][u32 count][records]. A record
    // is [f32 time][u16 count][event id][source u32][params] (walker 0x9a0a70). ParamsDamage shrank from 36 to 31 bytes (serializer
    // 132 0x45a9c0 0x29, 150 0x4569c0 0x24): other u32 0, physical 4, magical 8, true 0xC as before, then the event source as a byte at
    // 0x10 (132 u32), the script hash at 0x11, the parent script hash at 0x15, the parent caster at 0x19 and the bitfield as a u16 at
    // 0x1D (132 u32 at 0x20; same bits: parent source 0-3, team 4-7, source type 8-11, spell level 12-14). The 150 TryCombineAmount
    // (0x456da0) reads these offsets. Riot's recaps (118 in the 1.0.0.150 replays) also hold buff rows (event 42, 30 bytes: no amount) and heal
    // rows (event 41, 34 bytes: one float, the health given back), with the same twenty bytes of origin after the amounts.
    private static byte[]? DeathRecap(ReadOnlySpan<byte> p)
    {
        const int header132 = 0x19, header150 = 0x16;
        if (p.Length < header132) return p.ToArray();
        var count = BinaryPrimitives.ReadInt32LittleEndian(p[0x15..]);
        if (count < 0) return null;
        var output = new byte[header150 + Math.Min(count, p.Length) * 0x2A];
        p[..0xE].CopyTo(output);
        int at = header132, to = header150;
        for (var i = 0; i < count; i++)
        {
            if (p.Length < at + 7) return null;
            var amounts = p[at + 6] switch { 13 or 14 => 12, CombatPackets.RecapHealEvent => 4, CombatPackets.RecapBuffEvent => 0, _ => -1 };
            if (amounts < 0 || p.Length < at + 0x23 + amounts) return null;
            var from = p.Slice(at, 0x23 + amounts);
            var row = output.AsSpan(to, 0x1E + amounts);
            from[..6].CopyTo(row);
            row[6] = (byte)EventId150(from[6]);
            // Source, other and the amounts; then the event source as a byte, the two hashes, the parent's caster and the bits.
            from.Slice(7, 8 + amounts).CopyTo(row[7..]);
            var tail = 0x0F + amounts;
            row[tail] = from[tail];
            from.Slice(tail + 4, 12).CopyTo(row[(tail + 1)..]);
            BinaryPrimitives.WriteUInt16LittleEndian(row[(tail + 13)..], (ushort)BinaryPrimitives.ReadUInt32LittleEndian(from[(tail + 16)..]));
            at += from.Length;
            to += row.Length;
        }
        if (at != p.Length) return null;
        BinaryPrimitives.WriteInt32LittleEndian(output.AsSpan(0xE), to - header150);
        BinaryPrimitives.WriteInt32LittleEndian(output.AsSpan(0x12), count);
        return output[..to];
    }

    // DisplayFloatingText (132 0x1C, 150 0x19): same offsets (target 5, type 9, i32 0xA, text 0xE; 132 case 0x7fc920, 150 case 0x825430),
    // but the type enum was reordered. Both clients load one config per type from a table of 25 names (132 0xad9518, read at 0x8503a8;
    // 150 0xbba1c0, read at 0x83ea12; the 150 names are the FLOATTEXT_ sections of GamePermanent.cfg). A 132 type is sent as the 150
    // type of the same name; a 132 type whose name 150 no longer has is not sent.
    private static readonly sbyte[] FloatingTextTypes =
    [
        -1, // 0 Damage
        2,  // 1 Heal
        3,  // 2 ManaHeal
        4,  // 3 ManaDamage
        5,  // 4 Dodge
        6,  // 5 Critical
        -1, // 6 GoldKill
        -1, // 7 GoldOther
        -1, // 8 HealthLoss
        1,  // 9 Special
        7,  // 10 Experience
        8,  // 11 Gold
        9,  // 12 Level
        0,  // 13 Invulnerable
        -1, // 14 SpellImmune
        -1, // 15 PhysicalImmune
        10, // 16 Disable
        -1, // 17 SpellDamage
        -1, // 18 Damage2
        -1, // 19 Heal2
        -1, // 20 Critical2
        -1, // 21 Experience2
        11, // 22 QuestReceived
        12, // 23 QuestComplete
        13, // 24 Score
    ];

    private static byte[]? FloatingText(ReadOnlySpan<byte> p)
    {
        if (p.Length < 10) return p.ToArray();
        var type = p[9] < FloatingTextTypes.Length ? FloatingTextTypes[p[9]] : -1;
        if (type < 0) return null;
        var output = p.ToArray();
        output[9] = (byte)type;
        return output;
    }

    // SpawnLevelProp (132 0xDA, 150 0xCD, case 0x824d7a; 132 case 0x7fc372): the team became a u16 at 0x2E (both mask it with 0x1FF),
    // so every later field moves back by 2: the create byte 0x33 -> 0x31, the branch 0x34 -> 0x32, Name 0x35 -> 0x33 and PropName
    // 0x75 -> 0x73 (179 bytes). The rest (netid 5, node 9, the three vectors at 0xA, 0x16, 0x22) is unchanged. The prop animation
    // (132 0xDB, 150 0xCE) reads the same offsets in both.
    private static byte[] SpawnLevelProp(ReadOnlySpan<byte> p)
    {
        if (p.Length < 0x32) return p.ToArray();
        var output = new byte[p.Length - 2];
        p[..0x30].CopyTo(output);
        p[0x32..].CopyTo(output.AsSpan(0x30));
        return output;
    }

    // UpdateLevelProp, command 0 (132 0xDB, 150 0xCE, case 0x8251ca): the play flags at 0x51 reach the animation graph (LevelPropComponent::
    // PlayAnimation 0x938b60 -> 0x84bf..: time-synced 0x7aad10, else 0x7a9d50 -> 0x7aabe0 -> 0x7a6c80). Bit 0x4 there (0x7a6df6 -> 0x7a5cf0
    // -> 0x7a4ab0) queues the clip behind the one playing when that one has not ended, instead of playing it (0x7a4420). The shared Crystal Scar
    // props send every clip with 0x4 | 0x200 (DominionProps.ClipFlags), and the crystals and stairs hold Raised_Idle for 10 000 000 s: the fall's
    // Death and Explode went into that queue and never played, so the nexus never shattered (owner, 20 December 2026, "Dominion nexus
    // n'explose pas"). Riot's server (1.0.0.152 spectator replay of a Crystal Scar game, the 150 protocol) sends 1 for the looping clips (Open,
    // Idle2, PeckA-C, Raised_Idle) and 2 for the others (Close1-4, Raise, Death, Explode), so a clip replaces the one playing at once.
    private static byte[] LevelPropAnimation(ReadOnlySpan<byte> p)
    {
        var output = p.ToArray();
        var name = p.Slice(5, 64);
        var end = name.IndexOf((byte)0);
        var text = System.Text.Encoding.ASCII.GetString(end < 0 ? name : name[..end]);
        var looping = text.Equals("Open", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("Idle", StringComparison.OrdinalIgnoreCase) || text.StartsWith("Peck", StringComparison.OrdinalIgnoreCase);
        BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(0x51), looping ? 1u : 2u);
        return output;
    }

    // CreateNeutral (132 0x67, 150 0x60, case 0x823bb2): the 132 packet up to the group number at 0x13E, then BuffSide i32 at
    // 0x142 and RevealEvent i32 at 0x146 (the 132 behaviour-tree byte at 0x142 is not read). The client reads 330 bytes; Riot's 150
    // server sent 331, a zero byte after RevealEvent (replays of October 2012, every camp), so the packet is 331 bytes. Riot's values
    // match the ones below: BuffSide 100/200 for the buff camps, 0 otherwise; RevealEvent 0x2A for the Baron camp, 0x42 for the rest. Both go to the camp of that group number
    // (0x9286c0 -> 0x9285b0): a new camp stores them at +0x150 / +0x154; an existing camp takes BuffSide only when it is not 0 and
    // RevealEvent only when it is not 0x42. When the camp empties (NeutralCampEmpty, 0x865590) and the local hero is near, the client
    // plays the camp's RevealEvent if it is not 0x42; otherwise Interactive3DRevealEnemyBuffSteal (0x2C) when BuffSide is the local
    // hero's team, or Interactive3DClearNeutralCamp (0x41) when BuffSide is 0. The ids are the client's Interactive VO table (registered
    // at 0x4ff000-0x501500): 0x2A Interactive3DRevealEnemyWormKill, 0x2B Interactive3DRevealEnemyDragonKill; 0x42 is "none" (the camp
    // constructor 0x928540 and the 150 camp packet 0xE6, case 0x826e45, use it). The values are the camp's in the 150 level script
    // (NeutralMinionSpawn: GroupBuffSide of the buff camps, RevealEvent VO_INTERACTIVE_REVEAL_ENEMY_DRAGON_KILL / _NASHOR_KILL), given
    // to the match's Patch150Units; Nashor is the Worm (Riot's 4.17 server sent 42 = 0x2A for the Baron camp, 43 = 0x2B for the Dragon).
    private static byte[] CreateNeutral(ReadOnlySpan<byte> p, Patch150Units units)
    {
        var output = Pad(Cut(p, 0x142), 0x14B);
        var (buffSide, revealEvent) = units.CampOf(BinaryPrimitives.ReadInt32LittleEndian(p[0x13E..]));
        BinaryPrimitives.WriteInt32LittleEndian(output.AsSpan(0x142), buffSide);
        BinaryPrimitives.WriteInt32LittleEndian(output.AsSpan(0x146), revealEvent);
        return output;
    }

    internal const int NoRevealEvent = 0x42;

    /// <summary>The 150 client's Interactive VO id of a level script RevealEvent name; 0x42 (none) for an empty or unknown name.</summary>
    public static int RevealEventId(string name) => name switch
    {
        "VO_INTERACTIVE_REVEAL_ENEMY_NASHOR_KILL" => 0x2A,
        "VO_INTERACTIVE_REVEAL_ENEMY_DRAGON_KILL" => 0x2B,
        _ => NoRevealEvent,
    };

    // SpawnPet (132 0x3C, 150 0x36, world packet switch 0x8233b0): the 150 case reads the pet's netid at 1 (it deletes any unit of that
    // id, then the pet routine 0x91e6c0 gives the new pet that id and the node at 9) and finds the owner by the id at 5; 132 has them the
    // other way round (owner at 1, pet at 5). The 132 minimap-icon byte at 0x12F is no longer read: 150 takes bit 2 of the flags at 0x10E
    // (stored at the unit's 0x336F, 132's 0x311E). The rest is read at the 132 offsets. Riot's 150 server sent 303 bytes, without the
    // 132 minimap byte (replays of October 2012: Wukong's decoy), so the packet stops at the end of the AI script name (0x12F).
    private static byte[] SpawnPet(ReadOnlySpan<byte> p)
    {
        if (p.Length < 9) return p.ToArray();
        var output = p[..Math.Min(p.Length, 0x12F)].ToArray();
        p.Slice(1, 4).CopyTo(output.AsSpan(5));
        p.Slice(5, 4).CopyTo(output.AsSpan(1));
        if (p.Length > 0x12F && p[0x12F] != 0) output[0x10E] |= 4;
        return output;
    }

    // 150 sets the auto-attack slot and the critical one; it ignores -1, so a reset keeps the client's current slots.
    // WorldSendGameNumber (132 0x99 -> 150 0x8F, case 0x825cda): game id u64 at 5, platform char[32] at 0xD, summoner name char[128]
    // at 0x2D, 173 bytes as Riot's 150 server sent it (replays of October 2012: "EUW1" and the recording player's name). The 132 packet
    // has the platform at 0xD and, after its NUL, the name (LoadingPackets.WorldSendGameNumber).
    private static byte[] WorldSendGameNumber(ReadOnlySpan<byte> p)
    {
        var output = new byte[173];
        p[..Math.Min(p.Length, 0xD)].CopyTo(output);
        if (p.Length <= 0xD) return output;
        var rest = p[0xD..];
        var end = rest.IndexOf((byte)0);
        var platform = end < 0 ? rest : rest[..end];
        platform[..Math.Min(platform.Length, 31)].CopyTo(output.AsSpan(0xD));
        if (end < 0) return output;
        var name = rest[(end + 1)..];
        var nameEnd = name.IndexOf((byte)0);
        if (nameEnd >= 0) name = name[..nameEnd];
        name[..Math.Min(name.Length, 127)].CopyTo(output.AsSpan(0x2D));
        return output;
    }

    private static byte[] SetAutocast(ReadOnlySpan<byte> p)
    {
        var output = Pad(p, 7);
        if (p.Length < 7) output[6] = output[5];
        return output;
    }

    // SetItem: 132 [slot u8 @5][item u32 @6][count @10][charges @11] -> 150 [item u32 @5][slot u8 @9][count @10][charges @11]
    // (132 0x880810, 150 0x9214a0 -> 0x921310). BuyItemAns: Patch150Shop.BuyItemAnswer.
    private static byte[] ItemAnswer(ReadOnlySpan<byte> p)
    {
        if (p.Length < 12) return p.ToArray();
        var output = p.ToArray();
        p.Slice(6, 4).CopyTo(output.AsSpan(5));
        output[9] = p[5];
        return output;
    }

    // ChangeSlotSpellData: [netid][slot: bits 0-5, bit 6 summoner][type][data]; 0 targeting type, 1 name, 3 icon, 4 offset target.
    private static byte[] SlotSpellData(ReadOnlySpan<byte> p, byte opcode)
    {
        if (p.Length < 6) return p.ToArray();
        var type = opcode switch { 0x1A => (byte)0, 0x35 => (byte)1, 0x36 => (byte)3, _ => (byte)4 };
        var output = new byte[p.Length + 1];
        p[..5].CopyTo(output);
        output[5] = (byte)((p[5] & 0x3F) | ((p[5] & 0x80) != 0 ? 0x40 : 0));
        output[6] = type;
        p[6..].CopyTo(output.AsSpan(7));
        return output;
    }

    // The attack slot byte at 14 (0 the base attack, else 0x40 + slot; Riot's 150 server wrote the base attack 0x40, 60 374 times against 32). 132: 0x41-0x43 the extra attacks, 0x44 the crit, 0x45 the
    // miss (the server's dodge is 0x46). 150 (BasicAttackSlotToIniString 0x8dd950, the spell names 0x8dcc70): 0x41-0x43 ExtraAttack1-3,
    // 0x44 CritAttack, 0x45-0x47 ExtraCritAttack1-3, no miss or dodge slot. The miss and dodge play the base attack; the server's slots
    // 7-9 (0x47-0x49 in the 132 layout, past every 132 slot) are the 150 extra crits.
    private static byte[] AttackSlot(ReadOnlySpan<byte> p)
    {
        var output = p.ToArray();
        output[14] = p[14] switch { 0x00 or 0x45 or 0x46 => 0x40, >= 0x47 and <= 0x49 => (byte)(p[14] - 2), var slot => slot };
        return output;
    }

    // 132 26 bytes (position x, y, z) -> 150 22 bytes (x, z); the danger category changes number (Patch150Shop.PingFlagsToClient).
    private static byte[] MapPingToClient(ReadOnlySpan<byte> p)
    {
        if (p.Length < 26) return p.ToArray();
        var output = new byte[22];
        p[..9].CopyTo(output);
        p[13..26].CopyTo(output.AsSpan(9));
        output[21] = Patch150Shop.PingFlagsToClient(output[21]);
        return output;
    }

    // 150 18 bytes (x @5, z @9, target @13, category @17; sender 0x98a520) -> 132 22 bytes (x, y = 0, z, target @17, category @21); the
    // danger category changes number (Patch150Shop.PingCategoryFromClient).
    private static byte[] MapPingFromClient(ReadOnlySpan<byte> p)
    {
        var output = Insert(p, 9, 4);
        output[21] = Patch150Shop.PingCategoryFromClient(output[21]);
        return output;
    }

    // 132 [status u32][yes u8][no u8][team u32] -> 150 [status u8][yes u8][no u8][team u32].
    private static byte[] SurrenderStatus(ReadOnlySpan<byte> p)
    {
        if (p.Length < 15) return p.ToArray();
        var output = new byte[12];
        p[..5].CopyTo(output);
        output[5] = p[5];
        output[6] = p[9];
        output[7] = p[10];
        p.Slice(11, 4).CopyTo(output.AsSpan(8));
        return output;
    }

    /// <summary>
    /// The loading channel's packets keep their numbers in 150 (0x65 RequestReskin, 0x66 RequestRename, 0x67 TeamRosterUpdate) but are
    /// packed: the 132 alignment padding is gone. Evidence: the 1.0.0.150 client's channel-6 switch at 0x8c2da1.
    /// <list type="bullet">
    /// <item>0x65 (0x8c2e42): player id u64 @1, skin id u32 @9, the name as a C string @0x11 (the 132 size u32 now sits at 0xD,
    /// unread). 0x66 (0x8c2dee): player id u64 @1, name @0x11. 132: 7 padding bytes after the opcode, so the 150 packet is the
    /// opcode then the 132 bytes from 8.</item>
    /// <item>0x67 (0x8c2740): team sizes u32 @1 and @5, order ids u64[24] @9, chaos ids u64[24] @0xC9, counts u32 @0x189 and
    /// @0x18D: 401 bytes. 132: 3 padding bytes after the opcode and 4 after the two sizes (408 bytes).</item>
    /// </list>
    /// Sent unpacked, the 150 client read the order team size from bytes 1-4 (0x06000000) and copied that many roster ids past the
    /// packet's end (ACCESS_VIOLATION during loading, the owner's games of 19/12/2026), and found no name for its loading card
    /// ("not connected").
    /// </summary>
    private static byte[] LoadingToClient(ReadOnlySpan<byte> p)
    {
        switch (p[0])
        {
            case 0x65 or 0x66 when p.Length >= 8:
            {
                var output = new byte[p.Length - 7];
                output[0] = p[0];
                p[8..].CopyTo(output.AsSpan(1));
                return output;
            }
            case 0x67 when p.Length == 408:
            {
                var output = new byte[401];
                output[0] = 0x67;
                p.Slice(4, 8).CopyTo(output.AsSpan(1));
                p[16..].CopyTo(output.AsSpan(9));
                return output;
            }
            default:
                return p.ToArray();
        }
    }

    // 132 [count i16][ping u16][ready u8] -> 150 [count i16][ping:15 | ready:1].
    private static byte[] PingLoadInfoToClient(ReadOnlySpan<byte> p)
    {
        if (p.Length < 30) return p.ToArray();
        var output = p[..29].ToArray();
        var ping = BinaryPrimitives.ReadUInt16LittleEndian(p[27..]) & 0x7FFF;
        BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(27), (ushort)(ping | ((p[29] & 1) << 15)));
        return output;
    }

    private static byte[] PingLoadInfoFromClient(ReadOnlySpan<byte> p)
    {
        var output = new byte[30];
        p[..29].CopyTo(output);
        var packed = BinaryPrimitives.ReadUInt16LittleEndian(p[27..]);
        BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(27), (ushort)(packed & 0x7FFF));
        output[29] = (byte)(packed >> 15);
        return output;
    }

    // The move order (132 0x76, 150 0x6F) keeps its fields but the point became 2D: 150 [order @5][x @6][z @0xA][target @0xE], 18 bytes
    // before the client's waypoint trail; 132 [order @5][x @6][y @0xA][z @0xE][target @0x12], 22 bytes (both clients' order senders
    // fill these offsets). FromClient inserts a zero y at 0xA, which moves the target and the trail to their 132 places.

    // 150 26 bytes: [slot: bits 0-5, bit 6 summoner][x z][end x z][target] -> 132 34 bytes: [slot << 1 | summoner][x y z][end x y z][target].
    private static byte[] CastRequest(ReadOnlySpan<byte> p)
    {
        var output = new byte[34];
        p[..5].CopyTo(output);
        output[5] = (byte)(((p[5] & 0x3F) << 1) | ((p[5] >> 6) & 1));
        p.Slice(6, 4).CopyTo(output.AsSpan(6));
        p.Slice(10, 4).CopyTo(output.AsSpan(14));
        p.Slice(14, 4).CopyTo(output.AsSpan(18));
        p.Slice(18, 4).CopyTo(output.AsSpan(26));
        p.Slice(22, 4).CopyTo(output.AsSpan(30));
        return output;
    }

    // ---- Replication (132 0xCD, 150 0xC1) ----
    //
    // Re-read 19/12 in both executables (150 handler case 0xC1 0x823661 -> 0x971980; 132 case 0xCD 0x7fb016 -> 0x87f080):
    // header [op][u32 unread][syncId u32 @5][count u8 @9], then per unit [setMaps u8][netid u32] and per set [mask u32][4 bytes per
    // set bit]. 150 reads the sets in the bit order 0x01, 0x02, 0x04, 0x08, 0x20, 0x10 (132: 0x01..0x10) and skips 4 + 4 * popcount(mask)
    // per set (0x971890; 132 0x87efb0), whatever the class has: CReplData32 (0x922b60) copies the raw 32-bit value of each set bit
    // below its table's variable count and ignores higher bits, and a class without a table for the set ignores the set. No value is
    // encoded by type (CReplInfo32::AddVar 0x409af0 stores only a name and an offset). The per-(unit, set) sync id: 0x4bc9c0 applies a
    // set only when the stored id is lower than the packet's and then stores it; creation clears them (0x4bc9a0).
    //
    // 150 tables (AddVar 0x409af0; each variable stores its set bit at +8) and their 132 sources (AddVar 0x855ee0):
    // - obj_AI_Hero (0x916260; 132 0x888390): set 0 0xaf44a38 = mGold, mCanCastBits1-2, mEvolvePoints, mEvolveFlag, ManaCost_0-3
    //   (5-8), ManaCost_Ex0-7 (9-16, spell slots 0x2A+); 132 0xaec8c50 = mGold, mCanCastBits1-2, ManaCost_0-3 (3-6), ManaCost_42-49
    //   (7-14, the same slots 0x2A+), ManaCost_52-55 (15-18). Set 1 0xaf44f60 (0x9c1d30 + 0x9c2260) = 132 0xaecfb28 (0x8f73b0 + 0x8f78b0)
    //   plus mPassiveCooldownEndTime/TotalTime at 21-22. Set 2: none (132 0xaed08d8 IsPhysicalImmune, IsMagicImmune). Set 3 0xaf44e58 =
    //   mHP, mMP, mMaxHP, mMaxMP, mExp, mLifetime, mMaxLifetime, mLifetimeTicks, 0x9c2180 (bubbles 8-9, mMoveSpeed 10, mCrit 11,
    //   mPathfindingRadiusMod 12), mLevelRef 13, mNumNeutralMinionsKilled 14, mIsTargetable 15, mIsTargetableToTeamFlags 16.
    // - obj_AI_Minion (0x9145d0, vtable slot 36; 132 0x886580): set 1 0xaf44d50 = mHP, mMP, mMaxHP, mMaxMP, mLifetime, mMaxLifetime,
    //   mLifetimeTicks, 0x9c1d30 (7-10), 0x9c1fb0 (11-21); set 3 0xaf46b78 = 0x9c1dc0 (0-3) and 0x925120 (mIsTargetable 4, flags 5).
    // - obj_AI_Turret (0x912790, vtable slot 36; 132 0x8849a0): set 1 0xaf44c48 = mHP, mMaxHP, 0x9c1d30 (2-5), 0x9c1e60 (6-13); 132
    //   0xaecf810 = 0x8f74f0 (0-7), mHP 8, mMaxHP 9, 0x8f73b0 (10-13). Set 3 0xaf46650 (0-3, unchanged); set 5 0xaf46440 (mIsTargetable 0, flags 1).
    // - obj_HQ (0x9396a0), obj_Barracks (0x93c5f0), obj_BarracksDampener (0x93f520): set 1 = mHP 0, IsInvulnerable 1 (0x93b4c0; 132
    //   0x874820, the same two), set 5 = mIsTargetable 0, flags 1 (0x925120 with 0x20). They have no creation packet (net id 0xFFxxxxxx).
    // - LevelPropAI (0x91f110, SpawnLevelProp branch 0): set 1 0xaf44b40 = mHP, mMaxHP, IsInvulnerable (132 0xaececb8, the same), set 3
    //   0xaf47778 = bubbles 0-1, mMoveSpeed 2, mCrit 3 (132 0xaed0de8, the same), mIsTargetable 4, flags 5.
    // A repeated name in one table keeps its first index (0x409b50 -> 0x409bea).

    internal enum UnitKind : byte { Other, Hero, Minion, Turret, Building, LevelProp }

    /// <summary>The 150 (set, bit) of a 132 replicated field, or null when 150 has no such field (PROTOCOL-150.md, Réplication).</summary>
    private static (int Set, int Bit)? Field150(UnitKind kind, int set, int bit) => kind switch
    {
        UnitKind.Hero => set switch
        {
            0 => bit switch { <= 2 => (0, bit), <= 6 => (0, bit + 2), 7 => (0, 3), 8 => (0, 4), _ => null },
            1 => bit <= 20 ? (1, bit) : (1, bit + 2),
            2 => null,
            3 => bit switch { <= 4 => (3, bit), <= 8 => (3, bit + 3), 9 => (3, 13), 10 => (3, 14), _ => null },
            _ => (set, bit),
        },
        UnitKind.Minion => set == 1 ? (1, bit <= 3 ? bit : bit + 3) : (set, bit),
        UnitKind.Turret => set == 1 ? (1, bit switch { <= 6 => bit + 6, 7 => 13, 8 => 0, 9 => 1, _ => bit - 8 }) : (set, bit),
        // Buildings and level props: the 132 tables are the 150 ones up to the fields 150 added after them.
        _ => (set, bit),
    };

    // ActionState (the CharacterState word, replicated first in 0x9c1d30; 132 0x8f73b0). Re-read 19/12 in the debug print of the word
    // (150 0x923390, the "CharacterState:" lines; 132 0x8814xx at "  CanAttack:"): 150 inserted IsFleeing at bit 8, and every 132 bit from
    // 8 up is one higher. 132: 7 Feared, 8 Suppressed (CanCast tests 0x100), 9 Asleep, 10 NearSight, 11 Ghosted, 13 Charmed, 14 NoRender,
    // 15 ForceRenderParticles. 150: 7 Feared, 8 Fleeing, 9 Suppressed (CanCast tests 0x200), 10 Asleep, 11 NearSight, 12 Ghosted,
    // 14 Charmed, 15 NoRender, 16 ForceRenderParticles; 13 (between Ghosted and Charmed) is GhostProof, as 132's 12. Bits 0-7 are the same.
    // RiotZed's 4.17 layout (core/combat.hpp State) has the same 8 fleeing and 9 suppressed. Sent as it was, a NoRender trap read as
    // charmed (and was drawn), a suppression as a flee, a ghosted minion as near-sighted.

    /// <summary>True for the 132 (set, bit) of a class's ActionState: hero set 1 bit 0, minion set 1 bit 4, turret set 1 bit 10.</summary>
    internal static bool IsActionState132(UnitKind kind, int set, int bit) => set == 1 && kind switch
    {
        UnitKind.Hero => bit == 0,
        UnitKind.Minion => bit == 4,
        UnitKind.Turret => bit == 10,
        _ => false,
    };

    /// <summary>
    /// The 150 ActionState of a 132 word: bits 0-7 kept, bits 8-30 one higher, and the server's own flee mark
    /// (<see cref="Amberline.Simulation.Buffs.CharacterState.FleeingMark"/>, a bit 132 does not have) on the 150 IsFleeing bit 8.
    /// </summary>
    internal static uint ActionState150(uint word)
    {
        const uint Fleeing150 = 1u << 8;
        var flee = (word & Amberline.Simulation.Buffs.CharacterState.FleeingMark) != 0;
        word &= ~Amberline.Simulation.Buffs.CharacterState.FleeingMark;
        return (word & 0xFFu) | ((word & ~0xFFu) << 1) | (flee ? Fleeing150 : 0u);
    }

    /// <summary>Where 150 replicates mIsTargetable (mIsTargetableToTeamFlags is the next bit), or null for a class with neither.</summary>
    internal static (int Set, int Bit)? TargetableField150(UnitKind kind) => kind switch
    {
        UnitKind.Hero => (3, 15),
        UnitKind.Minion or UnitKind.LevelProp => (3, 4),
        UnitKind.Turret or UnitKind.Building => (5, 0),
        _ => null,
    };

    // The 150 client reads the sets in the order of the bits 0x01, 0x02, 0x04, 0x08, 0x20, 0x10.
    private static readonly int[] SetOrder150 = [0, 1, 2, 3, 5, 4];

    private static byte[]? Replication(ReadOnlySpan<byte> p, Patch150Units units)
    {
        if (p.Length < 10) return null;
        var output = new List<byte>(p.Length + 16);
        output.AddRange(p[..10].ToArray());
        output[0] = 0xC1;
        var count = p[9];
        var written = 0;
        var netIds = new List<uint>(count);
        var offset = 10;
        for (var entry = 0; entry < count; entry++)
        {
            if (offset + 5 > p.Length) return null;
            var setMaps = p[offset];
            var netId = BinaryPrimitives.ReadUInt32LittleEndian(p[(offset + 1)..]);
            offset += 5;
            var kind = units.KindOf(netId);
            var sets = new SortedDictionary<int, uint>[6];
            for (var set = 0; set < 6; set++) sets[set] = new SortedDictionary<int, uint>();
            for (var set = 0; set < 5; set++)
            {
                if ((setMaps & (1 << set)) == 0) continue;
                if (offset + 4 > p.Length) return null;
                var mask = BinaryPrimitives.ReadUInt32LittleEndian(p[offset..]);
                offset += 4;
                for (var bit = 0; bit < 32; bit++)
                {
                    if ((mask & (1u << bit)) == 0) continue;
                    if (offset + 4 > p.Length) return null;
                    var value = BinaryPrimitives.ReadUInt32LittleEndian(p[offset..]);
                    offset += 4;
                    if (Field150(kind, set, bit) is { } field && field.Bit < 32)
                        sets[field.Set][field.Bit] = IsActionState132(kind, set, bit) ? ActionState150(value) : value;
                }
            }
            // A unit with nothing left for 150 (only fields 150 dropped) is left out: the client asserts header.setMaps != 0 (0x9719cf).
            if (!WriteEntry(output, netId, sets)) continue;
            netIds.Add(netId);
            written++;
        }
        if (written == 0) return null;
        output[9] = (byte)written;
        var sync = units.NextSync(netIds, BinaryPrimitives.ReadUInt32LittleEndian(p[5..]));
        for (var index = 0; index < 4; index++) output[5 + index] = (byte)(sync >> (8 * index));
        return output.ToArray();
    }

    private static bool WriteEntry(List<byte> output, uint netId, SortedDictionary<int, uint>[] sets)
    {
        byte setMaps = 0;
        for (var set = 0; set < 6; set++)
            if (sets[set].Count > 0) setMaps |= (byte)(1 << set);
        if (setMaps == 0) return false;
        output.Add(setMaps);
        AddU32(output, netId);
        foreach (var set in SetOrder150)
        {
            if (sets[set].Count == 0) continue;
            uint mask = 0;
            foreach (var bit in sets[set].Keys) mask |= 1u << bit;
            AddU32(output, mask);
            foreach (var value in sets[set].Values) AddU32(output, value);
        }
        return true;
    }

    private static void AddU32(List<byte> output, uint value)
    {
        Span<byte> bytes = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, value);
        output.AddRange(bytes.ToArray());
    }

    /// <summary>
    /// 132 UnitTargetableStatusChanged ([netid][IsTargetable u8][IsTargetableToTeam u32]) is gone from 150, which replicates
    /// mIsTargetable and mIsTargetableToTeamFlags again (<see cref="TargetableField150"/>): hero set 3 bits 15-16, minion and level prop
    /// set 3 bits 4-5, turret, nexus and inhibitor set 5 bits 0-1. Both are 32-bit values (1/0 and the sflags_e value; the 150 default
    /// is 1 and 0x2000000, 0x925405), as the 126 server replicated them. The block takes the unit's next 150 sync id
    /// (<see cref="Patch150Units.NextSync"/>): the client drops a set whose sync id is not above the one it holds (0x4bc9d1), and the
    /// stat blocks of the same unit fill the same set (hero and minion set 3) or the previous conversion does (set 5).
    /// </summary>
    private static byte[]? Targetable(ReadOnlySpan<byte> p, Patch150Units units)
    {
        if (p.Length < 10) return null;
        var netId = BinaryPrimitives.ReadUInt32LittleEndian(p[1..]);
        if (TargetableField150(units.KindOf(netId)) is not { } field) return null;
        var sets = new SortedDictionary<int, uint>[6];
        for (var set = 0; set < 6; set++) sets[set] = new SortedDictionary<int, uint>();
        sets[field.Set][field.Bit] = p[5] != 0 ? 1u : 0u;
        sets[field.Set][field.Bit + 1] = BinaryPrimitives.ReadUInt32LittleEndian(p[6..]);
        var output = new List<byte> { 0xC1, 0, 0, 0, 0 };
        AddU32(output, units.NextSync([netId], 0));
        output.Add(1);
        WriteEntry(output, netId, sets);
        return output.ToArray();
    }
}

/// <summary>
/// The client class of each unit of one match, learnt from the creation packets the server sends (hero 0x50, turret 0xA6, minion
/// 0x81, pet 0x3C, neutral 0x67, level prop 0xDA branch 0), so that a replication block can be laid out in the 150 tables of that class.
/// A unit with no creation packet and a map net id (0xFFxxxxxx: nexus, inhibitor) is a building, whose set 1 150 did not change. Net ids
/// repeat from match to match, so each match network keeps its own instance.
/// </summary>
public sealed class Patch150Units
{
    internal static readonly Patch150Units Shared = new();

    /// <summary>The key of the client's shared package (Data/Spells, Data/Particles), "[Shared]".</summary>
    internal static readonly uint SharedPackage = Patch150Wire.PackageHash("[Shared]");

    private readonly System.Collections.Concurrent.ConcurrentDictionary<uint, Patch150Wire.UnitKind> _kinds = new();

    internal void Remember(uint netId, Patch150Wire.UnitKind kind)
    {
        if (netId != 0) _kinds[netId] = kind;
    }

    /// <summary>
    /// A hero's life state by its net ID for the 150 CreateHero (MatchRuntimeNetwork): State 0 alive, 1 zombie, 2 dead with the seconds left
    /// to its respawn and since its death; null or none sends alive.
    /// </summary>
    public System.Func<uint, (int State, float Remaining, float Age)?>? HeroDeath { get; set; }

    /// <summary>The missile's age in seconds by its net ID (MatchRuntimeNetwork: ReplicationDelivery.MissileAge); none sends 0.</summary>
    public System.Func<uint, float>? MissileAge { get; set; }

    private readonly System.Collections.Concurrent.ConcurrentDictionary<uint, int> _skins = new();
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, int> _characterSkins = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The characters whose own folders hold the particle with this effect-name hash, each with the skin number of the folder
    /// (-1 for Skins/Base, which every skin's package lists); null or none for a particle of Data/Particles
    /// (MatchRuntimeNetwork: GameDataPaths.SkinParticleOwners).
    /// </summary>
    public System.Func<uint, System.Collections.Generic.IReadOnlyList<(string Character, int Skin)>?>? FxOwners { get; set; }

    /// <summary>
    /// The 150 client's hash of an effect name by the hash the server's 132 layout carries, null for a name the client's lists do not
    /// hold (MatchRuntimeNetwork: GameDataPaths.ParticleNameHashes150). Not set, the hash goes out as it is.
    /// </summary>
    public System.Func<uint, uint?>? FxNameHash { get; set; }

    /// <summary>
    /// The package key of what created an effect, by the effect's assigned net ID (MatchRuntimeNetwork: ProtocolSpellEffectSink.PackageOf);
    /// 0 when unknown. Used for a particle of Data/Particles, as Riot's server does.
    /// </summary>
    public System.Func<uint, uint>? FxPackageOfEffect { get; set; }

    /// <summary>
    /// The fourth net id (@0xC) of an effect by its assigned net ID (MatchRuntimeNetwork: ProtocolSpellEffectSink.FourthOf); 0 sends none.
    /// Riot's 150 server names the attacker there on a spell's hit effect.
    /// </summary>
    public System.Func<uint, uint>? FxFourthOfEffect { get; set; }

    /// <summary>
    /// The package key of the script run that added the buff in a holder's slot (MatchRuntimeNetwork: ProtocolSpellEffectSink.BuffPackageOf);
    /// 0 when unknown. Used for a buff of Data/Spells, as Riot's server does (Patch150Wire.BuffAdd).
    /// </summary>
    public System.Func<uint, byte, uint>? BuffPackageOfAdd { get; set; }

    /// <summary>
    /// Notes the character and skin number a packet gives the client for a unit (132 layouts: CreateHero 0x50, SpawnMinion 0x81,
    /// SpawnPet 0x3C, and the character a PushCharacterData 0xA0 puts on a unit, with that unit's skin number). The client makes a
    /// character's package when it loads the character (0x53ed40 from the character loaders), so these are the packages it holds.
    /// </summary>
    internal void RememberCharacter(ReadOnlySpan<byte> p)
    {
        if (FxOwners is null && BuffOwners is null || p.Length < 10) return;
        switch (p[0])
        {
            case 0x50 when p.Length >= 0x97 + 1:
                Note(BinaryPrimitives.ReadUInt32LittleEndian(p[5..]), Text(p[0x97..]), BinaryPrimitives.ReadInt32LittleEndian(p[0x13..]));
                break;
            case 0x81 when p.Length >= 0x6B + 1:
                Note(BinaryPrimitives.ReadUInt32LittleEndian(p[5..]), Text(p[0x6B..]), BinaryPrimitives.ReadInt32LittleEndian(p[0x16..]));
                break;
            case 0x3C when p.Length >= 0xC6 + 4:
                Note(BinaryPrimitives.ReadUInt32LittleEndian(p[5..]), Text(p.Slice(0xA6, 32)), BinaryPrimitives.ReadInt32LittleEndian(p[0xC6..]));
                break;
            case 0xA0 when p.Length >= 11:
                var netId = BinaryPrimitives.ReadUInt32LittleEndian(p[1..]);
                Note(netId, Text(p[10..]), _skins.TryGetValue(netId, out var skin) ? skin : 0);
                break;
        }

        static string Text(ReadOnlySpan<byte> bytes)
        {
            var end = bytes.IndexOf((byte)0);
            return System.Text.Encoding.ASCII.GetString(end < 0 ? bytes : bytes[..end]);
        }
    }

    private void Note(uint netId, string character, int skin)
    {
        if (character.Length == 0 || skin < 0) return;
        _skins[netId] = skin;
        // The first skin number seen for a character stays: any of its packages lists the Base particles.
        _characterSkins.TryAdd(character, skin);
        _givenSkins[(character.ToLowerInvariant(), skin)] = Patch150Wire.CharacterPackageHash(character, skin);
    }

    // Every character and skin the client was given, with its package key.
    private readonly System.Collections.Concurrent.ConcurrentDictionary<(string Character, int Skin), uint> _givenSkins = new();

    /// <summary>
    /// Whether <paramref name="made"/>, the key of the script run that made an effect or a buff, is a package of <paramref name="character"/> the
    /// client holds, in a skin whose package lists the file (<paramref name="folder"/>, -1 for Skins/Base). Riot's 1.0.0.150/151 server names the
    /// caster's own skin: every effect of a skin 1 Kha'Zix (4 609 in 6 replays) under Khazix01, of a skin 3 Ahri under Ahri03. It decides between two
    /// players of the same champion in different skins.
    /// </summary>
    private bool HoldsPackage(string character, int folder, uint made)
    {
        if (made == 0) return false;
        var name = character.ToLowerInvariant();
        foreach (var (given, key) in _givenSkins)
            if (key == made && given.Character == name && (folder < 0 || folder == given.Skin)) return true;
        return false;
    }

    /// <summary>
    /// Whether the 1.0.0.150 client has a spell record of this name (MatchRuntimeNetwork: GameDataPaths.ClientHasSpellRecord); none
    /// set: every name is sent.
    /// </summary>
    public System.Func<string, bool>? ClientHasSpell { get; set; }

    /// <summary>Called with the name of a spell a ChangeSlotSpellName was not sent for (MatchRuntimeNetwork logs it).</summary>
    public System.Action<uint, string>? SpellNameDropped { get; set; }

    /// <summary>
    /// The name of a spell the 150 client cannot unhash (kept only in a character's Spells folder, not in Data/Spells/ini.filelist) by
    /// its hash, null for any other hash (MatchRuntimeNetwork: GameDataPaths.CharacterFolderSpells). Not set, SetSpellData goes out as it is.
    /// </summary>
    public System.Func<uint, string?>? CharacterFolderSpell { get; set; }

    /// <summary>
    /// The characters whose Spells folder alone holds the buff of this name hash, null or none for a buff of Data/Spells
    /// (MatchRuntimeNetwork: GameDataPaths.CharacterFolderBuffOwners). Not set, BuffAdd2 names no package.
    /// </summary>
    public System.Func<uint, System.Collections.Generic.IReadOnlyList<string>?>? BuffOwners { get; set; }

    // The common controls load with the client's shared scripts, before any champion's: Riot's 1.0.0.150/151 server keyed every add of them
    // [Shared], whoever's script made it (Taunt 7 803, Stun 3 166, Silence 1 101, NearSight 249, Flee 49, and Stealth 581; none under a champion).
    private static readonly System.Collections.Generic.HashSet<uint> SharedControls150 =
        new[] { "Stun", "Silence", "Taunt", "Flee", "Fear", "NearSight", "Root", "Stealth" }.Select(name => SpellPackets.BuffNameHash(name)).ToHashSet();

    /// <summary>
    /// The package key BuffAdd2 carries for a buff (Patch150Wire.BuffAdd). For a buff of a character's Spells folder, that character's key
    /// with the skin number the client was given for it (skin 0 when it was never given that character, whose package it then does not
    /// hold either). For a buff of Data/Spells, the package of the script run that added it (<see cref="BuffPackageOfAdd"/>, as Riot's
    /// server: no add of the 1.0.0.150 replays carries 0), else the shared package by its own key, "[Shared]" (0xd553ffbd), as Riot's server
    /// names it on an add no script run made: Stun, Taunt, Fear, Silence, Root of a native (BBApplyStun ...), 7 047 adds of 88 197 in 29
    /// replays of 1.0.0.150/151, none with 0. The client reads 0 and an unknown key as that same package (0x949d50).
    /// </summary>
    internal uint BuffPackage(uint buffHash, uint holderNetId = 0, byte slot = 0)
    {
        if (SharedControls150.Contains(buffHash)) return SharedPackage;
        if (BuffOwners?.Invoke(buffHash) is not { Count: > 0 } owners)
            return holderNetId != 0 && BuffPackageOfAdd is { } of && of(holderNetId, slot) is var added and not 0 ? added : SharedPackage;
        var made = holderNetId != 0 && BuffPackageOfAdd is { } maker ? maker(holderNetId, slot) : 0;
        foreach (var character in owners)
            if (HoldsPackage(character, -1, made)) return made;
        foreach (var character in owners)
            if (_characterSkins.TryGetValue(character, out var given))
                return Patch150Wire.CharacterPackageHash(character, given);
        return Patch150Wire.CharacterPackageHash(owners[0], 0);
    }

    internal bool ClientLacksSpell(ReadOnlySpan<byte> p)
    {
        if (ClientHasSpell is null || !SpellPackets.TryReadChangeSlotSpellName(p, out var update) || ClientHasSpell(update.SpellName)) return false;
        SpellNameDropped?.Invoke(update.NetId, update.SpellName);
        return true;
    }

    /// <summary>
    /// The package key FXCreateGroup carries for an effect (Patch150Wire.FxCreateGroup): 0 for a particle of Data/Particles; for a
    /// particle of a character's folder, the key of that character with the skin number the client was given for it. A particle of
    /// a Skin&lt;NN&gt; folder takes that number. A character the client was never given takes skin 0.
    /// </summary>
    internal uint FxPackage(uint effectHash, uint assignedNetId = 0)
    {
        if (FxOwners?.Invoke(effectHash) is not { Count: > 0 } owners)
            return assignedNetId != 0 && FxPackageOfEffect is { } of ? of(assignedNetId) : 0;
        var made = assignedNetId != 0 && FxPackageOfEffect is { } maker ? maker(assignedNetId) : 0;
        foreach (var (character, skin) in owners)
            if (HoldsPackage(character, skin, made)) return made;
        foreach (var (character, skin) in owners)
            if (_characterSkins.TryGetValue(character, out var given) && (skin < 0 || skin == given))
                return Patch150Wire.CharacterPackageHash(character, given);
        var (first, folder) = owners[0];
        return Patch150Wire.CharacterPackageHash(first, Math.Max(folder, 0));
    }

    internal Patch150Wire.UnitKind KindOf(uint netId) =>
        _kinds.TryGetValue(netId, out var kind) ? kind
        : (netId & 0xFF000000u) == 0xFF000000u ? Patch150Wire.UnitKind.Building : Patch150Wire.UnitKind.Other;

    private readonly object _syncLock = new();
    private readonly System.Collections.Generic.Dictionary<uint, uint> _sync150 = new();

    /// <summary>
    /// The 150 sync id of a replication block for these units: the server's own (<paramref name="serverSync"/>, one counter per unit)
    /// unless a block already sent for one of them took it or a higher one, then the next one up. The 150 client applies a set only when
    /// its sync id is above the one it holds for that unit and set (0x4bc9d1), and a 0xF4 the server sends with no sync id becomes a block
    /// here, so it takes the next id too and the following stat block one more. Each client receives a unit's blocks in the order they
    /// pass here, so its ids rise; a client's stored ids are never above the ones issued here.
    /// </summary>
    internal uint NextSync(System.Collections.Generic.IReadOnlyList<uint> netIds, uint serverSync)
    {
        lock (_syncLock)
        {
            var sync = serverSync;
            foreach (var netId in netIds)
                if (_sync150.TryGetValue(netId, out var last) && last >= sync) sync = last + 1;
            if (sync == 0) sync = 1;
            foreach (var netId in netIds) _sync150[netId] = sync;
            return sync;
        }
    }

    private System.Collections.Generic.IReadOnlyDictionary<int, (int BuffSide, int RevealEvent)> _camps =
        new System.Collections.Generic.Dictionary<int, (int, int)>();

    /// <summary>The match's camps as its level script sets them: camp number, GroupBuffSide and the RevealEvent name.</summary>
    public void UseCamps(System.Collections.Generic.IEnumerable<(int Number, int BuffSide, string RevealEvent)> camps) =>
        _camps = camps.ToDictionary(camp => camp.Number, camp => (camp.BuffSide, Patch150Wire.RevealEventId(camp.RevealEvent)));

    /// <summary>The champion that cleared a camp (NeutralCampState.LastKillerNetId), 0 for none; null leaves NeutralCampEmpty as it is.</summary>
    public Func<int, uint>? CampKiller { get; set; }

    internal (int BuffSide, int RevealEvent) CampOf(int number) =>
        _camps.TryGetValue(number, out var camp) ? camp : (0, Patch150Wire.NoRevealEvent);
}
