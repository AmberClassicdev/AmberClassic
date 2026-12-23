using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Scripting.BuildingBlocks.Runtime;
using Amberline.Simulation;
using Amberline.Simulation.Spells;
using Amberline.Simulation.Spells.Bb;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150: item casts, area target lists, channels, effects and spawned units as Riot's 1.0.0.150/151 replays show them (the counts stand beside
/// each rule in the source).
/// </summary>
public static partial class ChampionLiveRegressionChecks
{
    private sealed record WireCast(uint[] Targets, float TotalTime, float Cooldown);

    private static WireCast? WireCastOf(Match match, int seat, string spell)
    {
        foreach (var packet in match.Captures[seat].Packets)
        {
            var bytes = packet.Plaintext.Span;
            if (bytes.Length < 57 || bytes[0] != SpellPackets.CastSpellAnswerOpcode || HashOf(packet, 11) != SpellSystem.ProtocolHash(spell)) continue;
            var targets = new uint[bytes[56]];
            for (var i = 0; i < targets.Length; i++) targets[i] = HashOf(packet, 57 + 17 * i);
            var tail = bytes[(57 + 17 * targets.Length)..];
            return new WireCast(targets, BinaryPrimitives.ReadSingleLittleEndian(tail[8..]), BinaryPrimitives.ReadSingleLittleEndian(tail[12..]));
        }
        return null;
    }

    private static uint HashOf(PlaintextPacket packet, int at) => BinaryPrimitives.ReadUInt32LittleEndian(packet.Plaintext.Span[at..]);

    /// <summary>The opcodes seat 0 received, in order, with every cast answer of <paramref name="spell"/> replaced by its name.</summary>
    private static List<string> ItemWire(Match match, string spell) =>
        match.Captures[0].Packets.Where(packet => packet.Plaintext.Length > 0).Select(packet => Opcode(packet) == SpellPackets.CastSpellAnswerOpcode
            ? HashOf(packet, 11) == SpellSystem.ProtocolHash(spell) ? spell : "cast" : $"{Opcode(packet):X2}").ToList();

    [Check("items-150-cast-answer-first-then-the-use-then-the-script")]
    public static void ItemCastAnswerOrder()
    {
        // Item, its spell, the designer total, the cooldown the answer names at 10 % reduction, the one its slot then has, the target count and
        // whether the script sends a cooldown packet.
        foreach (var (item, spell, total, named, kept, targets, packet) in new (int, string, double, double, double, int, bool)[]
                 {
                     (2003, "RegenerationPotion", 2.0, 0.9, 0.9, 1, false), (2042, "OracleElixirSight", 2.0, 0.9, 0.9, 1, false),
                     (2044, "SightWard", 1.4, 0.45, 0.45, 0, false), (3154, "WriggleLantern", 1.4, double.NaN, 180.0, 0, true),
                     (3142, "YoumusBlade", 1.0, 54.0, 60.0, 1, true), (3143, "RanduinsOmen", 1.0, 54.0, 60.0, 1, true),
                     (3157, "ZhonyasHourglass", 2.0, 81.0, 90.0, 1, true), (3140, "QuicksilverSash", 2.0, 0.0, 90.0, 1, true),
                     (3128, "DeathfireGrasp", 0.8, 54.0, 60.0, 1, true),
                 })
        {
            using var match = new Match("Annie", Team.Order);
            var hero = match.Hero(0);
            match.Hero(1).Position = hero.Position + new Position2(400, 0);
            hero.Inventory = [new(item, 2), null, null, null, null, null];
            match.Runtime.Tick(0.05);
            hero.CooldownMod = -0.1;
            hero.Health = 300;
            match.Clear();
            var targeted = item == 3128;
            match.Cast(0, SpellSystem.ChampionSlotCount, targeted ? match.Hero(1) : hero);
            match.Runtime.Delivery.Flush();
            var wire = ItemWire(match, spell);
            var cast = WireCastOf(match, 0, spell);
            TestAssert.True(cast is not null, $"{spell} is announced");
            TestAssert.Equal(1, wire.Count(entry => entry == spell), $"{spell}: once");
            TestAssert.Near(total, cast!.TotalTime, 0.001, $"{spell}: the designer total");
            if (!double.IsNaN(named)) TestAssert.Near(named, cast.Cooldown, 0.001, $"{spell}: its record's cooldown with the reduction");
            TestAssert.Near(kept, hero.ItemCooldowns[0], 0.001, $"{spell}: the slot's cooldown");
            TestAssert.Equal(targets, cast.Targets.Length, $"{spell}: the listed units");
            if (targets > 0)
                TestAssert.True(cast.Targets.Contains(targeted ? match.Hero(1).NetId : hero.NetId), $"{spell}: lists its unit or its caster");
            TestAssert.Equal("A8", wire[wire.IndexOf(spell) + 1], $"{spell}: the use answer follows the cast answer: {string.Join(" ", wire)}");
            TestAssert.Equal(packet ? 1 : 0, wire.Count(entry => entry == "8B"), $"{spell}: only the script sends a cooldown packet");
            if (packet) TestAssert.True(wire.IndexOf("8B") > wire.IndexOf(spell), $"{spell}: after the cast answer");
        }
    }

