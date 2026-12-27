using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Scripting.BuildingBlocks;
using Amberline.Scripting.BuildingBlocks.Runtime;
using Amberline.Simulation;
using Amberline.Simulation.Spells;
using Amberline.Simulation.Spells.Bb;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// BuildingBlocks engine M3: Ryze plays from his shipped scripts in a production <c>MatchRuntime</c>. Every expected number is
/// read from the shipped files (the script tables through <see cref="BbScriptLoader"/>, the spell inibins through
/// <see cref="GameData"/>) and pinned a second time as the literal the two files agree on.
/// </summary>
public static class BbRyzeChecks
{
    // Batch 203: APBonusDamageToTowers and DisconnectTarget run from their shipped scripts now (a champion's CharOnActivate adds the first).
    // They stay in this list because the check counts the shared system buffs of the closure, not what the engine applies.
    private static readonly string[] SystemBuffs =
    [
        "APBonusDamageToTowers", "ChampionChampionDelta", "PositiveChampionDelta", "NegativeChampionDelta",
        "DisconnectTimer", "DisconnectTarget", "FortifyCheck", "FortifyBuff",
    ];

    // ------------------------------------------------------------------------------------------------------------
    // Closure, cast kinds, registration, packets
    // ------------------------------------------------------------------------------------------------------------

