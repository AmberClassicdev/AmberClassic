using Amberline.Core;
using Amberline.Simulation;

namespace Amberline.Tests;

/// <summary>
/// 150: the type byte of the 0x62 (ApplyDamage) a cast spell's own DAMAGESOURCE_ATTACK hit goes out with. Trundle's Rabid Bite is cast in place of
/// the swing (TrundleTrollSmash: SkipNextAutoAttack, SpellCast TrundleQ) and its TargetExecute deals the bite as an attack hit: Riot's 1.0.0.150/151
/// replays send it as 0x0C (physical, attack bit; 156 of 166). Talon's Noxian Diplomacy, an attack override, stays 0x04 at Riot (41 of 48).
/// </summary>
public static partial class ChampionLiveRegressionChecks
{
    private static List<byte> DamageTypeBytes150(Match match, Entity hero, Entity foe)
    {
        var bytes = new List<byte>();
        foreach (var packet in match.Captures[0].Packets)
        {
            var plain = packet.Plaintext.ToArray(); if (plain.Length == 0) continue;
            if (!ReferenceEquals(_unitsOf150, match)) { _units150 = NewUnits150(match); _unitsOf150 = match; }
            var tr = Amberline.Network.Protocol.Patch150Wire.ToClient(packet.Channel, plain, _units150);
            if (tr is null || tr.Length != 18 || tr[0] != 0x62) continue;
            ReadOnlySpan<byte> b = tr;
            if (System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(b[6..]) == foe.NetId &&
                System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(b[10..]) == hero.NetId &&
                System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian(b[14..]) > 20.0f)
                bytes.Add(b[5]);
        }
        match.Clear();
        return bytes;
    }

    private static List<byte> FirstEmpoweredHitTypes150(string champion)
    {
        using var match = new Match(champion, Team.Order, ally: true, enemyChampion: "Annie");
        var hero = match.Hero(0); var annie = match.Hero(1);
        hero.Level = 18; annie.Level = 18;
        hero.SkillPoints = Math.Max(hero.SkillPoints, 1); match.Runtime.Spells.RankUp(hero, 0);
        if (hero.SpellRanks[0] < 1) hero.SpellRanks[0] = 1;
        foreach (var unit in new[] { hero, annie }) match.Runtime.HeroStats.Refresh(unit);
        match.Runtime.Tick(0.3);
        annie.Position = new Position2(hero.Position.X + 150.0, hero.Position.Z);
        annie.Health = annie.MaxHealth; hero.Mana = hero.MaxMana;
        match.Runtime.Tick(0.2); match.Runtime.Delivery.Flush(); match.Clear();
        TestAssert.True(Cast150(match, hero, 0, annie.Position, annie), "Q accepted");
        match.Runtime.Tick(0.3);
        Attack150(match, 0, annie);
        var bytes = new List<byte>();
        for (var t = 0; t < 30 && bytes.Count == 0; t++)
        {
            match.Runtime.Tick(1.0 / 30.0); match.Runtime.Delivery.Flush();
            bytes.AddRange(DamageTypeBytes150(match, hero, annie));
        }
        return bytes;
    }

    [Check("authored150.trundle-rabid-bite-hit-carries-the-attack-bit")]
    public static void TrundleBiteAttackBit()
    {
        var bytes = FirstEmpoweredHitTypes150("Trundle");
        TestAssert.True(bytes.Count >= 1, "the bite hits");
        TestAssert.Equal((byte)0x0C, bytes[0], $"Rabid Bite goes out as 0x0C, as Riot's (got {string.Join(",", bytes.Select(b => b.ToString("x2")))})");
    }

    /// <summary>Riot's cast answer of the bite (TrundleQ, extra slot 42) names 0.25 s and 1.0 s, 329 of 329 (150 to 152 replays), and its damage comes with it.</summary>
    [Check("authored150.trundle-rabid-bite-announces-its-cast-time-and-hits-at-once")]
    public static void TrundleBiteCastTime()
    {
        using var match = new Match("Trundle", Team.Order, ally: true, enemyChampion: "Annie");
        var hero = match.Hero(0); var annie = match.Hero(1);
        match.Runtime.Spells.RankUp(hero, 0);
        if (hero.SpellRanks[0] < 1) hero.SpellRanks[0] = 1;
        match.Runtime.Tick(0.3);
        annie.Position = new Position2(hero.Position.X + 150.0, hero.Position.Z);
        annie.Health = annie.MaxHealth; hero.Mana = hero.MaxMana;
        match.Runtime.Tick(0.2);
        TestAssert.True(Cast150(match, hero, 0, annie.Position, annie), "Q accepted");
        match.Runtime.Tick(0.3); match.Runtime.Delivery.Flush(); match.Clear();
        Attack150(match, 0, annie);
        var health = annie.Health;
        for (var t = 0; t < 45; t++)
        {
            match.Runtime.Tick(1.0 / 30.0); match.Runtime.Delivery.Flush();
            foreach (var packet in match.Captures[0].Packets)
            {
                var plain = packet.Plaintext.ToArray(); if (plain.Length == 0) continue;
                if (!ReferenceEquals(_unitsOf150, match)) { _units150 = NewUnits150(match); _unitsOf150 = match; }
                var tr = Amberline.Network.Protocol.Patch150Wire.ToClient(packet.Channel, plain, _units150);
                if (tr is null || tr.Length < 90 || tr[0] != 0xB2 || tr[^17] != 42) continue;
                TestAssert.Near(0.25, BitConverter.ToSingle(tr, tr.Length - 38), 1e-4, "the bite's cast time");
                TestAssert.Near(1.0, BitConverter.ToSingle(tr, tr.Length - 30), 1e-4, "the bite's total time");
                TestAssert.True(annie.Health < health, "the bite has landed with its cast answer");
                return;
            }
            match.Clear();
        }
        throw new InvalidOperationException("no cast answer of the bite");
    }

    [Check("authored150.talon-noxian-diplomacy-hit-has-no-attack-bit")]
    public static void TalonDiplomacyAttackBit()
    {
        var bytes = FirstEmpoweredHitTypes150("Talon");
        TestAssert.True(bytes.Count >= 1, "the empowered attack hits");
        TestAssert.Equal((byte)0x04, bytes[0], $"Noxian Diplomacy goes out as 0x04, as Riot's (got {string.Join(",", bytes.Select(b => b.ToString("x2")))})");
    }
}