    [Check("items-150-an-item-ends-a-channel-and-a-potion-does-not")]
    public static void ItemUseAndChannels()
    {
        foreach (var (champion, slot, buff, item, used, ends) in new[]
                 {
                     ("MasterYi", 1, "Meditate", 2003, "RegenerationPotion", false),
                     ("Annie", SpellSystem.RecallSlot, "Recall", 2003, "RegenerationPotion", false),
                     ("Annie", SpellSystem.RecallSlot, "Recall", 2042, "OracleElixirSight", true),
                     ("Annie", SpellSystem.RecallSlot, "Recall", 3142, "SpectralFury", true),
                 })
        {
            using var match = new Match(champion, Team.Order);
            var hero = match.Hero(0);
            hero.Inventory = [new(item, 2), null, null, null, null, null];
            match.Runtime.Tick(0.05);
            hero.Health = 300;
            match.Cast(0, slot, hero);
            for (var i = 0; i < 20; i++) match.Runtime.Tick(0.05);
            TestAssert.True(hero.ActiveScriptChannels > 0 && hero.Buffs.Any(b => b.Name == buff), $"{buff} is being channelled");
            match.Cast(0, SpellSystem.ChampionSlotCount, hero);
            TestAssert.True(hero.Buffs.Any(b => b.Name == used), $"{used}: the item is used; buffs {string.Join(",", hero.Buffs.Select(b => b.Name))}");
            TestAssert.Equal(!ends, hero.ActiveScriptChannels > 0, $"{buff}: {used} {(ends ? "ends" : "leaves")} the channel");
            TestAssert.Equal(!ends, hero.Buffs.Any(b => b.Name == buff), $"{buff} after {used}");
        }
    }

    [Check("spells-150-only-flash-and-teleport-end-a-recall")]
    public static void SummonersAndTheRecall()
    {
        foreach (var (summoner, ends) in new[] { ("SummonerDot", false), ("SummonerExhaust", false), ("SummonerHeal", false),
                     ("SummonerFlash", true), ("SummonerTeleport", true) })
        {
            using var match = new Match("Annie", Team.Order);
            var hero = match.Hero(0);
            hero.SummonerSpells[1] = summoner;
            match.Hero(1).Position = hero.Position + new Position2(300, 0);
            match.Runtime.Tick(0.05);
            hero.Health = 300;
            match.Cast(0, SpellSystem.RecallSlot, hero);
            for (var i = 0; i < 20; i++) match.Runtime.Tick(0.05);
            TestAssert.True(hero.Buffs.Any(b => b.Name == "Recall"), "the Recall is being channelled");
            var target = summoner switch
            {
                "SummonerDot" or "SummonerExhaust" or "SummonerFlash" => match.Hero(1),
                "SummonerTeleport" => match.Runtime.World.Entities.Values.First(unit => unit.Kind == EntityKind.Turret && unit.Team == Team.Order &&
                    unit.Alive && Simulation.Combat.TurretRules.IsLaneTurret(unit)),
                _ => hero,
            };
            match.Cast(0, 1, target, summoner: true);
            TestAssert.Equal(!ends, hero.Buffs.Any(b => b.Name == "Recall"), $"{summoner} {(ends ? "ends" : "leaves")} the Recall");
        }
    }

    [Check("spells-150-area-cast-lists-the-units-its-flags-admit")]
    public static void AreaCastListsTheUnitsItsFlagsAdmit()
    {
        // Triumphant Roar heals: the caster and the ally beside it, not the enemy. Tempest and Pulverize: the caster and the enemy, not the ally.
        // Sinister Steel: nobody, its flags name no team but the neutral one (Riot's list is empty in 81 of 99 casts of the 1.0.0.150 replays).
        foreach (var (champion, slot, spell, self, friend, foe) in new[]
                 {
                     ("Alistar", 2, "TriumphantRoar", true, true, false), ("Alistar", 0, "Pulverize", true, false, true),
                     ("LeeSin", 2, "BlindMonkEOne", true, false, true), ("Katarina", 1, "KatarinaW", false, false, false),
                 })
        {
            using var match = new Match(champion, Team.Order, ally: true, allyChampion: "Annie");
            var hero = match.Hero(0);
            match.Hero(1).Position = hero.Position + new Position2(150, 0);
            match.Hero(2).Position = hero.Position + new Position2(0, 150);
            match.Runtime.Tick(0.05);
            match.Clear();
            match.Cast(0, slot, hero);
            var cast = WireCastOf(match, 0, spell);
            TestAssert.True(cast is not null, $"{spell} is announced");
            TestAssert.Equal(self, cast!.Targets.Contains(hero.NetId), $"{spell}: the caster");
            TestAssert.Equal(friend, cast.Targets.Contains(match.Hero(2).NetId), $"{spell}: the ally");
            TestAssert.Equal(foe, cast.Targets.Contains(match.Hero(1).NetId), $"{spell}: the enemy");
        }
    }

