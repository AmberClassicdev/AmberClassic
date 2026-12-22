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
}
