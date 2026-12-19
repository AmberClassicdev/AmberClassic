using System.Buffers.Binary;
using System.Numerics;
using Amberline.Network.Protocol;

namespace Amberline.Tests.Network;

/// <summary>
/// Patch 150 replication (132 0xCD, 150 0xC1), re-read in the 150 executable on 19 December 2026: the per-class CReplInfo32 tables
/// (CReplInfo32::AddVar 0x409af0), the reader (0x971980: sets in the bit order 0x01, 0x02, 0x04, 0x08, 0x20, 0x10, 4 raw bytes per
/// set bit) and the per-(unit, set) sync id the client applies only when it rises (0x4bc9c0). The tables are listed in Patch150Wire.
/// </summary>
public static class Patch150ReplicationChecks
{
    private const uint Hero = 0x40000001, Minion = 0x40000010, Turret = 0xFF000001, Nexus = 0xFFF97DB5, Prop = 0x40000077;

    private static readonly int[] SetOrder150 = [0, 1, 2, 3, 5, 4];

    private static Patch150Units Units()
    {
        var units = new Patch150Units();
        Create(units, 0x50, Hero, 200);
        Create(units, 0x81, Minion, 171);
        Create(units, 0xA6, Turret, 79);
        return units;
    }

    private static void Create(Patch150Units units, byte opcode, uint netId, int length)
    {
        var bytes = new byte[length];
        bytes[0] = opcode;
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(1), netId);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(5), netId);
        Patch150Wire.ToClient(3, bytes, units);
    }

    private static byte[] Wire(PlaintextPacket packet, Patch150Units units) =>
        Patch150Wire.ToClient(packet.Channel, packet.Plaintext.Span, units) ?? [];

    /// <summary>One-unit 150 block read the way 0x971980 reads it: set -> (mask, values), checking the length.</summary>
    private static (uint Sync, uint NetId, Dictionary<int, (uint Mask, uint[] Values)> Sets) Read150(byte[] wire)
    {
        TestAssert.Equal((byte)0xC1, wire[0]);
        TestAssert.Equal((byte)1, wire[9], "one unit");
        var setMaps = wire[10];
        TestAssert.True(setMaps != 0, "header.setMaps != 0");
        var sets = new Dictionary<int, (uint, uint[])>();
        var offset = 15;
        foreach (var set in SetOrder150)
        {
            if ((setMaps & (1 << set)) == 0) continue;
            var mask = BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(offset));
            var values = new uint[BitOperations.PopCount(mask)];
            for (var index = 0; index < values.Length; index++)
                values[index] = BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(offset + 4 + 4 * index));
            sets[set] = (mask, values);
            offset += 4 + 4 * values.Length;
        }
        TestAssert.Equal(wire.Length, offset, "the client consumes 4 + 4 * popcount per set");
        return (BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(5)), BinaryPrimitives.ReadUInt32LittleEndian(wire.AsSpan(11)), sets);
    }

    private static uint Mask(params int[] bits) => bits.Aggregate(0u, (mask, bit) => mask | 1u << bit);

    private static float F(uint value) => BitConverter.UInt32BitsToSingle(value);

    [Check("protocol.150-replication-hero-stats")]
    public static void HeroStatsReachThe150HeroTables()
    {
        var units = Units();
        var stats = new HeroStatsSnapshot(AttackDamage: 60, Armor: 20, SpellBlock: 30, HpRegen: 1.5f, MpRegen: 2.5f, AttackRange: 550,
            AttackSpeedMod: 1.1f, MaxHp: 500, MaxMp: 300, MoveSpeed: 335, CooldownMod: -0.1f, LifeSteal: 0.12f, SpellVamp: 0.2f);
        var block = Read150(Wire(CombatPackets.HeroStats(Hero, stats, syncId: 7, currentHp: 420, currentMp: 250, level: 3, gold: 475,
            exp: 120, manaCosts: [50, 60, 70, 100]), units));
        TestAssert.Equal(7u, block.Sync, "the server's sync id when nothing took it");
        TestAssert.Equal(Hero, block.NetId);
        // Set 0 (0xaf44a38): mGold, mCanCastBits1-2 at 0-2, mEvolvePoints/mEvolveFlag at 3-4, ManaCost_0-3 at 5-8.
        TestAssert.Equal(Mask(0, 1, 2, 5, 6, 7, 8), block.Sets[0].Mask);
        TestAssert.Equal(475f, F(block.Sets[0].Values[0]));
        TestAssert.Equal(100f, F(block.Sets[0].Values[6]), "ManaCost_3 at bit 8");
        // Set 1 (0xaf44f60): 0-20 as in 132, mPassiveCooldownEndTime/TotalTime at 21-22, the 132 bits 21-26 at 23-28.
        TestAssert.Equal(Mask(0, 4, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 18, 20, 23, 24, 25, 26, 27, 28), block.Sets[1].Mask);
        TestAssert.Equal(-0.1f, F(block.Sets[1].Values[13]), "mPercentCooldownMod at 20");
        TestAssert.Equal(0.2f, F(block.Sets[1].Values[19]), "mPercentSpellVampMod at 28");
        // Set 3 (0xaf44e58): mHP..mExp 0-4, mMoveSpeed 10, mLevelRef 13.
        TestAssert.Equal(Mask(0, 1, 2, 3, 4, 10, 13), block.Sets[3].Mask);
        TestAssert.Equal(420f, F(block.Sets[3].Values[0]));
        TestAssert.Equal(335f, F(block.Sets[3].Values[5]), "mMoveSpeed");
        TestAssert.Equal(3u, block.Sets[3].Values[6], "mLevelRef");
        TestAssert.False(block.Sets.ContainsKey(2), "150 heroes have no set 2");

        // The MAP fields after mExp: bubbles 5-6 -> 8-9, mCrit (model scale) 8 -> 11, mNumNeutralMinionsKilled 10 -> 14.
        TestAssert.Equal(Mask(8, 9), Read150(Wire(CombatPackets.UnitBubbleRadiusMods(Hero, 10, 0.2f, isHero: true), units)).Sets[3].Mask);
        TestAssert.Equal(Mask(11), Read150(Wire(CombatPackets.UnitModelScale(Hero, 1.2f, isHero: true), units)).Sets[3].Mask);
        TestAssert.Equal(Mask(14), Read150(Wire(CombatPackets.HeroNeutralKills(Hero, 4), units)).Sets[3].Mask);
    }

    [Check("protocol.150-replication-minion-turret-stats")]
    public static void MinionAndTurretStatsReachThe150Tables()
    {
        var units = Units();
        var minion = Read150(Wire(CombatPackets.MinionStats(Minion, new MinionStatsSnapshot(Hp: 450, AttackDamage: 12, Speed: 325,
            Armor: 5, HpRegen: 1, CurrentHp: 400)), units));
        // Set 1 (0xaf44d50): mHP, mMP, mMaxHP, mMaxMP at 0-3, the lifetime fields at 4-6, the 132 bits 4-18 at 7-21.
        TestAssert.Equal(Mask(0, 1, 2, 3) | Mask(Enumerable.Range(7, 15).ToArray()), minion.Sets[1].Mask);
        TestAssert.Equal(400f, F(minion.Sets[1].Values[0]));
        TestAssert.Equal(7u, minion.Sets[1].Values[4], "ActionState at 7");
        TestAssert.Equal(12f, F(minion.Sets[1].Values[8]), "mBaseAttackDamage at 11");
        // Set 3 (0xaf46b78): mMoveSpeed stays at 2.
        TestAssert.Equal(Mask(2), minion.Sets[3].Mask);

        var turret = Read150(Wire(CombatPackets.TurretStats(Turret, new TurretStatsSnapshot(Hp: 1800, Damage: 150, MaxHp: 2000,
            Armor: 40, Protected: true)), units));
        // Set 1 (0xaf44c48): mHP, mMaxHP, ActionState, MagicImmune, IsInvulnerable, IsPhysicalImmune, then the stats.
        TestAssert.Equal(Mask(Enumerable.Range(0, 14).ToArray()), turret.Sets[1].Mask);
        TestAssert.Equal(1800f, F(turret.Sets[1].Values[0]), "mHP");
        TestAssert.Equal(2000f, F(turret.Sets[1].Values[1]), "mMaxHP");
        TestAssert.Equal(7u, turret.Sets[1].Values[2], "ActionState");
        TestAssert.Equal(1u, turret.Sets[1].Values[4], "IsInvulnerable");
        TestAssert.Equal(150f, F(turret.Sets[1].Values[6]), "mBaseAttackDamage");
        TestAssert.Equal(40f, F(turret.Sets[1].Values[7]), "mArmor");
        TestAssert.Equal(Mask(4), Read150(Wire(CombatPackets.TurretProtectionFlags(Turret, 0, invulnerable: 1)[0], units)).Sets[1].Mask,
            "132 IsInvulnerable 12 -> 4");
    }

    [Check("protocol.150-replication-action-state-layout")]
    public static void ActionStateTakesThe150BitLayout()
    {
        // 150 inserted IsFleeing at bit 8 of the CharacterState word (debug print 0x923390): every 132 bit from 8 up is one higher.
        const uint Ghosted132 = 1u << 11, NoRender132 = 1u << 14, Suppressed132 = 1u << 8, Feared = 1u << 7;
        TestAssert.Equal(7u | Feared, Patch150Wire.ActionState150(7u | Feared), "bits 0-7 unchanged");
        TestAssert.Equal(1u << 9, Patch150Wire.ActionState150(Suppressed132), "Suppressed 8 -> 9");
        TestAssert.Equal(1u << 15, Patch150Wire.ActionState150(NoRender132), "NoRender 14 -> 15 (14 is Charmed in 150)");
        TestAssert.Equal(1u << 8 | 5u, Patch150Wire.ActionState150(Amberline.Simulation.Buffs.CharacterState.FleeingMark | 5u),
            "the server's flee mark -> IsFleeing 8");

        var units = Units();
        var minion = Read150(Wire(CombatPackets.MinionActionState(Minion, 7u | Ghosted132 | NoRender132), units));
        TestAssert.Equal(Mask(7), minion.Sets[1].Mask, "minion ActionState at 7");
        TestAssert.Equal(7u | 1u << 12 | 1u << 15, minion.Sets[1].Values[0], "Ghosted 12, NoRender 15");

        var hero = Read150(Wire(CombatPackets.HeroStats(Hero, new HeroStatsSnapshot(ActionState: 3u | Suppressed132), syncId: 7,
            currentHp: 420, currentMp: 250, level: 3, gold: 475, exp: 120, manaCosts: [50, 60, 70, 100]), units));
        TestAssert.Equal(3u | 1u << 9, hero.Sets[1].Values[0], "hero ActionState (set 1 bit 0)");

        var turret = Read150(Wire(CombatPackets.TurretStats(Turret, new TurretStatsSnapshot(Hp: 1800, Damage: 150, MaxHp: 2000)), units));
        TestAssert.Equal(7u, turret.Sets[1].Values[2], "turret ActionState (set 1 bit 2), a word below bit 8");
        // MagicImmune, next to it, is not a state word.
        TestAssert.Equal(0u, turret.Sets[1].Values[3]);
    }

    [Check("protocol.150-replication-buildings")]
    public static void BuildingsKeepSetOneAndReplicateTheirTargetability()
    {
        var units = Units();
        var packets = CombatPackets.BuildingStats(Nexus, 5500, CombatPackets.SFlagNontargetableEnemy, invulnerable: 1);
        // obj_HQ / obj_BarracksDampener set 1 (0x93b4c0): mHP 0, IsInvulnerable 1, as in 132 (0x874820).
        var stats = Read150(Wire(packets[0], units));
        TestAssert.Equal(Mask(0, 1), stats.Sets[1].Mask);
        TestAssert.Equal(5500f, F(stats.Sets[1].Values[0]));
        // Set 5 (0x925120 with 0x20): mIsTargetable 0, mIsTargetableToTeamFlags 1.
        var targetable = Read150(Wire(packets[1], units));
        TestAssert.Equal((byte)0x20, Wire(packets[1], new Patch150Units())[10]);
        TestAssert.Equal(Mask(0, 1), targetable.Sets[5].Mask);
        TestAssert.Equal(1u, targetable.Sets[5].Values[0]);
        TestAssert.Equal(CombatPackets.SFlagNontargetableEnemy, targetable.Sets[5].Values[1]);
    }

    [Check("protocol.150-replication-level-prop")]
    public static void LevelPropAiTargetabilityGoesToSetThree()
    {
        var units = Units();
        var create = new byte[181];
        create[0] = 0xDA;
        BinaryPrimitives.WriteUInt32LittleEndian(create.AsSpan(5), Prop);
        Patch150Wire.ToClient(3, create, units);
        // LevelPropAI set 3 (0xaf47778): bubbles, mMoveSpeed, mCrit, mIsTargetable 4, mIsTargetableToTeamFlags 5.
        var block = Read150(Wire(CombatPackets.UnitTargetableStatus(Prop, false, CombatPackets.SFlagNontargetableAll), units));
        TestAssert.Equal(Mask(4, 5), block.Sets[3].Mask);
        TestAssert.Equal(0u, block.Sets[3].Values[0]);

        // Branch 1 places a scene prop, no LevelPropAI: its net id stays unknown.
        var placed = (byte[])create.Clone();
        BinaryPrimitives.WriteUInt32LittleEndian(placed.AsSpan(5), Prop + 1);
        placed[0x34] = 1;
        Patch150Wire.ToClient(3, placed, units);
        TestAssert.Equal(0, Wire(CombatPackets.UnitTargetableStatus(Prop + 1, true, CombatPackets.SFlagTargetableToAll), units).Length);
    }

    [Check("protocol.150-replication-sync-ids")]
    public static void EveryBlockOfAUnitTakesAHigherSyncId()
    {
        var units = Units();
        // A stat block with the server's sync id 3, then two targetability changes with none: the client applies a set only when its
        // sync id rises (0x4bc9d1), so each conversion takes the next id, and the next stat block (server id 4) goes above them.
        TestAssert.Equal(3u, Read150(Wire(CombatPackets.MinionStats(Minion, 450, 12, 325, syncId: 3), units)).Sync);
        var first = Read150(Wire(CombatPackets.UnitTargetableStatus(Minion, false, CombatPackets.SFlagNontargetableAll), units));
        var second = Read150(Wire(CombatPackets.UnitTargetableStatus(Minion, true, CombatPackets.SFlagTargetableToAll), units));
        TestAssert.Equal(Mask(4, 5), first.Sets[3].Mask, "minion set 3 bits 4-5");
        TestAssert.Equal(4u, first.Sync);
        TestAssert.Equal(5u, second.Sync);
        TestAssert.Equal(6u, Read150(Wire(CombatPackets.MinionMovementSpeed(Minion, 330, syncId: 4), units)).Sync);
        TestAssert.Equal(9u, Read150(Wire(CombatPackets.MinionMovementSpeed(Minion, 330, syncId: 9), units)).Sync, "a higher id is kept");

        // The same block sent to a second client (one more pass) still rises.
        var packet = CombatPackets.TurretStats(Turret, 1800, 150, syncId: 2);
        TestAssert.Equal(2u, Read150(Wire(packet, units)).Sync);
        TestAssert.Equal(3u, Read150(Wire(packet, units)).Sync);
        var turretFirst = Read150(Wire(CombatPackets.TurretTargetableStatus(Turret, true, isProtected: false), units));
        var turretSecond = Read150(Wire(CombatPackets.TurretTargetableStatus(Turret, true, isProtected: true), units));
        TestAssert.True(turretSecond.Sync > turretFirst.Sync, "turret set 5: every conversion rises");
    }

    [Check("protocol.150-replication-empty-unit")]
    public static void AUnitWithOnlyDroppedFieldsIsNotSent()
    {
        var units = Units();
        // 132 hero set 2 (IsPhysicalImmune, IsMagicImmune) has no 150 table: the block would carry setMaps 0, which 0x9719cf asserts.
        var bytes = new byte[10 + 5 + 4 + 8];
        bytes[0] = 0xCD;
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(5), 1);
        bytes[9] = 1;
        bytes[10] = 0x04;
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(11), Hero);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(15), 0x3);
        TestAssert.True(Patch150Wire.ToClient(3, bytes, units) is null, "nothing left: not sent");
    }
}
