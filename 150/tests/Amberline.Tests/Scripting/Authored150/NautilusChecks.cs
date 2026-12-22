using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Data;
using Amberline.Simulation;

namespace Amberline.Tests;

/// <summary>NOT RETAIL: Nautilus as written for Amberline (150/scripts), played in a headless match. Helpers in ZiggsChecks.cs.</summary>
public static partial class ChampionLiveRegressionChecks
{
    private static double Ap150(Entity hero, string spell, string field = "Coefficient") =>
        hero.AbilityPower * (field == "Coefficient2" ? GameData.Default.Spell(spell).Coefficient2 : GameData.Default.Spell(spell).Coefficient);

    [Check("scripting.authored150-nautilus-tooltips-show-the-saved-cooldown-and-the-bonus-health")]
    public static void NautilusTooltips150()
    {
        using var match = new Match("Nautilus", Team.Order, enemyChampion: "Annie");
        var nautilus = match.Hero(0);
        match.Runtime.Tick(0.5);
        var q = nautilus.ScriptSpellTooltips[0][0];
        var w = nautilus.ScriptSpellTooltips[1][0];
        TestAssert.True(q > 0, $"Dredge Line @f1@ is the seconds a wall hit saves ({q:0.00})");
        TestAssert.True(w >= 0, "Titan's Wrath @f1@ is written");
    }

    // Riot's 1.0.0.151 and 1.0.0.152 replays: the plain run up to 357 movement speed, Run1 at 370 and 377.4, Run2 at 489, and Run1 again within
    // 0.26 s of the end of Dredge Line.
    [Check("scripting.authored150-nautilus-run-clip-follows-his-speed")]
    public static void NautilusRun()
    {
        foreach (var skin in new[] { 0, 1, 2, 3 })
        {
            using var match = new Match("Nautilus", Team.Order, enemyChampion: "Annie");
            var nautilus = match.Hero(0);
            nautilus.SkinId = skin;
            match.Hero(1).Position = new Position2(nautilus.Position.X + 3000.0, nautilus.Position.Z);
            string? Run() => nautilus.ScriptAnimationOverrides.GetValueOrDefault("run");
            void SpeedUpTo(double speed)
            {
                if (nautilus.Buffs.FirstOrDefault(b => b.Name == "ProbeHaste") is { } old) match.Runtime.Buffs.RemoveBuff(nautilus, old.Slot);
                match.Runtime.Tick(0.1);
                var raw = speed > 475.0 ? 490.0 + (speed - 475.0) / 0.5 : speed; // the movement speed caps: 80 % from 415, half from 490
                match.Runtime.Buffs.AddBuff(nautilus, "ProbeHaste", BuffType.Haste, 60.0, nautilus.NetId, new BuffPayload { MoveSpeedPercent = raw / nautilus.Speed - 1.0 });
                match.Runtime.Tick(0.6);
                TestAssert.Near(speed, nautilus.Speed, 0.2, "the haste");
            }
            match.Runtime.Tick(0.6);
            TestAssert.Equal(null, Run(), $"skin {skin}: the plain run at {nautilus.Speed}");
            foreach (var (speed, clip) in new (double, string?)[] { (357.0, null), (370.0, "Run1"), (489.0, "Run2"), (377.4, "Run1"), (350.0, null), (370.0, "Run1") })
            {
                SpeedUpTo(speed);
                TestAssert.Equal(clip, Run(), $"skin {skin}: the run at {speed}");
            }
            match.Clear();
            match.Runtime.Tick(2.0);
            TestAssert.False(string.Join("\n", Steps150(match, 0.5)).Contains("SetAnimStates"), $"skin {skin}: sent once, not on every pass");
            TestAssert.True(Cast150(match, nautilus, 0, new Position2(nautilus.Position.X - 900.0, nautilus.Position.Z)), "Dredge Line is cast");
            match.Runtime.Tick(0.35);
            TestAssert.Equal("Spell1_idle", Run(), $"skin {skin}: the hold of Dredge Line");
            for (var t = 0; t < 40 && HasBuff150(nautilus, "NautilusFacingFix"); t++) match.Runtime.Tick(0.05);
            TestAssert.False(HasBuff150(nautilus, "NautilusFacingFix"), "the anchor is back");
            match.Runtime.Tick(0.3);
            TestAssert.Equal("Run1", Run(), $"skin {skin}: the clip of his speed again");
        }
    }

