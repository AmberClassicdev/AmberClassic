using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation;
using Amberline.Simulation.Neutral;
using Amberline.Network.Replication;
using Amberline.Network.Protocol;

namespace Amberline.Tests;

/// <summary>NOT RETAIL: Syndra as written for Amberline (150/scripts), played in a headless match. Helpers in ZiggsChecks.cs.</summary>
public static partial class ChampionLiveRegressionChecks
{
    private static bool Sent150(Match match, string effect) =>
        match.Captures.Any(capture => capture.Packets.Any(packet => BbM3.EffectNamed(packet, effect)));

    private static List<Entity> Spheres150(Match match) => match.Runtime.World.Entities.Values
        .Where(u => u.Alive && u.Buffs.Any(b => b.Name.Equals("SyndraQSpell", StringComparison.OrdinalIgnoreCase))).ToList();

    [Check("scripting.authored150-syndra-tooltips-show-how-long-force-of-will-slows")]
    public static void SyndraTooltips150()
    {
        using var match = new Match("Syndra", Team.Order, enemyChampion: "Annie");
        var syndra = match.Hero(0);
        match.Runtime.Tick(0.5);
        var w = syndra.ScriptSpellTooltips[1];
        TestAssert.True(w[1] >= 1.5 - 1e-3, $"Force of Will (@f2@) is the slow time, 1.5 s or more ({w[1]:0.00})");
    }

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
        match.Runtime.Tick(0.3);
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

