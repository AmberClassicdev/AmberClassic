using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation;

namespace Amberline.Tests;

/// <summary>NOT RETAIL: Zyra as written for Amberline (150/scripts), played in a headless match. Helpers in ZiggsChecks.cs.</summary>
public static partial class ChampionLiveRegressionChecks
{
    private static List<Entity> WithBuff150(Match match, string buff) => match.Runtime.World.Entities.Values
        .Where(u => u.Alive && u.Buffs.Any(b => b.Name.Equals(buff, StringComparison.OrdinalIgnoreCase))).ToList();

    [Check("scripting.authored150-zyra-tooltips-show-the-plant-damage-and-the-seed-time")]
    public static void ZyraTooltips150()
    {
        using var match = new Match("Zyra", Team.Order, enemyChampion: "Annie");
        var zyra = match.Hero(0);
        match.Runtime.Tick(0.5);
        TestAssert.Near(6 * zyra.Level + 8, zyra.ScriptSpellTooltips[0][2], 1e-3, "Deadly Bloom @f3@ = 6 x level + 8 (Riot's replay)");
        TestAssert.Near(6 * zyra.Level + 8, zyra.ScriptSpellTooltips[2][2], 1e-3, "Grasping Roots @f3@ = 6 x level + 8");
        TestAssert.True(zyra.ScriptSpellTooltips[1][0] > 0, $"Rampant Growth @f1@ is the seed time ({zyra.ScriptSpellTooltips[1][0]:0.00})");
    }

    [Check("scripting.authored150-zyra-q-bursts-and-grows-a-spitter-that-shoots")]
    public static void ZyraQ()
    {
        using var match = new Match("Zyra", Team.Order, enemyChampion: "Annie");
        var zyra = match.Hero(0);
        var annie = match.Hero(1);
        var spot = new Position2(zyra.Position.X + 500.0, zyra.Position.Z);
        annie.Position = new Position2(spot.X + 300.0, spot.Z);
        RealHealth150(match, annie);
        match.Runtime.Tick(0.5); // the first pass of her character script gives the charges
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
        match.Runtime.Delivery.Flush();
        var born = Trace150(match);
        TestAssert.True(born.Any(l => l.Contains("PlayAnimation") && l.Contains("[ZyraThornPlant]") && l.Contains("'Attack1'")) &&
                        !PlantCameUp150(born, "ZyraThornPlant"), "born with Annie in reach, it shoots at once (Attack1, not up):\n" + string.Join("\n", born));
        var shots = Drops150(match, annie, 3.0);
        var shot = Mitigated150((8.0 + 6.0 * zyra.Level) + zyra.AbilityPower * GameData.Default.Spell("ZyraQFissure").Coefficient2,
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
        match.Runtime.Tick(0.5); // the first pass of her character script gives the charges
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
        match.Runtime.Delivery.Flush();
        TestAssert.True(PlantCameUp150(Trace150(match), "ZyraGraspingPlant"), "it comes up out of the seed (up, as Riot's 152 server played it)");
    }

    [Check("scripting.authored150-zyra-plants-shoot-as-riots-server-did")]
    public static void ZyraPlantShots()
    {
        // Five replays of 1.0.0.150-152 with a Zyra (287 plants, 826 shots): a plant without an enemy champion in reach at its birth comes up
        // ("up"), then casts every 1.30 s (five 0.26 s passes) with a 0.25 s windup before the hit, and is not turned by the server.
        using var match = new Match("Zyra", Team.Order, enemyChampion: "Annie");
        var zyra = match.Hero(0);
        var annie = match.Hero(1);
        var spot = new Position2(zyra.Position.X + 500.0, zyra.Position.Z);
        annie.Position = new Position2(1000.0, 13000.0);
        RealHealth150(match, annie);
        match.Runtime.Tick(0.5); // the first pass of her character script gives the charges
        TestAssert.True(Cast150(match, zyra, 1, spot), "a seed is planted");
        match.Runtime.Tick(0.3);
        TestAssert.True(Cast150(match, zyra, 0, new Position2(spot.X + 150.0, spot.Z)), "Deadly Bloom grows it");
        var lines = new List<string>();
        void Run(double seconds)
        {
            for (var t = 0.0; t < seconds - 1e-9; t += 1.0 / 30.0) { match.Runtime.Tick(1.0 / 30.0); match.Runtime.Delivery.Flush(); lines.AddRange(Trace150(match)); }
        }
        Run(1.2);
        TestAssert.True(PlantCameUp150(lines, "ZyraThornPlant"), "it comes up out of the seed (up)");
        lines.Clear();
        annie.Position = new Position2(spot.X + 300.0, spot.Z);
        Run(4.5);
        double At(string l) => double.Parse(l.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0], System.Globalization.CultureInfo.InvariantCulture);
        var casts = lines.Where(l => l.Contains("CastSpellAns") && l.Contains("ZyraThornPlantMissile")).Select(At).ToList();
        var hits = lines.Where(l => l.Contains("Zyra_Q_plant_tar.troy")).Select(At).ToList();
        var all = string.Join("\n", lines);
        TestAssert.True(casts.Count >= 3 && hits.Count >= 2, $"casts and hits:\n{all}");
        for (var i = 1; i < casts.Count; i++) TestAssert.Near(1.3, casts[i] - casts[i - 1], 0.08, $"a shot every 1.30 s:\n{all}");
        TestAssert.True(hits[0] - casts[0] is > 0.35 and < 0.65, $"the hit comes after the 0.25 s windup and the flight ({hits[0] - casts[0]:0.00} s)");
        TestAssert.False(lines.Any(l => l.Contains("FaceDirection") && l.Contains("[ZyraThornPlant]")), "the server does not turn the plant");

        // Born with an enemy champion in reach (35 plants of 35): a first thorn at once, a bare missile, and a full period before the first cast.
        for (var slot = 0; slot < 2; slot++) zyra.SpellCooldowns[slot] = 0.0;
        zyra.Mana = zyra.MaxMana;
        GiveSeed150(match, zyra);
        TestAssert.True(Cast150(match, zyra, 1, new Position2(spot.X, spot.Z + 200.0)), "another seed");
        Run(0.3);
        TestAssert.True(Cast150(match, zyra, 0, new Position2(spot.X + 150.0, spot.Z + 200.0)), "Deadly Bloom grows it");
        lines.Clear();
        Run(1.6);
        all = string.Join("\n", lines);
        var plant = lines.FindIndex(l => l.Contains("SpawnMinion") && l.Contains("ZyraThornPlant"));
        var thorn = lines.FindIndex(l => l.Contains("MissileReplication") && l.Contains("ZyraThornPlantMissileOnSpawn"));
        TestAssert.True(plant >= 0 && thorn > plant && At(lines[thorn]) - At(lines[plant]) < 0.05, $"the thorn it is born with, behind its creation:\n{all}");
        TestAssert.False(lines.Any(l => l.Contains("CastSpellAns") && l.Contains("ZyraThornPlantMissileOnSpawn")), $"no cast answer for it:\n{all}");
    }