    [Check("scripting.authored150-nautilus-q-hooks-an-enemy-and-both-meet")]
    public static void NautilusQHooks()
    {
        using var match = new Match("Nautilus", Team.Order, enemyChampion: "Annie");
        var nautilus = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(nautilus.Position.X + 600.0, nautilus.Position.Z);
        var start = nautilus.Position;
        RealHealth150(match, annie);
        TestAssert.True(Cast150(match, nautilus, 0, annie.Position), "Dredge Line is cast");
        var drops = Drops150(match, annie, 2.0);
        TestAssert.Equal(1, drops.Count, "one hit: " + string.Join(", ", drops));
        TestAssert.Near(Mitigated150(Effect150("NautilusAnchorDrag", 1, 1) + Ap150(nautilus, "NautilusAnchorDrag"), annie.SpellBlock),
            drops[0].Damage, 2.0, "Dredge Line's damage");
        // They are pulled to 75 units apart, Nautilus over 0.813 * gap - 194 (the fit of Riot's 1.0.0.150/151 pulls, NautilusAnchorDragMissile.lua),
        // then the pull's end throws Annie back 150 (NautilusMinorKnockAway).
        var gap = Dist150(nautilus.Position, annie.Position);
        TestAssert.True(gap > 200.0 && gap < 250.0, "they meet, then Annie is thrown back a little: " + gap);
        TestAssert.Near(0.813 * 600.0 - 194.0, nautilus.Position.X - start.X, 6.0, "Nautilus's share of the way at 600");
    }

    [Check("scripting.authored150-nautilus-q-on-terrain-pulls-him-and-halves-the-cooldown")]
    public static void NautilusQTerrain()
    {
        using var match = new Match("Nautilus", Team.Order, enemyChampion: "Annie");
        var nautilus = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(1000.0, 13000.0);
        var navigation = match.Runtime.Spells.Movement.Navigation;
        // A walkable point with a wall 300 to 700 units east of it and open ground in between.
        Position2? found = null;
        for (var x = 1500.0; x < 12500.0 && found is null; x += 100.0)
            for (var z = 1500.0; z < 12500.0 && found is null; z += 100.0)
            {
                var here = new Position2(x, z);
                if (!navigation.IsMovementWalkable(here)) continue;
                var open = 0.0;
                while (open < 800.0 && navigation.IsMovementWalkable(new Position2(x + open + 25.0, z))) open += 25.0;
                if (open is >= 300.0 and <= 700.0) found = here;
            }
        TestAssert.True(found is not null, "a wall to throw at");
        nautilus.Position = found!.Value;
        var start = nautilus.Position;
        TestAssert.True(Cast150(match, nautilus, 0, new Position2(start.X + 900.0, start.Z)), "Dredge Line is cast at the wall");
        Drops150(match, annie, 2.0);
        TestAssert.True(nautilus.Position.X > start.X + 150.0, "Nautilus pulls himself to the wall: " + (nautilus.Position.X - start.X));
        var full = GameData.Default.Spell("NautilusAnchorDrag").Raw.TryGetValue(InibinReader.KeyHash("SpellData*Cooldown1"), out var value)
            ? value.AsDouble() : 0.0;
        TestAssert.True(nautilus.SpellCooldowns[0] < full * 0.5, $"the cooldown is cut: {nautilus.SpellCooldowns[0]} of {full}");
    }

