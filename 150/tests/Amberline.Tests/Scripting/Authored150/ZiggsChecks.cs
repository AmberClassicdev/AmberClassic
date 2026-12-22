using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation;

namespace Amberline.Tests;

/// <summary>NOT RETAIL: Ziggs as written for Amberline (150/scripts), played in a headless match. Numbers are read from the 150 spell data.</summary>
public static partial class ChampionLiveRegressionChecks
{
    private static double Effect150(string spell, int effect, int rank) => GameData.Default.Spell(spell).EffectNumber(effect, rank);

    // The cast order as the gameplay dispatcher hands it to the spell system, past the wire (the tests' 0xA3 packets are 1.0.0.132's).
    private static bool Cast150(Match match, Entity hero, int slot, Position2 point, Entity? target = null)
    {
        var at = new Position3(point.X, 0.0, point.Z);
        var check = match.Runtime.Spells.CanCast(hero, slot, target?.NetId ?? 0, at, match.Runtime.Spells.CurrentTime, at);
        if (!check.Allowed) Console.WriteLine($"cast {hero.ChampionName} slot {slot} refused: {check}");
        return match.Runtime.Spells.HandleCastRequest(hero, new SpellCastRequest(slot, false, at, at, target?.NetId ?? 0),
            match.Runtime.Spells.CurrentTime);
    }

    private static double Mitigated150(double raw, double resistance) => raw * 100.0 / (100.0 + resistance);

    private static List<(double T, double Damage)> Drops150(Match match, Entity victim, double seconds, double step = 1.0 / 30.0)
    {
        var drops = new List<(double T, double Damage)>();
        var last = victim.Health;
        for (var elapsed = step; elapsed <= seconds + 1e-9; elapsed += step)
        {
            match.Runtime.Tick(step);
            if (victim.Health < last - 1.0) drops.Add((elapsed, last - victim.Health));
            last = victim.Health;
        }
        return drops;
    }

    [Check("scripting.authored150-ziggs-q-explodes-on-an-enemy-where-it-lands")]
    public static void ZiggsQExplodesOnAnEnemy()
    {
        using var match = new Match("Ziggs", Team.Order, enemyChampion: "Annie");
        var ziggs = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(ziggs.Position.X + 600.0, ziggs.Position.Z);
        TestAssert.True(Cast150(match, ziggs, 0, annie.Position), "Bouncing Bomb is cast at a point");
        var drops = Drops150(match, annie, 2.0);
        TestAssert.Equal(1, drops.Count, "one explosion: " + string.Join(", ", drops));
        var expected = Mitigated150(Effect150("ZiggsQ", 1, 1) + ziggs.AbilityPower * GameData.Default.Spell("ZiggsQ").Coefficient, annie.SpellBlock);
        TestAssert.Near(expected, drops[0].Damage, 2.0, "Bouncing Bomb's damage at rank 1");
    }

    [Check("scripting.authored150-ziggs-q-bounces-twice-and-hits-beyond-the-throw")]
    public static void ZiggsQBouncesOn()
    {
        using var match = new Match("Ziggs", Team.Order, enemyChampion: "Annie");
        var ziggs = match.Hero(0);
        var annie = match.Hero(1);
        // Thrown 500 toward +x: the bounces land near 691 and 824; Annie stands at the second bounce.
        annie.Position = new Position2(ziggs.Position.X + 691.0, ziggs.Position.Z);
        TestAssert.True(Cast150(match, ziggs, 0, new Position2(ziggs.Position.X + 500.0, ziggs.Position.Z)), "cast");
        var drops = Drops150(match, annie, 3.0);
        TestAssert.Equal(1, drops.Count, "the bomb bounces once and explodes on Annie: " + string.Join(", ", drops));
        TestAssert.True(drops[0].T > 0.5, "after the first flight and a bounce");
    }