    // The trace prints names of 4 letters or more: the 2-letter "up" is known by its PlayAnimation's length (14 + 2).
    private static bool PlantCameUp150(List<string> lines, string plant) =>
        lines.Any(l => l.Contains("PlayAnimation") && l.Contains($"[{plant}]") && l.Contains("len 16 "));

    /// <summary>Lets the recharge give one more seed.</summary>
    private static void GiveSeed150(Match match, Entity zyra)
    {
        match.Runtime.Tick(0.5);
        int Charges() => zyra.Buffs.First(b => b.Name == "ZyraSeedCharge").Stacks;
        var had = Charges();
        for (var t = 0; t < 40 && Charges() <= had && had < 3; t++) match.Runtime.Tick(0.5);
        TestAssert.True(had == 3 || Charges() == had + 1, "the recharge gives a seed: " + Charges());
    }

    [Check("scripting.authored150-zyra-plants-lose-health-as-on-riots-server")]
    public static void ZyraPlantHealth150()
    {
        // Riot's replays (5 games of 1.0.0.150-152, 287 plants of 6 health): a tower's shot kills a plant, a champion's attack takes 2, a minion's
        // or a monster's 1, a single target spell 4, an area spell 1.5, an on-hit effect or a periodic tick 0.5, and a smaller hit is not raised.
        using var match = new Match("Zyra", Team.Order, enemyChampion: "Annie");
        var zyra = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(1000.0, 13000.0);
        var minion = match.Runtime.Waves!.SpawnFixture(Team.Chaos, MinionType.Melee, 0, "C", 0, 0);
        minion.Position = annie.Position;
        var turret = match.Runtime.World.Entities.Values.First(e => e.Kind == EntityKind.Turret && e.Team == Team.Chaos && e.Alive);
        match.Runtime.Tick(0.5); // the first pass of her character script gives the charges
        for (var slot = 0; slot < 3; slot += 2)
        {
            Entity Grow()
            {
                for (var s = 0; s < 3; s++) zyra.SpellCooldowns[s] = 0.0;
                zyra.Mana = zyra.MaxMana;
                GiveSeed150(match, zyra);
                var spot = new Position2(zyra.Position.X + 300.0, zyra.Position.Z);
                TestAssert.True(Cast150(match, zyra, 1, spot), "a seed is planted");
                match.Runtime.Tick(0.3);
                TestAssert.True(Cast150(match, zyra, slot, spot), "the seed is cast on");
                var buff = slot == 0 ? "ZyraThorn" : "ZyraGraspingPlant";
                for (var i = 0; i < 60 && WithBuff150(match, buff).Count == 0; i++) match.Runtime.Tick(1.0 / 30.0);
                var plant = WithBuff150(match, buff).Single();
                TestAssert.Near(6.0, plant.Health, 1e-6, "a plant has 6 health");
                return plant;
            }
            var plant = Grow();
            void Takes(double expected, Entity source, DamageSourceKind? kind, double amount, string what)
            {
                plant.Health = 6.0;
                match.Runtime.Combat.ApplyHit(source.NetId, plant.NetId, amount, DamageType.Magic, kind, sourceIsPeriodic: kind is null);
                TestAssert.Near(expected, 6.0 - Math.Max(0.0, plant.Health), 1e-6, what);
            }
            Takes(2.0, annie, DamageSourceKind.Basic, 60.0, "a champion's attack");
            Takes(1.0, minion, DamageSourceKind.Basic, 12.0, "a minion's attack");
            Takes(4.0, annie, DamageSourceKind.Spell, 200.0, "a single target spell");
            Takes(1.5, annie, DamageSourceKind.SpellAoe, 200.0, "an area spell");
            Takes(0.5, annie, DamageSourceKind.Proc, 40.0, "an on-hit effect");
            Takes(0.5, annie, null, 40.0, "a periodic tick");
            Takes(0.25, annie, DamageSourceKind.Spell, 0.25, "a smaller hit stays as it is");
            TestAssert.True(plant.Alive, "none of them killed it");
            // The shot itself, fired by the tower: one is enough.
            plant.Health = 6.0;
            turret.Position = plant.Position + new Position2(400.0, 0.0);
            turret.Protected = false;
            turret.AttackTarget = plant.NetId;
            var shots = new List<double>();
            var last = plant.Health;
            for (var i = 0; i < 90 && plant.Alive; i++)
            {
                match.Runtime.Tick(1.0 / 30.0);
                if (plant.Health < last) { shots.Add(last - plant.Health); last = plant.Health; }
            }
            Console.WriteLine($"slot {slot}: tower shots taken {shots.Count} ({string.Join(", ", shots)}), alive {plant.Alive}");
            TestAssert.True(!plant.Alive && shots.Count == 1, $"one tower shot kills the plant: {shots.Count} hits, health {plant.Health}");
            turret.Position = new Position2(13000.0, 1000.0);
            turret.AttackTarget = null;
        }
    }