    // Riot's replays: throws that met nothing end 1074 to 1075 from Nautilus in 1.0.0.146 (3) and 1073 to 1077 in 1.0.0.151 and 152 (17).
    [Check("scripting.authored150-nautilus-q-reaches-1075")]
    public static void NautilusQReach()
    {
        foreach (var (away, hooks) in new[] { (1000.0, true), (1065.0, true), (1085.0, false) })
        {
            using var match = new Match("Nautilus", Team.Order, enemyChampion: "Annie");
            var nautilus = match.Hero(0);
            var annie = match.Hero(1);
            var navigation = match.Runtime.Spells.Movement.Navigation;
            Position2? found = null;
            for (var x = 1500.0; x < 12500.0 && found is null; x += 100.0)
                for (var z = 1500.0; z < 12500.0 && found is null; z += 100.0)
                    if (Enumerable.Range(0, 48).All(i => navigation.IsMovementWalkable(new Position2(x + 25.0 * i, z)))) found = new Position2(x, z);
            TestAssert.True(found is not null, "1200 units of open ground");
            nautilus.Position = found!.Value;
            annie.Position = new Position2(nautilus.Position.X + away, nautilus.Position.Z);
            RealHealth150(match, annie);
            TestAssert.True(Cast150(match, nautilus, 0, annie.Position), "Dredge Line is cast");
            var hooked = false;
            for (var t = 0.0; t < 1.2; t += 1.0 / 30.0)
            {
                match.Runtime.Tick(1.0 / 30.0);
                hooked |= HasBuff150(annie, "NautilusAnchorDragRoot");
            }
            TestAssert.Equal(hooks, hooked, $"an enemy {away} away is hooked");
        }
    }

    [Check("scripting.authored150-nautilus-q-hooks-an-enemy-against-a-wall")]
    public static void NautilusQAgainstAWall()
    {
        var cases = 0;
        foreach (var (steps, gap) in new[] { (5, 25.0), (6, 25.0), (7, 25.0), (12, 25.0), (13, 25.0), (14, 25.0), (13, -40.0) })
        {
            using var match = new Match("Nautilus", Team.Order, enemyChampion: "Annie");
            var nautilus = match.Hero(0);
            var annie = match.Hero(1);
            var navigation = match.Runtime.Spells.Movement.Navigation;
            // Open ground up to a wall that starts the given number of 25 unit steps east (NautilusAnchorDrag looks for the wall in such steps).
            Position2? found = null;
            for (var x = 1500.0; x < 12500.0 && found is null; x += 25.0)
                for (var z = 1500.0; z < 12500.0 && found is null; z += 100.0)
                    if (Enumerable.Range(0, steps).All(i => navigation.IsMovementWalkable(new Position2(x + 25.0 * i, z))) &&
                        !navigation.IsMovementWalkable(new Position2(x + 25.0 * steps, z))) found = new Position2(x, z);
            TestAssert.True(found is not null, $"a wall {steps} steps away");
            nautilus.Position = found!.Value;
            var wall = 25.0 * steps;
            annie.Position = new Position2(nautilus.Position.X + wall - gap, nautilus.Position.Z);
            RealHealth150(match, annie);
            TestAssert.True(Cast150(match, nautilus, 0, new Position2(nautilus.Position.X + 900.0, nautilus.Position.Z)), "Dredge Line is cast");
            var hooked = false;
            var drops = 0;
            for (var t = 0.0; t < 1.2; t += 1.0 / 30.0)
            {
                var before = annie.Health;
                match.Runtime.Tick(1.0 / 30.0);
                if (annie.Health < before - 1.0) drops++;
                hooked |= HasBuff150(annie, "NautilusAnchorDragRoot");
            }
            TestAssert.Equal(gap > 0.0, hooked, $"an enemy {gap} short of a wall {wall} away is hooked");
            TestAssert.Equal(gap > 0.0, drops > 0, $"and hurt ({gap} short of a wall {wall} away)");
            cases++;
        }
        TestAssert.Equal(7, cases, "every case ran");
    }

