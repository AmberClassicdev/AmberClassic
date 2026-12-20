using Amberline.Core;

namespace Amberline.Tests;

/// <summary>
/// DIAGNOSTICS: the champions G to L casting their kit, to compare what our server sends with Riot's 1.0.0.150 traffic
/// (150/tools/replay/spellcompare.py --ours %TEMP%/trace150.wire). TRACE150_SKIN picks the skin, TRACE150_SEAT=1 records the enemy's view, 2 the ally's; output as in Trace150.cs.
/// </summary>
public static partial class ChampionLiveRegressionChecks
{
    /// <summary>
    /// Plays <paramref name="steps"/>, one per word: a slot letter (Q W E R) followed by the aim, a = Annie (unit and point),
    /// s = the champion himself, p = Annie's point without a target, b = a point behind the champion, l = the ally (Ashe, 400 to the side); or A for an attack on Annie.
    /// A digit after the word is the time to run in tenths of a second (default 15). Before each word the champion gets his mana
    /// back and the slot's cooldown is cleared, and Annie, healed, stands <paramref name="gap"/> in front of him.
    /// </summary>
    private static void Kit150(string champion, double gap, string steps)
    {
        using var match = new Match(champion, Team.Order, enemyChampion: "Annie", ally: true, allyChampion: "Ashe");
        var hero = match.Hero(0); var annie = match.Hero(1); var ally = match.Hero(2);
        hero.SkinId = TraceSkin150;
        for (var slot = 0; slot < 4; slot++) hero.SpellRanks[slot] = Math.Max(1, hero.SpellRanks[slot]);
        annie.Position = new Position2(hero.Position.X + gap, hero.Position.Z);
        ally.Position = new Position2(hero.Position.X, hero.Position.Z + 400.0);
        match.Runtime.Tick(0.2); match.Clear();
        annie.MaxHealth = annie.Health = 20000;
        // Who is who and from which side the trace is seen, for spellcompare.py (a trace starts after CreateHero).
        File.AppendAllText(Path.Combine(Path.GetTempPath(), "trace150.wire"), FormattableString.Invariant(
            $"#viewer {(TraceSeat150 == 1 ? "chaos" : "order")}\n#hero {hero.NetId} {champion} order {hero.SkinId}\n#hero {annie.NetId} Annie chaos 0\n#hero {ally.NetId} Ashe order 0\n"));
        foreach (var word in steps.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var seconds = word.Length > 2 && int.TryParse(word[2..], out var tenths) ? tenths / 10.0 : 1.5;
            annie.Health = annie.MaxHealth;
            if (word[0] == 'A') { Attack150(match, 0, annie); Run150(match, word.Length > 1 && int.TryParse(word[1..], out var t) ? t / 10.0 : 1.5, champion + " attack"); continue; }
            var slot = "QWER".IndexOf(word[0]);
            if (slot < 0) throw new ArgumentException("unknown step " + word);
            hero.Mana = hero.MaxMana; hero.SpellCooldowns[slot] = 0;
            var aim = word[1];
            var behind = new Position2(hero.Position.X - 300.0, hero.Position.Z);
            var (point, target) = aim switch
            {
                'a' => (annie.Position, annie),
                's' => (hero.Position, hero),
                'p' => (annie.Position, (Entity?)null),
                'b' => (behind, null),
                'l' => (ally.Position, ally),
                _ => throw new ArgumentException("unknown aim " + word),
            };
            Cast150(match, hero, slot, point, target);
            Run150(match, seconds, $"{champion} {word[0]} ({word})");
            annie.Position = new Position2(hero.Position.X + gap, hero.Position.Z);
            ally.Position = new Position2(hero.Position.X, hero.Position.Z + 400.0);
        }
    }