    /// <summary>The last landing always explodes, 240 around it; the first two only for an enemy within 180 (Riot's 1.0.0.151 replays).</summary>
    [Check("scripting.authored150-ziggs-q-blast-is-wider-than-what-stops-the-bomb")]
    public static void ZiggsQBlastRadius()
    {
        foreach (var (gap, hit) in new[] { (228.0, true), (252.0, false) })
        {
            using var match = new Match("Ziggs", Team.Order, enemyChampion: "Annie");
            var ziggs = match.Hero(0);
            var annie = match.Hero(1);
            // Thrown 500 toward +x, the bomb lands at 500, 691 and 823.5.
            annie.Position = new Position2(ziggs.Position.X + 823.5, ziggs.Position.Z + gap);
            TestAssert.True(Cast150(match, ziggs, 0, new Position2(ziggs.Position.X + 500.0, ziggs.Position.Z)), "cast");
            TestAssert.Equal(hit ? 1 : 0, Drops150(match, annie, 3.0).Count, $"a hero {gap:0} from the last landing is " + (hit ? "hit" : "missed"));
        }
    }

    // The move order 0x76 (attack) in the 1.0.0.150 numbering, as the client sends it; the session translates it back on receipt.
    private static void Attack150(Match match, int seat, Entity target)
    {
        // The 150 header is 18 bytes: order @5, x @6, z @10, target @14 (Patch150ClientPackets.MoveOrder).
        var request = new byte[18];
        request[0] = Amberline.Network.Protocol.Patch150Wire.Opcode150(0x76) ?? throw new InvalidOperationException("no 150 opcode for 0x76");
        request[5] = 3;
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(request.AsSpan(1), match.Hero(seat).NetId);
        System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(request.AsSpan(6), (float)target.Position.X);
        System.Buffers.Binary.BinaryPrimitives.WriteSingleLittleEndian(request.AsSpan(10), (float)target.Position.Z);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(request.AsSpan(14), target.NetId);
        // The session reads 150 packets only when a 150 client is on the wire (MatchRuntimeNetwork sets it); this packet is one.
        match.Runtime.Session.ClientWire150 = true;
        try { match.Runtime.Session.Receive(seat + 1, 1, match.Runtime.Cipher.Encrypt(request), match.Runtime.Dependencies.Gameplay); }
        finally { match.Runtime.Session.ClientWire150 = false; }
        match.Runtime.Delivery.Flush();
    }

    // The harness starts its heroes at 5000 health; the first stat refresh (a buff's SetStatus, a slow) brings a hero back to its own
    // maximum and would read as a hit. This refreshes the hero first and fills it up.
    private static void RealHealth150(Match match, Entity hero)
    {
        match.Runtime.HeroStats.Refresh(hero);
        hero.Health = hero.MaxHealth;
    }

