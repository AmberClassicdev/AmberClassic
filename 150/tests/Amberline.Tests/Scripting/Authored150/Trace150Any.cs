using Amberline.Core;
using Amberline.Simulation;

namespace Amberline.Tests;

/// <summary>DIAGNOSTICS: a plain run of any champion for the comparison with Riot's replays (150/tools/replay/spellcompare.py).</summary>
public static partial class ChampionLiveRegressionChecks
{
    // TRACE150_CHAMPION=<name> (character folder name, e.g. MonkeyKing), TRACE150_GAP=<distance to Annie, default 350>,
    // TRACE150_WAIT=<seconds after each of the two casts of a slot, default 3> (Lee Sin's second casts need less),
    // TRACE150_SLOTS=<slots, e.g. 02> (default 0123), TRACE150_PRE=<slot cast once first>, TRACE150_SKIN=<n>, TRACE150_RANK=<rank of the slots, default 1; 5 = level 18, the ultimate at 3>, TRACE150_MANA=<mana or Ferocity before each cast> (default: full). An allied LeeSin stands behind the champion.
    // Attacks, then each slot cast twice (cooldown and mana refilled) on the first target it accepts among Annie, the ally and itself,
    // then each slot cast on the champion itself, then attacks again.
    private static double Wait150 => double.TryParse(Environment.GetEnvironmentVariable("TRACE150_WAIT"), System.Globalization.NumberStyles.Float,
        System.Globalization.CultureInfo.InvariantCulture, out var w) ? w : 3.0;

