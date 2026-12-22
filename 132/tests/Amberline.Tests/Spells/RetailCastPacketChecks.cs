using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Network.Protocol;
using Amberline.Network.Replication;
using Amberline.Simulation.Spells;

namespace Amberline.Tests;

/// <summary>What the recorded 1.0.0.132 games (264 games, counts beside each rule in the source) show on the cast and buff packets.</summary>
public static partial class ChampionLiveRegressionChecks
{
    private sealed record WireCast(uint[] Targets, float TotalTime, float Cooldown, byte Flags);

    private static WireCast? WireCastOf(Match match, int seat, string spell)
    {
        foreach (var packet in match.Captures[seat].Packets)
        {
            var bytes = packet.Plaintext.Span;
            if (bytes.Length < 57 || bytes[0] != 0xBE || BinaryPrimitives.ReadUInt32LittleEndian(bytes[11..]) != SpellSystem.ProtocolHash(spell)) continue;
            var targets = new uint[bytes[56]];
            for (var i = 0; i < targets.Length; i++) targets[i] = BinaryPrimitives.ReadUInt32LittleEndian(bytes[(57 + 17 * i)..]);
            var tail = bytes[(57 + 17 * targets.Length)..];
            return new WireCast(targets, BinaryPrimitives.ReadSingleLittleEndian(tail[8..]), BinaryPrimitives.ReadSingleLittleEndian(tail[12..]), tail[20]);
        }
        return null;
    }

    private static int BuffAdds(IEnumerable<PlaintextPacket> packets, string buff) =>
        packets.Count(packet => packet.Plaintext.Span is [0xC0, ..] and { Length: > 13 } bytes &&
            BinaryPrimitives.ReadUInt32LittleEndian(bytes[9..]) == SpellSystem.ProtocolHash(buff));

    [Check("spells-area-cast-lists-the-units-its-flags-admit-caster-included")]
    public static void AreaCastListsTheUnitsItsFlagsAdmit()
    {
        // Tides of Blood: AlwaysSelf and the enemies within its radius. Raise Morale: no Affect flag at all, every unit in the radius.
        using (var match = new Match("Vladimir", Team.Order, extraEnemy: true))
        {
            match.Hero(2).Position = new Position2(9500, 7000);
            match.Cast(0, 2, match.Hero(0));
            var cast = WireCastOf(match, 0, "VladimirTidesofBlood");
            TestAssert.True(cast is not null, "Tides of Blood is announced");
            TestAssert.True(cast!.Targets.Order().SequenceEqual(new[] { match.Hero(0).NetId, match.Hero(1).NetId }.Order()),
                "it lists Vladimir and the enemy in range, not the one 2500 away");
        }
        using (var match = new Match("Gangplank", Team.Order, ally: true))
        {
            match.Cast(0, 2, match.Hero(0));
            var cast = WireCastOf(match, 0, "RaiseMorale");
            TestAssert.True(cast is not null && new[] { 0, 1, 2 }.All(seat => cast.Targets.Contains(match.Hero(seat).NetId)),
                "Raise Morale lists its caster, the ally and the enemy");
        }
        using (var match = new Match("Orianna", Team.Order))
        {
            match.Cast(0, 1, match.Hero(1));
            var cast = WireCastOf(match, 0, "OrianaDissonanceCommand");
            TestAssert.True(cast is not null && cast.Targets.SequenceEqual([match.Hero(0).NetId]), "Command: Dissonance lists Orianna alone");
        }
    }

