using Amberline.Core;
using Amberline.Network.Replication;

namespace Amberline.Tests;

public static partial class ChampionLiveRegressionChecks
{
    /// <summary>
    /// Owner, 21 December 2026: "E then R on Talon makes his R vanish". Cutthroat's script orders Talon to attack its target (AI_ATTACKTO), and the
    /// instant Shadow Assault left that order standing: the swing came 0.3 s after the cast and its BuffOnHitUnit ended the 2.5 s stealth. In Riot's 150
    /// and 151 replays Talon never swings within a second of an E then R (his next attack is the player's, 1 s or more later, and one of five
    /// stealths ran its 2.6 s). A script's attack order is replaced by the next cast, instant or not.
    /// </summary>
    [Check("spells-talon-shadow-assault-after-cutthroat-keeps-its-stealth")]
    public static void TalonShadowAssaultAfterCutthroatKeepsItsStealth()
    {
        using var match = new Match("Talon", Team.Order, ally: true);
        var talon = match.Hero(0);
        var foe = match.Hero(1);
        talon.Position = new Position2(7000, 7000);
        foe.Position = new Position2(7500, 7000);
        match.Hero(2).Position = new Position2(6000, 6000);
        match.Runtime.Tick(0.1); match.Runtime.Delivery.Flush(); match.Clear();
        for (var slot = 0; slot < 4; slot++) talon.SpellRanks[slot] = 3;
        match.Cast(0, 2, foe);
        match.Cast(0, 3, talon);
        for (var elapsed = 0.0; elapsed < 2.2; elapsed += 0.05)
        {
            match.Runtime.Tick(0.05); match.Runtime.Delivery.Flush(); match.Clear();
            if (elapsed > 0.1)
                TestAssert.True(VisibilityRules.IsStealthed(talon), $"Talon is still stealthed {elapsed:F2} s after Shadow Assault");
        }
        TestAssert.True(talon.AttackTarget is null, "the attack Cutthroat ordered is gone once Shadow Assault is cast");
    }
}
