using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation;

namespace Amberline.Tests;

/// <summary>NOT RETAIL: Syndra as written for Amberline (150/scripts), played in a headless match. Helpers in ZiggsChecks.cs.</summary>
public static partial class ChampionLiveRegressionChecks
{
    private static List<Entity> Spheres150(Match match) => match.Runtime.World.Entities.Values
        .Where(u => u.Alive && u.Buffs.Any(b => b.Name.Equals("SyndraQSpell", StringComparison.OrdinalIgnoreCase))).ToList();

    [Check("scripting.authored150-syndra-q-hits-and-leaves-a-sphere")]
    public static void SyndraQ()
    {
        using var match = new Match("Syndra", Team.Order, enemyChampion: "Annie");
        var syndra = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(syndra.Position.X + 500.0, syndra.Position.Z);
        RealHealth150(match, annie);
        TestAssert.True(Cast150(match, syndra, 0, annie.Position), "Dark Sphere is cast");
        var drops = Drops150(match, annie, 1.5);
        TestAssert.Equal(1, drops.Count, "one hit: " + string.Join(", ", drops));
        TestAssert.Near(Mitigated150(Effect150("SyndraQ", 1, 1) + Ap150(syndra, "SyndraQ"), annie.SpellBlock), drops[0].Damage, 2.0, "Dark Sphere's damage");
        TestAssert.True(drops[0].T > 0.3, "after the delay");
        var spheres = Spheres150(match);
        TestAssert.Equal(1, spheres.Count, "a sphere lies there");
        TestAssert.True(Dist150(spheres[0].Position, annie.Position) < 50.0, "where it landed");
        Drops150(match, annie, Effect150("SyndraQ", 2, 1) + 0.5);
        TestAssert.Equal(0, Spheres150(match).Count, "the sphere is gone after Effect2 seconds");
    }

    [Check("scripting.authored150-syndra-w-grabs-a-sphere-and-throws-it")]
    public static void SyndraW()
    {
        using var match = new Match("Syndra", Team.Order, enemyChampion: "Annie");
        var syndra = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(syndra.Position.X - 2000.0, syndra.Position.Z);
        var spot = new Position2(syndra.Position.X + 400.0, syndra.Position.Z + 200.0);
        TestAssert.True(Cast150(match, syndra, 0, spot), "Dark Sphere is cast");
        Drops150(match, annie, 1.0);
        TestAssert.Equal(1, Spheres150(match).Count, "a sphere to grab");
        TestAssert.True(Cast150(match, syndra, 1, spot), "Force of Will grabs");
        match.Runtime.Tick(0.1);
        TestAssert.True(HasBuff150(syndra, "SyndraWTooltip"), "Syndra holds it");
        TestAssert.True(Dist150(Spheres150(match)[0].Position, syndra.Position) < 200.0, "the sphere rides with her");
        annie.Position = new Position2(syndra.Position.X + 600.0, syndra.Position.Z);
        RealHealth150(match, annie);
        TestAssert.True(Cast150(match, syndra, 1, annie.Position), "Force of Will throws");
        var drops = Drops150(match, annie, 1.5);
        TestAssert.Equal(1, drops.Count, "one hit: " + string.Join(", ", drops));
        TestAssert.Near(Mitigated150(Effect150("SyndraW", 2, 1) + Ap150(syndra, "SyndraW"), annie.SpellBlock), drops[0].Damage, 2.0, "the throw's damage");
        TestAssert.True(HasBuff150(annie, "SyndraWSlow"), "slowed");
        TestAssert.False(HasBuff150(syndra, "SyndraWTooltip"), "the hold is over");
        TestAssert.True(syndra.SpellCooldowns[1] > 1.0, "the cooldown starts at the throw: " + syndra.SpellCooldowns[1]);
        var spheres = Spheres150(match);
        TestAssert.Equal(1, spheres.Count, "the sphere lies at the landing");
        TestAssert.True(Dist150(spheres[0].Position, annie.Position) < 60.0, "under Annie");
    }

    [Check("scripting.authored150-syndra-w-with-nothing-to-grab-costs-nothing")]
    public static void SyndraWEmpty()
    {
        using var match = new Match("Syndra", Team.Order, enemyChampion: "Annie");
        var syndra = match.Hero(0);
        var mana = syndra.Mana;
        Cast150(match, syndra, 1, new Position2(syndra.Position.X + 400.0, syndra.Position.Z));
        match.Runtime.Tick(0.1);
        TestAssert.False(HasBuff150(syndra, "SyndraWTooltip"), "nothing held");
        TestAssert.Near(mana, syndra.Mana, 1.0, "the mana is given back");
        TestAssert.True(syndra.SpellCooldowns[1] < 0.01, "no cooldown");
    }