    private static double Dist150(Position2 a, Position2 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

    private static bool HasBuff150(Entity unit, string name) => unit.Buffs.Any(b => string.Equals(b.Name, name, StringComparison.OrdinalIgnoreCase));

    [Check("scripting.authored150-ziggs-w-detonates-after-its-fuse-and-knocks-back")]
    public static void ZiggsWDetonatesAfterItsFuse()
    {
        using var match = new Match("Ziggs", Team.Order, enemyChampion: "Annie");
        var ziggs = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(ziggs.Position.X + 600.0, ziggs.Position.Z);
        var start = annie.Position;
        TestAssert.True(Cast150(match, ziggs, 1, annie.Position), "Satchel Charge is thrown");
        var drops = Drops150(match, annie, 6.0);
        TestAssert.Equal(1, drops.Count, "one blast: " + string.Join(", ", drops));
        TestAssert.True(drops[0].T > 4.0, "the charge waits its fuse: " + drops[0].T);
        var expected = Mitigated150(Effect150("ZiggsW", 1, 1) + ziggs.AbilityPower * GameData.Default.Spell("ZiggsW").Coefficient, annie.SpellBlock);
        TestAssert.Near(expected, drops[0].Damage, 2.0, "Satchel Charge's damage at rank 1");
        TestAssert.True(Dist150(start, annie.Position) > 150.0, "Annie is knocked away: " + Dist150(start, annie.Position));
        TestAssert.False(HasBuff150(ziggs, "ZiggsW"), "the charge is gone");
        var cooldown = match.Runtime.Spells.CanCast(ziggs, 1, 0, new Position3(start.X, 0, start.Z), match.Runtime.Spells.CurrentTime,
            new Position3(start.X, 0, start.Z));
        TestAssert.False(cooldown.Allowed, "the cooldown runs from the blast");
    }

    [Check("scripting.authored150-ziggs-w-recast-detonates-early")]
    public static void ZiggsWRecastDetonatesEarly()
    {
        using var match = new Match("Ziggs", Team.Order, enemyChampion: "Annie");
        var ziggs = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(ziggs.Position.X + 600.0, ziggs.Position.Z);
        TestAssert.True(Cast150(match, ziggs, 1, annie.Position), "Satchel Charge is thrown");
        Drops150(match, annie, 1.5);
        TestAssert.True(HasBuff150(ziggs, "ZiggsW"), "the charge lies");
        TestAssert.Equal("ZiggsWToggle", ziggs.ActiveSpellNames[1], "the slot holds the detonator");
        var health = annie.Health;
        TestAssert.True(Cast150(match, ziggs, 1, annie.Position), "the recast is allowed");
        match.Runtime.Tick(1.0 / 30.0);
        TestAssert.True(annie.Health < health - 1.0, "the recast detonates at once");
        TestAssert.Equal("ZiggsW", ziggs.ActiveSpellNames[1], "the slot holds Satchel Charge again");
        TestAssert.False(HasBuff150(ziggs, "ZiggsW"), "the charge is gone");
    }

    [Check("scripting.authored150-ziggs-w-throws-ziggs-from-his-own-charge")]
    public static void ZiggsWThrowsZiggs()
    {
        using var match = new Match("Ziggs", Team.Order, enemyChampion: "Annie");
        var ziggs = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(ziggs.Position.X + 3000.0, ziggs.Position.Z);
        var start = ziggs.Position;
        var health = ziggs.Health;
        TestAssert.True(Cast150(match, ziggs, 1, new Position2(start.X + 100.0, start.Z)), "thrown at his feet");
        Drops150(match, annie, 6.0);
        TestAssert.True(Dist150(start, ziggs.Position) > 150.0, "Ziggs flies: " + Dist150(start, ziggs.Position));
        TestAssert.True(ziggs.Position.X < start.X, "away from the charge");
        TestAssert.True(ziggs.Health >= health - 1e-6, "without damage");
    }

    [Check("scripting.authored150-ziggs-e-mines-burst-slow-and-weaken-after-the-first")]
    public static void ZiggsEMines()
    {
        using var match = new Match("Ziggs", Team.Order, enemyChampion: "Annie");
        var ziggs = match.Hero(0);
        var annie = match.Hero(1);
        // In the middle of the map, away from the fountains.
        ziggs.Position = new Position2(6800.0, 7300.0);
        var center = new Position2(ziggs.Position.X + 700.0, ziggs.Position.Z);
        annie.Position = new Position2(center.X + 1000.0, center.Z);
        TestAssert.True(Cast150(match, ziggs, 2, center), "Hexplosive Minefield is cast");
        Drops150(match, annie, 2.0);
        var mines = match.Runtime.World.Entities.Values
            .Where(u => u.Placemarker && u.Buffs.Any(b => b.Name.Equals("ZiggsEMine", StringComparison.OrdinalIgnoreCase))).ToList();
        TestAssert.Equal(11, mines.Count, "eleven mines lie in the field");
        TestAssert.True(mines.All(m => Dist150(m.Position, center) <= 201.0), "around the centre");
        var full = Mitigated150(Effect150("ZiggsE", 1, 1) + ziggs.AbilityPower * GameData.Default.Spell("ZiggsE").Coefficient, annie.SpellBlock);
        // Riot's 1.0.0.151 traffic: the burst reaches 135 units from the mine to the unit's centre. Beyond an outer mine, the others are farther than that.
        var outer = mines.Where(m => Dist150(m.Position, center) > 190.0).ToList();
        TestAssert.Equal(8, outer.Count, "eight mines on the outer ring");
        Position2 Beyond(Entity mine, double distance) => new(
            mine.Position.X + (mine.Position.X - center.X) / Dist150(mine.Position, center) * distance,
            mine.Position.Z + (mine.Position.Z - center.Z) / Dist150(mine.Position, center) * distance);
        bool Lies(Entity mine) => mine.Buffs.Any(b => b.Name.Equals("ZiggsEMine", StringComparison.OrdinalIgnoreCase));
        annie.Position = Beyond(outer[0], 140.0);
        Drops150(match, annie, 0.6);
        TestAssert.Equal(11, mines.Count(Lies), "no mine bursts at 140 units");
        annie.Position = Beyond(outer[0], 125.0);
        var first = Drops150(match, annie, 0.6);
        // The harness starts its heroes at 5000 health; the slow's stat refresh brings Annie back to her own maximum, so the first drop is
        // not the mine's damage alone. The second mine, past the slow, measures the formula (40 % of the full amount).
        TestAssert.Equal(1, first.Count, "the mine 125 units from Annie bursts once: " + string.Join(", ", first));
        TestAssert.True(HasBuff150(annie, "ZiggsESlow"), "slowed");
        TestAssert.False(Lies(outer[0]), "the mine is spent");
        TestAssert.Equal(10, mines.Count(Lies), "the others lie");
        var far = outer.OrderByDescending(m => Dist150(m.Position, outer[0].Position)).First();
        annie.Position = new Position2(center.X + 1000.0, center.Z);
        Drops150(match, annie, 2.0);
        TestAssert.False(HasBuff150(annie, "ZiggsESlow"), "the slow lasts Effect4 seconds");
        annie.Health = annie.MaxHealth;
        annie.Position = Beyond(far, 125.0);
        var second = Drops150(match, annie, 0.6);
        TestAssert.Equal(1, second.Count, "another mine bursts");
        TestAssert.Near(full * 0.4, second[0].Damage, 2.0, "a further mine deals 40 %");
    }

    /// <summary>A mine that lands in a wall bursts at once instead of lying there (Riot's 1.0.0.151 traffic: 83 such mines, none of the 1213 that opened).</summary>
    [Check("scripting.authored150-ziggs-e-mines-that-land-in-a-wall-do-not-lie")]
    public static void ZiggsEMinesInAWall()
    {
        using var match = new Match("Ziggs", Team.Order, enemyChampion: "Annie");
        var ziggs = match.Hero(0);
        match.Hero(1).Position = new Position2(13000.0, 13000.0);
        ziggs.Position = new Position2(6800.0, 7300.0);
        var navigation = match.Runtime.Spells.Movement.Navigation;
        // The nearest throw whose outer ring (200 units) is partly in a wall whatever its turn: its centre walkable, a quarter to three quarters of the ring not.
        var center = Enumerable.Range(0, 72).SelectMany(a => Enumerable.Range(4, 14).Select(d => new Position2(
                ziggs.Position.X + Math.Cos(a * Math.PI / 36.0) * d * 50.0, ziggs.Position.Z + Math.Sin(a * Math.PI / 36.0) * d * 50.0)))
            .First(c => navigation.IsMovementWalkable(c) && Enumerable.Range(0, 72).Count(r => !navigation.IsMovementWalkable(new Position2(
                c.X + Math.Cos(r * Math.PI / 36.0) * 200.0, c.Z + Math.Sin(r * Math.PI / 36.0) * 200.0))) is >= 18 and <= 54);
        TestAssert.True(Cast150(match, ziggs, 2, center), "Hexplosive Minefield is cast");
        Drops150(match, match.Hero(1), 2.0);
        var lying = match.Runtime.World.Entities.Values
            .Where(u => u.Placemarker && u.Buffs.Any(b => b.Name.Equals("ZiggsEMine", StringComparison.OrdinalIgnoreCase))).ToList();
        TestAssert.True(lying.Count is > 0 and < 11, "some mines lie and some burst in the wall: " + lying.Count);
        TestAssert.True(lying.All(m => navigation.IsMovementWalkable(m.Position)), "every lying mine is on walkable ground");
    }

    [Check("scripting.authored150-ziggs-r-full-at-the-centre-80-percent-outside")]
    public static void ZiggsRBlast()
    {
        using var match = new Match("Ziggs", Team.Order, enemyChampion: "Annie");
        var ziggs = match.Hero(0);
        var annie = match.Hero(1);
        ziggs.SpellRanks[3] = 1;
        var center = new Position2(ziggs.Position.X + 1500.0, ziggs.Position.Z);
        annie.Position = center;
        TestAssert.True(Cast150(match, ziggs, 3, center), "Mega Inferno Bomb is cast");
        var drops = Drops150(match, annie, 4.0);
        TestAssert.Equal(1, drops.Count, "one blast: " + string.Join(", ", drops));
        var full = Mitigated150(Effect150("ZiggsR", 1, 1) + ziggs.AbilityPower * GameData.Default.Spell("ZiggsR").Coefficient, annie.SpellBlock);
        TestAssert.Near(full, drops[0].Damage, 3.0, "full damage at the centre");

        using var second = new Match("Ziggs", Team.Order, enemyChampion: "Annie");
        var ziggs2 = second.Hero(0);
        var annie2 = second.Hero(1);
        ziggs2.SpellRanks[3] = 1;
        var center2 = new Position2(ziggs2.Position.X + 1500.0, ziggs2.Position.Z);
        annie2.Position = new Position2(center2.X + 400.0, center2.Z);
        TestAssert.True(Cast150(second, ziggs2, 3, center2), "cast");
        var outer = Drops150(second, annie2, 4.0);
        TestAssert.Equal(1, outer.Count, "one blast");
        TestAssert.Near(full * Effect150("ZiggsR", 2, 1) / 100.0, outer[0].Damage, 3.0, "outer ring damage");
    }

    [Check("scripting.authored150-ziggs-short-fuse-is-ready-and-casts-shorten-its-wait")]
    public static void ZiggsShortFuse()
    {
        using var match = new Match("Ziggs", Team.Order, enemyChampion: "Annie");
        var ziggs = match.Hero(0);
        var annie = match.Hero(1);
        match.Runtime.Tick(0.1);
        TestAssert.True(HasBuff150(ziggs, "ZiggsShortFuse"), "the fuse is ready at the start");
        annie.Position = new Position2(ziggs.Position.X + 400.0, ziggs.Position.Z);
        var physical = ziggs.AttackDamage * 100.0 / (100.0 + annie.Armor);
        var bonus = Mitigated150(13.0 + 7.0 * ziggs.Level + 0.35 * ziggs.AbilityPower, annie.SpellBlock);
        Attack150(match, 0, annie);
        var drops = Drops150(match, annie, 2.0);
        TestAssert.True(drops.Count >= 1, "Ziggs attacks");
        TestAssert.Near(physical + bonus, drops[0].Damage, 3.0, "the empowered attack: " + string.Join(", ", drops));
        TestAssert.False(HasBuff150(ziggs, "ZiggsShortFuse"), "spent");
        TestAssert.True(HasBuff150(ziggs, "ZiggsShortFuseCooldown"), "waiting");
        var before = ziggs.Buffs.First(b => b.Name.Equals("ZiggsShortFuseCooldown", StringComparison.OrdinalIgnoreCase)).ExpiresAt;
        TestAssert.True(Cast150(match, ziggs, 0, annie.Position), "Bouncing Bomb");
        match.Runtime.Tick(0.1);
        var after = ziggs.Buffs.First(b => b.Name.Equals("ZiggsShortFuseCooldown", StringComparison.OrdinalIgnoreCase)).ExpiresAt;
        TestAssert.Near(before - 4.1, after, 0.2, "a cast takes 4 s off");
    }

    // Riot's 151 traffic (118 fields): three mines 70 from the centre, eight 200 out, the inner ring turned by 120 r degrees and the outer
    // by 45 r from north toward east, one random r per field.
    [Check("scripting.authored150-ziggs-e-field-is-turned-by-one-random-fraction-of-each-ring-step")]
    public static void ZiggsEFieldTurn()
    {
        using var match = new Match("Ziggs", Team.Order, enemyChampion: "Annie");
        var ziggs = match.Hero(0);
        var annie = match.Hero(1);
        ziggs.Position = new Position2(6800.0, 7300.0);
        var center = new Position2(ziggs.Position.X + 700.0, ziggs.Position.Z);
        annie.Position = new Position2(center.X + 1500.0, center.Z);
        TestAssert.True(Cast150(match, ziggs, 2, center), "Hexplosive Minefield is cast");
        Drops150(match, annie, 2.0);
        var mines = match.Runtime.World.Entities.Values
            .Where(u => u.Placemarker && u.Buffs.Any(b => b.Name.Equals("ZiggsEMine", StringComparison.OrdinalIgnoreCase))).ToList();
        var inner = mines.Where(m => Dist150(m.Position, center) < 100.0).ToList();
        var outer = mines.Where(m => Dist150(m.Position, center) >= 100.0).ToList();
        TestAssert.Equal(3, inner.Count, "three inner mines");
        TestAssert.Equal(8, outer.Count, "eight outer mines");
        TestAssert.True(inner.All(m => Math.Abs(Dist150(m.Position, center) - 70.0) < 1.0), "70 from the centre");
        TestAssert.True(outer.All(m => Math.Abs(Dist150(m.Position, center) - 200.0) < 1.0), "200 from the centre");
        // Degrees from north toward east, as a fraction of the ring's step.
        double Fraction(Entity mine, double step)
        {
            var bearing = Math.Atan2(mine.Position.X - center.X, mine.Position.Z - center.Z) * 180.0 / Math.PI;
            return ((bearing % step) + step) % step / step;
        }
        var r = Fraction(inner[0], 120.0);
        foreach (var mine in inner.Concat(outer))
        {
            var own = Fraction(mine, mine == inner[0] || inner.Contains(mine) ? 120.0 : 45.0);
            var apart = Math.Abs(own - r);
            TestAssert.True(Math.Min(apart, 1.0 - apart) < 0.01, $"every mine shares the turn {r:F3}: {own:F3}");
        }
    }

    // Riot's 151 traffic: past ZiggsRBoom's reach the bomb is ZiggsRBoomMedium / Long at 1550 units/s (3746 units: blast 2.43 s after
    // the launch), and ZiggsRImpactSound goes on a unit at the target about 1.4 s before the blast.
    [Check("scripting.authored150-ziggs-r-long-throw-warns-before-the-blast")]
    public static void ZiggsRLongThrow()
    {
        using var match = new Match("Ziggs", Team.Order, enemyChampion: "Annie");
        var ziggs = match.Hero(0);
        var annie = match.Hero(1);
        ziggs.SpellRanks[3] = 1;
        ziggs.Position = new Position2(3000.0, 3000.0);
        var center = new Position2(ziggs.Position.X + 2500.0, ziggs.Position.Z + 2500.0);
        annie.Position = center;
        TestAssert.True(Cast150(match, ziggs, 3, center), "Mega Inferno Bomb is cast");
        bool Warned() => match.Runtime.World.Entities.Values.Any(u => HasBuff150(u, "ZiggsRImpactSound"));
        double? warnedAt = null, blastAt = null;
        // Annie takes other hits out there (a drop every second or so, not the bomb's): the blast is the drop of the R's own damage.
        var blast = Mitigated150(Effect150("ZiggsR", 1, 1) + ziggs.AbilityPower * GameData.Default.Spell("ZiggsR").Coefficient, annie.SpellBlock);
        var health = annie.Health;
        for (var t = 1.0 / 30.0; t < 5.0; t += 1.0 / 30.0)
        {
            match.Runtime.Tick(1.0 / 30.0);
            if (warnedAt is null && Warned()) warnedAt = t;
            if (blastAt is null && Math.Abs(health - annie.Health - blast) < 3.0) blastAt = t;
            health = annie.Health;
        }
        TestAssert.True(blastAt is not null && warnedAt is not null, "the bomb warns and lands");
        // 3536 units at 1550 units/s after the 0.43 s windup (Riot: the missile 0.36 to 0.39 s after the cast answer, then length / 1550).
        TestAssert.Near(0.43 + 3536.0 / 1550.0, blastAt!.Value, 0.1, "the long bomb flies at 1550 units/s");
        TestAssert.True(blastAt > warnedAt, $"the warning comes first: {warnedAt:F2} then {blastAt:F2}");
    }
    // Riot's 151 traffic (079770ba, 87004ffe): Ziggs spawns with ZiggsPassiveBuff (aura, 25000 s, shown) before ZiggsShortFuse.
    [Check("scripting.authored150-ziggs-spawns-with-the-passive-buff-and-the-fuse")]
    public static void ZiggsSpawnBuffs()
    {
        using var match = new Match("Ziggs", Team.Order, enemyChampion: "Annie");
        var ziggs = match.Hero(0);
        match.Runtime.Tick(0.1);
        TestAssert.True(HasBuff150(ziggs, "ZiggsPassiveBuff"), "ZiggsPassiveBuff is on Ziggs");
        TestAssert.True(HasBuff150(ziggs, "ZiggsShortFuse"), "and the fuse");
    }

}
