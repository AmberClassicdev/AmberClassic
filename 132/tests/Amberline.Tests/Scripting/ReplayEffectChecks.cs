using Amberline.Core;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// Effects measured in the 1.0.0.132 replays (264 games recorded on Riot's servers; effect packet 0x8D, one group per name hash, flags 0x20 for a
/// script's BBSpellEffectCreate and 0 for the default hit pass of the spell's inibin).
/// </summary>
public static class ReplayEffectChecks
{
    // Hungering Strike's TargetExecute creates Master Yi's Meditate_eff.troy bound to Warwick, target object the unit he hits. Replays: seen
    // (flags 0x20, target-object netid the Q's target, bind netid Warwick) within 1 s of 2207 of Warwick's 2284 Hungering Strike casts in 45 games.
    [Check("scripting.replay-fx-warwick-hungering-strike-sends-the-meditate-effect")]
    public static void HungeringStrikeSendsTheMeditateEffect()
    {
        using var match = new Match("Warwick", foeChampion: "Orianna");
        match.Runtime.Waves!.AutomaticSpawningEnabled = false;
        match.Learn(1);
        match.Refill();
        match.Foe.Position = match.Hero.Position + new Position2(200, 0);
        var own = Observe(match, Team.Order, match.Hero);
        var enemy = Observe(match, Team.Chaos, match.Foe, id: 9002);
        match.Advance(0.2);
        TestAssert.True(match.Cast(0, match.Foe), "Hungering Strike is cast: " + match.CanCast(0).Reason);
        match.Advance(0.5);
        foreach (var (client, wire) in new[] { ("Warwick's", own), ("the enemy's", enemy) })
        {
            var packets = wire.Packets.Select(item => item.Packet).ToArray();
            TestAssert.Equal(1, packets.Count(packet => EffectNamed(packet, "Meditate_eff")), $"{client} client gets Meditate_eff once");
            TestAssert.True(packets.Any(packet => EffectNamed(packet, "HungeringStrike_tar")), $"{client} client gets the Q's own hit effect");
        }
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    // The default hit pass (the inibin's HitEffectName under HaveHitEffect, sent as 0x8D with flags 0) runs only for a script with a
    // TargetExecute hook. Replays: all 91 cast spells with HaveHitEffect and TargetExecute show it; none of the 30 without TargetExecute does, over
    // 35 937 casts. RenektonCleave (SelfExecute only) names Akali's akali_shadowSwipe_tar: 0 packets in 2974 casts over the 44 games without Akali.
    [Check("scripting.replay-fx-renekton-cull-the-meek-sends-no-akali-hit-effect")]
    public static void CullTheMeekSendsNoAkaliHitEffect()
    {
        using var match = new Match("Renekton", foeChampion: "Orianna");
        match.Runtime.Waves!.AutomaticSpawningEnabled = false;
        match.Learn(1);
        match.Refill();
        match.Foe.Position = match.Hero.Position + new Position2(150, 0);
        var own = Observe(match, Team.Order, match.Hero);
        var enemy = Observe(match, Team.Chaos, match.Foe, id: 9002);
        match.Advance(0.2);
        var health = match.Foe.Health;
        TestAssert.True(match.Cast(0), "Cull the Meek is cast: " + match.CanCast(0).Reason);
        match.Advance(0.5);
        TestAssert.True(match.Foe.Health < health, "fixture: the Q hits Orianna");
        foreach (var (client, wire) in new[] { ("Renekton's", own), ("the enemy's", enemy) })
        {
            var packets = wire.Packets.Select(item => item.Packet).ToArray();
            TestAssert.Equal(0, packets.Count(packet => EffectNamed(packet, "akali_shadowSwipe_tar")), $"{client} client gets no akali_shadowSwipe_tar");
            TestAssert.True(packets.Any(packet => EffectNamed(packet, "RenektonCleave_trail", "renektoncleave_trail_rage")),
                $"{client} client still gets the Q's own trail");
        }
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    // The control: AkaliShadowSwipe has the same inibin hit fields (akali_shadowSwipe_tar) and a TargetExecute hook. Replays: 3849 flags-0 packets
    // bound to the units hit, on 1581 of Akali's 1713 Crescent Slash casts (20 games).
    [Check("scripting.replay-fx-akali-crescent-slash-keeps-its-hit-effect")]
    public static void CrescentSlashKeepsItsHitEffect()
    {
        using var match = new Match("Akali", foeChampion: "Orianna");
        match.Runtime.Waves!.AutomaticSpawningEnabled = false;
        match.Learn(1);
        match.Refill();
        match.Foe.Position = match.Hero.Position + new Position2(150, 0);
        var own = Observe(match, Team.Order, match.Hero);
        match.Advance(0.2);
        var health = match.Foe.Health;
        TestAssert.True(match.Cast(2), "Crescent Slash is cast: " + match.CanCast(2).Reason);
        match.Advance(0.5);
        TestAssert.True(match.Foe.Health < health, "fixture: the E hits Orianna");
        TestAssert.Equal(1, own.Packets.Count(item => EffectNamed(item.Packet, "akali_shadowSwipe_tar")), "Akali's client gets akali_shadowSwipe_tar once");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }
}