    [Check("spells-area-line-cast-lists-its-circle-and-flies-one-missile")]
    public static void AreaLineCastListsItsCircle()
    {
        foreach (var (champion, slot, spell, ally) in new[]
                 { ("Galio", 0, "GalioResoluteSmite", false), ("Cassiopeia", 1, "CassiopeiaMiasma", false), ("Lux", 2, "LuxLightStrikeKugel", true) })
        {
            using var match = new Match(champion, Team.Order, ally: true);
            var target = match.Hero(ally ? 2 : 1);
            match.Hero(1).Position = ally ? new Position2(7000, 7900) : new Position2(7500, 7000);
            match.Hero(2).Position = ally ? new Position2(7500, 7000) : new Position2(7000, 7900);
            match.Runtime.Tick(0.05);
            match.Clear();
            match.CastGround(0, new Position2(7500, 7000), slot);
            var cast = WireCastOf(match, 0, spell);
            TestAssert.True(cast is not null, $"{spell} is announced");
            TestAssert.True(cast!.Targets.SequenceEqual([target.NetId]), $"{spell} lists the unit in its circle its flags admit, and no other");
            for (var i = 0; i < 6; i++) match.Runtime.Tick(0.05);
            TestAssert.Equal(1, match.Runtime.Spells.SharedProjectiles.Count(p => p.Snapshot.CasterNetId == match.Hero(0).NetId), $"{spell}: one missile");
        }
    }

    [Check("spells-area-cast-list-does-not-reveal-its-caster")]
    public static void TheWiderListRevealsNoOne()
    {
        // The packet's list is wider than the enemies the reveal reads: an ally beside the caster must not count as a struck unit.
        using var match = new Match("Sona", Team.Order, ally: true);
        match.Hero(1).Position = new Position2(11000, 11000);
        match.Runtime.Delivery.Flush();
        match.Clear();
        match.Cast(0, 1, match.Hero(0));
        var cast = WireCastOf(match, 0, "SonaAriaofPerseverance");
        TestAssert.True(cast is not null && cast.Targets.Contains(match.Hero(2).NetId), "the song lists the ally");
        TestAssert.True(WireCastOf(match, 1, "SonaAriaofPerseverance") is null, "the far enemy is sent no cast");
    }

    [Check("spells-child-cast-names-its-own-cooldown")]
    public static void ChildCastNamesItsOwnCooldown()
    {
        using var match = new Match("Sivir", Team.Order);
        match.Hero(0).CooldownMod = -0.1;
        match.Cast(0, 0, match.Hero(1));
        for (var i = 0; i < 10; i++) match.Runtime.Tick(0.05);
        var cast = WireCastOf(match, 0, "SpiralBladeMissile");
        TestAssert.True(cast is not null, "the missile child is announced");
        TestAssert.Near(9.0 * (1.0 + match.Hero(0).CooldownMod), cast!.Cooldown, 0.001, "Spiral Blade's child: 9 s with the cooldown reduction");
    }

    [Check("spells-drain-announces-its-channel-length-and-opens-no-gate")]
    public static void DrainAnnouncesItsChannelLength()
    {
        using var match = new Match("FiddleSticks", Team.Order);
        match.Cast(0, 1, match.Hero(1));
        match.Runtime.Tick(0.05);
        var cast = WireCastOf(match, 0, "Drain");
        TestAssert.True(cast is not null, "Drain is announced");
        TestAssert.Near(6.25, cast!.TotalTime, 0.001, "0.25 s of cast and 6 s of channel");
        TestAssert.Equal(0, cast.Flags & 0x04, "with no channel flag on its slot");
        // The longer total opens no channel refusal: a click given while he channels is answered as before.
        for (var i = 0; i < 9; i++) match.Runtime.Tick(0.05);
        match.Move(0, match.Hero(0).Position + new Position2(0, 400));
        match.Runtime.Tick(0.05);
        TestAssert.True(match.Hero(0).Waypoints.Count > 0, "a click still ends Drain at once");
    }