    [Check("trace150.any")]
    public static void TraceAny()
    {
        var champion = Environment.GetEnvironmentVariable("TRACE150_CHAMPION");
        if (string.IsNullOrEmpty(champion)) { Console.WriteLine("TRACE150_CHAMPION is not set"); return; }
        var gap = double.TryParse(Environment.GetEnvironmentVariable("TRACE150_GAP"), System.Globalization.CultureInfo.InvariantCulture, out var g) ? g : 350.0;
        using var match = new Match(champion, Team.Order, ally: true, enemyChampion: "Annie");
        var hero = match.Hero(0); var annie = match.Hero(1); var ally = match.Hero(2);
        hero.SkinId = TraceSkin150;
        // Ranks are spent through the spellbook, as a player does, so CharOnLevelUpSpell runs (Vayne's Silver Bolts buff is added there);
        // the test match hands out rank 1 directly.
        var rank = int.TryParse(Environment.GetEnvironmentVariable("TRACE150_RANK"), out var r) ? r : 1;
        hero.Level = Math.Max(hero.Level, rank > 1 ? 18 : 6);
        for (var slot = 0; slot < 4; slot++)
        {
            hero.SpellRanks[slot] = 0;
            for (var step = 0; step < rank; step++)
            {
                hero.SkillPoints = Math.Max(hero.SkillPoints, 1);
                match.Runtime.Spells.RankUp(hero, slot);
            }
        }
        for (var slot = 0; slot < 4; slot++) hero.SpellRanks[slot] = Math.Max(1, hero.SpellRanks[slot]);
        // TRACE150_AT=<x,z>: the champion stands there, and comes back before each cast (near the start point a push ends at the walls).
        // TRACE150_ROUNDS=<casts of each slot, default 2>.
        var fixedPlace = Environment.GetEnvironmentVariable("TRACE150_AT")?.Split(',').Length == 2;
        if (fixedPlace)
        {
            var at = Environment.GetEnvironmentVariable("TRACE150_AT")!.Split(',');
            hero.Position = new Position2(double.Parse(at[0], System.Globalization.CultureInfo.InvariantCulture), double.Parse(at[1], System.Globalization.CultureInfo.InvariantCulture));
        }
        var rounds = int.TryParse(Environment.GetEnvironmentVariable("TRACE150_ROUNDS"), out var n) ? n : 2;
        match.Runtime.Tick(0.2); match.Clear();
        // Who is who for spellcompare.py (a trace starts after CreateHero).
        // The ranks are set, not learned: run the character script's level-up hook too (Miss Fortune's Impure Shots passive and other
        // CharOnLevelUpSpell buffs come from it).
        if (match.Runtime.Dependencies.ChampionDispatcher.FindModule(hero.ChampionName) is Amberline.Simulation.Spells.Bb.BbChampionModule module)
            for (var slot = 0; slot < 4; slot++) module.OnRankUp(match.Runtime.Spells, hero, slot, hero.SpellRanks[slot]);
        match.Runtime.Tick(0.1); match.Clear();
        File.AppendAllText(Path.Combine(Path.GetTempPath(), "trace150.wire"),
            $"#hero {hero.NetId} {champion} order {hero.SkinId}\n#hero {annie.NetId} Annie chaos\n#hero {ally.NetId} LeeSin order\n");
        var start = hero.Position;
        void Place()
        {
            if (fixedPlace) hero.Position = start;
            annie.Health = annie.MaxHealth; ally.Health = ally.MaxHealth;
            annie.Position = new Position2(hero.Position.X + gap, hero.Position.Z);
            ally.Position = new Position2(hero.Position.X - 200.0, hero.Position.Z + 100.0);
        }
        var mana = double.TryParse(Environment.GetEnvironmentVariable("TRACE150_MANA"), System.Globalization.CultureInfo.InvariantCulture, out var m) ? m : (double?)null;
        void Refill() { hero.Mana = mana ?? hero.MaxMana; for (var s = 0; s < 4; s++) hero.SpellCooldowns[s] = 0; }
        bool Allowed(int slot, Entity target)
        {
            var at = new Position3(target.Position.X, 0.0, target.Position.Z);
            return match.Runtime.Spells.CanCast(hero, slot, target.NetId, at, match.Runtime.Spells.CurrentTime, at).Allowed;
        }
        void Try(int slot, params Entity[] targets)
        {
            // A step first, so a moved Annie is seen again (a target out of sight is not targetable).
            match.Runtime.Tick(0.1); match.Runtime.Delivery.Flush(); Trace150(match);
            var target = targets.FirstOrDefault(t => Allowed(slot, t));
            if (target is null && targets[0] == annie)
            {
                // Out of range (a melee spell such as Fling): Annie steps next to the champion.
                annie.Position = new Position2(hero.Position.X + 100.0, hero.Position.Z);
                match.Runtime.Tick(0.1); match.Runtime.Delivery.Flush(); Trace150(match);
                if (Allowed(slot, annie)) target = annie;
                else
                {
                    // Annie can stand in a bush the champion has walked up to (Skarner's, Garen's or Akali's ultimate was never cast): both go back to the start.
                    hero.Position = start;
                    annie.Position = new Position2(start.X + gap, start.Z);
                    match.Runtime.Tick(0.1); match.Runtime.Delivery.Flush(); Trace150(match);
                    if (Allowed(slot, annie)) target = annie;
                }
            }
            if (target is null)
            {
                var at = new Position3(targets[0].Position.X, 0.0, targets[0].Position.Z);
                Dump150($"cast of slot {slot} refused: {match.Runtime.Spells.CanCast(hero, slot, targets[0].NetId, at, match.Runtime.Spells.CurrentTime, at)}", []);
                return;
            }
            Dump150($"cast of slot {slot} on {(target == annie ? "Annie" : target == ally ? "the ally" : "itself")}", []);
            Cast150(match, hero, slot, target.Position, target);
        }
        var slots = Environment.GetEnvironmentVariable("TRACE150_SLOTS") is { Length: > 0 } only ? only.Select(c => c - '0').ToArray() : new[] { 0, 1, 2, 3 };
        Place();
        // TRACE150_PRE=<slot>: that slot is cast once before everything else (Elise's R, so the run is in spider form).
        if (int.TryParse(Environment.GetEnvironmentVariable("TRACE150_PRE"), out var pre))
        {
            Refill(); Try(pre, annie, ally, hero); Run150(match, 3.0, $"{champion} slot {pre} first");
        }
        Attack150(match, 0, annie); Run150(match, 3.0, champion + " attacks");
        foreach (var slot in slots)
            for (var round = 1; round <= rounds; round++)
            {
                Place(); Refill();
                Try(slot, annie, ally, hero); Run150(match, Wait150, $"{champion} slot {slot} ({round})");
            }
        foreach (var slot in slots)
        {
            Place(); Refill();
            Try(slot, hero); Run150(match, 3.0, $"{champion} slot {slot} on itself");
        }
        Place(); Attack150(match, 0, annie); Run150(match, 3.0, champion + " attacks after the spells");
        // TRACE150_HURT=<fraction>: then the champion's health is set to that fraction of its maximum and Annie attacks it for six seconds
        // (Blitzcrank's Mana Barrier, which a hit below 20% sets off).
        if (double.TryParse(Environment.GetEnvironmentVariable("TRACE150_HURT"), System.Globalization.CultureInfo.InvariantCulture, out var hurt))
        {
            Place(); hero.Health = hero.MaxHealth * hurt; annie.Position = new Position2(hero.Position.X + 300.0, hero.Position.Z);
            Attack150(match, 1, hero); Run150(match, 6.0, champion + " hurt by Annie");
        }
    }
}
