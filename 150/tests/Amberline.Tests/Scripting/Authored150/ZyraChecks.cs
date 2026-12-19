using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation;

namespace Amberline.Tests;

/// <summary>NOT RETAIL: Zyra as written for Amberline (150/scripts), played in a headless match. Helpers in ZiggsChecks.cs.</summary>
public static partial class ChampionLiveRegressionChecks
{
    private static List<Entity> WithBuff150(Match match, string buff) => match.Runtime.World.Entities.Values
        .Where(u => u.Alive && u.Buffs.Any(b => b.Name.Equals(buff, StringComparison.OrdinalIgnoreCase))).ToList();

    [Check("scripting.authored150-zyra-q-bursts-and-grows-a-spitter-that-shoots")]
    public static void ZyraQ()
    {
        using var match = new Match("Zyra", Team.Order, enemyChampion: "Annie");
        var zyra = match.Hero(0);
        var annie = match.Hero(1);
        var spot = new Position2(zyra.Position.X + 500.0, zyra.Position.Z);
        annie.Position = new Position2(spot.X + 300.0, spot.Z);
        RealHealth150(match, annie);
        TestAssert.True(Cast150(match, zyra, 1, spot), "a seed is planted");
        match.Runtime.Tick(0.3);
        TestAssert.Equal(1, WithBuff150(match, "ZyraSeed").Count, "one seed");
        TestAssert.True(Cast150(match, zyra, 0, new Position2(spot.X + 150.0, spot.Z)), "Deadly Bloom is cast");
        var drops = Drops150(match, annie, 1.0);
        TestAssert.True(drops.Count >= 1, "the burst hits: " + string.Join(", ", drops));
        TestAssert.Near(Mitigated150(Effect150("ZyraQFissure", 1, 1) + Ap150(zyra, "ZyraQFissure"), annie.SpellBlock), drops[0].Damage, 2.0,
            "Deadly Bloom's damage");
        TestAssert.True(drops[0].T > 0.3, "after the delay");
        TestAssert.Equal(0, WithBuff150(match, "ZyraSeed").Count, "the seed grew");
        var plants = WithBuff150(match, "ZyraThorn");
        TestAssert.Equal(1, plants.Count, "a Thorn Spitter stands");
        var shots = Drops150(match, annie, 3.0);
        var shot = Mitigated150(Math.Max(30.0, 23.0 + 6.5 * zyra.Level) + zyra.AbilityPower * GameData.Default.Spell("ZyraQFissure").Coefficient2,
            annie.SpellBlock);
        TestAssert.True(shots.Count(d => Math.Abs(d.Damage - shot) < 1.0) >= 2, $"it shoots Annie ({shot:0.0}): " + string.Join(", ", shots));
        Drops150(match, annie, 8.0);
        TestAssert.Equal(0, WithBuff150(match, "ZyraThorn").Count, "the plant withers after 10 s");
    }

    [Check("scripting.authored150-zyra-e-roots-and-grows-a-lasher")]
    public static void ZyraE()
    {
        using var match = new Match("Zyra", Team.Order, enemyChampion: "Annie");
        var zyra = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(zyra.Position.X + 700.0, zyra.Position.Z);
        TestAssert.True(Cast150(match, zyra, 1, new Position2(zyra.Position.X + 300.0, zyra.Position.Z + 30.0)), "a seed is planted");
        match.Runtime.Tick(0.3);
        RealHealth150(match, annie);
        var before = annie.Health;
        TestAssert.True(Cast150(match, zyra, 2, annie.Position), "Grasping Roots is cast");
        var rooted = false;
        for (var i = 0; i < 45 && !rooted; i++) { match.Runtime.Tick(1.0 / 30.0); rooted = HasBuff150(annie, "ZyraGraspingRootsHold"); }
        TestAssert.True(rooted, "Annie is rooted");
        TestAssert.Near(Mitigated150(Effect150("ZyraGraspingRoots", 1, 1) + Ap150(zyra, "ZyraGraspingRoots"), annie.SpellBlock), before - annie.Health,
            2.0, "Grasping Roots' damage");
        TestAssert.Equal(1, WithBuff150(match, "ZyraGraspingPlant").Count, "a Vine Lasher stands");
    }

