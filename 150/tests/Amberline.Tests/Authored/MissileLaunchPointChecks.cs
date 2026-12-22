using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Network.Protocol;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. Where the 1.0.0.150 client starts a missile: at the launch point of the cast info when its bit 0x08 is set, else at the caster's
/// bone. The values are those of Riot's 1.0.0.150 and 151 replays (the notes are in the scripts these checks read: DravenRCast, DravenDoubleShot,
/// CharScriptChogath, SyndraE).
/// </summary>
public static class MissileLaunchPointChecks
{
    [Check("authored150.missile-launch-points-as-riot-sent-them")]
    public static void LaunchPoints()
    {
        using (var match = new Match("Draven", foeChampion: "Ezreal"))
        {
            // The throw still starts 250 ahead of him, on the ground.
            var capture = Cast(match, 3, new Position2(7600, 7000));
            Expect(capture, "DravenR", new Position2(7250, 7000));
        }
        using (var match = new Match("Draven", foeChampion: "Ezreal"))
            Expect(Cast(match, 2, new Position2(7600, 7000)), "DravenDoubleShotMissile", new Position2(7000, 7000));
        using (var match = new Match("Syndra", foeChampion: "Ezreal"))
            Expect(Cast(match, 2, new Position2(7600, 7000)), "SyndraEMissile", null);
        using (var match = new Match("Chogath", foeChampion: "Ezreal"))
        {
            Place(match);
            var dummy = Enemy(match, "LaunchPointDummy", new Position2(7120, 7000));
            dummy.MaxHealth = dummy.Health = 100000.0;
            TestAssert.True(match.Cast(2), "Vorpal Spikes is turned on");
            match.Advance(0.5);
            var capture = Observe(match, Team.Order, match.Hero);
            TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, dummy), "attack queued");
            match.Advance(1.5);
            Expect(capture, "VorpalSpikesMissle", match.Hero.Position + new Position2(25, 0));
        }
    }

    private static void Place(Match match)
    {
        match.Learn(1);
        match.Refill();
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(9000, 9000);
    }

    private static WireCapture Cast(Match match, int slot, Position2 at)
    {
        Place(match);
        var capture = Observe(match, Team.Order, match.Hero);
        TestAssert.True(match.Cast(slot, at: at), "the spell is cast");
        match.Advance(1.0);
        return capture;
    }

    // The cast info ends every packet that carries one: the flags 18 bytes before the end, the launch point in the last 12.
    private static void Expect(WireCapture capture, string spell, Position2? launch)
    {
        var bytes = capture.Packets.Where(entry => MissileOf(entry.Packet) is { } missile && missile.Spell == SpellPackets.BuffNameHash(spell))
            .Select(entry => entry.Packet.Plaintext.ToArray()).FirstOrDefault();
        TestAssert.True(bytes is not null, $"{spell} is sent");
        TestAssert.Equal(launch is not null, (bytes![^18] & 0x08) != 0, $"{spell} names its launch point");
        if (launch is not { } point) return;
        TestAssert.Near(point.X, BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan(bytes.Length - 12)), 3.0, $"{spell} launch x");
        TestAssert.Near(point.Z, BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan(bytes.Length - 4)), 3.0, $"{spell} launch z");
    }
}