    [Check("trace150.galio")] public static void TraceGalio() => Kit150("Galio", 500.0, "Qp Ws Wl Ep Rs30 A");
    [Check("trace150.gangplank")] public static void TraceGangplank() => Kit150("Gangplank", 450.0, "Qa Ws Es A Rp40");
    [Check("trace150.garen")] public static void TraceGaren() => Kit150("Garen", 150.0, "Qs A Ws Es35 Ra");
    [Check("trace150.gragas")] public static void TraceGragas() => Kit150("Gragas", 450.0, "Qp10 Qp Ws30 A Ep Rp");
    [Check("trace150.graves")] public static void TraceGraves() => Kit150("Graves", 450.0, "Qp Wp30 Eb A Rp");
    [Check("trace150.heimerdinger")] public static void TraceHeimerdinger() => Kit150("Heimerdinger", 450.0, "Qb30 Ws Ep Rs Qb A");
    [Check("trace150.irelia")] public static void TraceIrelia() => Kit150("Irelia", 450.0, "Qa Ws A Ea Rp8 Rp8 Rp8 Rp A");
    // Irelia's E on an Annie at a lower health share than hers (the slow, irelia_equilibriumStrike_tar_02), then her Q on an Annie it kills
    // (the cooldown reset's irelia_gotasu_ability_indicator and irelia_gotasu_mana_refresh): the casts trace150.irelia never shows.
    [Check("trace150.irelia-slow-and-kill")]
    public static void TraceIreliaSlowAndKill()
    {
        using var match = new Match("Irelia", Team.Order, enemyChampion: "Annie", ally: true, allyChampion: "Ashe");
        var hero = match.Hero(0); var annie = match.Hero(1); var ally = match.Hero(2);
        for (var slot = 0; slot < 4; slot++) hero.SpellRanks[slot] = Math.Max(1, hero.SpellRanks[slot]);
        annie.Position = new Position2(hero.Position.X + 300.0, hero.Position.Z);
        ally.Position = new Position2(hero.Position.X, hero.Position.Z + 400.0);
        match.Runtime.Tick(0.2); match.Clear();
        File.AppendAllText(Path.Combine(Path.GetTempPath(), "trace150.wire"), FormattableString.Invariant(
            $"#viewer {(TraceSeat150 == 1 ? "chaos" : "order")}\n#hero {hero.NetId} Irelia order {hero.SkinId}\n#hero {annie.NetId} Annie chaos 0\n#hero {ally.NetId} Ashe order 0\n"));
        annie.MaxHealth = 20000; annie.Health = 5000;
        Cast150(match, hero, 2, annie.Position, annie);
        Run150(match, 2.5, "Irelia E (slow)");
        annie.Health = 10;
        hero.Mana = 100;
        Cast150(match, hero, 0, annie.Position, annie);
        Run150(match, 1.5, "Irelia Q (kill)");
    }

    [Check("trace150.janna")] public static void TraceJanna() => Kit150("Janna", 500.0, "Qp10 Qp Wa Es El A Rs30");
    [Check("trace150.jarvaniv")] public static void TraceJarvanIV() => Kit150("JarvanIV", 500.0, "Qp Ws Ep Qp A Ra30 Rs");
    [Check("trace150.jax")] public static void TraceJax() => Kit150("Jax", 150.0, "Qa Ws A Es10 Es A Rs A A");
    [Check("trace150.karma")] public static void TraceKarma() => Kit150("Karma", 450.0, "Qp Wa30 Es El Rs10 Qp Rs10 El A");
    [Check("trace150.karthus")] public static void TraceKarthus() => Kit150("Karthus", 450.0, "Qp Wp Es20 Es A Rs40");
    [Check("trace150.kassadin")] public static void TraceKassadin() => Kit150("Kassadin", 400.0, "Qa Ws A Ep Rp Rp");
    [Check("trace150.kayle")] public static void TraceKayle() => Kit150("Kayle", 450.0, "Qa Ws Wl Es A A Rs30 Rl30");
    [Check("trace150.kennen")] public static void TraceKennen() => Kit150("Kennen", 400.0, "Qp A A Ws Es10 Es Rs30");
    [Check("trace150.leblanc")] public static void TraceLeblanc() => Kit150("Leblanc", 450.0, "Qa Wp10 Wp Ep Rp A");
    [Check("trace150.leesin")] public static void TraceLeeSin() => Kit150("LeeSin", 450.0, "Qp10 Qs Ws10 Ws Wl10 Ws Es10 Es A Ra");
    [Check("trace150.leona")] public static void TraceLeona() => Kit150("Leona", 150.0, "Qs A Ws30 Ep Rp20 A");
    [Check("trace150.lux")] public static void TraceLux() => Kit150("Lux", 500.0, "Qp Wp Ep10 Es A Rp");
}