    [Check("scripting.authored150-zyra-w-has-two-charges")]
    public static void ZyraWCharges()
    {
        using var match = new Match("Zyra", Team.Order, enemyChampion: "Annie");
        var zyra = match.Hero(0);
        match.Hero(1).Position = new Position2(1000.0, 13000.0);
        match.Runtime.Tick(0.5);
        // Learnt with one charge (Riot's ammunition count is one more); the second comes with the recharge.
        TestAssert.Equal(2, zyra.Buffs.First(b => b.Name == "ZyraSeedCharge").Stacks, "one charge when learnt");
        GiveSeed150(match, zyra);
        TestAssert.True(Cast150(match, zyra, 1, new Position2(zyra.Position.X + 300.0, zyra.Position.Z)), "first seed");
        match.Runtime.Tick(0.5);
        TestAssert.True(Cast150(match, zyra, 1, new Position2(zyra.Position.X + 300.0, zyra.Position.Z + 200.0)), "second seed");
        match.Runtime.Tick(0.5);
        TestAssert.Equal(2, WithBuff150(match, "ZyraSeed").Count, "two seeds");
        TestAssert.False(Cast150(match, zyra, 1, new Position2(zyra.Position.X + 300.0, zyra.Position.Z - 200.0)), "no charge left");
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
        TestAssert.True(lifted > 1.5 && lifted < 2.0, "the vines snap as the carrier ends, 1170 / 650 = 1.8 s after the cast: " + lifted);
        var air = 0;
        while (air < 90 && HasBuff150(annie, "ZyraBrambleZoneKnockUp")) { match.Runtime.Tick(1.0 / 30.0); air++; }
        TestAssert.Near(1.63, air / 30.0, 0.14, "1.5 s in the air and up to the next buff pass, as Riot's server sent it (1.5 to 1.7)");
        match.Runtime.Delivery.Flush();
        foreach (var (effect, times) in new[] { ("Zyra_r_outer", 6), ("Zyra_r_inner", 0), ("Zyra_ult_unit_ground_tar", 2), ("Global_Stun", 1) })
            TestAssert.Equal(times, match.Captures[0].Packets.Count(packet => BbM3.EffectNamed(packet, effect)), effect);
    }