    [Check("scripting.bb-ryze-module-binds-the-shipped-closure")]
    public static void ModuleReadsTheClosureAndRunsEveryNativeOfItsHooks()
    {
        var module = new BbChampionModule("Ryze");
        var hero = new Entity { ChampionName = "Ryze" };
        TestAssert.Equal(["Overload", "RunePrison", "SpellFlux", "DesperatePower"],
            Enumerable.Range(0, 4).Select(slot => module.SpellName(hero, slot)).ToArray(), "spell names come from Ryze.inibin");
        TestAssert.Equal([5, 5, 5, 3], Enumerable.Range(0, 4).Select(slot => module.MaxRank(hero, slot)).ToArray(), "ranks");

        var closure = new BbScriptResolver(GameData.Default.Paths).Resolve("Ryze");
        TestAssert.Equal(0, closure.Diagnostics.Count, "the closure resolves cleanly");
        TestAssert.Equal(module.ScriptNames.Count, closure.ScriptNames.Count(), "the module loads the whole closure");
        // Port 150: 27 on the merged 1.0.0.150 data (26 on the 1.0.0.132 files; the count was already 27 before Ryze's 150 values). The list holds
        // SpellFluxMissile, the release's own Spell Flux bounce (Spells/SpellFluxMissile.lua, written for 150).
        TestAssert.Equal(27, closure.ScriptNames.Count(), "the Ryze closure is 27 scripts: " + string.Join(",", closure.ScriptNames.Order(StringComparer.Ordinal)));
        TestAssert.Equal(8, closure.ScriptNames.Count(name => SystemBuffs.Contains(name, StringComparer.OrdinalIgnoreCase)),
            "eight of the 16 scripts are the shared system buffs (batch 203: the engine runs APBonusDamageToTowers and DisconnectTarget from their shipped scripts)");
        var unbound = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var script in closure.Scripts.Where(item => !SystemBuffs.Contains(item.Name, StringComparer.OrdinalIgnoreCase)))
            foreach (var (hook, block) in script.Script.Walk())
                if (hook != BbScript.PreLoadHook && hook != "CharOnDisconnect" &&
                    BbNativeCatalog.OwnerOf(block.Function) is not null && !BbNativeHandlers.IsBound(block.Function))
                    unbound.Add($"{script.Name}:{hook}:{block.Function}");
        TestAssert.Equal(0, unbound.Count, "every native a Ryze hook runs is bound: " + string.Join(", ", unbound));
    }

    [Check("scripting.bb-cast-type-and-chain-parameters-come-from-the-shipped-data")]
    public static void CastTypeDecidesTheFlightAndTheScriptNamesTheChain()
    {
        // The client builds a flying missile only for CastType 1 (missile), 2 (chain) and 3 (line); CastType 0 runs the effect at
        // once (the cast-and-serve routine), whatever MissileSpeed the inibin lists.
        // 132 RicochetAttack.inibin MissileSpeed is 1100 (126: 900). Port 150: Spell Flux reads its 1.0.0.150 record (MissileSpeed 1000, V1.0.0.139
        // "Projectile speed reduced.") and its cast type, 1: a homing missile whose bounces are SpellFluxMissile casts (Spells/SpellFlux.lua).
        var expected = new (string Spell, int CastType, double Speed)[]
        {
            ("Overload", 1, 1400.0), ("RunePrison", 0, 500.0), ("SpellFlux", 1, 1000.0), ("DesperatePower", 0, 1200.0),
            ("Imbue", 0, 1200.0), ("Dazzle", 1, 1400.0), ("JudicatorReckoning", 1, 1301.4), ("JudicatorDivineBlessing", 0, 20.0),
            ("RicochetAttack", 2, 1100.0), ("SpiralBladeMissile", 3, 1350.0),
        };
        foreach (var (spell, castType, speed) in expected)
        {
            var data = GameData.Default.Spell(spell, 1);
            TestAssert.Equal(castType, BbChampionModule.CastType(data), $"{spell} CastType");
            TestAssert.Near(speed, data.MissileSpeed, 0.05, $"{spell} MissileSpeed");
        }

        // Port 150: Spell Flux's written script has no chain table (its bounces are SpellFluxMissile casts).
        TestAssert.True(BbChainParameters.Read(Script("SpellFlux")) is null, "SpellFlux has no chain");
        TestAssert.Near(375.0, BbChainParameters.BounceRadius(GameData.Default.Spell("SpellFlux", 1)), 1e-9, "SpellFlux.inibin BounceRadius (the 150 record, unused)");
        var ricochet = BbChainParameters.Read(Script("RicochetAttack"))!;
        // 132 RicochetAttack.luaobj MaximumHits is six at every rank (126: 2, 3, 4, 5, 6 by rank).
        TestAssert.Equal([6.0, 6.0, 6.0, 6.0, 6.0], ricochet.MaximumHits.ToArray(), "RicochetAttack.luaobj MaximumHits");
        TestAssert.True(!ricochet.CanHitCaster && !ricochet.CanHitSameTarget && !ricochet.CanHitSameTargetConsecutively, "RicochetAttack chain flags");
        TestAssert.True(BbChainParameters.Read(Script("Overload")) is null, "a spell without the table has no chain");
    }

    [Check("scripting.bb-chain-missile-sync-matches-the-client-struct")]
    public static void ChainMissileSyncPacketHasTheClientsLayout()
    {
        // ChainMissileSync: cmd, FromID, int size, owner, 32 target slots (141 bytes), the layout
        // the spell caster's chain-missile setter copies, and the patch-126 enum value ChainMissileSync = 0x6F.
        // The sender is the missile (the obj_SpellChainMissile registers for packets from its
        // own net ID, through its getter and handler); the owner is the caster.
        var packet = Amberline.Network.Protocol.SpellPackets.ChainMissileSync(0x40030007u, 0x40000001u,
            [0x40000002u, 0x40000001u, 0x40000002u]);
        var bytes = packet.Plaintext.Span;
        TestAssert.Equal(141, bytes.Length, "sizeof(ChainMissileSync)");
        TestAssert.Equal((byte)0x70, bytes[0], "opcode");
        TestAssert.Equal(0x40030007u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(bytes[1..]), "sender (FromID) is the missile");
        TestAssert.Equal(3, System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(bytes[5..]), "target count at +5");
        TestAssert.Equal(0x40000001u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(bytes[9..]), "owner at +9");
        TestAssert.Equal(0x40000002u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(bytes[13..]), "first target at +13 (0xD)");
        TestAssert.Equal(0x40000001u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(bytes[17..]), "second target");
        TestAssert.Equal(0u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(bytes[25..]), "unused slots are zero");
        TestAssert.True(packet.Reliability == Amberline.Network.Protocol.LeaguePacketReliability.Reliable, "reliable");
    }

    /// <summary>
    /// Port 150: Spell Flux's bounces are SpellFluxMissile casts (ExtraSpell2), each a missile of its own that leaves the unit just hit when the
    /// hit lands, as Riot's 1.0.0.151 server sent them (653 SpellFluxMissile replications at speed 1000); no chain list (ChainMissileSync) is sent.
    /// A lone enemy 300 from Ryze: Foe, Ryze, Foe, Ryze, Foe, four bounces.
    /// </summary>
    [Check("scripting.bb-ryze-e-bounces-are-spell-flux-missiles-from-the-unit-hit")]
    public static void SpellFluxBouncesAreMissilesOfTheirOwn()
    {
        using var match = new Match("Ryze");
        match.Learn(1);
        var wire = Observe(match, Team.Order, match.Hero);
        match.Advance(0.3);
        match.Refill();
        wire.Packets.Clear();
        TestAssert.True(match.Cast(2, match.Foe), "E cast");
        match.Advance(2.5);
        var packets = wire.Packets;
        TestAssert.Equal(0, packets.Count(item => item.Packet.Plaintext.Span[0] == 0x70), "no chain list");
        var hash = SpellSystem.ProtocolHash("SpellFluxMissile");
        var bounces = packets.Where(item => item.Packet.Plaintext.Span[0] == 0x41 && item.Packet.Plaintext.Length >= 0x68 &&
            System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(item.Packet.Plaintext.Span[0x64..]) == hash).ToArray();
        TestAssert.Equal(4, bounces.Length, "four bounces, each a SpellFluxMissile");
        var foeHits = HitsOn(match, "Foe");
        TestAssert.Equal(3, foeHits.Count, "the Foe is hit on hops one, three and five");
        TestAssert.Near(foeHits[0].At, bounces[0].At, 0.05, "the first bounce leaves when the first hit lands");
        var start = bounces[0].Packet.Plaintext.Span;
        var x = System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian(start[5..]);
        TestAssert.Near(match.Foe.Position.X, x, 5.0, "from the unit hit");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    // The chain planner with the 1.0.0.132 SpellFlux.luaobj's table and record (port 150: Spell Flux itself no longer flies a chain, but the planner
    // serves Fiddlesticks's Dark Wind and the other chains).
    [Check("scripting.bb-ryze-chain-hops-follow-the-parameters")]
    public static void TheChainBouncesToTheNearestAllowedUnitAndBackToTheCaster()
    {
        using var match = new Match("Ryze");
        var data = GameData.Default.Spell("SpellFlux", 1);
        var flags = BbSpellTargeting.Names(BbSpellTargeting.Flags(data));
        // The 1.0.0.132 SpellFlux.luaobj's table: MaximumHits 5, CanHitCaster, CanHitSameTarget, not consecutively.
        var parameters = new BbChainParameters([5.0, 5.0, 5.0, 5.0, 5.0], true, true, false);
        string Chain(Entity first) => string.Join(",", parameters.Build(match.Runtime.Spells, match.Hero, first, data, 1, flags)
            .Select(unit => unit.NetId == match.Hero.NetId ? "Ryze" : unit.NetId == match.Foe.NetId ? "Foe" : unit.Name));

        // One enemy with Ryze 300 away (inside 375): the orb goes back and forth between them, five hits in all.
        TestAssert.Equal("Foe,Ryze,Foe,Ryze,Foe", Chain(match.Foe), "a lone enemy bounces to Ryze and back");
        // Ryze out of reach (500 > 375): nothing else to hit, the chain stops after the first.
        match.Hero.Position = new Position2(6800, 7000);
        TestAssert.Equal("Foe", Chain(match.Foe), "no unit within the bounce radius ends the chain");
        match.Hero.Position = new Position2(7000, 7000);

        // Two enemies: the orb takes the new one, then (the same unit twice in a row is not allowed, an earlier one again is) Ryze, within reach of
        // the Foe, before an enemy is hit a second time (batch 938: a new unit, then the caster, then a repeat).
        Enemy(match, "Minion", new Position2(7500, 7000));
        TestAssert.Equal("Foe,Minion,Foe,Ryze,Foe", Chain(match.Foe), "two enemies, then Ryze before a second repeat");
        // Friends and enemies beyond the radius are not hops.
        match.Ally.Position = new Position2(7350, 7000);
        Enemy(match, "FarMinion", new Position2(7300, 7600));
        TestAssert.Equal("Foe,Minion,Foe,Ryze,Foe", Chain(match.Foe), "an ally and a unit beyond 375 are not hops");
        // A dead unit is not a hop (Ryze steps up so that he is the only unit left within reach of the minion).
        match.Foe.Health = 0.0;
        match.Foe.Alive = false;
        match.Hero.Position = new Position2(7300, 7000);
        TestAssert.Equal("Minion,Ryze,Minion,Ryze,Minion", Chain(match.Runtime.World.Entities.Values.First(unit => unit.Name == "Minion")),
            "a dead unit is skipped and the orb returns to Ryze");
    }

    [Check("scripting.bb-ryze-cast-packets-pass-the-four-client-gates")]
    public static void CastPacketsCarryNamesTimesCostsAndTargets()
    {
        using var match = new Match("Ryze");
        match.Learn(1);
        var spells = GameData.Default.Champion("Ryze").SpellNames;
        TestAssert.Equal(["Overload", "RunePrison", "SpellFlux", "DesperatePower"], spells.ToArray(), "slot names");
        var snapshot = match.Runtime.HeroStats.Snapshot(match.Hero);
        // Port 150: the 1.0.0.150 records (Overload 60, V1.0.0.139 "Mana cost reduced to 60 from 70.").
        TestAssert.Equal([60.0, 80.0, 60.0, 0.0], snapshot.ManaCosts.ToArray(), "rank-one mana costs from the spell inibins");
        TestAssert.True(snapshot.CanCastBits1 == uint.MaxValue && snapshot.CanCastBits2 == uint.MaxValue, "cast bits are open");
        var expectedCooldown = new[] { 3.5, 14.0, 14.0, 70.0 };
        var expectedCost = new[] { 60.0, 80.0, 60.0, 0.0 };
        var targets = new Entity?[] { match.Foe, match.Foe, match.Foe, null };
        // Overload and Spell Flux (CastType 1) fly a missile; Rune Prison (0) and Desperate Power (0) do not.
        var missile = new[] { true, false, true, false };
        for (var slot = 0; slot < 4; slot++)
        {
            match.Refill();
            var before = match.Log.Casts.Count;
            TestAssert.True(match.Cast(slot, targets[slot]), $"{spells[slot]} is accepted");
            TestAssert.Equal(before + 1, match.Log.Casts.Count, $"{spells[slot]} announces exactly one cast");
            var cast = match.Log.Casts[^1];
            var data = GameData.Default.Spell(spells[slot], slot == 3 ? 3 : 5);
            TestAssert.Equal(SpellSystem.ProtocolHash(spells[slot]), cast.SpellHash, $"{spells[slot]} hash");
            TestAssert.Equal((byte)slot, cast.Slot, $"{spells[slot]} slot");
            TestAssert.Equal(1, cast.Rank, $"{spells[slot]} rank");
            TestAssert.Equal(match.Hero.NetId, cast.CasterNetId, $"{spells[slot]} caster");
            TestAssert.Near(expectedCost[slot], cast.ManaCost, 1e-6, $"{spells[slot]} mana cost");
            TestAssert.Near(expectedCooldown[slot], cast.Cooldown, 1e-6, $"{spells[slot]} cooldown");
            TestAssert.True(cast.DesignerTotalTime > 0.0, $"{spells[slot]} designer total time {cast.DesignerTotalTime}");
            TestAssert.Near(data.CastDelay, cast.DesignerCastTime, 1e-6, $"{spells[slot]} designer cast time is the data's");
            TestAssert.Near(data.TotalTime, cast.DesignerTotalTime, 1e-6, $"{spells[slot]} designer total time is the data's");
            // Port 150: Spell Flux (CastType 1) names its first unit; its bounces are SpellFluxMissile casts, with no chain list.
            TestAssert.Equal(targets[slot] is null ? 0 : 1, cast.Targets.Count, $"{spells[slot]} target list");
            if (targets[slot] is { } target) TestAssert.Equal(target.NetId, cast.Targets[0].NetId, $"{spells[slot]} names its target");
            TestAssert.Equal(0, match.Log.ChainSyncs.Count(item => item.Missile == cast.MissileNetId), $"{spells[slot]}: no list with the cast");
            TestAssert.Equal(missile[slot], cast.MissileNetId != 0u, $"{spells[slot]} missile");
            match.Advance(1.0);
            var syncs = match.Log.ChainSyncs.Where(item => item.Missile == cast.MissileNetId).ToArray();
            TestAssert.Equal(0, syncs.Length, $"{spells[slot]} is not a chain");
        }
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    // ------------------------------------------------------------------------------------------------------------
    // Q Overload
    // ------------------------------------------------------------------------------------------------------------

    [Check("scripting.bb-ryze-q-overload-damages-and-the-passive-trims-the-others")]
    public static void OverloadDamagesByRankAndManaAndArcaneMasteryTrimsTheOtherCooldowns()
    {
        var overload = Script("Overload");
        var damage = ByLevel("Overload", "TargetExecute", "BaseDamage");
        var data = GameData.Default.Spell("Overload", 5);
        // Port 150 (BbScriptOverrides.Line150.OtoR.RyzeRammus.cs, V1.0.0.134 and V1.0.0.139): base 60-160, 6.5% of maximum mana, 0.4 AP.
        TestAssert.Equal([60.0, 85.0, 110.0, 135.0, 160.0], damage, "Overload.luaobj BaseDamage");
        var blocks = Blocks(overload, "TargetExecute").ToArray();
        TestAssert.Near(0.065, blocks.First(block => block.Function == "BBMath" && block.Text("DestVar") == "BonusDamage").Number("Src2Value")!.Value,
            1e-12, "Overload.luaobj maximum-mana ratio");
        var apply = blocks.First(block => block.Function == "BBApplyDamage");
        TestAssert.Near(0.4, apply.Number("SpellDamageRatio")!.Value, 1e-12, "Overload.luaobj ability power ratio");
        TestAssert.Near(0.4, data.Coefficient, 1e-6, "Overload.inibin Coefficient agrees");
        for (var rank = 1; rank <= 5; rank++) TestAssert.Near(6.5, data.EffectNumber(3, rank), 1e-6, $"Overload.inibin Effect3 rank {rank} is the mana ratio");
        for (var rank = 1; rank <= 5; rank++) TestAssert.Equal(damage[rank - 1], data.EffectNumber(1, rank), $"Overload.inibin Effect1 rank {rank}");
        TestAssert.Equal([3.5, 3.5, 3.5, 3.5, 3.5], data.Cooldowns.ToArray(), "Overload cooldowns");
        TestAssert.Equal([60.0, 60.0, 60.0, 60.0, 60.0], data.ManaCosts.ToArray(), "Overload mana costs");
        TestAssert.Near(650.0, data.CastRange, 1e-9, "Overload.inibin CastRange (the base entry)");
        for (var rank = 1; rank <= 5; rank++)
            TestAssert.Near(650.0, data.CastRangeAt(rank), 1e-9, $"Overload.inibin CastRange{rank} is what the client reaches at rank {rank}");

        using var match = new Match("Ryze");
        match.GiveAbilityPower();
        match.Learn(3);
        var ap = match.Hero.AbilityPower;
        var maxMana = match.Hero.MaxMana;
        match.Refill();
        match.Hero.SpellCooldowns[1] = 10.0;
        match.Hero.SpellCooldowns[2] = 6.5;
        match.Hero.SpellCooldowns[3] = 0.5;
        var spellBlock = match.Foe.SpellBlock;
        var mana = match.Hero.Mana;
        TestAssert.True(match.Cast(0, match.Foe), "Q cast");
        // Batch 340: the cast frame pays (DoCast_ClientAndServer -> ApplyCostsOfSpell), not the press (checked after the flight below).
        TestAssert.Near(mana, match.Hero.Mana, 1e-6, "the press spends nothing");
        // Arcane Mastery (BuffOnSpellCast): every other slot with a cooldown running loses one second; the cast slot is untouched.
        TestAssert.Near(9.0, match.Hero.SpellCooldowns[1], 1e-6, "W cooldown 10 -> 9");
        TestAssert.Near(5.5, match.Hero.SpellCooldowns[2], 1e-6, "E cooldown 6.5 -> 5.5");
        TestAssert.Near(0.0, match.Hero.SpellCooldowns[3], 1e-6, "R cooldown 0.5 stops at zero");
        TestAssert.Near(0.0, match.Hero.SpellCooldowns[0], 1e-6, "Q's own cooldown waits for its cast frame");
        var flightStart = match.Now;
        match.Advance(0.1);
        TestAssert.Equal(0, HitsOn(match, "Foe").Count, "nothing lands before the windup and the flight");
        match.Advance(0.7);
        TestAssert.Near(mana - 60.0, match.Hero.Mana, 1.5, "60 mana, spent at the cast frame (regeneration allowed)");
        TestAssert.Near(3.5, match.Hero.SpellCooldowns[0] + 0.8 - match.CastFrameOf(0), Step + 1e-6, "Q keeps its own 3.5 s from the cast frame");
        var hits = HitsOn(match, "Foe");
        TestAssert.Equal(1, hits.Count, "the Foe is hit once");
        var raw = damage[2] + 0.065 * maxMana + 0.4 * ap;
        NearF32(raw, hits[0].Raw, "rank 3: 110 + 6.5% of maximum mana + 0.4 AP");
        NearF32(Mitigated(raw, spellBlock), hits[0].Dealt, "Overload's damage is magic: mitigated by the spell block");
        TestAssert.True(hits[0].Kind == "Spell", "damage source SPELL");
        var arrival = data.CastDelay + 300.0 / 1400.0;
        TestAssert.Near(arrival, hits[0].At - flightStart, 0.1, "the missile lands after the windup plus 300 / 1400");
        TestAssert.True(match.Log.Effects.Any(line => line.Contains("overload_tar.troy", StringComparison.OrdinalIgnoreCase)), "the impact effect");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    [Check("scripting.bb-ryze-q-ranks-add-the-overload-cooldown-reduction")]
    public static void EveryQRankReplacesTheOverloadBuffWithItsCooldownReduction()
    {
        var bonus = ByLevel("Overload", "OnBuffActivate", "CooldownBonus");
        TestAssert.Equal([-0.02, -0.04, -0.06, -0.08, -0.1], bonus, "Overload.luaobj CooldownBonus");
        var data = GameData.Default.Spell("Overload", 5);
        for (var rank = 1; rank <= 5; rank++)
            TestAssert.Near(2.0 * rank, data.EffectNumber(2, rank), 1e-9, $"Overload.inibin Effect2 rank {rank} is the cooldown reduction in percent");

        using var match = new Match("Ryze");
        match.Hero.SkillPoints = 10;
        TestAssert.True(Buff(match.Hero, "Overload") is null, "no Overload buff before the first rank");
        TestAssert.True(match.Runtime.Combat.AwardHeroProgress(match.Hero, 0.0, 100000.0), "experience");
        for (var rank = 1; rank <= 5; rank++)
        {
            TestAssert.True(match.Runtime.Spells.RankUp(match.Hero, 0), $"Q rank {rank}");
            match.Advance(0.1);
            TestAssert.True(Buff(match.Hero, "Overload") is { Type: BuffType.Internal }, $"rank {rank}: CharOnLevelUpSpell added the Overload buff");
            TestAssert.Equal(1, match.Hero.Buffs.Count(buff => buff.Name == "Overload"), "REPLACE_EXISTING keeps one buff");
            TestAssert.Near(bonus[rank - 1], match.Hero.CooldownMod, 1e-9, $"rank {rank}: cooldown modifier");
        }
        match.Hero.SpellRanks[1] = 1;
        match.Refill();
        TestAssert.True(match.Cast(1, match.Foe), "W cast with the reduction");
        // Batch 340: the cooldown starts at the cast frame (CastFrameOf; 0 for an instacast).
        match.Advance(match.CastFrameOf(1));
        TestAssert.Near(14.0 * 0.9, match.Hero.SpellCooldowns[1], Step + 1e-6, "ten percent off the 14 s Rune Prison");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    // ------------------------------------------------------------------------------------------------------------
    // W Rune Prison
    // ------------------------------------------------------------------------------------------------------------

    [Check("scripting.bb-ryze-w-rune-prison-roots-and-damages")]
    public static void RunePrisonRootsForItsDurationAndDamages()
    {
        var damage = ByLevel("RunePrison", "TargetExecute", "BaseDamage");
        TestAssert.Equal([60.0, 95.0, 130.0, 165.0, 200.0], damage, "RunePrison.luaobj BaseDamage");
        var buffAdd = Blocks(Script("RunePrison"), "TargetExecute").First(block => block.Function == "BBSpellBuffAdd");
        var duration = Table(buffAdd, "DurationByLevel");
        // Port 150 (V1.0.0.139): 0.75 / 1 / 1.25 / 1.5 / 1.75 s and 4.5% of maximum mana.
        TestAssert.Equal([0.75, 1.0, 1.25, 1.5, 1.75], duration, "RunePrison.luaobj DurationByLevel");
        var data = GameData.Default.Spell("RunePrison", 5);
        for (var rank = 1; rank <= 5; rank++)
        {
            // Rank two's duration (1) is stored in the inibin's boolean section; the effect table reads it as 1.
            TestAssert.Equal(duration[rank - 1], data.EffectNumber(1, rank), $"RunePrison.inibin Effect1 rank {rank} is the duration");
            TestAssert.Near(4.5, data.EffectNumber(3, rank), 1e-6, $"RunePrison.inibin Effect3 rank {rank} is the mana ratio");
            TestAssert.Equal(damage[rank - 1], Amberline.Simulation.Spells.Champions.ChampionSpellSupport.RawNumber(data, $"SpellData*Effect2Level{rank}Amount", -1.0),
                $"RunePrison.inibin Effect2 rank {rank} is the damage");
        }
        TestAssert.Near(0.6, data.Coefficient, 1e-6, "RunePrison.inibin Coefficient");
        TestAssert.Equal([80.0, 90.0, 100.0, 110.0, 120.0], data.ManaCosts.ToArray(), "RunePrison mana costs");
        TestAssert.Near(625.0, data.CastRange, 1e-9, "RunePrison range");

        using var match = new Match("Ryze");
        match.GiveAbilityPower();
        match.Learn(4);
        var ap = match.Hero.AbilityPower;
        var maxMana = match.Hero.MaxMana;
        match.Refill();
        var spellBlock = match.Foe.SpellBlock;
        TestAssert.True(match.CanCast(1, match.Foe).Allowed, "an enemy in range is a legal target");
        TestAssert.True(match.CanCast(1, match.Ally).Failure == SpellCastFailure.Target, "an ally is not (AffectEnemies only)");
        // Batch 939: the root lands at the cast frame and holds to the first step at or past the shipped duration (2 s = 60 steps at 132's rank 4;
        // port 150's rank 4 is 1.5 s, 45 steps),
        // and the enemy can move again in the step it ends. Batch 906 (a timer set in a step is not counted in that step) made the 1.25, 1.5,
        // 1.75 and 2 s roots hold one step longer: 38, 45, 53 and 60 steps (before: 37, 44, 52 and 59, each short of the shipped time but 1 s).
        // The old end sample, a fixed 60 steps after the rank-4 cast, was the step the root used to end in.
        var castFrame = (int)Math.Ceiling(match.CastFrameOf(1) / Step - 1e-9);
        TestAssert.True(match.Cast(1, match.Foe), "W cast");
        var landed = StepsUntil(match, () => Buff(match.Foe, "RunePrison") is not null, 90);
        TestAssert.Equal(castFrame, landed, "rank 4: the root lands at the cast frame (none during the windup)");
        var buff = Buff(match.Foe, "RunePrison");
        TestAssert.True(buff is { Type: BuffType.Net }, "the Net buff named after the spell is on the enemy: " + Names(match.Foe));
        TestAssert.True(buff!.Payload.MovementDisabled, "SetCanMove(false) holds the enemy in place");
        TestAssert.Near(duration[3], buff.TimerSpan, 1e-6, "rank 4: the root's timer starts at 1.5 seconds");
        var hits = HitsOn(match, "Foe");
        TestAssert.Equal(1, hits.Count, "one hit");
        var raw = damage[3] + 0.045 * maxMana + 0.6 * ap;
        NearF32(raw, hits[0].Raw, "rank 4: 165 + 4.5% of maximum mana + 0.6 AP");
        NearF32(Mitigated(raw, spellBlock), hits[0].Dealt, "magic damage");
        TestAssert.True(match.Log.Assists.Any(line => line.Contains("Ryze->Foe", StringComparison.Ordinal)), "assist marker on the enemy");
        TestAssert.True(match.Log.Effects.Any(line => line.Contains("RunePrison_tar.troy", StringComparison.OrdinalIgnoreCase)), "the rune effect");
        TestAssert.True(StepsUntil(match, () => Buff(match.Foe, "RunePrison") is null, 150) > 0, "the root ends");
        var lands = new List<int>();
        var holds = new List<int>();
        var walks = new List<bool>();
        for (var rank = 1; rank <= 5; rank++)
        {
            match.Hero.SpellRanks[1] = rank;
            match.Refill();
            TestAssert.True(match.Cast(1, match.Foe), $"rank {rank}: W cast");
            lands.Add(StepsUntil(match, () => Buff(match.Foe, "RunePrison") is not null, 90));
            holds.Add(StepsUntil(match, () => Buff(match.Foe, "RunePrison") is null, 150));
            walks.Add(!match.Foe.AnyBuffOrStatus(held => held.Payload.MovementDisabled));
        }
        TestAssert.Equal(string.Join(' ', Enumerable.Repeat(castFrame, 5)), string.Join(' ', lands), "ranks 1-5: the root lands at the cast frame (steps)");
        // 1.0.0.150: the root ends on the foe's pass, the first one at or past its end (up to 8 steps later, Riot replays).
        var firstSteps = duration.Select(seconds => (int)Math.Ceiling(seconds / Step - 1e-9)).ToArray();
        TestAssert.True(holds.Zip(firstSteps).All(pair => pair.First >= pair.Second && pair.First <= pair.Second + 8),
            $"ranks 1-5: steps the root holds, to the foe's first pass at or past 0.75, 1, 1.25, 1.5 and 1.75 s ({string.Join(' ', firstSteps)} + up to 8): {string.Join(' ', holds)}");
        TestAssert.True(walks.All(free => free), "the enemy can move in the step each root ends");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    /// <summary>Steps one server step at a time until <paramref name="done"/> holds; the number of steps taken, or -1 after <paramref name="limit"/>.</summary>
    private static int StepsUntil(Match match, Func<bool> done, int limit)
    {
        for (var step = 1; step <= limit; step++)
        {
            match.Advance(Step);
            if (done()) return step;
        }
        return -1;
    }

    // ------------------------------------------------------------------------------------------------------------
    // E Spell Flux
    // ------------------------------------------------------------------------------------------------------------

    [Check("scripting.bb-ryze-e-spell-flux-bounces-damages-and-shreds-resistance")]
    public static void SpellFluxHitsEveryHopOnceAndShredsMagicResistance()
    {
        // Port 150: Spells/SpellFlux.lua reads its numbers from the record (Effect1 damage, Effect2 the resistance shred).
        double[] damage = [50.0, 70.0, 90.0, 110.0, 130.0];
        double[] shred = [-12.0, -15.0, -18.0, -21.0, -24.0];
        var data = GameData.Default.Spell("SpellFlux", 5);
        for (var rank = 1; rank <= 5; rank++)
        {
            TestAssert.Equal(damage[rank - 1], data.EffectNumber(1, rank), $"SpellFlux.inibin Effect1 rank {rank}");
            TestAssert.Equal(-shred[rank - 1], data.EffectNumber(2, rank), $"SpellFlux.inibin Effect2 rank {rank} is the resistance shred");
        }
        TestAssert.Near(0.35, data.Coefficient, 1e-6, "SpellFlux.inibin Coefficient");
        // Port 150: the 1.0.0.150 record: 60 / 70 / 80 / 90 / 100 mana, 1% mana ratio (the numbers Spells/SpellFlux.lua reads).
        TestAssert.Equal([60.0, 70.0, 80.0, 90.0, 100.0], data.ManaCosts.ToArray(), "SpellFlux mana costs");
        for (var rank = 1; rank <= 5; rank++) TestAssert.Near(1.0, data.EffectNumber(3, rank), 1e-9, $"SpellFlux.inibin Effect3 rank {rank} is the mana ratio");
        TestAssert.Equal([14.0, 14.0, 14.0, 14.0, 14.0], data.Cooldowns.ToArray(), "SpellFlux cooldowns");

        // A lone enemy 300 from Ryze: Foe, Ryze, Foe, Ryze, Foe. The Foe is hit three times, Ryze none (the script skips the caster).
        using var match = new Match("Ryze");
        match.GiveAbilityPower();
        match.Learn(2);
        var ap = match.Hero.AbilityPower;
        var maxMana = match.Hero.MaxMana;
        match.Refill();
        var spellBlock = match.Foe.SpellBlock;
        TestAssert.True(match.Cast(2, match.Foe), "E cast");
        var cast = match.Now;
        match.Advance(0.1);
        TestAssert.Equal(0, HitsOn(match, "Foe").Count, "nothing lands during the windup");
        match.Advance(2.0);
        var hits = HitsOn(match, "Foe");
        TestAssert.Equal(3, hits.Count, "the Foe is hit on hops one, three and five");
        TestAssert.Equal(0, HitsOn(match, "Ryze").Count, "Ryze takes nothing from his own orb");
        var raw = damage[1] + 0.01 * maxMana + 0.35 * ap;
        foreach (var hit in hits)
        {
            NearF32(raw, hit.Raw, "rank 2: 70 + 1% of maximum mana + 0.35 AP on every hop (V1.0.0.139, Spells/SpellFlux.lua)");
            TestAssert.True(hit.Kind == "SpellAoe", "damage source SPELLAOE");
        }
        // The first hit already meets the shred (the buff is added before the damage): 15 less magic resistance for the first hit.
        NearF32(Mitigated(raw, spellBlock + shred[1]), hits[0].Dealt, "the first hop is mitigated by the shredded resistance");
        NearF32(Mitigated(raw, spellBlock + shred[1]), hits[2].Dealt, "so is the last (the shred renews, it does not stack)");
        var leg = 300.0 / 1000.0;
        TestAssert.Near(data.CastDelay + leg, hits[0].At - cast, 0.1, "the orb reaches the first unit after the windup plus 300 / 1000");
        TestAssert.Near(2.0 * leg, hits[1].At - hits[0].At, 0.1, "and the next Foe hit comes after a leg to Ryze and one back");
        TestAssert.Near(2.0 * leg, hits[2].At - hits[1].At, 0.1, "again");
        // 132 SpellFlux.luaobj adds its buff as BUFF_Shred (126: BUFF_CombatDehancer). The add names no BuffName, so the buff is the script's
        // own name, SpellFlux; the BuffName global "Spell Flux" (the same in 126) is the display name.
        TestAssert.True(Buff(match.Foe, "SpellFlux") is { Type: BuffType.Shred }, "the shred buff is named after the spell");
        TestAssert.Near(spellBlock + shred[1], match.Foe.SpellBlock, 1e-6, "spell block -15 for the duration");
        TestAssert.Equal(1, match.Log.Effects.Count(line => line.Contains("SpellFlux_tar2.troy", StringComparison.OrdinalIgnoreCase)),
            "the hit effect plays on the first unit alone, as Riot's server sent it");
        match.Advance(5.0);
        TestAssert.True(Buff(match.Foe, "SpellFlux") is null, "the shred ends after five seconds");
        TestAssert.Near(spellBlock, match.Foe.SpellBlock, 1e-6, "resistance restored");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    [Check("scripting.bb-ryze-e-spell-flux-alternates-between-two-enemies-and-survives-a-death")]
    public static void SpellFluxAlternatesAndCarriesOnPastADeadUnit()
    {
        using var match = new Match("Ryze");
        match.Learn(1);
        var minion = Enemy(match, "Minion", new Position2(7500, 7000));
        match.Refill();
        TestAssert.True(match.Cast(2, match.Foe), "E cast");
        TestAssert.Equal(1, match.Log.Casts[^1].Targets.Count, "the cast names the first unit only");
        match.Advance(1.7);
        // Port 150: each bounce goes to the closest enemy other than the unit just hit (Riot's ABABA), so the minion 200 away is preferred to
        // Ryze 300 away: Foe, Minion, Foe, Minion, Foe.
        TestAssert.Equal(3, HitsOn(match, "Foe").Count, "the Foe is hit three times");
        TestAssert.Equal(2, HitsOn(match, "Minion").Count, "the minion twice");
        TestAssert.Equal(0, HitsOn(match, "Ryze").Count, "Ryze never");

        // A unit that dies before the first hit is never picked: the bounces go to Ryze and back (Foe, Ryze, Foe, Ryze, Foe).
        match.Refill();
        match.Advance(15.0);
        match.Refill();
        var before = HitsOn(match, "Minion").Count;
        TestAssert.True(match.Cast(2, match.Foe), "second E cast");
        match.Advance(0.2);
        minion.Health = 0.0;
        minion.Alive = false;
        match.Advance(2.0);
        TestAssert.Equal(before, HitsOn(match, "Minion").Count, "a dead unit takes no hit");
        TestAssert.Equal(3 + 3, HitsOn(match, "Foe").Count, "the later hops on the Foe still land");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    // ------------------------------------------------------------------------------------------------------------
    // R Desperate Power
    // ------------------------------------------------------------------------------------------------------------

    [Check("scripting.bb-ryze-r-desperate-power-gives-spell-vamp-and-widens-the-spells")]
    public static void DesperatePowerAddsSpellVampAndAnAreaToEverySpell()
    {
        var vamp = ByLevel("DesperatePower", "TargetExecute", "Vamp");
        TestAssert.Equal([0.15, 0.2, 0.25], vamp, "DesperatePower.luaobj Vamp");
        var duration = Table(Blocks(Script("DesperatePower"), "TargetExecute").First(block => block.Function == "BBSpellBuffAdd"), "DurationByLevel");
        TestAssert.Equal([5.0, 6.0, 7.0], duration, "DesperatePower.luaobj DurationByLevel");
        var data = GameData.Default.Spell("DesperatePower", 3);
        for (var rank = 1; rank <= 3; rank++)
        {
            TestAssert.Equal(vamp[rank - 1] * 100.0, data.EffectNumber(2, rank), $"DesperatePower.inibin Effect2 rank {rank}");
            TestAssert.Equal(duration[rank - 1], data.EffectNumber(3, rank), $"DesperatePower.inibin Effect3 rank {rank}");
        }
        TestAssert.Equal([70.0, 60.0, 50.0], data.Cooldowns.ToArray(), "DesperatePower cooldowns");
        // Port 150 (V1.0.0.139, Patches/DesperatePower.lua): 35 / 45 / 55 movement speed, the 1.0.0.150 record's Effect4.
        for (var rank = 1; rank <= 3; rank++) TestAssert.Equal(25.0 + 10.0 * rank, data.EffectNumber(4, rank), $"DesperatePower.inibin Effect4 rank {rank}");

        using var match = new Match("Ryze");
        match.GiveAbilityPower();
        match.Learn(3);
        var ap = match.Hero.AbilityPower;
        var maxMana = match.Hero.MaxMana;
        var minion = Enemy(match, "Minion", new Position2(7450, 7000));
        Enemy(match, "FarMinion", new Position2(7300, 7700));
        match.Refill();
        var speed = match.Hero.FlatMovementSpeedMod;
        TestAssert.True(match.Cast(3), "R cast");
        var buff = Buff(match.Hero, "DesperatePower");
        TestAssert.True(buff is { Type: BuffType.CombatEnhancer }, "the buff is on Ryze: " + Names(match.Hero));
        TestAssert.Near(match.Now + 7.0, buff!.ExpiresAt, 0.4, "rank 3: seven seconds");
        TestAssert.Near(0.25, match.Hero.SpellVamp, 1e-9, "rank 3: 25 percent spell vamp");
        TestAssert.Near(50.0, match.Hero.SpellCooldowns[3], 1e-6, "rank 3 cooldown 50 s");
        match.Advance(Step);
        TestAssert.Near(speed + 55.0, match.Hero.FlatMovementSpeedMod, 1e-6, "rank 3: 55 flat movement speed");
        TestAssert.True(match.Log.Effects.Any(line => line.Contains("ManaLeach_tar2.troy", StringComparison.OrdinalIgnoreCase)), "the aura effect on Ryze");

        // Q with the buff: the target takes the full hit, every other enemy within 300 half of the base (+ 0.1 AP), none beyond.
        match.Hero.Health = 40.0;
        var hero = match.Hero.Health;
        TestAssert.True(match.Cast(0, match.Foe), "Q during Desperate Power");
        match.Advance(0.8);
        var total = 110.0 + 0.065 * maxMana;
        var foeHit = HitsOn(match, "Foe").Single();
        NearF32(total + 0.4 * ap, foeHit.Raw, "the target takes the full Overload damage");
        var splash = HitsOn(match, "Minion").Single();
        NearF32(0.5 * total + 0.2 * ap, splash.Raw, "the minion within 300 takes half of the base damage + 0.2 AP");
        TestAssert.True(splash.Kind == "SpellAoe", "the splash is area damage");
        TestAssert.Equal(0, HitsOn(match, "FarMinion").Count + HitsOn(match, "Ally").Count, "units beyond 300 and friends are untouched");
        TestAssert.True(match.Hero.Health > hero, "spell vamp heals Ryze for the damage he dealt");
        var expected = 0.25 * foeHit.Dealt + 0.25 * splash.Dealt * 0.333;
        TestAssert.Near(Math.Min(match.Hero.MaxHealth, hero + expected), match.Hero.Health, 1.5, "25 percent of the target's damage plus a third of that of the splash");

        // The buff ends after its seven seconds and the splash goes with it.
        match.Advance(7.2);
        TestAssert.True(Buff(match.Hero, "DesperatePower") is null, "the buff ends");
        TestAssert.Near(0.0, match.Hero.SpellVamp, 1e-9, "spell vamp gone");
        TestAssert.Near(speed, match.Hero.FlatMovementSpeedMod, 1e-6, "movement speed back");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    [Check("scripting.bb-ryze-desperate-power-adds-splash-to-rune-prison-and-spell-flux")]
    public static void DesperatePowerSplashesRunePrisonAndEveryFluxHop()
    {
        using var match = new Match("Ryze");
        match.GiveAbilityPower();
        match.Learn(1);
        var ap = match.Hero.AbilityPower;
        var maxMana = match.Hero.MaxMana;
        var minion = Enemy(match, "Minion", new Position2(7500, 7000));
        match.Refill();
        TestAssert.True(match.Cast(3), "R cast");

        TestAssert.True(match.Cast(1, match.Foe), "W during Desperate Power");
        match.Advance(0.8);
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed: " + string.Join(" | ", match.Module.ScriptFailures.Take(2).Select(f => f.Message)));
        NearF32(60.0 + 0.045 * maxMana + 0.6 * ap, HitsOn(match, "Foe").Single().Raw, "Rune Prison's own damage");
        var splash = HitsOn(match, "Minion").Single();
        NearF32(0.5 * (60.0 + 0.045 * maxMana) + 0.3 * ap, splash.Raw, "the splash is half of it + 0.3 AP");
        TestAssert.True(Buff(match.Hero, "DesperatePower") is not null, "still on");

        // Spell Flux: Foe, Minion, Foe, Minion, Foe (port 150), each enemy hop splashing the other unit (half of the 50 + 1% of maximum mana, + 0.175 AP); Ryze's own hop
        // runs nothing (TargetExecute opens with Target != Owner).
        match.Refill();
        match.Hero.SpellCooldowns[3] = 99.0;
        var foeBefore = HitsOn(match, "Foe").Count;
        var minionBefore = HitsOn(match, "Minion").Count;
        TestAssert.True(match.Cast(2, match.Foe), "E during Desperate Power");
        match.Advance(2.0);
        var foe = HitsOn(match, "Foe").Skip(foeBefore).ToList();
        var other = HitsOn(match, "Minion").Skip(minionBefore).ToList();
        TestAssert.Equal(3 + 2, foe.Count, "the Foe: three hops and two splashes from the Minion's hops");
        TestAssert.Equal(2 + 3, other.Count, "the Minion: two hops and three splashes from the Foe's hops");
        TestAssert.Equal(2, foe.Count(hit => hit.Kind == "SpellAoe" && Math.Abs(hit.Raw - (0.5 * (50.0 + 0.01 * maxMana) + 0.175 * ap)) < 1e-3),
            "the splash is half of the 50 + 1% of maximum mana, + 0.175 AP");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    // ------------------------------------------------------------------------------------------------------------
    // Passives: tooltips, mana per ultimate rank
    // ------------------------------------------------------------------------------------------------------------

    [Check("scripting.bb-ryze-passive-publishes-tooltips-and-r-ranks-add-no-mana")]
    public static void CharacterScriptWritesTooltipsAndUltimateRanksAddNoMana()
    {
        using var match = new Match("Ryze");
        TestAssert.True(Buff(match.Hero, "ArcaneMastery") is { Type: BuffType.Aura }, "CharOnActivate added Arcane Mastery");
        // UpdateSelfBuffActions: once a second, the Overload and Rune Prison tooltip values from the maximum mana.
        match.Advance(0.2);
        var maxMana = match.Hero.MaxMana;
        TestAssert.True(Enumerable.Range(0, 3).All(slot => match.Hero.ScriptSpellTooltips.ContainsKey(slot)),
            "the character script wrote tooltip variables for the slots 0, 1 and 2");
        // Port 150 (V1.0.0.139): 6.5%, 4.5% and Spell Flux's new 1% (Patches/CharScriptRyze.lua).
        TestAssert.Near(0.065 * maxMana, match.Hero.ScriptSpellTooltips[0][0], 1e-3, "Overload: 6.5% of maximum mana");
        TestAssert.Near(0.045 * maxMana, match.Hero.ScriptSpellTooltips[1][0], 1e-3, "Rune Prison: 4.5% of maximum mana");
        TestAssert.Near(0.01 * maxMana, match.Hero.ScriptSpellTooltips[2][0], 1e-3, "Spell Flux: 1% of maximum mana");

        // Port 150 (V1.0.0.139, "Removed: Passive 75 / 150 / 225 bonus mana."): the ultimate's ranks add no maximum mana.
        match.Hero.SkillPoints = 10;
        TestAssert.True(match.Runtime.Combat.AwardHeroProgress(match.Hero, 0.0, 100000.0), "experience");
        var mana = match.Hero.MaxMana;
        for (var rank = 1; rank <= 3; rank++)
        {
            TestAssert.True(match.Runtime.Spells.RankUp(match.Hero, 3), $"R rank {rank}");
            match.Advance(0.1);
            TestAssert.Near(mana, match.Hero.MaxMana, 1e-6, $"rank {rank}: no bonus mana");
        }
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    // ------------------------------------------------------------------------------------------------------------
    // Registration, ranks and production safety
    // ------------------------------------------------------------------------------------------------------------

    [Check("scripting.bb-ryze-production-installs-the-sink-and-his-passives")]
    public static void RyzeJoinsTheMatchThroughTheSharedScriptSink()
    {
        using var match = new Match("Ryze");
        TestAssert.True(((Amberline.Simulation.Runtime.MatchGameplayHooks)match.Runtime.Dependencies.ChampionHooks).ScriptHooks is not null,
            "a Ryze in the roster installs the sink when his hero is created");
        TestAssert.True(match.Module.IsBound, "the module is bound to the match");
        TestAssert.Equal(1, match.Hero.Buffs.Count(buff => buff.Name == "ChampionChampionDelta"),
            "the shared system buffs are applied once, natively");
        TestAssert.Equal(1, match.Hero.Buffs.Count(buff => buff.Name == "APBonusDamageToTowers"),
            "batch 203: the champion's shipped CharOnActivate add is the one tower buff; nothing refuses it any more");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    [Check("scripting.bb-ryze-ranks-levels-and-cooldowns")]
    public static void RankGatesLevelUpsAndCooldownsFollowTheData()
    {
        using var match = new Match("Ryze");
        var ryze = match.Hero;
        ryze.SkillPoints = 20;
        TestAssert.True(match.Runtime.Spells.RankUp(ryze, 0), "Q rank 1 at level 1");
        TestAssert.False(match.Runtime.Spells.RankUp(ryze, 0), "Q rank 2 needs level 3");
        TestAssert.False(match.Runtime.Spells.RankUp(ryze, 3), "R needs level 6");
        TestAssert.True(match.Runtime.Combat.AwardHeroProgress(ryze, 0.0, 100000.0), "experience");
        TestAssert.Equal(18, ryze.Level, "enough experience reaches level 18");
        for (var slot = 0; slot < 4; slot++)
            while (match.Runtime.Spells.RankUp(ryze, slot)) { }
        TestAssert.Equal([5, 5, 5, 3], ryze.SpellRanks.ToArray(), "all ranks reachable at level 18");

        var cooldowns = new[] { new[] { 3.5, 3.5, 3.5, 3.5, 3.5 }, new[] { 14.0, 14, 14, 14, 14 }, new[] { 14.0, 14, 14, 14, 14 }, new[] { 70.0, 60, 50 } };
        // Port 150: the 1.0.0.150 records (V1.0.0.139: Overload 60, Rune Prison 80 / 90 / 100 / 110 / 120; Spell Flux 60 / 70 / 80 / 90 / 100).
        var manaCosts = new[] { new[] { 60.0, 60, 60, 60, 60 }, new[] { 80.0, 90, 100, 110, 120 }, new[] { 60.0, 70, 80, 90, 100 }, new[] { 0.0, 0, 0 } };
        for (var slot = 0; slot < 4; slot++)
        {
            var data = GameData.Default.Spell(GameData.Default.Champion("Ryze").SpellNames[slot], slot == 3 ? 3 : 5);
            TestAssert.Equal(cooldowns[slot], data.Cooldowns.ToArray(), $"slot {slot} cooldowns");
            TestAssert.Equal(manaCosts[slot], data.ManaCosts.ToArray(), $"slot {slot} mana costs");
        }
        Entity?[] targets = [match.Foe, match.Foe, match.Foe, null];
        foreach (var slot in new[] { 1, 3 })
        {
            ryze.SpellRanks[slot] = slot == 3 ? 2 : 4;
            match.Refill();
            ryze.CooldownMod = -0.1;
            ryze.Position = new Position2(7000, 7000);
            TestAssert.True(match.Cast(slot, targets[slot]), $"slot {slot} cast");
            // Batch 340: a windup's cooldown starts at its cast frame (CastFrameOf; 0 for an instacast).
            match.Advance(match.CastFrameOf(slot));
            TestAssert.Near(cooldowns[slot][ryze.SpellRanks[slot] - 1] * 0.9, ryze.SpellCooldowns[slot], Step + 1e-6, $"slot {slot} cooldown with 10% reduction");
            match.Advance(0.5);
        }
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    // ------------------------------------------------------------------------------------------------------------
    // Ryze bots in a headless match
    // ------------------------------------------------------------------------------------------------------------

    [Check("scripting.bb-ryze-bots-play-a-six-minute-headless-match", Serial = true)]
    public static void RyzeBotsPlayWithoutScriptExceptionsOrPacketViolations()
    {
        var root = Path.Combine(Path.GetTempPath(), "league-ryze-match-" + Guid.NewGuid().ToString("N"));
        try
        {
            string[] roster = ["Ryze", "Annie", "Janna", "Ezreal", "Vayne", "Ryze", "Orianna", "Blitzcrank", "Nidalee", "Shaco"];
            var casts = new Dictionary<(uint Hero, int Slot), int>();
            var previous = new Dictionary<(uint Hero, int Slot), double>();
            var failures = new List<string>();
            var options = new Amberline.Tools.Diagnostics.HeadlessMatchOptions(20261016, Path.Combine(root, "m"), 6.0, roster)
            {
                OnStep = runtime =>
                {
                    foreach (var hero in runtime.World.Heroes().Where(hero => hero.ChampionName == "Ryze"))
                    {
                        for (var slot = 0; slot < 4; slot++)
                        {
                            var key = (hero.NetId, slot);
                            var now = hero.SpellCooldowns[slot];
                            if (previous.TryGetValue(key, out var before) && now > before + 0.5) casts[key] = casts.GetValueOrDefault(key) + 1;
                            previous[key] = now;
                        }
                    }
                    var module = (BbChampionModule)runtime.Dependencies.ChampionDispatcher.FindModule("Ryze")!;
                    foreach (var failure in module.ScriptFailures.Skip(failures.Count))
                        failures.Add($"{failure.Script}/{failure.Hook}/{failure.BlockPath}: {failure.Message}");
                },
            };
            var report = Amberline.Tools.Diagnostics.HeadlessMatch.Run(options);
            TestAssert.Equal("cap", report.Outcome, "six game minutes end at the cap, not in a crash");
            TestAssert.Equal(0L, report.PacketViolations, "the packet-stream checker finds no violation");
            TestAssert.Equal(0L, report.LifecycleViolations, "the lifecycle monitor stays quiet");
            TestAssert.Equal(0, failures.Count, "no script exception: " + string.Join(" | ", failures.Take(3)));
            var log = File.ReadAllText(Path.Combine(root, "m", "session.jsonl"));
            TestAssert.False(log.Contains("script.exception", StringComparison.Ordinal), "no script.exception line in the session log");
            TestAssert.True(casts.Values.Sum() > 0, "the Ryze bots cast their spells: " +
                string.Join(", ", casts.OrderBy(pair => pair.Key.Slot).Select(pair => $"slot {pair.Key.Slot} x{pair.Value}")));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, recursive: true); }
    }
}
