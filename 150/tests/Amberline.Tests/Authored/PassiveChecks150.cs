using Amberline.Core;
using Amberline.Simulation;
using Amberline.Simulation.Spells;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. Garen's and Sona's passives as written for 1.0.0.150 in 150/scripts: Perseverance's 9 s delay that lane minions do not
/// reset (1.0.0.145 notes, Riot's 1.0.0.151 replays), and Power Chord's 8 + 10 x level bonus (1.0.0.136 notes).
/// </summary>
public static class PassiveChecks150
{
    private static ISpellCombatService Combat(Match match) => (ISpellCombatService)typeof(SpellSystem).GetField("_combat",
        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(match.Runtime.Spells)!;

    [Check("authored150.garen-perseverance-regenerates-and-waits-9-s-after-champion-damage-not-minion-damage")]
    public static void Perseverance()
    {
        using var match = new Match("Garen", foeChampion: "Orianna");
        match.Learn(1);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7300, 7000);
        match.Advance(0.5);
        TestAssert.True(Buff(match.Hero, "GarenPassive") is not null, $"the 150 passive buff is on ({Names(match.Hero)})");
        TestAssert.True(Buff(match.Hero, "GarenRecouperate1") is not null, "he regenerates");
        match.Hero.Health = match.Hero.MaxHealth - 500;
        var before = match.Hero.Health;
        match.Advance(2.0);
        var withPassive = match.Hero.Health - before;
        var minion = LaneMinion(match, new Position2(7100, 7000));
        Combat(match).ApplyDamage(minion, match.Hero, 20, DamageType.Physical, DamageSourceKind.Basic);
        match.Advance(0.3);
        TestAssert.True(Buff(match.Hero, "GarenRecoupDebuff") is null && Buff(match.Hero, "GarenRecouperate1") is not null, "lane minion damage does not stop it");
        Combat(match).ApplyDamage(match.Foe, match.Hero, 20, DamageType.Physical, DamageSourceKind.Spell);
        match.Advance(0.3);
        TestAssert.True(Buff(match.Hero, "GarenRecoupDebuff") is not null && Buff(match.Hero, "GarenRecouperate1") is null, "champion damage stops it");
        match.Hero.Health = match.Hero.MaxHealth - 500;
        before = match.Hero.Health;
        match.Advance(2.0);
        var without = match.Hero.Health - before;
        TestAssert.Near(2 * 0.005 * match.Hero.MaxHealth, withPassive - without, 1.0, $"0.5% of max health a second over the natural regeneration ({withPassive} - {without})");
        match.Advance(6.4);
        TestAssert.True(Buff(match.Hero, "GarenRecouperate1") is null, "still stopped 8.7 s later");
        match.Advance(1.8);
        TestAssert.True(Buff(match.Hero, "GarenRecouperate1") is not null, "back 9 to 10 s after the hit (the timer is looked at once a second)");
    }

    [Check("authored150.sona-power-chord-deals-8-plus-10-per-level")]
    public static void PowerChord()
    {
        using var match = new Match("Sona", foeChampion: "Orianna");
        match.Learn(1);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7400, 7000);
        match.Foe.SpellBlock = 0;
        match.Foe.Armor = 0;
        for (var cast = 0; cast < 3; cast++)
        {
            match.Refill();
            TestAssert.True(match.Cast(2), $"Song of Celerity cast {cast + 1}");
            match.Advance(1.0);
        }
        TestAssert.True(Buff(match.Hero, "SonaPowerChord") is not null || Buff(match.Hero, "SonaPowerChordReady") is not null, $"Power Chord is ready ({Names(match.Hero)})");
        TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe), "attack queued");
        match.Advance(2.0);
        var bonus = 8 + 10 * match.Hero.Level;
        TestAssert.Equal(1, HitsOn(match, "Foe").Count(hit => hit.Kind == "Spell" && Math.Abs(hit.Raw - bonus) < 0.05), $"8 + 10 x level magic damage before resistance ({string.Join(", ", HitsOn(match, "Foe"))})");
    }
}