    private static string ZyraSlot150(Match match, Entity zyra, int slot) =>
        ((Amberline.Simulation.Spells.Bb.BbChampionModule)match.Runtime.Dependencies.ChampionDispatcher.FindModule("Zyra")!).SpellName(zyra, slot);

    private static (Match Match, Entity Zyra, Entity Annie) ZyraFalls150(int skin = 0)
    {
        var match = new Match("Zyra", Team.Order, enemyChampion: "Annie");
        var zyra = match.Hero(0);
        var annie = match.Hero(1);
        zyra.SkinId = skin;
        for (var slot = 0; slot < 4; slot++) zyra.SpellRanks[slot] = Math.Max(1, zyra.SpellRanks[slot]);
        annie.Position = new Position2(zyra.Position.X + 600.0, zyra.Position.Z);
        match.Runtime.Tick(0.2);
        RealHealth150(match, annie);
        zyra.SpellCooldowns[0] = 5.0;
        zyra.Health = 1.0;
        match.Runtime.Combat.ApplyHit(annie.NetId, zyra.NetId, 100.0, DamageType.True);
        match.Runtime.Tick(1.0 / 30.0);
        return (match, zyra, annie);
    }

    [Check("scripting.authored150-zyra-r-thicket-grows-outward")]
    public static void ZyraRGrows()
    {
        // The thicket grows with its carrier (ZyraBrambleZoneSplash, 650 a second, a step every 145): an enemy 400 from the centre is hit
        // about half a second after one standing on it, and each only once.
        using var match = new Match("Zyra", Team.Order, enemyChampion: "Annie", extraEnemy: true, extraEnemyChampion: "Ashe");
        var zyra = match.Hero(0);
        var annie = match.Hero(1);
        var ashe = match.Runtime.World.Heroes().First(hero => hero.ChampionName == "Ashe");
        var center = new Position2(zyra.Position.X + 500.0, zyra.Position.Z);
        annie.Position = center;
        ashe.Position = new Position2(center.X + 400.0, center.Z);
        RealHealth150(match, annie);
        RealHealth150(match, ashe);
        TestAssert.True(Cast150(match, zyra, 3, center), "Stranglethorns is cast");
        double? annieAt = null, asheAt = null;
        var annieHits = 0; var asheHits = 0;
        var (annieLast, asheLast) = (annie.Health, ashe.Health);
        for (var i = 0; i < 75; i++)
        {
            match.Runtime.Tick(1.0 / 30.0);
            if (annie.Health < annieLast - 1.0) { annieHits++; annieAt ??= i / 30.0; }
            if (ashe.Health < asheLast - 1.0) { asheHits++; asheAt ??= i / 30.0; }
            (annieLast, asheLast) = (annie.Health, ashe.Health);
        }
        TestAssert.True(annieAt is not null && asheAt is not null, $"both are hit ({annieAt}, {asheAt})");
        TestAssert.True(asheAt - annieAt > 0.4 && asheAt - annieAt < 0.8, $"the edge later ({annieAt:0.00} then {asheAt:0.00})");
        TestAssert.Equal(1, annieHits, "one hit on Annie");
        TestAssert.Equal(1, asheHits, "one hit on Ashe");
    }