    [Check("spells-internal-toggle-buff-reaches-only-a-joining-client")]
    public static void InternalToggleBuffReachesOnlyAJoiningClient()
    {
        using var match = new Match("Nidalee", Team.Order);
        match.Cast(0, 3, match.Hero(0));
        for (var i = 0; i < 10; i++) match.Runtime.Tick(0.05);
        TestAssert.True(match.Hero(0).Buffs.Any(buff => buff.Name == "AspectOfTheCougar"), "Nidalee is a cougar");
        TestAssert.Equal(0, match.Captures.Sum(capture => BuffAdds(capture.Packets, "AspectOfTheCougar")), "no client is sent the form's Internal buff");

        // Out of the enemy's sight and back: the reveal resends what the client misses, but no Internal buff.
        var near = match.Hero(1).Position;
        match.Hero(1).Position = new Position2(11000, 11000);
        match.Runtime.Tick(0.05); match.Runtime.Tick(0.3);
        TestAssert.False(match.Runtime.Session.Participants[1].View.Visible.Contains(match.Hero(0).NetId), "the enemy lost sight of her");
        match.Hero(1).Position = near;
        match.Runtime.Tick(0.05); match.Runtime.Tick(0.3);
        TestAssert.True(match.Runtime.Session.Participants[1].View.Visible.Contains(match.Hero(0).NetId), "and sees her again");
        TestAssert.Equal(0, BuffAdds(match.Captures[1].Packets, "AspectOfTheCougar"), "coming into sight sends none either");

        TestAssert.True(match.Runtime.Delivery.RemoveObserver(1), "her client leaves");
        var joining = new Capture();
        match.Runtime.Delivery.AddObserver(new ReplicationObserver(1, Team.Order, match.Hero(0).NetId, joining, ready: true));
        match.Runtime.Delivery.Flush();
        TestAssert.Equal(1, BuffAdds(joining.Packets, "AspectOfTheCougar"), "a client that joins is given the state, Internal buffs included");
    }

    [Check("spells-item-pressed-inside-a-windup-is-used-after-the-cast-frame")]
    public static void ItemWaitsForTheCastFrame()
    {
        using var match = new Match("Katarina", Team.Order);
        var hero = match.Hero(0);
        hero.Inventory = [new(2003), null, null, null, null, null];
        match.Runtime.Tick(0.05);
        hero.Health = 1000;
        bool Drinking() => hero.Buffs.Any(buff => buff.Name == "RegenerationPotion");
        match.Cast(0, 0, match.Hero(1));
        match.Runtime.Tick(0.05);
        match.Cast(0, SpellSystem.ChampionSlotCount, hero);
        match.Runtime.Tick(0.1);
        TestAssert.False(Drinking(), "the potion waits for the cast frame of Bouncing Blades");
        match.Runtime.Tick(0.15);
        TestAssert.True(Drinking(), "and is drunk on the first step past it");
        TestAssert.True(hero.Inventory[0] is null, "once");
    }

    private static uint HashOf(PlaintextPacket packet, int at) => BinaryPrimitives.ReadUInt32LittleEndian(packet.Plaintext.Span[at..]);

    /// <summary>The opcodes seat 0 received, in order, with every cast answer replaced by its spell.</summary>
    private static List<string> ItemWire(Match match, params string[] spells) =>
        match.Captures[0].Packets.Where(packet => packet.Plaintext.Length > 0).Select(packet => packet.Plaintext.Span[0] == 0xBE
            ? spells.FirstOrDefault(spell => HashOf(packet, 11) == SpellSystem.ProtocolHash(spell)) ?? "cast"
            : $"{packet.Plaintext.Span[0]:X2}").ToList();

