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

    // Riot's servers (1.0.0.146, 151 and 152): 13 of the 14 Ravages cast well before her next attack was due were followed by one 0.22 to 0.27 s later.
    [Check("scripting.authored150-evelynn-ravage-resets-her-attack")]
    public static void EvelynnRavageResetsHerAttack() => AttackFollowsCast150("Evelynn", 2, onEnemy: true, 0.2, 0.35);

    // Riot's servers (1.0.0.149, 151 and 152): 8 of 8 Devastating Charges cast between two attacks were followed by one within 0.1 s.
    [Check("scripting.authored150-hecarim-devastating-charge-resets-his-attack")]
    public static void HecarimDevastatingChargeResetsHisAttack() => AttackFollowsCast150("Hecarim", 2, onEnemy: false, 0.0, 0.15);

    // The control: his Spirit of Dread leaves the timer alone (the next attack came when it was due in the same replays).
    [Check("scripting.authored150-hecarim-spirit-of-dread-does-not-reset-his-attack")]
    public static void HecarimSpiritOfDreadDoesNotResetHisAttack()
    {
        var (due, next) = NextAttack150("Hecarim", 1, onEnemy: false);
        TestAssert.True(Math.Abs(next - due) < 0.1, $"the next attack comes when it was due ({due:0.00}, came at {next:0.00})");
    }

    private static void AttackFollowsCast150(string champion, int slot, bool onEnemy, double earliest, double latest)
    {
        var (due, next) = NextAttack150(champion, slot, onEnemy);
        TestAssert.True(due > latest + 0.15, "the next attack was due later: " + due);
        TestAssert.True(next >= earliest && next <= latest, $"the attack follows the cast (due {due:0.00}, came at {next:0.00})");
    }

    /// <summary>Casts the spell just after a basic attack landed: when the next attack was due, and when it began (seconds after the cast).</summary>
    private static (double Due, double Next) NextAttack150(string champion, int slot, bool onEnemy)
    {
        using var match = new Match(champion, Team.Order, enemyChampion: "Annie");
        var hero = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(hero.Position.X + 120.0, hero.Position.Z);
        RealHealth150(match, annie);
        annie.Health = annie.MaxHealth = 100000;
        Attack150(match, 0, annie);
        TestAssert.True(Drops150(match, annie, 0.8).Count >= 1, "the first attack lands");
        var due = hero.AttackCooldown;
        TestAssert.True(Cast150(match, hero, slot, onEnemy ? annie.Position : hero.Position, onEnemy ? annie : null), "the spell is cast");
        const double step = 1.0 / 60.0;
        var last = hero.AttackCooldown;
        for (var t = step; t < 3.0; t += step)
        {
            match.Runtime.Tick(step);
            if (hero.AttackCooldown > last + 0.1) return (due, t);
            last = hero.AttackCooldown;
        }
        throw new InvalidOperationException("no attack followed");
    }
}