    [Check("scripting.authored150-zyra-passive-plant-form-fires-one-thorn-at-the-cursor")]
    public static void ZyraPassive()
    {
        // 150 tooltip: "Upon death, Zyra returns to her plant form. After 2 seconds, she can press any ability to fire a Vengeful Thorn,
        // dealing @f1@ true damage to each enemy it strikes. Lasts 8 seconds."
        var (match, zyra, annie) = ZyraFalls150();
        using var _ = match;
        TestAssert.True(HasBuff150(zyra, "ZyraPQueenOfThorns"), "her death becomes the plant form");
        TestAssert.True(zyra.Alive, "the plant stands (a zombie life)");
        TestAssert.False(match.Runtime.Combat.IsTargetable(zyra, annie), "out of reach");
        for (var slot = 0; slot < 4; slot++)
            TestAssert.Equal("ZyraPassiveDeathManager", ZyraSlot150(match, zyra, slot), $"slot {slot} holds the thorn");
        var before = annie.Health;
        TestAssert.False(Cast150(match, zyra, 1, annie.Position), "not before 2 s");
        Drops150(match, annie, 2.0);
        TestAssert.True(Cast150(match, zyra, 1, annie.Position), "the thorn fires after 2 s");
        Drops150(match, annie, 0.9);
        TestAssert.Near(99.0 + 25.0 * zyra.Level, before - annie.Health, 1.0, "true damage 99 + 25 per level");
        TestAssert.False(Cast150(match, zyra, 2, annie.Position), "one thorn only");
        Drops150(match, annie, 1.0);
        TestAssert.False(zyra.Alive, "the plant form ends after the thorn");
        TestAssert.Equal("ZyraQFissure", ZyraSlot150(match, zyra, 0), "her spells are back");
        TestAssert.Equal("ZyraBrambleZone", ZyraSlot150(match, zyra, 3), "her spells are back");
        TestAssert.True(zyra.SpellCooldowns[0] > 1.0 && zyra.SpellCooldowns[0] < 3.0, $"what was left of a cooldown is kept ({zyra.SpellCooldowns[0]:0.00})");
        TestAssert.True(zyra.RespawnAt > match.Runtime.Spells.CurrentTime, "her respawn timer runs");
    }

    [Check("scripting.authored150-zyra-passive-plant-form-ends-after-8-s-unfired")]
    public static void ZyraPassiveUnfired()
    {
        var (match, zyra, annie) = ZyraFalls150(skin: 1);
        using var _ = match;
        TestAssert.Equal("ZyraPassiveDeathManagerFire", ZyraSlot150(match, zyra, 0), "Wildfire Zyra's thorn");
        Drops150(match, annie, 7.5);
        TestAssert.True(zyra.Alive, "still a plant at 7.5 s");
        Drops150(match, annie, 1.0);
        TestAssert.False(zyra.Alive, "dead after 8 s");
        TestAssert.Equal("ZyraSeed", ZyraSlot150(match, zyra, 1), "her spells are back");
    }

    [Check("scripting.authored150-zyra-a-fifth-seed-replaces-the-oldest")]
    public static void ZyraSeedLimit()
    {
        using var match = new Match("Zyra", Team.Order, enemyChampion: "Annie");
        var zyra = match.Hero(0);
        match.Hero(1).Position = new Position2(1000.0, 13000.0);
        Position2? first = null;
        for (var i = 0; i < 5; i++)
        {
            // The recharge is longer than a fifth of a seed's life: the charge is given by hand.
            match.Runtime.Tick(0.5);
            zyra.Buffs.First(buff => buff.Name == "ZyraSeedCharge").Stacks = 3;
            var spot = new Position2(zyra.Position.X + 300.0, zyra.Position.Z - 400.0 + i * 200.0);
            first ??= spot;
            TestAssert.True(Cast150(match, zyra, 1, spot), $"seed {i + 1}");
            match.Runtime.Tick(0.5);
        }
        var seeds = WithBuff150(match, "ZyraSeed");
        TestAssert.Equal(4, seeds.Count, "four seeds at most");
        TestAssert.False(seeds.Any(seed => Dist150(seed.Position, first!.Value) < 50.0), "the first seed gave way");
    }

