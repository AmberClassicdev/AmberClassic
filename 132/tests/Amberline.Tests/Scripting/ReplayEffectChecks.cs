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
}
