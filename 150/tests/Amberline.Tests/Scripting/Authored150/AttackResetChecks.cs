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

    // Riot's servers (1.0.0.146, 151 and 152) followed 43 of the 48 Titan's Wraths cast less than 1.2 s after an attack with the next one within 0.1 s.
    [Check("scripting.authored150-nautilus-titans-wrath-resets-his-attack")]
    public static void NautilusTitansWrathResetsHisAttack()
    {
        using var match = new Match("Nautilus", Team.Order, enemyChampion: "Annie");
        var nautilus = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(nautilus.Position.X + 120.0, nautilus.Position.Z);
        RealHealth150(match, annie);
        annie.Health = annie.MaxHealth = 100000;
        Attack150(match, 0, annie);
        TestAssert.True(Drops150(match, annie, 0.8).Count >= 1, "his first attack lands");
        match.Runtime.Tick(0.1);
        var before = nautilus.AttackCooldown;
        TestAssert.True(before > 0.4, "the next attack is still due later: " + before);
        TestAssert.True(Cast150(match, nautilus, 1, nautilus.Position), "Titan's Wrath is cast");
        match.Runtime.Tick(0.05);
        TestAssert.True(nautilus.AttackCooldown < 0.2 || nautilus.AttackCooldown > before, $"the timer was reset or the attack went at once ({before:0.00} -> {nautilus.AttackCooldown:0.00})");
        TestAssert.True(Drops150(match, annie, before).Count >= 1, "the next attack lands before the old one was due");
        TestAssert.True(HasBuff150(nautilus, "NautilusPiercingGazeShield"), "the shield holds");
    }

    // The same replays: a Titan's Wrath cast during the windup stopped that swing (0x33 0x11) and began another within 0.1 s.
    [Check("scripting.authored150-nautilus-titans-wrath-restarts-a-swing-in-its-windup")]
    public static void NautilusTitansWrathRestartsASwing()
    {
        double FirstHit(bool wrath)
        {
            using var match = new Match("Nautilus", Team.Order, enemyChampion: "Annie");
            var nautilus = match.Hero(0);
            var annie = match.Hero(1);
            annie.Position = new Position2(nautilus.Position.X + 120.0, nautilus.Position.Z);
            RealHealth150(match, annie);
            annie.Health = annie.MaxHealth = 100000;
            Attack150(match, 0, annie);
            match.Runtime.Tick(0.2);
            TestAssert.Near(100000, annie.Health, 0.5, "the first swing is still in its windup");
            if (wrath) TestAssert.True(Cast150(match, nautilus, 1, nautilus.Position), "Titan's Wrath is cast");
            var drops = Drops150(match, annie, 1.0);
            TestAssert.True(drops.Count >= 1, $"a hit lands (wrath {wrath})");
            return drops[0].T;
        }
        var plain = FirstHit(false);
        var restarted = FirstHit(true);
        TestAssert.True(restarted > plain + 0.1 && restarted < plain + 0.3, $"the swing begins again at the cast ({plain:0.00} -> {restarted:0.00})");
    }
}