    // Owner's report on 0.1.10 (19 December 2026): W tried to take everything, champions, turrets and monsters.
    [Check("scripting.authored150-syndra-w-takes-no-champion-turret-or-epic-monster")]
    public static void SyndraWRefuses()
    {
        using var match = new Match("Syndra", Team.Order, enemyChampion: "Annie");
        var syndra = match.Hero(0);
        var annie = match.Hero(1);
        var all = match.Runtime.World.Entities.Values.ToList();
        var seen = string.Join(",", all.Select(e => e.Kind + ":" + e.ChampionName).Distinct().Take(60));
        var turret = all.FirstOrDefault(e => e.Alive && e.Team != syndra.Team && e.Kind.ToString().Contains("Turret", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException("no enemy turret in the match: " + seen);
        // The harness has no jungle: the camps are spawned the way the match's own jungle does, with their character scripts bound.
        var r = match.Runtime; var nav = r.Navigation;
        var wire = new ProtocolNeutralPacketSink(p => r.Delivery.Enqueue(p), r.SyncIds,
            r.World.Allocate, new(nav.MinX, nav.MaxX, nav.MinZ, nav.MaxZ), (x, z) => nav.HeightAt(new(x, z)));
        var scheduler = new JungleScheduler(r.World, r.GameData, wire, navigation: nav);
        scheduler.BindUnitCharacter = (unit, character) => r.Spells.UnitScripts!.BindUnit(unit, character);
        scheduler.Start(); scheduler.Tick(1000);
        var camp = scheduler.Members.Values.Select(m => m.Entity).Where(e => e.Alive).ToList();
        var epics = camp.Where(e => HasBuff150(e, "ResistantSkin") || HasBuff150(e, "ResistantSkinDragon")).ToList();
        TestAssert.True(epics.Any(e => e.Name == "Dragon"), "the Dragon is among the epic monsters: " + string.Join(",", camp.Select(e => e.Name).Distinct()));
        TestAssert.True(epics.Any(e => e.Name == "Worm"), "Baron Nashor is among the epic monsters: " + string.Join(",", camp.Select(e => e.Name).Distinct()));
        var targets = new List<(string Name, Entity Unit)> { ("a champion", annie), ("a turret", turret) };
        targets.AddRange(epics.Select(e => ("the epic monster " + e.Name, e)));
        foreach (var (name, unit) in targets)
        {
            if (!ReferenceEquals(unit, annie)) annie.Position = new Position2(unit.Position.X + 3000.0, unit.Position.Z);
            else annie.Position = new Position2(syndra.Position.X + 300.0, syndra.Position.Z);
            if (!ReferenceEquals(unit, annie)) syndra.Position = new Position2(unit.Position.X - 400.0, unit.Position.Z);
            syndra.SpellCooldowns[1] = 0.0;
            syndra.Mana = syndra.MaxMana;
            var mana = syndra.Mana;
            var at = unit.Position;
            Cast150(match, syndra, 1, at, unit);
            match.Runtime.Tick(0.1);
            TestAssert.False(HasBuff150(syndra, "SyndraWTooltip"), "Syndra holds nothing after W on " + name);
            TestAssert.False(HasBuff150(unit, "SyndraWBuff"), name + " is not seized");
            TestAssert.Near(at.X, unit.Position.X, 1.0, name + " has not moved");
            TestAssert.Near(mana, syndra.Mana, 1.0, "the mana is given back after W on " + name);
            TestAssert.True(syndra.SpellCooldowns[1] < 0.01, "no cooldown after W on " + name);
        }
        // A small camp monster is still taken (LoL Wikia, Syndra, revision of 2012-09-30: enemy minions and neutral monsters).
        var small = camp.First(e => !epics.Contains(e));
        syndra.Position = new Position2(small.Position.X - 400.0, small.Position.Z);
        syndra.SpellCooldowns[1] = 0.0;
        syndra.Mana = syndra.MaxMana;
        Cast150(match, syndra, 1, small.Position, small);
        match.Runtime.Tick(0.1);
        TestAssert.True(HasBuff150(small, "SyndraWBuff"), "the small monster " + small.Name + " is seized");
        // The Ancient Golem (Riot, 3 of 3): the WB effects while she holds it, 10 mana and ManaPotion_itm at the throw.
        match.Runtime.Tick(0.5);
        Cast150(match, syndra, 1, new Position2(small.Position.X, small.Position.Z + 300.0));
        match.Runtime.Tick(1.5);
        TestAssert.False(Sent150(match, "Syndra_WB_tar1") || Sent150(match, "ManaPotion_itm"), "no other monster has them");
        var golem = camp.First(e => e.Alive && e.Name == "AncientGolem");
        syndra.Position = new Position2(golem.Position.X - 400.0, golem.Position.Z);
        match.Runtime.Tick(0.5); // she sees it
        syndra.SpellCooldowns[1] = 0.0;
        syndra.Mana = syndra.MaxMana * 0.6;
        Cast150(match, syndra, 1, golem.Position, golem);
        match.Runtime.Tick(0.5);
        TestAssert.True(HasBuff150(golem, "SyndraWBuff"), "the golem is seized");
        TestAssert.True(Sent150(match, "Syndra_WB_tar1"), "Syndra_WB_tar1 on it");
        var before = syndra.Mana;
        Cast150(match, syndra, 1, new Position2(golem.Position.X, golem.Position.Z + 300.0));
        match.Runtime.Tick(0.1);
        TestAssert.Near(before + 10.0, syndra.Mana, 1.5, "10 mana at the throw");
        TestAssert.True(Sent150(match, "ManaPotion_itm"), "with ManaPotion_itm");
    }

    [Check("scripting.authored150-syndra-orbiting-spheres-leave-with-r-and-come-back")]
    public static void SyndraOrbit()
    {
        using var match = new Match("Syndra", Team.Order, enemyChampion: "Annie");
        var syndra = match.Hero(0);
        var annie = match.Hero(1);
        match.Runtime.Tick(0.2);
        TestAssert.True(HasBuff150(syndra, "SyndraRVisual"), "the orbit is on Syndra from the start");
        annie.Position = new Position2(syndra.Position.X + 400.0, syndra.Position.Z);
        RealHealth150(match, annie);
        TestAssert.True(Cast150(match, syndra, 3, annie.Position, annie), "Unleashed Power is cast");
        match.Runtime.Tick(0.5);
        TestAssert.True(HasBuff150(syndra, "SyndraRTimer"), "the spheres are away");
        match.Runtime.Tick(2.0);
        TestAssert.True(HasBuff150(syndra, "SyndraRTimer"), "still away after 2.5 s (3 s in Riot's replays)");
        for (var step = 0; step < 30; step++) match.Runtime.Tick(1.0 / 30.0);     // it ends on a 0.26 s pass
        TestAssert.False(HasBuff150(syndra, "SyndraRTimer"), "the spheres are back");
        TestAssert.True(HasBuff150(syndra, "SyndraRVisual"), "the orbit is on Syndra again");
    }

    [Check("scripting.authored150-syndra-speaks-when-a-spell-reaches-rank-five")]
    public static void SyndraRankFive()
    {
        using var match = new Match("Syndra", Team.Order, enemyChampion: "Annie");
        var syndra = match.Hero(0);
        for (var slot = 0; slot < 3; slot++)
        {
            var line = "Syndra_" + "QWE"[slot] + "5_dialogue";
            bool Spoken() => Sent150(match, line);
            syndra.SpellRanks[slot] = 4;
            syndra.Level = 18;
            syndra.SkillPoints = 1;
            TestAssert.False(Spoken(), line + " is not said before");
            TestAssert.True(match.Runtime.Spells.RankUp(syndra, slot), "rank 5 is learnt");
            match.Runtime.Tick(0.05);
            TestAssert.True(Spoken(), line + " is said at rank 5");
        }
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

    // Riot's replays (1.0.0.147 to 154): rank 5 names SyndraE5 into the slot; it casts one sound line and fifteen rays of three lines, out to
    // 28 degrees either side, where SyndraE casts seven, out to 14.
    [Check("scripting.authored150-syndra-e-is-syndrae5-at-rank-five")]
    public static void SyndraE5()
    {
        using var match = new Match("Syndra", Team.Order, enemyChampion: "Annie", extraEnemy: true, extraEnemyChampion: "Ashe");
        var syndra = match.Hero(0);
        var annie = match.Hero(1);
        var ashe = match.Hero(2);
        syndra.SpellRanks[2] = 4;
        syndra.Level = 18;
        syndra.SkillPoints = 1;
        string LiveName() => syndra.ActiveSpellNames.Count > 2 && syndra.ActiveSpellNames[2] is { Length: > 0 } live ? live : "SyndraE";
        TestAssert.Equal("SyndraE", LiveName(), "the slot below rank 5");
        TestAssert.True(match.Runtime.Spells.RankUp(syndra, 2), "rank 5 is learnt");
        TestAssert.Equal("SyndraE5", LiveName(), "the slot at rank 5");
        Position2 At(double degrees, double distance) => new(
            syndra.Position.X + distance * Math.Cos(degrees * Math.PI / 180.0), syndra.Position.Z + distance * Math.Sin(degrees * Math.PI / 180.0));
        annie.Position = At(28.0, 500.0);
        ashe.Position = At(-28.0, 500.0);
        RealHealth150(match, annie);
        RealHealth150(match, ashe);
        TestAssert.True(Cast150(match, syndra, 2, At(0.0, 500.0)), "Scatter the Weak is cast");
        var drops = Drops150(match, annie, 1.5);
        TestAssert.Equal(1, drops.Count, "the edge of the cone hits Annie once: " + string.Join(", ", drops));
        TestAssert.Near(Mitigated150(Effect150("SyndraE", 1, 5) + Ap150(syndra, "SyndraE"), annie.SpellBlock), drops[0].Damage, 2.0, "rank 5's damage");
        TestAssert.True(ashe.Health < ashe.MaxHealth - 1.0, "the other edge hits Ashe");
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
        // At the first shot her other two are real Dark Spheres on the ground, 200 behind her, and the two older ones still lie there.
        for (var i = 0; i < 8; i++) match.Runtime.Tick(1.0 / 30.0);
        TestAssert.Equal(4, Spheres150(match).Count, "her two waiting spheres and the two on the ground");
        for (var i = 0; i < 8; i++) match.Runtime.Tick(1.0 / 30.0);
        TestAssert.Equal(2, Spheres150(match).Count, "her own two, nearer than the 300 of the others, went first");
        TestAssert.True(Spheres150(match).All(s => Dist150(s.Position, syndra.Position) > 250.0), "the older two are left");
        var drops = Drops150(match, annie, 2.5);
        var one = Mitigated150(Effect150("SyndraR", 1, 1) + Ap150(syndra, "SyndraR"), annie.SpellBlock);
        // One sphere every 0.13 s: her own three, then the two on the ground. Each lands by itself.
        TestAssert.Near(5.0 * one, drops.Sum(drop => drop.Damage), 5.0, $"five spheres of {one:0.0}: " + string.Join(", ", drops));
        TestAssert.True(drops.Count >= 3, "the spheres land one after the other: " + string.Join(", ", drops));
        // Each sphere drops beside the target and lies there as a Dark Sphere.
        TestAssert.Equal(5, Spheres150(match).Count, "five spheres lie beside the target");
    }

    // V1.0.0.150: "Grab time reduced to 0.25 seconds from 0.33. Throw commands given during the grab time now execute immediately after the
    // grab finishes." A throw pressed 0.05 s into the grab waits for its end, then flies.
    [Check("scripting.authored150-syndra-w-throw-during-the-grab-waits-for-its-end")]
    public static void SyndraWEarlyThrow()
    {
        using var match = new Match("Syndra", Team.Order, enemyChampion: "Annie");
        var syndra = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(syndra.Position.X - 2000.0, syndra.Position.Z);
        var spot = new Position2(syndra.Position.X + 400.0, syndra.Position.Z + 200.0);
        TestAssert.True(Cast150(match, syndra, 0, spot), "Dark Sphere is cast");
        Drops150(match, annie, 1.0);
        TestAssert.True(Cast150(match, syndra, 1, spot), "Force of Will grabs");
        match.Runtime.Tick(0.05);
        annie.Position = new Position2(syndra.Position.X + 600.0, syndra.Position.Z);
        RealHealth150(match, annie);
        TestAssert.True(Cast150(match, syndra, 1, annie.Position), "the throw is accepted during the grab");
        match.Runtime.Tick(0.1);
        TestAssert.True(HasBuff150(syndra, "SyndraWTooltip"), "still grabbing at 0.15 s: the throw waits");
        var drops = Drops150(match, annie, 1.5);
        TestAssert.Equal(1, drops.Count, "the waiting throw lands: " + string.Join(", ", drops));
        TestAssert.False(HasBuff150(syndra, "SyndraWTooltip"), "the hold is over");
        var spheres = Spheres150(match);
        TestAssert.Equal(1, spheres.Count, "the sphere lies at the landing");
        TestAssert.True(Dist150(spheres[0].Position, annie.Position) < 60.0, "under Annie");
    }

    // Owner, 20 December 2026: "Syndra can push herself with her E". The 1.0.0.150 record of SyndraEMissile names AffectFriends and the
    // lines start on Syndra; only enemies are struck.
    [Check("scripting.authored150-syndra-e-does-not-push-syndra")]
    public static void SyndraENotSelf()
    {
        using var match = new Match("Syndra", Team.Order, enemyChampion: "Annie", ally: true);
        var syndra = match.Hero(0);
        var annie = match.Hero(1);
        var ally = match.Hero(2);
        annie.Position = new Position2(syndra.Position.X - 2000.0, syndra.Position.Z);
        ally.Position = new Position2(syndra.Position.X + 250.0, syndra.Position.Z);
        var (start, allyStart) = (syndra.Position, ally.Position);
        TestAssert.True(Cast150(match, syndra, 2, new Position2(syndra.Position.X + 500.0, syndra.Position.Z)), "Scatter the Weak is cast");
        var moved = 0.0;
        var allyMoved = 0.0;
        for (var i = 0; i < 45; i++)
        {
            match.Runtime.Tick(1.0 / 30.0);
            moved = Math.Max(moved, Dist150(start, syndra.Position));
            allyMoved = Math.Max(allyMoved, Dist150(allyStart, ally.Position));
        }
        TestAssert.True(moved < 30.0, $"Syndra is not knocked back (moved {moved:0.0}; the knockback is 338)");
        TestAssert.True(allyMoved < 30.0, $"the ally in the wave is not knocked back (moved {allyMoved:0.0})");
        TestAssert.False(HasBuff150(syndra, "SyndraEMissile") || HasBuff150(ally, "SyndraEMissile"), "no friend is struck");
    }

    // Owner, 20 December 2026: "Syndra's spheres are very jerky in W". Riot's 1.0.0.1501 server moved the held object by one dash every 0.5 s;
    // a dash on every update while she walked restarted the object's dash each 0.05 s.
    [Check("scripting.authored150-syndra-w-held-sphere-follows-by-half-second-dashes")]
    public static void SyndraWFollowDashes()
    {
        using var match = new Match("Syndra", Team.Order, enemyChampion: "Annie");
        var syndra = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(syndra.Position.X - 2000.0, syndra.Position.Z);
        TestAssert.True(Cast150(match, syndra, 0, new Position2(syndra.Position.X + 300.0, syndra.Position.Z)), "Dark Sphere is cast");
        Drops150(match, annie, 1.0);
        var sphere = Spheres150(match).Single();
        TestAssert.True(Cast150(match, syndra, 1, sphere.Position), "Force of Will grabs the sphere");
        match.Runtime.Delivery.Flush();
        match.Captures[0].Packets.Clear();
        // Syndra walks for 2 s at 330 a second.
        for (var t = 0.0; t < 2.0; t += 1.0 / 30.0)
        {
            syndra.Position = new Position2(syndra.Position.X, syndra.Position.Z + 11.0);
            match.Runtime.Tick(1.0 / 30.0);
        }
        match.Runtime.Delivery.Flush();
        var dashes = match.Captures[0].Packets.Select(packet => packet.Plaintext.ToArray()).Count(bytes => bytes.Length > 20 &&
            bytes[0] == Amberline.Network.Protocol.VisionPackets.DashOpcode && bytes.AsSpan().IndexOf(BitConverter.GetBytes(sphere.NetId)) > 0);
        TestAssert.True(dashes is >= 3 and <= 5, $"one follow dash every 0.5 s in 2 s of walking, not one per update ({dashes})");
        TestAssert.True(Dist150(sphere.Position, syndra.Position) < 400.0, "the sphere keeps up with her: " + Dist150(sphere.Position, syndra.Position));
    }

    // Riot's 1.0.0.150/151 replays: "run" up to 359 movement speed, run1 from 375 to 423.56, run2 from 433.34, and the same on the way down.
    [Check("scripting.authored150-syndra-run-clip-follows-her-speed")]
    public static void SyndraRun()
    {
        foreach (var skin in new[] { 0, 1 })
        {
            using var match = new Match("Syndra", Team.Order, enemyChampion: "Annie");
            var syndra = match.Hero(0);
            syndra.SkinId = skin;
            match.Hero(1).Position = new Position2(syndra.Position.X + 3000.0, syndra.Position.Z);
            match.Runtime.Tick(0.6);
            TestAssert.Equal("run", RunClip150(syndra), $"skin {skin}: at {syndra.Speed}");
            foreach (var (speed, clip) in new[] { (359.0, "run"), (375.0, "run1"), (423.5, "run1"), (433.4, "run2"), (391.0, "run1"), (359.0, "run") })
            {
                RunAt150(match, syndra, speed);
                TestAssert.Equal(clip, RunClip150(syndra), $"skin {skin}: at {speed}");
            }
            match.Clear();
            match.Runtime.Tick(2.0);
            TestAssert.False(string.Join("\n", Steps150(match, 0.5)).Contains("SetAnimStates"), $"skin {skin}: sent once, not on every pass");
            syndra.Alive = false;
            syndra.Health = 0.0;
            match.Runtime.Combat.ScheduleRespawn(syndra);
            for (var t = 0; t < 90 && !syndra.Alive; t++) match.Runtime.Tick(1.0);
            TestAssert.True(syndra.Alive, "Syndra is back alive");
            RunAt150(match, syndra, 400.0);
            TestAssert.Equal("run1", RunClip150(syndra), $"skin {skin}: the faster run after a death");
        }
    }

    // Player report, 25 December 2026: Dark Sphere then Scatter the Weak at once did not push the sphere. Riot's lines push each sphere they reach
    // (0x25 and 0x61 of 6 replays, 1.0.0.1501 to 154), so also one that lands while the wave goes by.
    private static (Entity Syndra, Entity Sphere) SphereAt150(Match match, double x, double z)
    {
        var syndra = match.Hero(0);
        match.Hero(1).Position = new Position2(3000.0, 9000.0);
        syndra.Position = new Position2(7000.0, 7000.0);
        TestAssert.True(Cast150(match, syndra, 0, new Position2(7000.0 + x, 7000.0 + z)), "Dark Sphere is cast");
        Steps150(match, 30);
        return (syndra, Spheres150(match).Single());
    }

    private static void Steps150(Match match, int steps)
    {
        for (var i = 0; i < steps; i++) match.Runtime.Tick(1.0 / 30.0);
    }

    [Check("scripting.authored150-syndra-e-right-after-q-pushes-the-sphere")]
    public static void SyndraQThenE()
    {
        foreach (var wait in new[] { 3, 6, 9 })
        {
            using var match = new Match("Syndra", Team.Order, enemyChampion: "Annie");
            var syndra = match.Hero(0);
            match.Hero(1).Position = new Position2(3000.0, 9000.0);
            syndra.Position = new Position2(7000.0, 7000.0);
            var spot = new Position2(7210.0, 7210.0);
            TestAssert.True(Cast150(match, syndra, 0, spot), "Dark Sphere is cast");
            Steps150(match, wait);
            TestAssert.True(Cast150(match, syndra, 2, spot), "Scatter the Weak is cast");
            Steps150(match, 45);
            TestAssert.Near(836.0, Dist150(Spheres150(match).Single().Position, spot), 25.0, $"the push, E {wait} steps after Q");
        }
    }

    [Check("scripting.authored150-syndra-e-reaches-spheres-as-riots-lines-do")]
    public static void SyndraEReach()
    {
        foreach (var (x, z, pushed) in new[] { (450.0, 450.0, true), (495.0, 495.0, false), (-200.0, -200.0, false) })
        {
            using var match = new Match("Syndra", Team.Order, enemyChampion: "Annie");
            var (syndra, sphere) = SphereAt150(match, x, z);
            var from = sphere.Position;
            TestAssert.True(Cast150(match, syndra, 2, new Position2(7500.0, 7500.0)), "Scatter the Weak is cast");
            Steps150(match, 45);
            var moved = Dist150(from, sphere.Position);
            TestAssert.True(pushed ? moved > 400.0 : moved < 1.0, $"a sphere at ({x}, {z}) moves {moved:0}");
        }
    }

    [Check("scripting.authored150-syndra-e-pushes-from-where-it-was-cast-once")]
    public static void SyndraEPushOrigin()
    {
        using var match = new Match("Syndra", Team.Order, enemyChampion: "Annie");
        // 15 degrees off the aim, 400 away.
        var angle = Math.PI / 4.0 + Math.PI / 12.0;
        var (syndra, sphere) = SphereAt150(match, 400.0 * Math.Cos(angle), 400.0 * Math.Sin(angle));
        TestAssert.True(Cast150(match, syndra, 2, new Position2(7500.0, 7500.0)), "Scatter the Weak is cast");
        for (var i = 0; i < 30 && !HasBuff150(sphere, "SyndraEMarker"); i++)
        {
            match.Runtime.Tick(1.0 / 30.0);
            // She flashes away while the wave flies (it leaves at the end of the 0.25 s windup).
            if (i == 9) syndra.Position = new Position2(6800.0, 7300.0);
        }
        TestAssert.True(HasBuff150(sphere, "SyndraEMissile") && HasBuff150(sphere, "SyndraEDebuff"), "Riot's two buffs are on the pushed sphere");
        Steps150(match, 45);
        TestAssert.Near(7000.0 + 1190.0 * Math.Cos(angle), sphere.Position.X, 25.0, "1190 from the cast point, on the line through the sphere (x)");
        TestAssert.Near(7000.0 + 1190.0 * Math.Sin(angle), sphere.Position.Z, 25.0, "1190 from the cast point, on the line through the sphere (z)");
        TestAssert.False(HasBuff150(sphere, "SyndraEMissile") || HasBuff150(sphere, "SyndraEDebuff"), "they leave with the push");
    }

    [Check("scripting.authored150-syndra-e-leaves-a-held-sphere-and-pushes-a-thrown-one")]
    public static void SyndraEHeldAndThrown()
    {
        using var match = new Match("Syndra", Team.Order, enemyChampion: "Annie");
        var (syndra, sphere) = SphereAt150(match, 210.0, 210.0);
        TestAssert.True(Cast150(match, syndra, 1, sphere.Position), "Force of Will grabs");
        Steps150(match, 12);
        // The held sphere, right in front of her.
        sphere.ForcedMove = null;
        sphere.Position = new Position2(7100.0, 7100.0);
        TestAssert.True(Cast150(match, syndra, 2, new Position2(7500.0, 7500.0)), "Scatter the Weak is cast");
        for (var i = 0; i < 15; i++)
        {
            match.Runtime.Tick(1.0 / 30.0);
            TestAssert.False(HasBuff150(sphere, "SyndraEMarker"), "the held sphere is not pushed");
        }
        syndra.SpellCooldowns[2] = 0.0;
        syndra.Mana = syndra.MaxMana;
        var landing = new Position2(7430.0, 7430.0);
        TestAssert.True(Cast150(match, syndra, 1, landing), "Force of Will throws");
        match.Runtime.Tick(1.0 / 30.0);
        TestAssert.True(Cast150(match, syndra, 2, new Position2(7500.0, 7500.0)), "Scatter the Weak is cast on the flying sphere");
        for (var i = 0; i < 30 && !HasBuff150(sphere, "SyndraEMarker"); i++) match.Runtime.Tick(1.0 / 30.0);
        TestAssert.True(Dist150(sphere.Position, landing) > 20.0, "the wave catches it before it lands");
        Steps150(match, 60);
        TestAssert.True(Dist150(sphere.Position, syndra.Position) > 1000.0,
            $"the thrown sphere is pushed on and not brought back to the landing: {Dist150(sphere.Position, syndra.Position):0}");
    }
}