    [Check("scripting.authored150-zyra-r-enrages-the-plants-inside")]
    public static void ZyraREnrages()
    {
        // 150 tooltip: "Rampant Growth: Plants within the thicket are enraged, increasing their Attack Speed by 50%."
        using var match = new Match("Zyra", Team.Order, enemyChampion: "Annie");
        var zyra = match.Hero(0);
        var annie = match.Hero(1);
        var spot = new Position2(zyra.Position.X + 500.0, zyra.Position.Z);
        annie.Position = new Position2(spot.X + 300.0, spot.Z);
        RealHealth150(match, annie);
        match.Runtime.Tick(0.5); // the first pass of her character script gives the charges
        TestAssert.True(Cast150(match, zyra, 1, spot), "a seed is planted");
        match.Runtime.Tick(0.3);
        TestAssert.True(Cast150(match, zyra, 0, new Position2(spot.X + 150.0, spot.Z)), "Deadly Bloom grows it");
        Drops150(match, annie, 1.0);
        var plants = WithBuff150(match, "ZyraThorn");
        TestAssert.Equal(1, plants.Count, "a Thorn Spitter stands");
        var plant = plants[0];
        TestAssert.True(Cast150(match, zyra, 3, new Position2(spot.X + 100.0, spot.Z)), "Stranglethorns is cast on it");
        Drops150(match, annie, 1.0);
        TestAssert.True(HasBuff150(plant, "ZyraPlantEnrage"), "the plant is enraged");
    }