    [Check("items-cast-answer-first-then-the-use-then-the-script")]
    public static void ItemCastAnswerOrder()
    {
        // Item, its spell, the designer total, the cooldown the answer names at 10 % reduction, the one its slot then has, the target count and
        // whether the script sends a cooldown packet. Randuin's Omen's flags admit allies, not enemies: the recorded casts listed 146 allies, no enemy.
        foreach (var (item, spell, total, named, kept, targets, packet) in new (int, string, double, double, double, int, bool)[]
                 {
                     (2003, "RegenerationPotion", 2.0, 0.9, 0.9, 1, false), (2039, "PotionOfBrilliance", 2.0, 10.8, 10.8, 1, false),
                     (2042, "OracleElixirSight", 2.0, 0.9, 0.9, 1, false), (2044, "SightWard", 1.4, 0.0, 0.0, 0, false),
                     (3154, "WriggleLantern", 1.4, 0.0, 180.0, 0, true), (3142, "YoumusBlade", 1.0, 54.0, 60.0, 1, true),
                     (3143, "RanduinsOmen", 1.0, 54.0, 60.0, 1, true), (3157, "ZhonyasHourglass", 2.0, 81.0, 90.0, 1, true),
                     (3140, "QuicksilverSash", 2.0, 0.0, 90.0, 1, true), (3128, "DeathfireGrasp", 0.8, 54.0, 60.0, 1, true),
                     (3123, "Mourning", 0.8, 36.0, 20.0, 1, true),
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
            var targeted = item is 3128 or 3123;
            match.Cast(0, SpellSystem.ChampionSlotCount, targeted ? match.Hero(1) : hero);
            match.Runtime.Delivery.Flush();
            var wire = ItemWire(match, spell, "ItemPlacementMissile");
            var cast = WireCastOf(match, 0, spell);
            TestAssert.True(cast is not null, $"{spell} is announced");
            TestAssert.Equal(1, wire.Count(entry => entry == spell), $"{spell}: once");
            TestAssert.Near(total, cast!.TotalTime, 0.001, $"{spell}: the designer total");
            TestAssert.Near(named, cast.Cooldown, 0.001, $"{spell}: its record's cooldown with the reduction");
            TestAssert.Near(kept, hero.ItemCooldowns[0], 0.001, $"{spell}: the slot's cooldown");
            TestAssert.Equal(targets, cast.Targets.Length, $"{spell}: the listed units");
            if (targets > 0)
                TestAssert.True(cast.Targets.Contains(targeted ? match.Hero(1).NetId : hero.NetId), $"{spell}: lists its unit or its caster");
            TestAssert.Equal("A8", wire[wire.IndexOf(spell) + 1], $"{spell}: the use answer follows the cast answer");
            TestAssert.Equal(packet ? 1 : 0, wire.Count(entry => entry == "8B"), $"{spell}: only the script sends a cooldown packet");
            if (packet) TestAssert.True(wire.IndexOf("8B") > wire.IndexOf(spell), $"{spell}: after the cast answer");
            if (item is 2044 or 3154)
            {
                match.Runtime.Tick(0.05);
                wire = ItemWire(match, "ItemPlacementMissile");
                TestAssert.False(wire.Contains("ItemPlacementMissile"), $"{spell}: the placement has no cast answer");
                TestAssert.Equal(1, wire.Count(entry => entry == "41"), $"{spell}: it is one missile");
            }
        }
    }

    [Check("items-used-in-a-channel-end-it")]
    public static void ItemUseEndsTheChannel()
    {
        // The recorded pairs: a potion in Meditate, in Monsoon and in the Recall, and an active in the Recall.
        foreach (var (champion, slot, buff, item, used) in new[]
                 {
                     ("MasterYi", 1, "Meditate", 2003, "RegenerationPotion"), ("Janna", 3, "ReapTheWhirlwind", 2003, "RegenerationPotion"),
                     ("Annie", SpellSystem.RecallSlot, "Recall", 2003, "RegenerationPotion"),
                     ("Annie", SpellSystem.RecallSlot, "Recall", 3142, "SpectralFury"),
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
            TestAssert.True(hero.Buffs.Any(b => b.Name == used), $"{used}: the item is used");
            TestAssert.Equal(0, hero.ActiveScriptChannels, $"{buff}: {used} ends the channel at once");
            TestAssert.False(hero.Buffs.Any(b => b.Name == buff), $"{buff} is gone");
        }
    }

    [Check("items-refused-in-a-channel-leave-it")]
    public static void RefusedItemLeavesTheChannel()
    {
        using var match = new Match("Annie", Team.Order);
        var hero = match.Hero(0);
        hero.Inventory = [new(2003, 2), null, null, null, null, null];
        match.Runtime.Tick(0.05);
        hero.Health = hero.MaxHealth;
        match.Cast(0, SpellSystem.RecallSlot, hero);
        for (var i = 0; i < 20; i++) match.Runtime.Tick(0.05);
        TestAssert.True(hero.ActiveScriptChannels > 0, "the Recall is being channelled");
        TestAssert.False(match.TryCast(0, SpellSystem.ChampionSlotCount, hero), "the potion is refused at full health");
        TestAssert.False(hero.Buffs.Any(b => b.Name == "RegenerationPotion"), "a full health hero drinks nothing");
        TestAssert.True(hero.ActiveScriptChannels > 0, "and the Recall goes on");
    }

    [Check("items-used-in-every-channel-stop-it-unless-uncancellable")]
    public static void ItemUseInEveryChannel()
    {
        // The channels a player's own cast may stop, and the ones that carry CantCancelWhileChanneling. The recorded games hold a potion in
        // Meditate, Monsoon, the Recall and the capture; the client's rule is the same for every spell of the first list.
        foreach (var (champion, slot, seconds, goesOn) in new[]
                 {
                     ("FiddleSticks", 1, 1.0, false), ("Galio", 3, 0.8, false), ("Pantheon", 2, 0.6, false), ("Pantheon", 3, 1.0, false),
                     ("Malzahar", 3, 1.0, false), ("Katarina", 3, 1.0, false), ("Nunu", 3, 1.0, false), ("Gragas", 1, 0.7, false),
                     ("MissFortune", 3, 1.0, false), ("FiddleSticks", 3, 1.0, true), ("Caitlyn", 3, 1.0, true), ("Warwick", 3, 1.0, true),
                     ("Karthus", 3, 1.0, true),
                 })
        {
            using var match = new Match(champion, Team.Order);
            var hero = match.Hero(0);
            var spell = $"{champion} slot {slot}";
            hero.Inventory = [new(2003, 2), null, null, null, null, null];
            match.Runtime.Tick(0.05);
            hero.Health = 300;
            match.Cast(0, slot, match.Hero(1));
            for (var elapsed = 0.0; elapsed < seconds - 1e-9; elapsed += 0.05) match.Runtime.Tick(0.05);
            TestAssert.True(hero.ActiveScriptChannels > 0, $"{spell} is being channelled");
            match.Cast(0, SpellSystem.ChampionSlotCount, hero);
            TestAssert.True(hero.Buffs.Any(b => b.Name == "RegenerationPotion"), $"{spell}: the potion is drunk");
            TestAssert.Equal(1, hero.Inventory[0]?.Count ?? 0, $"{spell}: one charge is gone");
            TestAssert.Equal(goesOn, hero.ActiveScriptChannels > 0, $"{spell}: the channel goes on");
        }
    }

    [Check("summoner-spells-leave-a-channel-running")]
    public static void SummonerSpellLeavesTheChannel()
    {
        // The recorded pairs: Ignite in Drain, Nether Grasp, Death Lotus and Heartseeker, and Clairvoyance in the Recall.
        foreach (var (champion, slot, summoner, goesOn) in new[]
                 {
                     ("FiddleSticks", 1, "SummonerDot", true), ("Malzahar", 3, "SummonerDot", true), ("Katarina", 3, "SummonerDot", true),
                     ("Annie", SpellSystem.RecallSlot, "SummonerClairvoyance", true), ("Annie", SpellSystem.RecallSlot, "SummonerFlash", false),
                 })
        {
            using var match = new Match(champion, Team.Order);
            var hero = match.Hero(0);
            hero.SummonerSpells[0] = summoner;
            hero.SummonerCooldowns[0] = 0;
            match.Runtime.Tick(0.05);
            match.Cast(0, slot, slot == SpellSystem.RecallSlot ? hero : match.Hero(1));
            for (var i = 0; i < 20; i++) match.Runtime.Tick(0.05);
            TestAssert.True(hero.ActiveScriptChannels > 0, $"{champion} slot {slot} is being channelled");
            var target = match.Hero(1);
            TestAssert.True(match.Runtime.Spells.HandleCastRequest(hero, new SpellCastRequest(0, true,
                new Position3(target.Position.X, 0, target.Position.Z), new Position3(target.Position.X, 0, target.Position.Z), target.NetId),
                match.Runtime.World.Clock.Now()), $"{summoner} is cast");
            TestAssert.Equal(goesOn, hero.ActiveScriptChannels > 0, $"{champion} slot {slot}: the channel goes on after {summoner}");
            for (var i = 0; i < 4; i++) match.Runtime.Tick(0.05);
            TestAssert.Equal(goesOn, hero.ActiveScriptChannels > 0, $"{champion} slot {slot}: and still after a few steps");
        }
    }
}