    [Check("scripting.authored150-syndra-e-knocks-back-and-stuns-with-a-sphere")]
    public static void SyndraE()
    {
        using var match = new Match("Syndra", Team.Order, enemyChampion: "Annie", extraEnemy: true, extraEnemyChampion: "Ashe");
        var syndra = match.Hero(0);
        var annie = match.Hero(1);
        var ashe = match.Hero(2);
        ashe.Position = new Position2(syndra.Position.X - 3000.0, syndra.Position.Z);
        annie.Position = new Position2(syndra.Position.X - 2000.0, syndra.Position.Z);
        var spot = new Position2(syndra.Position.X + 300.0, syndra.Position.Z);
        TestAssert.True(Cast150(match, syndra, 0, spot), "Dark Sphere is cast");
        Drops150(match, annie, 1.0);
        annie.Position = new Position2(syndra.Position.X + 250.0, syndra.Position.Z + 40.0);
        ashe.Position = new Position2(syndra.Position.X + 1000.0, syndra.Position.Z);
        RealHealth150(match, annie);
        RealHealth150(match, ashe);
        var annieStart = annie.Position;
        TestAssert.True(Cast150(match, syndra, 2, new Position2(syndra.Position.X + 500.0, syndra.Position.Z)), "Scatter the Weak is cast");
        var annieDrops = Drops150(match, annie, 1.5);
        TestAssert.Equal(1, annieDrops.Count, "the cone hits Annie once: " + string.Join(", ", annieDrops));
        TestAssert.Near(Mitigated150(Effect150("SyndraE", 1, 1) + Ap150(syndra, "SyndraE"), annie.SpellBlock), annieDrops[0].Damage, 2.0, "the cone's damage");
        TestAssert.True(annie.Position.X > annieStart.X + 200.0, "Annie is knocked back: " + (annie.Position.X - annieStart.X));
        TestAssert.True(ashe.Health < ashe.MaxHealth - 1.0, "the pushed sphere hits Ashe");
    }

    [Check("scripting.authored150-syndra-e-stun-on-the-sphere-path")]
    public static void SyndraEStun()
    {
        using var match = new Match("Syndra", Team.Order, enemyChampion: "Annie");
        var syndra = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(syndra.Position.X - 2000.0, syndra.Position.Z);
        TestAssert.True(Cast150(match, syndra, 0, new Position2(syndra.Position.X + 300.0, syndra.Position.Z)), "Dark Sphere is cast");
        Drops150(match, annie, 1.0);
        annie.Position = new Position2(syndra.Position.X + 1000.0, syndra.Position.Z);
        TestAssert.True(Cast150(match, syndra, 2, new Position2(syndra.Position.X + 500.0, syndra.Position.Z)), "Scatter the Weak is cast");
        var stunned = false;
        for (var i = 0; i < 45 && !stunned; i++) { match.Runtime.Tick(1.0 / 30.0); stunned = HasBuff150(annie, "Stun"); }
        TestAssert.True(stunned, "the sphere stuns Annie on its path");
    }

    [Check("scripting.authored150-syndra-r-fires-three-plus-her-spheres")]
    public static void SyndraR()
    {
        using var match = new Match("Syndra", Team.Order, enemyChampion: "Annie");
        var syndra = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(syndra.Position.X - 2000.0, syndra.Position.Z);
        TestAssert.True(Cast150(match, syndra, 0, new Position2(syndra.Position.X, syndra.Position.Z + 300.0)), "Dark Sphere is cast");
        Drops150(match, annie, 1.0);
        syndra.SpellCooldowns[0] = 0.0;
        syndra.Mana = syndra.MaxMana;
        TestAssert.True(Cast150(match, syndra, 0, new Position2(syndra.Position.X, syndra.Position.Z - 300.0)), "a second sphere");
        Drops150(match, annie, 1.0);
        TestAssert.Equal(2, Spheres150(match).Count, "two spheres");
        annie.Position = new Position2(syndra.Position.X + 500.0, syndra.Position.Z);
        RealHealth150(match, annie);
        TestAssert.True(Cast150(match, syndra, 3, annie.Position, annie), "Unleashed Power is cast on Annie");
        var drops = Drops150(match, annie, 2.5);
        var one = Mitigated150(Effect150("SyndraR", 1, 1) + Ap150(syndra, "SyndraR"), annie.SpellBlock);
        // One sphere every 0.13 s: her own three, then the two on the ground. Each lands by itself.
        TestAssert.Near(5.0 * one, drops.Sum(drop => drop.Damage), 5.0, $"five spheres of {one:0.0}: " + string.Join(", ", drops));
        TestAssert.True(drops.Count >= 3, "the spheres land one after the other: " + string.Join(", ", drops));
        // Each sphere drops beside the target and lies there as a Dark Sphere.
        TestAssert.Equal(5, Spheres150(match).Count, "five spheres lie beside the target");
    }
}