    [Check("scripting.authored150-zyra-e-draws-its-vines-along-the-line")]
    public static void ZyraEVines()
    {
        // The record's missile (Zyra_Dummy_Controller.troy) draws nothing: the vines are Zyra_E_sequence_impact set on the ground, with or
        // without a unit hit and none bound to a unit. Riot's 1.0.0.150/152 servers (208 casts in the replays) send six, 140 units apart, the
        // first in the frame the cast ends (0.26 s after the CastSpellAns) and then one every 0.124 s, from 227 units out to 927 (outward from Zyra).
        using var match = new Match("Zyra", Team.Order, enemyChampion: "Annie");
        var zyra = match.Hero(0);
        match.Hero(1).Position = new Position2(1000.0, 13000.0);
        match.Runtime.Tick(0.2); match.Clear();
        TestAssert.True(Cast150(match, zyra, 2, new Position2(zyra.Position.X + 1150.0, zyra.Position.Z)), "Grasping Roots is cast");
        var lines = new List<string>();
        for (var i = 0; i < 60; i++) { match.Runtime.Tick(1.0 / 30.0); lines.AddRange(Trace150(match)); }
        var vines = lines.Where(l => l.Contains("@6=Zyra_E_sequence_impact.troy")).ToList();
        TestAssert.Equal(6, vines.Count, "six vine segments along the line:\n" + string.Join("\n", lines));
        var cast = double.Parse(lines.First(l => l.Contains("CastSpellAns")).Split(' ', StringSplitOptions.RemoveEmptyEntries)[0], System.Globalization.CultureInfo.InvariantCulture);
        double At(string l) => double.Parse(l.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0], System.Globalization.CultureInfo.InvariantCulture);
        TestAssert.True(At(vines[0]) - cast is > 0.15 and < 0.35, $"the first vine as the cast ends ({At(vines[0]) - cast:0.00} s)");
        TestAssert.True(At(vines[5]) - At(vines[0]) is > 0.5 and < 0.75, $"the last one 0.62 s later ({At(vines[5]) - At(vines[0]):0.00} s)");
    }

    [Check("scripting.authored150-zyra-e-sets-its-vines-at-riots-height")]
    public static void ZyraEVineHeight()
    {
        // Riot's 1.0.0.150/152 replays (290 casts): each vine stands 85.4 to 72.7 units above the line from Zyra's feet to the ground at the end
        // of the range. Set on the ground, the 150 client showed only the tips of the vines.
        using var match = new Match("Zyra", Team.Order, enemyChampion: "Annie");
        var zyra = match.Hero(0);
        match.Hero(1).Position = new Position2(1000.0, 13000.0);
        zyra.Position = new Position2(6000.0, 6000.0);
        match.Runtime.Tick(0.2); match.Clear();
        TestAssert.True(Cast150(match, zyra, 2, new Position2(zyra.Position.X + 1000.0, zyra.Position.Z + 500.0)), "Grasping Roots is cast");
        var from = zyra.Position;
        double Ground(Position2 at) => match.Runtime.Movement.Navigation.HeightAt(at);
        var name = Hash150("Zyra_E_sequence_impact.troy");
        var units = NewUnits150(match);
        var vines = new List<(Position2 At, double Height)>();
        for (var i = 0; i < 45; i++)
        {
            match.Runtime.Tick(1.0 / 30.0); match.Runtime.Delivery.Flush();
            foreach (var packet in match.Captures[0].Packets)
            {
                // FXCreateGroup as the client reads it: count @5, then package, name, 10 bytes, a count and entries of 56 bytes (place @16).
                if (Amberline.Network.Protocol.Patch150Wire.ToClient(packet.Channel, packet.Plaintext.ToArray(), units) is not { Length: > 6 } bytes || bytes[0] != 0x85) continue;
                for (int group = 0, at = 6; group < bytes[5]; group++)
                {
                    int entries = bytes[at + 18];
                    if (BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(at + 4)) == name)
                        for (var entry = 0; entry < entries; entry++)
                        {
                            var place = bytes.AsSpan(at + 19 + 56 * entry + 16);
                            vines.Add((new Position2(2.0 * BinaryPrimitives.ReadInt16LittleEndian(place) + 6991.0,
                                2.0 * BinaryPrimitives.ReadInt16LittleEndian(place[6..]) + 7223.0), BinaryPrimitives.ReadSingleLittleEndian(place[2..])));
                        }
                    at += 19 + 56 * entries;
                }
            }
            match.Clear();
        }
        TestAssert.Equal(6, vines.Count, "six vines");
        var end = new Position2(from.X + 1150.0 * zyra.Facing.X, from.Z + 1150.0 * zyra.Facing.Z);
        var above = new[] { 85.4, 83.9, 82.0, 79.7, 76.7, 72.7 };
        for (var k = 0; k < 6; k++)
        {
            var distance = 227.0 + 140.0 * k;
            TestAssert.Near(distance, Dist150(vines[k].At, from), 6.0, $"vine {k}'s distance");
            var line = Ground(from) + (Ground(end) - Ground(from)) * distance / 1150.0 + above[k];
            TestAssert.Near(Math.Max(line, Ground(vines[k].At)), vines[k].Height, 2.0, $"vine {k}'s height");
        }
    }

    [Check("scripting.authored150-zyra-e-holds-her-from-the-start-of-the-cast-and-she-walks-on")]
    public static void ZyraEHoldsHerBriefly()
    {
        // Riot's replays: the Root on Zyra comes with the CastSpellAns and ends 0.30 to 0.58 s after it. Her walk then goes on by itself (nine of
        // nine to the same goal, 50 to 84 ms after the root) or a click given meanwhile is obeyed.
        foreach (var clicked in new[] { false, true })
            foreach (var wait in new[] { 15, 17, 19, 21 })
            {
                using var match = new Match("Zyra", Team.Order, enemyChampion: "Annie");
                var zyra = match.Hero(0);
                match.Hero(1).Position = new Position2(1000.0, 13000.0);
                for (var i = 0; i < wait; i++) match.Runtime.Tick(1.0 / 30.0);
                void Walk(Position2 to) => TestAssert.True(match.Runtime.Session.DispatchGameplay(1, 1,
                    Amberline.Network.Protocol.ClientGameplayPackets.MoveOrder(zyra.NetId, 2, to, 0).Plaintext.Span, match.Runtime.Dependencies.Gameplay), "a walk is ordered");
                var goal = new Position2(zyra.Position.X + 1500.0, zyra.Position.Z + 1500.0);
                Walk(goal);
                for (var i = 0; i < 6; i++) match.Runtime.Tick(1.0 / 30.0);
                TestAssert.True(Cast150(match, zyra, 2, new Position2(zyra.Position.X + 1000.0, zyra.Position.Z)), "Grasping Roots is cast");
                match.Runtime.Tick(1.0 / 30.0);
                TestAssert.True(HasBuff150(zyra, "Root"), "she is held from the start of the cast");
                if (clicked) Walk(goal = new Position2(goal.X, goal.Z - 1500.0));
                double held = 1.0 / 30.0, moving = 0.0;
                for (var t = 2.0 / 30.0; t < 1.2 && moving == 0.0; t += 1.0 / 30.0)
                {
                    match.Runtime.Tick(1.0 / 30.0);
                    if (HasBuff150(zyra, "Root")) held = t;
                    else if (zyra.Waypoints.Count > 0 && Dist150(zyra.Waypoints[^1], goal) < 100.0) moving = t;
                }
                var context = $"{(clicked ? "a click" : "the walk")}, {wait} steps: held {held:0.00} s, walks at {moving:0.00} s";
                TestAssert.True(held is > 0.25 and < 0.60, context);
                TestAssert.True(moving > held && moving - held < 0.14, context);
            }
    }

    [Check("scripting.authored150-zyra-passive-plant-form-shows-a-seed-then-a-plant")]
    public static void ZyraPassiveModel()
    {
        // Riot's 1.0.0.152 server (replay 73f62efa, two deaths): the seed plays Death2 (the bud opening) as it is made, the Vengeful Plant
        // comes up ~1.55 s after the death with its "up" clip, plays Attack1 as the thorn fires and Death as the form ends, and stays until
        // she respawns.
        var (match, zyra, annie) = ZyraFalls150();
        using var _ = match;
        match.Runtime.Delivery.Flush();
        var lines = new List<string>(Trace150(match));
        void Run(double seconds)
        {
            for (var t = 0.0; t < seconds - 1e-9; t += 1.0 / 30.0) { match.Runtime.Tick(1.0 / 30.0); match.Runtime.Delivery.Flush(); lines.AddRange(Trace150(match)); }
        }
        // A clip played on the seed or the plant (the trace prints names of 4 letters or more; a shorter one is known by the packet's length).
        bool PlayedOn(string who, string clip) => lines.Any(l => l.Contains("PlayAnimation") && l.Contains($"[{who}]") &&
            (clip.Length >= 4 ? l.Contains($"'{clip}'") : l.Contains($"len {14 + clip.Length} ")));
        TestAssert.True(zyra.ScriptFades.Any(f => f.Opacity == 0.0f), "her body fades out");
        var seeds = WithBuff150(match, "ZyraPQueenOfThornsSpawn");
        TestAssert.Equal(1, seeds.Count, "a seed where she fell");
        TestAssert.True(Dist150(seeds[0].Position, zyra.Position) < 50.0, $"on her spot ({Dist150(seeds[0].Position, zyra.Position):0.0})");
        TestAssert.False(match.Runtime.Combat.IsTargetable(seeds[0], annie), "the seed is out of reach");
        TestAssert.True(PlayedOn("ZyraSeed", "Death"), "the seed opens (Death):\n" + string.Join("\n", lines));
        TestAssert.Equal(0, WithBuff150(match, "ZyraVengefulPlant").Count, "no plant yet");
        Run(1.4);
        TestAssert.Equal(0, WithBuff150(match, "ZyraVengefulPlant").Count, "no plant at 1.4 s");
        Run(0.5);
        var plants = WithBuff150(match, "ZyraVengefulPlant");
        TestAssert.Equal(1, plants.Count, "the Vengeful Plant grows");
        TestAssert.True(PlayedOn("ZyraThornPlant", "up"), "the plant comes up (up):\n" + string.Join("\n", lines));
        TestAssert.False(match.Runtime.Combat.IsTargetable(plants[0], annie), "the plant is out of reach");
        Run(0.3);
        TestAssert.True(Cast150(match, zyra, 1, annie.Position), "the thorn fires");
        Run(1.0);
        TestAssert.True(PlayedOn("ZyraThornPlant", "Attack1"), "the plant fires (Attack1)");
        Run(1.0);
        TestAssert.False(zyra.Alive, "the form is over");
        TestAssert.True(PlayedOn("ZyraThornPlant", "Death"), "the plant withers (Death)");
        TestAssert.Equal(1, WithBuff150(match, "ZyraVengefulPlant").Count, "the plant stays while she is dead");
        Run(7.0);
        TestAssert.Equal(0, WithBuff150(match, "ZyraPQueenOfThornsSpawn").Count, "the seed is gone");
        for (var i = 0; i < 120 && !zyra.Alive; i++) match.Runtime.Tick(0.5);
        TestAssert.True(zyra.Alive, "she respawns");
        match.Runtime.Tick(0.5);
        TestAssert.Equal(0, WithBuff150(match, "ZyraVengefulPlant").Count, "the plant goes at her respawn");
        TestAssert.Equal(0, zyra.ScriptFades.Count, "seen again");
    }
}