    [Check("scripting.authored150-nautilus-w-shields-and-burns-around-his-target")]
    public static void NautilusW()
    {
        using var match = new Match("Nautilus", Team.Order, enemyChampion: "Annie");
        var nautilus = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(nautilus.Position.X + 150.0, nautilus.Position.Z);
        TestAssert.True(Cast150(match, nautilus, 1, nautilus.Position), "Titan's Wrath is cast");
        match.Runtime.Tick(0.1);
        TestAssert.True(HasBuff150(nautilus, "NautilusPiercingGazeShield"), "shielded");
        annie.Health = annie.MaxHealth;
        Attack150(match, 0, annie);
        var drops = Drops150(match, annie, 3.0);
        TestAssert.True(HasBuff150(annie, "NautilusPassiveRoot") || drops.Count > 0, "the attack lands");
        var burn = Mitigated150(Effect150("NautilusPiercingGaze", 4, 1) + Ap150(nautilus, "NautilusPiercingGaze"), annie.SpellBlock) / 2.0;
        // The first half lands with the attack itself (one drop with the attack's damage); the second is the buff's tick a second later,
        // on Annie's first quarter-second pass at or after it (Riot 151 replay 079770ba: the second packet 1.04 to 1.27 s after the add).
        TestAssert.True(drops.Count > 0 && drops[0].Damage > burn + 1.5, "the hit carries the first half: " + string.Join(", ", drops));
        TestAssert.True(drops.Any(d => Math.Abs(d.Damage - burn) < 1.5 && d.T - drops[0].T is > 0.95 and < 1.3),
            $"the second half ({burn:0.0}) a second after the hit: " + string.Join(", ", drops));
    }

    // Riot's 1.0.0.151 replay 079770ba, 76 casts, from the point 25 in front of Nautilus: the first wave strikes up to 350, the second from 200 to
    // 450, the third from 325 to 575.
    [Check("scripting.authored150-nautilus-e-three-waves-full-then-half")]
    public static void NautilusE()
    {
        using var match = new Match("Nautilus", Team.Order, enemyChampion: "Annie");
        var nautilus = match.Hero(0);
        var annie = match.Hero(1);
        var full = Mitigated150(Effect150("NautilusSplashZone", 1, 1) + Ap150(nautilus, "NautilusSplashZone"), annie.SpellBlock);
        // The first slow makes the server work out Annie's own maximum health, in place of the 5 000 the bench starts her with: one cast before the counts.
        annie.Position = new Position2(nautilus.Position.X + 100.0, nautilus.Position.Z);
        TestAssert.True(Cast150(match, nautilus, 2, nautilus.Position), "the first Riptide is cast");
        for (var t = 0.0; t < 12.5; t += 0.05) match.Runtime.Tick(0.05);
        foreach (var (away, waves) in new[] { (80.0, 1), (180.0, 1), (220.0, 2), (337.0, 3), (400.0, 2), (440.0, 2), (460.0, 1), (560.0, 1), (590.0, 0) })
        {
            nautilus.Facing = new Position2(1.0, 0.0);
            annie.Position = new Position2(nautilus.Position.X + 25.0 + away, nautilus.Position.Z);
            annie.Health = annie.MaxHealth;
            nautilus.Mana = nautilus.MaxMana;
            TestAssert.True(Cast150(match, nautilus, 2, nautilus.Position), "Riptide is cast");
            var drops = Drops150(match, annie, 1.5);
            TestAssert.Equal(waves, drops.Count, $"waves that reach a unit {away} from the centre: " + string.Join(", ", drops));
            for (var i = 0; i < drops.Count; i++) TestAssert.Near(i == 0 ? full : full * 0.5, drops[i].Damage, 2.0, $"wave {i + 1} of {waves} at {away}");
            if (waves > 0) TestAssert.True(HasBuff150(annie, "NautilusSplashZoneSlow"), "slowed");
            for (var t = 0.0; t < 11.0; t += 0.05) match.Runtime.Tick(0.05);
        }
    }

