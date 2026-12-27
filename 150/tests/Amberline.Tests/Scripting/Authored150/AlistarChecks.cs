using Amberline.Core;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>1.0.0.150: Triumphant Roar's cooldown falls by 2 s for a unit that dies near Alistar (CharScriptAlistar), never for a hidden marker.</summary>
public static class Authored150AlistarChecks
{
    [Check("scripting.authored150-alistar-roar-cooldown-ignores-hidden-markers")]
    public static void HiddenMarkers()
    {
        // Player report: "Alistar's heal is reset by Ziggs's E". The minefield is twelve hidden placemarkers that an ExpirationTimer kills.
        using var match = new Match("Ziggs", foeChampion: "Alistar");
        match.Learn(5);
        match.Refill();
        match.Foe.SpellRanks[2] = 1;
        match.Foe.Position = new Position2(7500, 7600);
        match.Foe.SpellCooldowns[2] = 60.0;
        match.Advance(0.1);
        var start = (Left: match.Foe.SpellCooldowns[2], At: match.Now);
        TestAssert.True(match.Cast(2, at: new Position2(7500, 7000)), "Hexplosive Minefield");
        match.Advance(20.0);
        TestAssert.Near(start.Left - (match.Now - start.At), match.Foe.SpellCooldowns[2], 0.1, "the minefield's markers take nothing off the cooldown");
        // A real death still does.
        var victim = Enemy(match, "Victim", new Position2(7500, 7500), team: Team.Order);
        victim.Health = 1.0;
        var before = (Left: match.Foe.SpellCooldowns[2], At: match.Now);
        match.Runtime.Combat.QueueScriptedHit(match.Foe, victim, 999.0, DamageType.True, DamageSourceKind.Spell, 0.0);
        match.Advance(0.3);
        TestAssert.True(!victim.Alive, "the minion dies");
        TestAssert.Near(before.Left - 2.0 - (match.Now - before.At), match.Foe.SpellCooldowns[2], 0.1, "a minion's death takes 2 s off");
    }

    [Check("scripting.authored150-trundle-decompose-ignores-hidden-markers")]
    public static void TrundleHiddenMarkers()
    {
        // CharScriptTrundle has the same GetNoRender test as Alistar's: the enemy's hidden placemarkers do not heal him.
        using var match = new Match("Ziggs", foeChampion: "Trundle");
        match.Learn(5);
        match.Refill();
        match.Foe.Position = new Position2(7500, 7600);
        match.Foe.HealthRegen = 0.0;
        match.Advance(0.1);
        TestAssert.True(match.Cast(2, at: new Position2(7500, 7000)), "Hexplosive Minefield");
        match.Foe.Health = match.Foe.MaxHealth - 400.0;
        var heals = 0;
        for (var at = 0.0; at < 20.0; at += 0.1)
        {
            var before = match.Foe.Health;
            match.Advance(0.1);
            // The smallest Decompose heal is 2 percent of a marker's maximum health, given at once; regeneration is a fraction of a point per tick.
            if (match.Foe.Health - before > 1.5) heals++;
        }
        TestAssert.Equal(0, heals, "the minefield's markers do not heal Trundle");
    }
}
