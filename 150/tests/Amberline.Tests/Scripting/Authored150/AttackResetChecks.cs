using Amberline.Core;

namespace Amberline.Tests;

/// <summary>Spells that reset the basic-attack timer, measured on Riot's 1.0.0.151 replays. Helpers in ZiggsChecks.cs.</summary>
public static partial class ChampionLiveRegressionChecks
{
    // Riot's servers followed 38 of 82 Burst of Speed casts, within 0.3 s, with an attack packet earlier than the next one was due.
    [Check("scripting.authored150-fiora-burst-of-speed-resets-her-attack")]
    public static void FioraBurstOfSpeedResetsHerAttack()
    {
        using var match = new Match("Fiora", Team.Order, enemyChampion: "Annie");
        var fiora = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(fiora.Position.X + 120.0, fiora.Position.Z);
        RealHealth150(match, annie);
        annie.Health = annie.MaxHealth = 100000;
        Attack150(match, 0, annie);
        TestAssert.True(Drops150(match, annie, 0.8).Count >= 1, "her first attack lands");
        match.Runtime.Tick(0.1);
        var before = fiora.AttackCooldown;
        TestAssert.True(before > 0.4, "the next attack is still due later: " + before);
        TestAssert.True(Cast150(match, fiora, 2, fiora.Position), "Burst of Speed is cast");
        match.Runtime.Tick(0.05);
        TestAssert.True(fiora.AttackCooldown < 0.2 || fiora.AttackCooldown > before, $"the timer was reset or the attack went at once ({before:0.00} -> {fiora.AttackCooldown:0.00})");
    }
}
