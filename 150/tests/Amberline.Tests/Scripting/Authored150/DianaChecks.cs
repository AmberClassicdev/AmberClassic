using Amberline.Core;
using Amberline.Simulation.Spells.Bb;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150: Diana plays from the scripts written for 150 (150/scripts; NOT RETAIL, the 150 client ships her scripts with their PreLoad only).
/// The figures are the 150 inibin numbers the scripts read at run time (DianaArc, DianaOrbs, DianaVortex, DianaTeleport).
/// </summary>
public static class Authored150DianaChecks
{
    private static Match Arena(int rank = 5)
    {
        var match = new Match("Diana", foeChampion: "Ezreal");
        match.Learn(rank);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7600, 7000);
        match.Refill();
        return match;
    }

    private static double Dist(Position2 a, Position2 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

    private static string Hits(Match match) => string.Join(" | ", match.Log.Hits);

    [Check("scripting.authored150-diana-passive-tooltip-shows-the-cleave-and-the-attack-speed")]
    public static void PassiveTooltip()
    {
        using var match = Arena();
        match.Advance(0.8);
        var passive = Buff(match.Hero, "DianaPassive");
        TestAssert.True(passive is not null, "Moonsilver Blade is on Diana");
        TestAssert.Near(20, passive!.Payload.TooltipValue1, 1e-3, "@f1@ is the cleave's base at level 1");
        TestAssert.Near(0.6 * (match.Hero.AbilityPower), passive.Payload.TooltipValue2, 1e-3, "@f2@ is 0.6 ability power");
        TestAssert.Near(20, passive.Payload.TooltipValue3, 1e-3, "@f3@ is the attack speed");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-diana-moonsilver-kill-still-sends-the-attack-damage-without-bit-3")]
    public static void MoonsilverKillSendsTheAttackDamage()
    {
        // Riot's 1.0.0.150/151 replays: when the third strike's magic cleave kills the unit, the swing's physical damage still goes out in the
        // same frame, as 0x04 (no bit 3) instead of 0x0C (193 of 193 such pairs ended the unit).
        using var match = Arena();
        var capture = Observe(match, match.Hero.Team, match.Hero);
        match.Foe.Position = new Position2(7120, 7000);
        match.Hero.HeroAutoAcquire = true;
        for (var i = 0; i < 80 && match.Log.Hits.Count(line => line.Contains("Diana->Foe ", StringComparison.Ordinal) && line.Contains(" Basic ", StringComparison.Ordinal)) < 2; i++)
            match.Advance(0.05);
        match.Foe.Health = 5;
        match.Advance(2.0);
        TestAssert.True(!match.Foe.Alive, $"the cleave kills the foe ({Hits(match)})");
        var damage = capture.Packets.Select(p => p.Packet.Plaintext.ToArray()).Where(b => b.Length == 18 && b[0] == 0x69 &&
            BitConverter.ToUInt32(b, 6) == match.Foe.NetId).ToList();
        var last = damage.TakeLast(2).ToList();
        TestAssert.Equal(2, last.Count, "two damage packets at the kill");
        TestAssert.Equal(1, (last[0][5] >> 4) & 3, $"the cleave first (magic) ({string.Join(" ", damage.Select(b => Convert.ToHexString(b.AsSpan(5, 1)) + ":" + BitConverter.ToSingle(b, 14).ToString("0")))}; {Hits(match)})");
        TestAssert.Equal(0, (last[1][5] >> 4) & 3, "then the swing (physical)");
        TestAssert.Equal(0, last[1][5] & 0x08, "without bit 3");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-diana-strikes-swing-her-three-attacks-in-turn-and-lapse")]
    public static void StrikesSwingInTurn()
    {
        // Riot's 1.0.0.150/151 replays: the first strike in attack slot 0x40 (the server's 0), the second in 0x41 and every swing under
        // DianaArcReady in 0x42 (952 of 952); without a strike for 3.3 to 4.3 s the count is dropped and DianaArcReady with it.
        using var match = Arena();
        var capture = Observe(match, match.Hero.Team, match.Hero);
        match.Foe.Position = new Position2(7120, 7000);
        match.Hero.HeroAutoAcquire = true;
        List<int> Swings() => capture.Packets.Select(p => p.Packet.Plaintext.ToArray()).Where(b => b.Length >= 15 && b[0] is 0x0D or 0x1D &&
            BitConverter.ToUInt32(b, 1) == match.Hero.NetId).Select(b => (int)b[14]).ToList();
        for (var i = 0; i < 200 && Swings().Count < 7; i++) match.Advance(0.05);
        TestAssert.True(Swings().Take(7).SequenceEqual([0, 0x41, 0x42, 0, 0x41, 0x42, 0]), $"three attacks in turn ({string.Join(" ", Swings().Select(s => s.ToString("X2")))})");
        for (var i = 0; i < 200 && Buff(match.Hero, "DianaArcReady") is null; i++) match.Advance(0.05);
        match.Hero.HeroAutoAcquire = false;
        match.Hero.Target = null;
        match.Foe.Position = new Position2(9500, 7000);
        match.Advance(2.5);
        TestAssert.True(Buff(match.Hero, "DianaArcReady") is not null, "the third strike is still ready 2.5 s after the second");
        match.Advance(2.2);
        TestAssert.True(Buff(match.Hero, "DianaArcReady") is null, "and lapsed 4.7 s after it");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-diana-closure-loads")]
    public static void ClosureLoads()
    {
        var module = new BbChampionModule("Diana");
        foreach (var name in new[] { "CharScriptDiana", "DianaArc", "DianaArcThrow", "DianaOrbs", "DianaOrbsMissile", "DianaShield", "DianaVortex",
                     "DianaVortexStun", "DianaArcSlow", "DianaTeleport", "DianaTeleportMarker", "DianaPassive", "DianaMoonlight" })
            TestAssert.True(module.ScriptNames.Contains(name, StringComparer.OrdinalIgnoreCase), $"{name} is in the closure");
    }

    [Check("scripting.authored150-diana-crescent-strike-hits-at-the-end-and-lights-moonlight")]
    public static void CrescentStrike()
    {
        using var match = Arena();
        TestAssert.True(match.Cast(0, match.Foe), "Crescent Strike casts at the foe 600 away");
        match.Advance(2.0);
        var hits = HitsOn(match, "Foe");
        TestAssert.Equal(1, hits.Count, $"the bolt strikes the foe once ({Hits(match)})");
        TestAssert.Near(230, hits[0].Raw, 1.0, "230 at rank 5, no ability power");
        TestAssert.True(Buff(match.Foe, "DianaMoonlight") is not null, "the foe is lit by Moonlight");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-diana-pale-cascade-shields-and-bursts")]
    public static void PaleCascade()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7150, 7000);
        TestAssert.True(match.Cast(1, match.Hero), "Pale Cascade casts");
        match.Advance(0.2);
        TestAssert.True(!match.Cast(1, match.Hero), "a second press while the orbs are out is refused");
        TestAssert.True(Buff(match.Hero, "DianaShield") is not null, "Diana is shielded");
        match.Advance(3.5);
        var hits = HitsOn(match, "Foe");
        TestAssert.True(hits.Count >= 1, $"an orb bursts on the foe beside her ({Hits(match)})");
        TestAssert.Near(76, hits[0].Raw, 1.0, "an orb deals 76 at rank 5");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    /// <summary>The third orb puts the shield back: Riot's 1.0.0.150/151 server showed Diana_W_shield_refreshed in place of Diana_W_shield, and did
    /// not send the first one again (322 casts of 323).</summary>
    [Check("scripting.authored150-diana-pale-cascade-refreshed-shield-shows-its-own-effect-alone")]
    public static void PaleCascadeRefreshedShield()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7150, 7000);
        TestAssert.True(match.Cast(1, match.Hero), "Pale Cascade casts");
        match.Advance(3.5);
        TestAssert.Equal(1, match.Log.Effects.Count(line => line.Contains("diana_w_shield_refreshed.troy", StringComparison.OrdinalIgnoreCase)), "the third orb refreshes the shield");
        TestAssert.Equal(1, match.Log.Effects.Count(line => line.Contains("diana_w_shield.troy", StringComparison.OrdinalIgnoreCase)), "the first effect is sent once");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    /// <summary>Riot's 1.0.0.150/151 replays (150/replays): no orb bursts sooner than 0.55 s after the cast (three 75-unit updates, as the shipped
    /// Fox-Fire orb counts), and the unit Diana attacks is reached within one turn of the orbs (212 of 235 casts). An orb reaches 165
    /// (DianaOrbs' CastRadiusSecondary 315 less the orbit's 150; not measured).</summary>
    [Check("scripting.authored150-diana-pale-cascade-orbs-arm-after-three-updates-and-reach-her-attack-range")]
    public static void PaleCascadeArmsAndReaches()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7150, 7000);
        TestAssert.True(match.Cast(1, match.Hero), "Pale Cascade casts");
        match.Advance(0.5);
        TestAssert.Equal(0, HitsOn(match, "Foe").Count, $"no orb bursts in the first half second, on a foe standing on the orbit ({Hits(match)})");
        match.Advance(0.2);
        TestAssert.True(HitsOn(match, "Foe").Count >= 1, $"an orb has burst on it by 0.7 s ({Hits(match)})");

        using var far = Arena();
        far.Foe.Position = new Position2(7260, 7000);
        TestAssert.True(far.Cast(1, far.Hero), "Pale Cascade casts");
        far.Advance(2.6);
        TestAssert.True(HitsOn(far, "Foe").Count >= 1, $"a foe 260 away, at her attack range, is reached within one turn ({Hits(far)})");

        using var out_ = Arena();
        out_.Foe.Position = new Position2(7340, 7000);
        TestAssert.True(out_.Cast(1, out_.Hero), "Pale Cascade casts");
        out_.Advance(3.9);
        TestAssert.Equal(0, HitsOn(out_, "Foe").Count, $"a foe 340 away is out of the orbs' reach ({Hits(out_)})");
    }

    [Check("scripting.authored150-diana-moonfall-pulls-and-slows")]
    public static void Moonfall()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7400, 7000);
        TestAssert.True(match.Cast(2, match.Hero), "Moonfall casts");
        match.Advance(1.3);
        // Riot's 1.0.0.150 pull (NA replay 97b41d48): to 100 from Diana's centre, no cap, here 400 -> 100 at 400 units/s.
        TestAssert.Near(100, Dist(match.Hero.Position, match.Foe.Position), 15, $"the foe is drawn to 100 from her ({Dist(match.Hero.Position, match.Foe.Position):0})");
        TestAssert.True(Buff(match.Foe, "DianaArcSlow") is not null, "then slowed");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-diana-lunar-rush-dashes-and-resets-on-moonlight")]
    public static void LunarRush()
    {
        using var match = Arena(rank: 3);
        TestAssert.True(match.Cast(0, match.Foe), "Crescent Strike lights the foe");
        match.Advance(1.5);
        match.Refill();
        TestAssert.True(match.Cast(3, match.Foe), "Lunar Rush casts on the foe");
        match.Advance(1.5);
        TestAssert.True(Dist(match.Hero.Position, match.Foe.Position) < 250, $"Diana reached the foe ({Dist(match.Hero.Position, match.Foe.Position):0})");
        TestAssert.True(HitsOn(match, "Foe").Any(hit => Math.Abs(hit.Raw - 220) < 1.0), $"Lunar Rush deals 220 at rank 3 ({Hits(match)})");
        TestAssert.True(match.Hero.SpellCooldowns[3] <= 0.0, $"Moonlight refreshed the cooldown ({match.Hero.SpellCooldowns[3]})");
        TestAssert.True(Buff(match.Foe, "DianaMoonlight") is null, "Moonlight is consumed");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-diana-moonsilver-blade-cleaves-every-third-strike")]
    public static void MoonsilverBlade()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7100, 7000);
        match.Hero.HeroAutoAcquire = true;
        match.Advance(5.0);
        TestAssert.True(HitsOn(match, "Foe").Any(hit => hit.Kind == "Proc" || Math.Abs(hit.Raw - 20) < 0.5), $"a third strike cleaves for 20 at level 1 ({Hits(match)})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-diana-crescent-strike-flies-the-aimed-arc-with-its-two-trails")]
    public static void CrescentStrikeArc()
    {
        // The bolt and its two trails are three circle missiles (0x41 in the 132 numbering); the trails' names are put in the two extra
        // slots for the cast and the slots are named back (four 0x35). At 600 the pair is DianaArcThrowInner3 / DianaArcThrowOuter3. The
        // bolt's circle has the record's radius, 480: it reaches the point after 2 asin(600 / 960) / 3.5 = 0.386 s of flight.
        using var match = Arena();
        var wire = Observe(match, match.Hero.Team, match.Hero);
        match.Advance(0.5);
        var castAt = match.Now;
        TestAssert.True(match.Cast(0, match.Foe), "Crescent Strike casts at the foe 600 away");
        match.Advance(2.0);
        var packets = ((IEnumerable<(double At, Amberline.Network.Protocol.PlaintextPacket Packet)>)wire.Packets).Where(entry => entry.At >= castAt).ToList();
        int Count(byte opcode) => packets.Count(entry => entry.Packet.Plaintext.Span[0] == opcode);
        string Names() => string.Join(",", packets.Where(entry => entry.Packet.Plaintext.Span[0] == 0x35)
            .Select(entry => System.Text.Encoding.ASCII.GetString(entry.Packet.Plaintext.Span[6..]).TrimEnd((char)0)));
        TestAssert.Equal("DianaArcThrowInner3,DianaArcThrowOuter3,DianaArcThrow,DianaArcThrowOuter", Names(), "the trail pair is named for the cast, then the slots' own spells");
        TestAssert.Equal(3, Count(0x41), "the bolt and two trails are sent");
        TestAssert.Equal(3, Count(0x5E), "the three missiles end at the explosion");
        var launched = packets.First(entry => entry.Packet.Plaintext.Span[0] == 0x41).At;
        var hit = HitsOn(match, "Foe");
        TestAssert.Equal(1, hit.Count, $"the foe is struck once ({Hits(match)})");
        TestAssert.Near(0.386, hit[0].At - launched, 0.07, "the bolt flies the arc of radius 480");
        TestAssert.True(Count(0x8D) >= 4, $"hit, explosion and the two Moonlight effects are sent ({Count(0x8D)})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, $"no script failure ({string.Join(" | ", match.Module.ScriptFailures)})");
    }
}