    [Check("scripting.authored150-nautilus-r-erupts-under-its-target-and-lifts-the-path")]
    public static void NautilusR()
    {
        using var match = new Match("Nautilus", Team.Order, enemyChampion: "Annie", extraEnemy: true, extraEnemyChampion: "Ashe");
        var nautilus = match.Hero(0);
        var annie = match.Hero(1);
        var ashe = match.Hero(2);
        annie.Position = new Position2(nautilus.Position.X + 700.0, nautilus.Position.Z);
        ashe.Position = new Position2(nautilus.Position.X + 350.0, nautilus.Position.Z + 50.0);
        annie.Health = annie.MaxHealth;
        ashe.Health = ashe.MaxHealth;
        TestAssert.True(Cast150(match, nautilus, 3, annie.Position, annie), "Depth Charge is cast on Annie");
        var asheHealth = ashe.Health;
        var drops = Drops150(match, annie, 2.0);
        TestAssert.Equal(1, drops.Count, "one eruption: " + string.Join(", ", drops));
        TestAssert.Near(Mitigated150(Effect150("NautilusGrandLine", 2, 1) + Ap150(nautilus, "NautilusGrandLine", "Coefficient2"), annie.SpellBlock),
            drops[0].Damage, 2.0, "the eruption's damage");
        TestAssert.True(drops[0].T > 0.3, "after the wave's travel");
        TestAssert.True(ashe.Health < asheHealth - 1.0, "the wave hit Ashe on its path");
    }

    /// <summary>
    /// The 25 casts of Riot's 1.0.0.151 and 152 replays 079770ba and 432f12ba: the charge starts 350 in front of Nautilus, and the enemies around the
    /// target that it did not run over are thrown away from the target when it erupts.
    /// </summary>
    [Check("scripting.authored150-nautilus-r-throws-the-enemies-around-its-target-away-as-riot")]
    public static void NautilusRKnockAway()
    {
        using var match = new Match("Nautilus", Team.Order, enemyChampion: "Annie", extraEnemy: true, extraEnemyChampion: "Ashe");
        var nautilus = match.Hero(0);
        var annie = match.Hero(1);
        var ashe = match.Hero(2);
        // Along the middle lane, on open ground.
        nautilus.Position = new Position2(6000.0, 6000.0);
        annie.Position = new Position2(6500.0, 6500.0);
        ashe.Position = new Position2(6675.0, 6675.0);
        annie.Health = annie.MaxHealth;
        RealHealth150(match, ashe);
        var before = ashe.Position;
        TestAssert.True(Cast150(match, nautilus, 3, annie.Position, annie), "Depth Charge is cast on Annie");
        var drops = Drops150(match, ashe, 2.5);
        TestAssert.Equal(1, drops.Count, "Ashe, 247 behind Annie, is hit once: " + string.Join(", ", drops));
        TestAssert.Near(Mitigated150(Effect150("NautilusGrandLine", 1, 1) + Ap150(nautilus, "NautilusGrandLine"), ashe.SpellBlock),
            drops[0].Damage, 2.0, "the damage of an enemy on the way");
        TestAssert.Near(125.0 / Math.Sqrt(2.0), ashe.Position.X - before.X, 12.0, "thrown straight away from Annie, x");
        TestAssert.Near(125.0 / Math.Sqrt(2.0), ashe.Position.Z - before.Z, 12.0, "thrown straight away from Annie, z");
    }

    [Check("scripting.authored150-nautilus-passive-roots-once-per-target")]
    public static void NautilusPassive()
    {
        using var match = new Match("Nautilus", Team.Order, enemyChampion: "Annie");
        var nautilus = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(nautilus.Position.X + 150.0, nautilus.Position.Z);
        match.Runtime.Tick(0.1);
        TestAssert.True(HasBuff150(nautilus, "NautilusPassive"), "Staggering Blow is on");
        RealHealth150(match, annie);
        Attack150(match, 0, annie);
        var drops = Drops150(match, annie, 1.5);
        var rooted = HasBuff150(annie, "NautilusPassiveRoot") || HasBuff150(annie, "NautilusPassiveCheck");
        TestAssert.True(rooted, "the first attack roots");
        var blow = Mitigated150(nautilus.AttackDamage + 2.0 + 6.0 * nautilus.Level, annie.Armor);
        TestAssert.True(drops.Any(d => Math.Abs(d.Damage - blow) < 1.0), $"the attack and its 2 + 6 x level bonus ({blow:0.0}): " + string.Join(", ", drops));
        TestAssert.True(HasBuff150(annie, "NautilusPassiveCheck"), "then Annie is immune for a while");
        Drops150(match, annie, 3.0);
        TestAssert.False(HasBuff150(annie, "NautilusPassiveRoot"), "the next attacks do not root again");
    }
}
