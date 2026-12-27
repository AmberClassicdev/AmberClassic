using Amberline.Core;
using Amberline.Simulation.Spells;
using Amberline.Simulation.Spells.Bb;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150: Elise plays from the scripts written for 150 (150/scripts; NOT RETAIL, the 150 client ships her scripts with their PreLoad only).
/// The figures are the 150 inibin numbers the scripts read (EliseHumanQ, EliseHumanW, EliseR, EliseSpiderQCast, EliseSpiderEInitial).
/// </summary>
public static class Authored150EliseChecks
{
    private static Match Arena(int rank = 5)
    {
        var match = new Match("Elise", foeChampion: "Ezreal");
        match.Learn(rank);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7400, 7000);
        match.Ally.Position = new Position2(3000, 3000);
        match.Refill();
        return match;
    }

    private static int Ready(Entity hero)
    {
        var buffs = hero.Buffs.Where(buff => buff.Name == "EliseSpiderlingsReady").ToList();
        return buffs.Count == 0 ? 0 : Math.Max(buffs.Count, buffs.Max(buff => buff.Stacks));
    }

    private static List<Entity> Spiderlings(Match match) =>
        match.Runtime.World.Entities.Values.Where(entity => entity.Alive && Buff(entity, "EliseSpiderlingStats") is not null).ToList();

    private static int Stacks(Entity unit, string name)
    {
        var buffs = unit.Buffs.Where(buff => buff.Name == name).ToList();
        return buffs.Count == 0 ? 0 : Math.Max(buffs.Count, buffs.Max(buff => buff.Stacks));
    }

    [Check("scripting.authored150-elise-closure-loads")]
    public static void ClosureLoads()
    {
        var module = new BbChampionModule("Elise");
        foreach (var name in new[] { "CharScriptElise", "ElisePassive", "EliseSpiderlingsReady", "EliseHumanQ", "EliseHumanW", "EliseHumanE", "EliseR",
                     "EliseRSpider", "EliseSpiderling", "EliseSpiderQCast", "EliseSpiderQ", "EliseSpiderW", "EliseSpiderEInitial", "EliseSpiderE",
                     "EliseSpiderEDescent", "EliseSpiderESpiderling" })
            TestAssert.True(module.ScriptNames.Contains(name, StringComparer.OrdinalIgnoreCase), $"{name} is in the closure");
    }

    [Check("scripting.authored150-elise-neurotoxin-takes-current-health-and-readies-a-spiderling")]
    public static void Neurotoxin()
    {
        using var match = Arena();
        var health = match.Foe.Health;
        TestAssert.True(match.Cast(0, match.Foe), "Neurotoxin casts");
        match.Advance(1.0);
        var hits = HitsOn(match, "Foe");
        TestAssert.True(hits.Count == 1, $"the foe is struck once ({string.Join(" | ", match.Log.Hits)})");
        TestAssert.Near(230 + 0.08 * health, hits[0].Raw, 1.0, "230 + 8% of current health at rank 5");
        TestAssert.Equal(1, Ready(match.Hero), "a spiderling is readied");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-elise-cocoon-stuns-the-first-enemy")]
    public static void Cocoon()
    {
        using var match = Arena();
        TestAssert.True(match.Cast(2, at: match.Foe.Position), "Cocoon casts");
        match.Advance(1.0);
        // Riot's 150 server stunned with a buff of the spell's own name (EliseHumanE, type Stun), not the global Stun.
        TestAssert.True(match.Foe.Buffs.Any(buff => buff.Name == "EliseHumanE" && buff.Type == Amberline.Core.Buffs.BuffType.Stun),
            $"the foe is stunned by EliseHumanE ({Names(match.Foe)})");
        TestAssert.Equal(1, Ready(match.Hero), "a spiderling is readied");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-elise-volatile-spiderling-walks-and-explodes")]
    public static void VolatileSpiderling()
    {
        using var match = Arena();
        TestAssert.True(match.Cast(1, at: match.Foe.Position), "Volatile Spiderling casts");
        match.Advance(2.0);
        var hits = HitsOn(match, "Foe");
        TestAssert.True(hits.Count == 1, $"the foe is struck once ({string.Join(" | ", match.Log.Hits)})");
        TestAssert.Near(275, hits[0].Raw, 1.0, "275 at rank 5, no ability power");
        TestAssert.Equal(1, Ready(match.Hero), "a spiderling is readied");
        TestAssert.False(match.Runtime.World.Entities.Values.Any(entity => entity.Alive && Buff(entity, "EliseHumanW") is not null), "the spiderling is gone");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-elise-volatile-spiderling-chases-a-champion")]
    public static void VolatileSpiderlingChases()
    {
        using var match = Arena();
        TestAssert.True(match.Cast(1, at: new Position2(7000, 7300)), "Volatile Spiderling casts at a point 300 short of the foe's side");
        match.Advance(3.0);
        var hits = HitsOn(match, "Foe");
        TestAssert.True(hits.Count == 1, $"it chased the foe and burst on it ({string.Join(" | ", match.Log.Hits)})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    /// <summary>
    /// The Volatile Spiderling walks around a wall instead of passing through it (community report, 22 December 2026). Riot's 1.0.0.150/151 servers
    /// moved every one of its 262 replayed spiderlings by WaypointGroup, 33 of them over more than two points, and none by a dash.
    /// </summary>
    [Check("scripting.authored150-elise-volatile-spiderling-walks-around-a-wall")]
    public static void VolatileSpiderlingWalksAroundAWall()
    {
        foreach (var chases in new[] { false, true })
        {
            using var match = Arena();
            var grid = match.Runtime.Navigation;
            match.Ally.Position = new Position2(1500, 1500);
            match.Foe.Position = match.FarFoe.Position = new Position2(12800, 12800);
            var (from, to) = AcrossAWall(match, chases ? 480.0 : 700.0);
            match.Hero.Position = from;
            if (chases) match.Foe.Position = to;
            match.Runtime.Movement.SetMoveOrder(match.Hero.NetId, from);
            match.Advance(0.1);
            TestAssert.True(match.Cast(1, at: to), "Volatile Spiderling casts over the wall");
            var seen = new List<Position2>();
            var speeds = new List<double>();
            for (var step = 0; step < 110; step++)
            {
                match.Advance(BbM3.Step);
                if (match.Runtime.World.Entities.Values.FirstOrDefault(entity => entity.Alive && Buff(entity, "EliseHumanW") is not null) is not { } spider) continue;
                TestAssert.True(spider.ForcedMove is null, "it walks, it does not dash");
                if (Buff(spider, "EliseHumanWBoom") is not null) speeds.Add(Math.Round(spider.Speed, 1));
                seen.Add(spider.Position);
            }
            var walked = seen.Zip(seen.Skip(1), (a, b) => Apart(a, b)).Sum();
            TestAssert.True(seen.Count > 15 && walked > 250.0, $"it goes ({seen.Count} steps, {walked:0} units; speeds {string.Join(" ", speeds.Distinct())})");
            var inside = seen.Count(point => !grid.IsMovementWalkable(point));
            TestAssert.Equal(0, inside, $"never inside the wall (from {from} to {to}: {string.Join(" ", seen.Where(point => !grid.IsMovementWalkable(point)).Take(3))})");
            // It bursts within 100 of a foe, tested each 0.1 s: up to 63 more units at its last seen step.
            TestAssert.True(Apart(seen[^1], to) < (chases ? 170.0 : 110.0), $"it comes to the other side ({seen[^1]} for {to})");
            TestAssert.Equal(chases ? 1 : 0, HitsOn(match, "Foe").Count(hit => Math.Abs(hit.Raw - 275.0) < 1.0), "it bursts on a foe behind the wall once it is round it");
            TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
        }
    }

    private static double Apart(Position2 a, Position2 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

    /// <summary>Two floor points <paramref name="apart"/> with a wall across the line between them and a way round of at most 1000 units.</summary>
    private static (Position2 From, Position2 To) AcrossAWall(Match match, double apart)
    {
        var grid = match.Runtime.Navigation;
        for (var x = 3000.0; x < 11000.0; x += 150.0)
        for (var z = 3000.0; z < 11000.0; z += 150.0)
        for (var turn = 0; turn < 8; turn++)
        {
            var (ux, uz) = (Math.Cos(turn * Math.PI / 4), Math.Sin(turn * Math.PI / 4));
            Position2 At(double along) => new(x + ux * along, z + uz * along);
            // Room for the spiderling at both ends, and 100 units of wall between them.
            bool Room(double along) => Enumerable.Range(0, 8).All(k =>
                grid.IsMovementWalkable(new Position2(At(along).X + 120 * Math.Cos(k * Math.PI / 4), At(along).Z + 120 * Math.Sin(k * Math.PI / 4))));
            if (!grid.IsMovementWalkable(At(0)) || !grid.IsMovementWalkable(At(apart)) || !Room(0) || !Room(apart)) continue;
            if (Enumerable.Range(0, (int)(apart / 10)).Count(k => !grid.IsMovementWalkable(At(k * 10.0))) < 10) continue;
            match.Hero.Position = At(0);
            var route = match.Runtime.Movement.SetMoveOrder(match.Hero.NetId, At(apart));
            if (route.Count < 3 || Apart(route[^1], At(apart)) > 5.0) continue;
            if (route.Zip(route.Skip(1), (a, b) => Apart(a, b)).Sum() is > 1000.0) continue;
            return (At(0), At(apart));
        }
        throw new InvalidOperationException("no such wall on the map");
    }

    /// <summary>
    /// Its run as Riot's 1.0.0.150/151 servers replicated it: the record's 460, +10% at the first quarter-second update, then 9% more at each one, up to +73%
    /// (451, 483, 503.7, 524.4 ... 627.9 under the soft caps).
    /// </summary>
    [Check("scripting.authored150-elise-volatile-spiderling-runs-faster-and-faster")]
    public static void VolatileSpiderlingSpeed()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(12800, 12800);
        TestAssert.True(match.Cast(1, at: new Position2(7600, 7600)), "Volatile Spiderling casts");
        var speeds = new List<double>();
        for (var step = 0; step < 100; step++)
        {
            match.Advance(BbM3.Step);
            if (match.Runtime.World.Entities.Values.FirstOrDefault(entity => entity.Alive && Buff(entity, "EliseHumanWBoom") is not null) is { } spider &&
                (speeds.Count == 0 || Math.Abs(speeds[^1] - spider.Speed) > 0.05)) speeds.Add(spider.Speed);
        }
        var riot = new[] { 451.0, 483.0, 503.7, 524.4, 545.1, 565.8, 586.5, 607.2, 627.9 };
        TestAssert.True(speeds.Count == riot.Length && speeds.Zip(riot).All(pair => Math.Abs(pair.First - pair.Second) < 0.1), $"Riot's steps ({string.Join(" ", speeds.Select(speed => $"{speed:0.0}"))})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-elise-spider-form-summons-and-returns-the-spiderlings")]
    public static void SpiderForm()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7500, 7000);
        TestAssert.True(match.Cast(0, match.Foe), "Neurotoxin casts");
        match.Advance(1.0);
        match.Foe.Position = new Position2(9500, 9500);
        TestAssert.Equal(1, Ready(match.Hero), "one spiderling is ready");
        var armor = match.Hero.Armor;
        TestAssert.True(match.Cast(3), "Spider Form casts");
        match.Advance(0.5);
        TestAssert.True(match.Hero.ScriptCharacterData is { SkinName: "EliseSpider", OverrideSpells: true }, "Elise is the spider");
        TestAssert.Equal("EliseSpiderQCast", match.Module.SpellName(match.Hero, 0), "the spider's Q");
        TestAssert.Equal("EliseRSpider", match.Module.SpellName(match.Hero, 3), "the spider's R");
        TestAssert.Equal(1, Spiderlings(match).Count, "one spiderling is summoned");
        // Riot's 1.0.0.150 server kept EliseSpiderlingsReady on Elise in Spider Form and added a hidden EliseSpiderling stack per spiderling
        // whose caster is that spiderling (replays of 150/replays).
        TestAssert.Equal(1, Ready(match.Hero), "the brood count stays on Elise in Spider Form");
        TestAssert.Equal(1, Stacks(match.Hero, "EliseSpiderling"), "one EliseSpiderling stack on Elise");
        TestAssert.True(Buff(match.Hero, "EliseSpiderling") is { HiddenOnClientByte: 1 } stack && stack.CasterNetId == Spiderlings(match)[0].NetId, "hidden, its caster the spiderling");
        TestAssert.True(Buff(Spiderlings(match)[0], "EliseSpiderlingFade") is null, "the 0.25 s fade-in buff is over");
        TestAssert.Near(armor + 20, match.Hero.Armor, 0.5, "+20 armor at R rank 3");
        TestAssert.True(match.Hero.SpellCooldowns[3] > 3.0, $"R waits its 4 s ({match.Hero.SpellCooldowns[3]:0.00})");
        TestAssert.True(match.Hero.SpellCooldowns[0] < 0.01, $"the spider's Q keeps its own cooldown, not Neurotoxin's ({match.Hero.SpellCooldowns[0]:0.00})");
        match.Advance(4.0);
        match.Refill();
        TestAssert.True(match.Cast(3), "Human Form casts");
        match.Advance(1.0 / 30.0);
        TestAssert.True(Buff(Spiderlings(match)[0], "EliseSpiderlingFadeOut") is not null || Buff(Spiderlings(match)[0], "EliseSpiderlingFadeOut2") is not null,
            "the spiderling starts to go in Human Form's frame");
        match.Advance(0.5);
        TestAssert.Equal(1, Spiderlings(match).Count, "the spiderling is fading, not gone yet");
        TestAssert.True(Buff(Spiderlings(match)[0], "EliseSpiderlingFadeOut2") is not null, "under EliseSpiderlingFadeOut2");
        match.Advance(1.0);
        TestAssert.True(match.Hero.ScriptCharacterData is null, "Elise is human again");
        TestAssert.Equal("EliseHumanQ", match.Module.SpellName(match.Hero, 0), "the human Q");
        TestAssert.Equal(0, Spiderlings(match).Count, "the spiderling is gone");
        TestAssert.Equal(1, Ready(match.Hero), "the brood count is unchanged");
        TestAssert.Equal(0, Stacks(match.Hero, "EliseSpiderling"), "EliseSpiderling left Elise with the spiderling");
        TestAssert.Near(armor, match.Hero.Armor, 0.5, "the armor bonus is gone");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-elise-spiderlings-fight-beside-her")]
    public static void SpiderlingsFight()
    {
        using var match = Arena();
        TestAssert.True(match.Cast(0, match.Foe), "Neurotoxin casts");
        match.Advance(1.0);
        match.Refill();
        TestAssert.True(match.Cast(2, at: match.Foe.Position), "Cocoon casts");
        match.Advance(1.0);
        TestAssert.Equal(2, Ready(match.Hero), "two spiderlings are ready");
        match.Refill();
        TestAssert.True(match.Cast(3), "Spider Form casts");
        match.Advance(0.5);
        var brood = Spiderlings(match);
        TestAssert.Equal(2, brood.Count, "two spiderlings");
        // 30 attack damage at R rank 3 (EliseR Effect1), no ability power.
        TestAssert.Near(30, brood[0].AttackDamage, 0.5, $"a spiderling's attack damage ({brood[0].AttackDamage:0.0})");
        match.Hero.HeroAutoAcquire = true;
        match.Advance(4.0);
        var bites = match.Log.Hits.Where(line => line.Contains("->Foe ", StringComparison.Ordinal) && !line.Contains("Elise->", StringComparison.Ordinal)).ToList();
        TestAssert.True(bites.Count > 0, $"the spiderlings attack the foe ({string.Join(" | ", match.Log.Hits.TakeLast(8))})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-elise-a-killed-spiderling-leaves-the-brood")]
    public static void SpiderlingKilled()
    {
        using var match = Arena();
        TestAssert.True(match.Cast(0, match.Foe), "Neurotoxin casts");
        match.Advance(1.0);
        match.Refill();
        TestAssert.True(match.Cast(2, at: match.Foe.Position), "Cocoon casts");
        match.Advance(1.0);
        match.Foe.Position = new Position2(9500, 9500);
        match.Refill();
        TestAssert.True(match.Cast(3), "Spider Form casts");
        match.Advance(0.5);
        var brood = Spiderlings(match);
        TestAssert.Equal(2, brood.Count, "two spiderlings");
        TestAssert.Equal(2, Stacks(match.Hero, "EliseSpiderling"), "two EliseSpiderling stacks on Elise");
        match.Runtime.Combat.ApplyHit(match.Foe.NetId, brood[0].NetId, 10000, DamageType.True);
        match.Advance(0.5);
        // Riot's 1.0.0.150 traffic: a spiderling's death takes one off both counts on Elise (replay 1501_ac137bec, 195.6 s).
        TestAssert.Equal(1, Spiderlings(match).Count, "one spiderling left");
        TestAssert.Equal(1, Ready(match.Hero), "the brood count went down");
        TestAssert.Equal(1, Stacks(match.Hero, "EliseSpiderling"), "and so did EliseSpiderling");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-elise-spiderlings-follow-bite-and-rappel")]
    public static void SpiderlingsFollow()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7300, 7000);
        TestAssert.True(match.Cast(0, match.Foe), "Neurotoxin casts");
        match.Advance(1.0);
        match.Refill();
        match.Hero.Position = new Position2(6400, 7000);
        TestAssert.True(match.Cast(3), "Spider Form casts");
        match.Advance(0.5);
        match.Refill();
        var pet = Spiderlings(match).Single();
        match.Hero.Position = new Position2(6900, 7000);
        pet.Position = new Position2(6500, 7000);
        TestAssert.True(match.Cast(0, match.Foe), "Venomous Bite casts");
        match.Advance(1.0);
        TestAssert.True(Dist(pet.Position, match.Foe.Position) < 250, $"the spiderling leapt with her ({Dist(pet.Position, match.Foe.Position):0})");
        match.Refill();
        match.Hero.Position = new Position2(5500, 7000);
        TestAssert.True(match.Cast(2, at: new Position2(5400, 7000)), "Rappel casts on the ground");
        match.Advance(0.3);
        TestAssert.False(match.Runtime.Combat.IsTargetable(pet, match.Foe), "the spiderling climbed too");
        match.Advance(3.0);
        TestAssert.True(match.Runtime.Combat.IsTargetable(pet, match.Foe), "the spiderling is down again");
        TestAssert.True(Dist(pet.Position, match.Hero.Position) < 200, $"it came down beside her ({Dist(pet.Position, match.Hero.Position):0})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-elise-venomous-bite-takes-missing-health")]
    public static void VenomousBite()
    {
        using var match = Arena();
        TestAssert.True(match.Cast(3), "Spider Form casts");
        match.Advance(0.5);
        match.Refill();
        match.Foe.Health = match.Foe.MaxHealth - 400;
        var missing = match.Foe.MaxHealth - match.Foe.Health;
        TestAssert.True(match.Cast(0, match.Foe), "Venomous Bite casts");
        match.Advance(1.0);
        var bite = HitsOn(match, "Foe").Where(hit => Math.Abs(hit.Raw - (230 + 0.08 * missing)) < 1.0).ToList();
        TestAssert.True(bite.Count == 1, $"230 + 8% of missing health at rank 5 ({string.Join(" | ", match.Log.Hits)})");
        TestAssert.True(Dist(match.Hero.Position, match.Foe.Position) < 250, $"Elise lunged to the foe ({Dist(match.Hero.Position, match.Foe.Position):0})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    /// <summary>
    /// Riot's 1.0.0.150 servers sealed both summoner spells while EliseSpiderE was on her (25 Rappels of 25, replays 14aa14e8 and 97b41d48) and gave
    /// them back as it ended, before the 0.5 s of EliseSpiderEDescentTrigger.
    /// </summary>
    [Check("scripting.authored150-elise-rappel-seals-the-summoner-spells")]
    public static void RappelSealsSummoners()
    {
        foreach (var onFoe in new[] { false, true })
        {
            using var match = Arena();
            var hero = match.Hero;
            hero.SummonerSpells[0] = "SummonerHeal";
            hero.SummonerSpells[1] = "SummonerHaste";
            hero.Health = hero.MaxHealth * 0.5;
            bool Summoner(int slot)
            {
                var here = new Position3(hero.Position.X, 0, hero.Position.Z);
                return match.Runtime.Spells.HandleCastRequest(hero, new SpellCastRequest(slot, true, here, here, hero.NetId), match.Now);
            }
            TestAssert.True(match.Cast(3), "Spider Form casts");
            match.Advance(0.5);
            match.Refill();
            TestAssert.False(hero.SpellSeals.IsSealed(true, 0) || hero.SpellSeals.IsSealed(true, 1), "both are open on the ground");
            TestAssert.True(onFoe ? match.Cast(2, match.Foe) : match.Cast(2, at: new Position2(6800, 7000)), "Rappel casts");
            match.Advance(0.3);
            TestAssert.True(Buff(hero, "EliseSpiderE") is not null, "Elise is in the air");
            TestAssert.True(hero.SpellSeals.IsSealed(true, 0) && hero.SpellSeals.IsSealed(true, 1), "both are sealed in the air");
            TestAssert.False(Summoner(0) || Summoner(1), "neither casts in the air");
            for (var waited = 0.0; waited < 4.0 && Buff(hero, "EliseSpiderE") is not null; waited += 0.05) match.Advance(0.05);
            TestAssert.True(Buff(hero, "EliseSpiderE") is null, "Rappel ended");
            TestAssert.Equal(onFoe, Buff(hero, "EliseSpiderEDescentTrigger") is not null, "only the descent on a foe has its 0.5 s left");
            TestAssert.False(hero.SpellSeals.IsSealed(true, 0) || hero.SpellSeals.IsSealed(true, 1), "both are given back as the buff ends");
            TestAssert.True(Summoner(0) && Summoner(1), "and both cast");
            TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
        }
    }

    [Check("scripting.authored150-elise-rappel-lifts-and-lands")]
    public static void Rappel()
    {
        using var match = Arena();
        TestAssert.True(match.Cast(3), "Spider Form casts");
        match.Advance(0.5);
        match.Refill();
        TestAssert.True(match.Cast(2, at: new Position2(6800, 7000)), "Rappel casts on the ground");
        match.Advance(0.3);
        TestAssert.True(Buff(match.Hero, "EliseSpiderE") is not null, "Elise is in the air");
        TestAssert.False(match.Runtime.Combat.IsTargetable(match.Hero, match.Foe), "she is untargetable");
        TestAssert.Equal("EliseSpiderEDescent", match.Module.SpellName(match.Hero, 2), "the descent is offered");
        TestAssert.True(match.Cast(2, match.Foe), "the descent casts on the foe");
        match.Advance(1.0 + HolderPass150.Lag); // 1.0.0.150: the landing ends on her pass
        TestAssert.True(Buff(match.Hero, "EliseSpiderE") is null, "she is down");
        TestAssert.True(match.Runtime.Combat.IsTargetable(match.Hero, match.Foe), "she is targetable again");
        TestAssert.True(Dist(match.Hero.Position, match.Foe.Position) < 100, $"she came down on the foe ({Dist(match.Hero.Position, match.Foe.Position):0})");
        TestAssert.Equal("EliseSpiderEInitial", match.Module.SpellName(match.Hero, 2), "Rappel is back");
        TestAssert.True(match.Hero.SpellCooldowns[2] > 15, $"its cooldown starts ({match.Hero.SpellCooldowns[2]:0.00})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-elise-rappel-on-an-enemy-climbs-then-comes-down-on-it")]
    public static void RappelOnEnemy()
    {
        using var match = Arena();
        TestAssert.True(match.Cast(3), "Spider Form casts");
        match.Advance(0.5);
        match.Refill();
        TestAssert.True(match.Cast(2, match.Foe), "Rappel casts on the foe");
        match.Advance(0.3);
        TestAssert.True(Buff(match.Hero, "EliseSpiderE") is not null, "Elise climbs first");
        TestAssert.True(match.Log.Animations.Any(line => line.Contains("play Elise Ult_C", StringComparison.Ordinal)),
            "the climb clip plays: " + string.Join(" | ", match.Log.Animations));
        TestAssert.True(Dist(match.Hero.Position, match.Foe.Position) > 300, "she has not moved yet");
        TestAssert.True(match.Log.Animations.Any(line => line.Contains("play Elise Ult_D", StringComparison.Ordinal)),
            "the hold clip plays with the climb (Riot 1.0.0.150 traffic)");
        TestAssert.True(Buff(match.Foe, "EliseSpiderEIndicator") is not null, "the first quarter-second tick marks the foe");
        var up = 0.3;
        while (Buff(match.Hero, "EliseSpiderE") is not null && up < 1.5)
        {
            match.Advance(1.0 / 30.0);
            up += 1.0 / 30.0;
        }
        TestAssert.True(up >= 0.65 && up <= 1.05 + HolderPass150.Lag, $"the third tick brings her down, 0.80 to 1.04 s after the cast at Riot: {up:0.000} s");
        TestAssert.True(Dist(match.Hero.Position, match.Foe.Position) < 100, $"she is on the foe ({Dist(match.Hero.Position, match.Foe.Position):0})");
        TestAssert.True(match.Log.Animations.Any(line => line.Contains("play Elise Ult_E", StringComparison.Ordinal)), "the landing clip plays");
        TestAssert.False(match.Runtime.Combat.IsTargetable(match.Hero, match.Foe), "she is out of reach while she comes down");
        match.Advance(0.6 + HolderPass150.Lag); // 1.0.0.150: the landing ends on her pass
        TestAssert.True(match.Runtime.Combat.IsTargetable(match.Hero, match.Foe), "she is targetable once down");
        TestAssert.True(match.Log.Animations.Any(line => line.Contains("stop Elise", StringComparison.Ordinal)), "the landing clip is released");
        TestAssert.Equal("EliseSpiderEInitial", match.Module.SpellName(match.Hero, 2), "Rappel is back");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-elise-rappel-left-alone-lands-where-she-rose")]
    public static void RappelExpires()
    {
        using var match = Arena();
        TestAssert.True(match.Cast(3), "Spider Form casts");
        match.Advance(0.5);
        match.Refill();
        var from = match.Hero.Position;
        TestAssert.True(match.Cast(2, at: new Position2(6800, 7000)), "Rappel casts on the ground");
        match.Advance(2.3);
        TestAssert.True(Buff(match.Hero, "EliseSpiderE") is not null, "she is still up 2.3 s later");
        // 1.0.0.150: the buff ends on her pass at or past its duration (0 to 0.26 s later).
        match.Advance(0.4 + HolderPass150.Lag);
        TestAssert.True(Buff(match.Hero, "EliseSpiderE") is null, "she is down after 2.5 s, on her pass");
        TestAssert.True(Dist(match.Hero.Position, from) < 5, "where she rose");
        TestAssert.True(match.Runtime.Combat.IsTargetable(match.Hero, match.Foe), "targetable again");
        TestAssert.True(match.Log.Animations.Any(line => line.Contains("play Elise Ult_E", StringComparison.Ordinal)), "the landing clip plays");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-elise-rappel-holds-her-other-spells")]
    public static void RappelHoldsHerOtherSpells()
    {
        // Riot 150/151 replays: during 50 Rappels Elise cast nothing but the descent. Ours took Human Form in the air, and Rappel's end then put
        // the spider E back in her human book (report of 20/12 on 0.1.20: "kit humain en araignée", "le E change quand même").
        using var match = Arena();
        TestAssert.True(match.Cast(3), "Spider Form casts");
        match.Advance(0.5);
        match.Refill();
        TestAssert.True(match.Cast(2, at: new Position2(6800, 7000)), "Rappel casts on the ground");
        match.Advance(0.3);
        match.Hero.SpellCooldowns[0] = match.Hero.SpellCooldowns[1] = match.Hero.SpellCooldowns[3] = 0;
        TestAssert.False(match.Cast(3), "no Human Form in the air");
        TestAssert.False(match.Cast(0, match.Foe), "no Venomous Bite in the air");
        TestAssert.False(match.Cast(1), "no Skittering Frenzy in the air");
        TestAssert.True(match.Cast(2, match.Foe), "the descent still casts");
        match.Advance(1.0 + HolderPass150.Lag);
        TestAssert.True(Buff(match.Hero, "EliseSpiderE") is null, "she is down");
        TestAssert.Equal("EliseSpiderEInitial", match.Module.SpellName(match.Hero, 2), "Rappel is back");
        match.Hero.SpellCooldowns[3] = 0;
        TestAssert.True(match.Cast(3), "Human Form casts once she is down");
        match.Advance(0.5);
        TestAssert.True(match.Hero.ScriptCharacterData is null, "she is human");
        TestAssert.Equal("EliseHumanE", match.Module.SpellName(match.Hero, 2), "with her human E");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-elise-spiderlings-have-the-150-health")]
    public static void SpiderlingHealth()
    {
        // 1.0.0.150: a spiderling has 125 to 550 health, 100 (its record's BaseHP) + 25 per level of Elise's (V3.10 notes: "Spiderling health
        // reduced to 90 - 260 from 125 - 550"); Riot's 150 spiderlings took up to 444 damage. The server gave them a flat 100, so a turret's
        // shot killed one at once ("spiderlings ne tank pas").
        using var match = Arena();
        match.Hero.Level = 10;
        TestAssert.True(match.Cast(0, match.Foe), "Neurotoxin casts");
        match.Advance(1.0);
        match.Foe.Position = new Position2(9500, 9500);
        match.Refill();
        TestAssert.True(match.Cast(3), "Spider Form casts");
        match.Advance(0.5);
        var spiderling = Spiderlings(match).Single();
        TestAssert.Near(350, spiderling.MaxHealth, 0.5, $"100 + 25 x 10 ({spiderling.MaxHealth:0})");
        TestAssert.Near(350, spiderling.Health, 0.5, $"summoned at full health ({spiderling.Health:0})");
        TestAssert.Near(30, spiderling.Armor, 0.5, "armor 30 (the record's, flat in 150)");
        match.Hero.Level = 18;
        match.Advance(0.5);
        TestAssert.Near(550, spiderling.MaxHealth, 0.5, $"Elise's level 18 ({spiderling.MaxHealth:0})");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-elise-spider-form-is-learnt-at-level-one")]
    public static void SpiderFormIsLearntAtLevelOne()
    {
        // 1.0.0.150: Elise's R is learnt at levels 1, 6, 11 and 16 (Data*SpellsUpLevels4, a byte vector 10 60 110 160) and has four ranks
        // (Data*MaxLevels 5 5 5 4). The server read only string rows: R needed level 6 and stopped at rank 3 ("think elise R is broken").
        using var match = new Match("Elise", foeChampion: "Ezreal");
        var hero = match.Hero;
        hero.Level = 1;
        for (var slot = 0; slot < 4; slot++) hero.SpellRanks[slot] = 0;
        hero.SkillPoints = 1;
        TestAssert.True(match.Runtime.Spells.RankUp(hero, 3), "R is learnt at level 1");
        TestAssert.Equal(1, hero.SpellRanks[3], "R rank 1");
        match.Refill();
        TestAssert.True(match.Cast(3), "Spider Form casts at level 1");
        match.Advance(0.2);
        TestAssert.True(Buff(hero, "EliseR") is not null, "she is in spider form");
        TestAssert.Equal("EliseRSpider", match.Module.SpellName(hero, 3), "the spider's R");
        hero.SkillPoints = 1;
        TestAssert.False(match.Runtime.Spells.RankUp(hero, 3), "rank 2 waits for level 6");
        foreach (var (level, rank) in new[] { (6, 2), (11, 3), (16, 4) })
        {
            hero.Level = level; hero.SkillPoints = 1;
            TestAssert.True(match.Runtime.Spells.RankUp(hero, 3), $"rank {rank} at level {level}");
            TestAssert.Equal(rank, hero.SpellRanks[3], $"R rank {rank}");
        }
        hero.Level = 18; hero.SkillPoints = 1;
        TestAssert.False(match.Runtime.Spells.RankUp(hero, 3), "no fifth rank");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-elise-starts-with-spider-form-at-rank-one")]
    public static void StartsWithSpiderForm()
    {
        // The 150 replays: Elise gets LevelUpSpell slot 3 at game time 0, with no skill point spent.
        using var match = new Match("Elise", foeChampion: "Ezreal");
        var hero = match.Hero;
        var points = hero.SkillPoints;
        for (var slot = 0; slot < 4; slot++) hero.SpellRanks[slot] = 0;
        match.Module.Router!.ActivateHero(hero);
        TestAssert.Equal(1, hero.SpellRanks[3], "R starts at rank 1");
        TestAssert.Equal(0, hero.SpellRanks[0] + hero.SpellRanks[1] + hero.SpellRanks[2], "Q, W and E start unlearnt");
        TestAssert.Equal(points, hero.SkillPoints, "no skill point spent");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    private static double Dist(Position2 a, Position2 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
}
