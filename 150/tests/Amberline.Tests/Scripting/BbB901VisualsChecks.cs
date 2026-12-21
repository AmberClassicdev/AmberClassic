using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Network.Protocol;
using Amberline.Simulation.Spells;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// Batch 901 (19 November 2026, the owner's 1.0.0.132 hand test): "Viktor E lacks ground effect (burned ground VFX)" and "Ahri W doesn't show the
/// VFX around her". docs/maintenance/2026-11-19-batch-901-visuals.md.
/// </summary>
public static class BbB901VisualsChecks
{
    // 1.0.0.150 (21 December 2026): Death Ray is the line missile ViktorDeathRayFixMissile, whose own particle draws the ground along the path, and
    // ViktorEntropicBeam_beam bound to and aimed at Viktor (Riot's server, a 1.0.0.148 game, 102 casts). The 1.0.0.132 trench unit and its two effects
    // are gone. A unit on the line is struck once, when the beam reaches it (780 per second).
    [Check("scripting.b901-viktor-death-ray-is-the-missile-of-150")]
    public static void ViktorDeathRayIsTheMissileOf150()
    {
        using var match = new Match("Viktor", foeChampion: "Orianna");
        match.Runtime.Waves!.AutomaticSpawningEnabled = false;
        match.Hero.Level = 6;
        match.Learn(2);
        match.Refill();
        var wire = Observe(match, Team.Order, match.Hero);
        var enemy = Observe(match, Team.Chaos, match.Foe, id: 9002);
        match.Advance(0.2);
        var before = match.Foe.Health;
        TestAssert.True(match.Cast(2, at: match.Foe.Position), "Death Ray is cast: " + match.CanCast(2, match.Foe).Reason);
        match.Advance(1.2);
        TestAssert.True(match.Foe.Health < before, "the beam strikes the unit on its line");
        var spell = SpellSystem.ProtocolHash("ViktorDeathRayFixMissile");
        foreach (var (client, capture) in new[] { ("Viktor's", wire), ("the enemy's", enemy) })
        {
            TestAssert.Equal(1, capture.Packets.Count(item => MissileOf(item.Packet) is { } missile && missile.Spell == spell), $"{client} client gets one beam missile");
            TestAssert.Equal(1, capture.Packets.Count(item => EffectNamed(item.Packet, "ViktorEntropicBeam_hit")), $"{client} client sees one hit");
            foreach (var gone in new[] { "ViktorEntropicBeam_tar_beam", "ViktorEntropicBeam_tar" })
                TestAssert.True(!capture.Packets.Any(item => EffectNamed(item.Packet, gone)), $"{gone}.troy is not sent");
        }
        var ray = wire.Packets.Select(item => item.Packet).First(packet => EffectNamed(packet, "ViktorEntropicBeam_beam"));
        TestAssert.Equal(match.Hero.NetId, BinaryPrimitives.ReadUInt32LittleEndian(ray.Plaintext.Span[29..]), "the beam is bound to Viktor");
        TestAssert.Equal(match.Hero.NetId, BinaryPrimitives.ReadUInt32LittleEndian(ray.Plaintext.Span[21..]), "the beam is aimed at Viktor");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    // AhriFoxFire's SelfExecute casts three AhriFoxFireMissile (CastType 4, Instacast) around Ahri. An Instacast missile child reaches every view as its
    // missile's creation alone (batch 582), so each client, Ahri's own and the enemy's, must get the three circle missiles' 0x41 (the orbiting fox-fires).
    [Check("scripting.b901-ahri-fox-fire-orbs-reach-every-client")]
    public static void AhriFoxFireOrbsReachEveryClient()
    {
        using var match = new Match("Ahri", foeChampion: "Orianna");
        match.Runtime.Waves!.AutomaticSpawningEnabled = false;
        match.Learn(1);
        match.Refill();
        match.Foe.Position = match.Hero.Position + new Position2(600, 0);
        var own = Observe(match, Team.Order, match.Hero);
        var enemy = Observe(match, Team.Chaos, match.Foe, id: 9002);
        match.Advance(0.2);
        TestAssert.True(match.Cast(1), "W is cast");
        // Past the fox-fires' 5 s life: each client must have built each orb exactly once (a second creation builds a second orb, batch 582).
        match.Advance(5.5);
        var spell = SpellSystem.ProtocolHash("AhriFoxFireMissile");
        foreach (var (name, wire) in new[] { ("Ahri's", own), ("the enemy's", enemy) })
        {
            var creations = wire.Packets.Select(item => MissileOf(item.Packet)).Where(missile => missile is { } found && found.Spell == spell)
                .Select(missile => missile!.Value.Missile).ToArray();
            TestAssert.Equal(3, creations.Distinct().Count(), $"{name} client gets the three orbiting fox-fires (AhriFoxFireMissile)");
            TestAssert.Equal(3, creations.Length, $"{name} client builds each fox-fire once (no second 0x41 or cast answer)");
        }
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }
}