    [Check("scripting.authored150-zyra-w-has-two-charges")]
    public static void ZyraWCharges()
    {
        using var match = new Match("Zyra", Team.Order, enemyChampion: "Annie");
        var zyra = match.Hero(0);
        match.Hero(1).Position = new Position2(1000.0, 13000.0);
        TestAssert.True(Cast150(match, zyra, 1, new Position2(zyra.Position.X + 300.0, zyra.Position.Z)), "first seed");
        match.Runtime.Tick(0.5);
        TestAssert.True(Cast150(match, zyra, 1, new Position2(zyra.Position.X + 300.0, zyra.Position.Z + 200.0)), "second seed");
        match.Runtime.Tick(0.5);
        TestAssert.Equal(2, WithBuff150(match, "ZyraSeed").Count, "two seeds");
        TestAssert.True(zyra.SpellCooldowns[1] > 5.0, "then the slot waits for a charge: " + zyra.SpellCooldowns[1]);
    }

    [Check("scripting.authored150-zyra-r-damages-then-knocks-up")]
    public static void ZyraR()
    {
        using var match = new Match("Zyra", Team.Order, enemyChampion: "Annie");
        var zyra = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(zyra.Position.X + 500.0, zyra.Position.Z);
        RealHealth150(match, annie);
        var before = annie.Health;
        TestAssert.True(Cast150(match, zyra, 3, annie.Position), "Stranglethorns is cast");
        // The thicket comes at the cast frame.
        for (var i = 0; i < 30 && annie.Health >= before; i++) match.Runtime.Tick(1.0 / 30.0);
        TestAssert.Near(Mitigated150(Effect150("ZyraBrambleZone", 3, 1) + Ap150(zyra, "ZyraBrambleZone"), annie.SpellBlock), before - annie.Health, 2.0,
            "the thicket's damage");
        var lifted = -1.0;
        for (var i = 0; i < 90 && lifted < 0; i++) { match.Runtime.Tick(1.0 / 30.0); if (HasBuff150(annie, "ZyraBrambleZoneKnockUp")) lifted = i / 30.0; }
        TestAssert.True(lifted > 1.8, "the knock-up comes 2 s later: " + lifted);
    }

    [Check("scripting.authored150-zyra-passive-fires-after-her-death")]
    public static void ZyraPassive()
    {
        using var match = new Match("Zyra", Team.Order, enemyChampion: "Annie");
        var zyra = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(zyra.Position.X + 600.0, zyra.Position.Z);
        match.Runtime.Tick(0.2);
        RealHealth150(match, annie);
        var before = annie.Health;
        zyra.Health = 1.0;
        match.Runtime.Combat.ApplyHit(annie.NetId, zyra.NetId, 100.0, DamageType.True);
        TestAssert.False(zyra.Alive, "Zyra falls");
        Drops150(match, annie, 3.0);
        TestAssert.Near(100.0 + 25.0 * zyra.Level, before - annie.Health, 1.0, "the thorn's bolt");
    }

    [Check("scripting.authored150-zyra-a-fifth-seed-replaces-the-oldest")]
    public static void ZyraSeedLimit()
    {
        using var match = new Match("Zyra", Team.Order, enemyChampion: "Annie");
        var zyra = match.Hero(0);
        match.Hero(1).Position = new Position2(1000.0, 13000.0);
        var vars = (match.Runtime.Dependencies.ChampionDispatcher.FindModule("Zyra") as Amberline.Simulation.Spells.Bb.BbChampionModule)!.CharVars(zyra);
        Position2? first = null;
        for (var i = 0; i < 5; i++)
        {
            vars["SeedCharges"] = 2.0;
            zyra.SpellCooldowns[1] = 0.0;
            var spot = new Position2(zyra.Position.X + 300.0, zyra.Position.Z - 400.0 + i * 200.0);
            first ??= spot;
            TestAssert.True(Cast150(match, zyra, 1, spot), $"seed {i + 1}");
            match.Runtime.Tick(0.5);
        }
        var seeds = WithBuff150(match, "ZyraSeed");
        TestAssert.Equal(4, seeds.Count, "four seeds at most");
        TestAssert.False(seeds.Any(seed => Dist150(seed.Position, first!.Value) < 50.0), "the first seed gave way");
    }
}