    [Check("spells-150-effects-riot-kept-from-the-players")]
    public static void WithheldEffects()
    {
        // Counter Strike's JaxDodger and Void Ooze's hit effect never reached a player; Counter Strike and Void Ooze still work.
        using (var match = new Match("Jax", Team.Order))
        {
            match.Cast(0, 2, match.Hero(0));
            for (var i = 0; i < 6; i++) match.Runtime.Tick(0.05);
            TestAssert.True(match.Hero(0).Buffs.Any(b => b.Name.StartsWith("JaxCounterStrike", StringComparison.Ordinal)), "Counter Strike is up");
            foreach (var capture in match.Captures)
                TestAssert.False(capture.Packets.Any(packet => BbM3.EffectNamed(packet, "JaxDodger")), "no JaxDodger effect");
        }
        // Frenzy's bite is shown to the bitten team too.
        using (var match = new Match("Volibear", Team.Order))
        {
            var hero = match.Hero(0);
            match.Hero(1).Position = hero.Position + new Position2(150, 0);
            match.Runtime.Tick(0.05);
            // Frenzy casts only at three stacks of VolibearWStats (VolibearW.luaobj CanCast).
            ((BbChampionModule)match.Runtime.Dependencies.ChampionDispatcher.FindModule("Volibear")!).Buffs!.Add(new BbBuffRequest(hero, hero, "VolibearWStats", (int)BbBuffAddType.BUFF_STACKS_AND_RENEWS,
                (int)BbBuffType.BUFF_CombatEnchancer, 3, 4.5, 0.0, false, new BbTable(), 3, true));
            match.Clear();
            match.Cast(0, 1, match.Hero(1));
            for (var i = 0; i < 20; i++) match.Runtime.Tick(1.0 / 30.0);
            foreach (var capture in match.Captures)
                TestAssert.Equal(1, capture.Packets.Count(packet => BbM3.EffectNamed(packet, "VolibearW_tar")), "each client gets the bite once");
        }
    }

    [Check("pets-150-spawned-units-regenerate-at-their-records-rate")]
    public static void SpawnedUnitsRegenerate()
    {
        // A mushroom: 0.3 + 0.0015 x 100 = 0.45 (its record has neither key). A ward: 0.
        using var match = new Match("Teemo", Team.Order);
        var hero = match.Hero(0);
        match.Hero(1).Position = new Position2(12000, 12000);
        match.Runtime.Combat.AwardHeroProgress(hero, experience: Simulation.Combat.ProgressionRules.ExperienceThreshold(6) - hero.Experience);
        for (var slot = 0; slot < 4; slot++)
        {
            hero.SpellRanks[slot] = 0;
            TestAssert.True(match.Runtime.Spells.RankUp(hero, slot), $"slot {slot} is trained");
        }
        hero.Mana = hero.MaxMana;
        hero.Inventory = [new(2044, 2), null, null, null, null, null];
        match.Runtime.Tick(0.05);
        match.CastGround(0, hero.Position + new Position2(150, 0), 3);
        match.CastGround(0, hero.Position + new Position2(0, 300), SpellSystem.ChampionSlotCount);
        for (var i = 0; i < 60; i++) match.Runtime.Tick(0.05);
        var units = match.Runtime.World.Entities.Values;
        var mushroom = units.Single(unit => unit.Name == "TeemoMushroom" && unit.Alive);
        var ward = units.Single(unit => unit.Name == "SightWard" && unit.Alive);
        TestAssert.Near(0.45, mushroom.HealthRegenRate, 1e-6, "the mushroom's rate");
        TestAssert.Near(0.0, ward.HealthRegenRate, 1e-9, "a ward has none");
        mushroom.Health = 50;
        ward.Health = 1;
        for (var i = 0; i < 80; i++) match.Runtime.Tick(0.05);
        TestAssert.Near(50 + 0.45 * 4, mushroom.Health, 0.05, "the mushroom's health rises at that rate");
        TestAssert.Near(1.0, ward.Health, 1e-9, "the ward's stays");
    }
}
