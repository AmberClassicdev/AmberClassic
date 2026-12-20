using System.Buffers.Binary;
using System.Text;
using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Diagnostics;
using Amberline.Simulation;

namespace Amberline.Tests;

/// <summary>DIAGNOSTICS: what seat 0's client is sent while a written 150 champion casts (names resolved from the 150 files).</summary>
public static partial class ChampionLiveRegressionChecks
{
    private static Dictionary<uint, string>? _names150;
    private static uint Hash150(string s) { uint h = 0; foreach (var c in s.ToLowerInvariant()) { h = (h << 4) + c; var g = h & 0xF0000000; if (g != 0) { h ^= g >> 24; h ^= g; } } return h; }
    private static Dictionary<uint, string> Names150()
    {
        if (_names150 is not null) return _names150;
        var map = new Dictionary<uint, string>();
        var root = Environment.GetEnvironmentVariable("GAME_DATA_ROOT")!;
        foreach (var file in Directory.EnumerateFiles(Path.Combine(root, "DATA"), "*.*", SearchOption.AllDirectories))
        {
            var ext = Path.GetExtension(file).ToLowerInvariant();
            if (ext is not (".troybin" or ".inibin" or ".luaobj")) continue;
            var name = Path.GetFileNameWithoutExtension(file);
            map[Hash150(name)] = ext == ".troybin" ? name + ".troy" : name;
        }
        return _names150 = map;
    }

    /// <summary>Every packet seat 0 received since the last Clear, one line each; 32-bit words that are a known name are named.</summary>
    [ThreadStatic] private static Amberline.Network.Protocol.Patch150Units? _units150;
    [ThreadStatic] private static Match? _unitsOf150;
    private static Amberline.Network.Protocol.Patch150Units NewUnits150(Match match)
    {
        var units = new Amberline.Network.Protocol.Patch150Units();
        Amberline.Network.Sessions.MatchRuntimeNetwork.Configure150(units, match.Runtime);
        return units;
    }
    private static List<string> Trace150(Match match, int seat = 0, bool clear = true)
    {
        var names = Names150();
        var ids = new Dictionary<uint, string>();
        foreach (var e in match.Runtime.World.Entities.Values) ids[e.NetId] = string.IsNullOrEmpty(e.ChampionName) ? e.Kind.ToString() : e.ChampionName;
        var lines = new List<string>();
        if (!ReferenceEquals(_unitsOf150, match)) { _units150 = NewUnits150(match); _unitsOf150 = match; }
        foreach (var packet in match.Captures[seat].Packets)
        {
            var p = packet.Plaintext.ToArray();
            if (p.Length == 0) continue;
            // The bytes the 1.0.0.150 client would get, in the format of `match --wire150`, for 150/tools/protocol/wirecheck.py.
            var translated = Amberline.Network.Protocol.Patch150Wire.ToClient(packet.Channel, p, _units150);
            File.AppendAllText(Path.Combine(Path.GetTempPath(), "trace150.wire"), FormattableString.Invariant(
                $"{match.Runtime.Spells.CurrentTime:0.000} {seat} {packet.Channel} {p[0]:X2} {p.Length} {(translated is null ? "-" : Convert.ToHexString(translated))}\n"));
            var name = WirePacketDecoder.LogName(p[0], packet.Channel);
            if (name is "OnReplication" or "SyncSimTime" or "UpdateStats" or "UnitTargetableStatusChanged" or "ApplyDamage") continue;
            var found = new List<string>();
            for (var i = 1; i + 4 <= p.Length; i++)
            {
                var word = BinaryPrimitives.ReadUInt32LittleEndian(p.AsSpan(i));
                if (word > 0xFFFF && names.TryGetValue(word, out var n)) found.Add($"@{i}={n}");
            }
            // ASCII runs (animation names).
            var run = new StringBuilder();
            for (var i = 5; i <= p.Length; i++)
            {
                if (i < p.Length && p[i] >= 0x20 && p[i] < 0x7F) { run.Append((char)p[i]); continue; }
                if (run.Length >= 4) found.Add("'" + run + "'");
                run.Clear();
            }
            var who = p.Length >= 5 && ids.TryGetValue(BinaryPrimitives.ReadUInt32LittleEndian(p.AsSpan(1)), out var w) ? w : "-";
            lines.Add($"{match.Runtime.Spells.CurrentTime,7:0.00} 0x{p[0]:X2} {name,-28} [{who}] len {p.Length} {string.Join(" ", found)}");
        }
        if (clear) match.Clear();
        return lines;
    }

    private static void Dump150(string title, IEnumerable<string> lines)
    {
        var path = Environment.GetEnvironmentVariable("TRACE150") ?? Path.Combine(Path.GetTempPath(), "trace150.txt");
        File.AppendAllLines(path, new[] { "=== " + title }.Concat(lines));
    }

    private static void Run150(Match match, double seconds, string title)
    {
        var all = new List<string>();
        for (var t = 0.0; t < seconds; t += 1.0 / 30.0) { match.Runtime.Tick(1.0 / 30.0); match.Runtime.Delivery.Flush(); all.AddRange(Trace150(match, TraceSeat150)); }
        var failures = (match.Runtime.Dependencies.ChampionDispatcher.FindModule(match.Hero(0).ChampionName) as
            Amberline.Simulation.Spells.Bb.BbChampionModule)?.ScriptFailures ?? [];
        foreach (var f in failures.Skip(_seenFailures)) all.Add("  SCRIPT FAILURE " + f);
        _seenFailures = failures.Count;
        Dump150(title, all);
    }
    [ThreadStatic] private static int _seenFailures;
    // TRACE150_SEAT=<n>: record what the client of seat n receives instead of the champion's own (seat 0): 1 is the enemy (Annie), 2 the ally
    // of the traces that have one (Trace150GtoL.cs). Riot's spectator stream is seen from Order, as an ally's client and not the caster's.
    private static int TraceSeat150 => int.TryParse(Environment.GetEnvironmentVariable("TRACE150_SEAT"), out var seat) ? seat : 0;
    // TRACE150_SKIN=<n>: the traced champion wears that skin, to read which skin effects the scripts send.
    private static int TraceSkin150 => int.TryParse(Environment.GetEnvironmentVariable("TRACE150_SKIN"), out var skin) ? skin : 0;

    [Check("trace150.syndra")]
    public static void TraceSyndra()
    {
        using var match = new Match("Syndra", Team.Order, enemyChampion: "Annie");
        var syndra = match.Hero(0); var annie = match.Hero(1);
        syndra.SkinId = TraceSkin150;
        annie.Position = new Position2(syndra.Position.X + 500.0, syndra.Position.Z);
        match.Runtime.Tick(0.2); match.Clear();
        Cast150(match, syndra, 0, annie.Position); Run150(match, 1.5, "Syndra Q");
        Cast150(match, syndra, 1, annie.Position); Run150(match, 1.0, "Syndra W grab");
        Cast150(match, syndra, 1, new Position2(annie.Position.X + 100, annie.Position.Z)); Run150(match, 1.5, "Syndra W throw");
        Cast150(match, syndra, 2, annie.Position); Run150(match, 1.5, "Syndra E");
        syndra.SpellCooldowns[0] = 0; Cast150(match, syndra, 0, new Position2(syndra.Position.X + 300, syndra.Position.Z)); Run150(match, 1.0, "Syndra Q2");
        Cast150(match, syndra, 3, annie.Position, annie); Run150(match, 2.5, "Syndra R");
        Run150(match, 6.0, "Syndra spheres expire");
    }

    [Check("trace150.evelynn")]
    public static void TraceEvelynn()
    {
        using var match = new Match("Evelynn", Team.Order, enemyChampion: "Annie");
        var eve = match.Hero(0); var annie = match.Hero(1);
        eve.SkinId = TraceSkin150;
        annie.Position = new Position2(eve.Position.X + 300.0, eve.Position.Z);
        match.Runtime.Tick(0.2); match.Clear();
        Cast150(match, eve, 0, annie.Position); Run150(match, 1.5, "Evelynn Q");
        Cast150(match, eve, 1, eve.Position); Run150(match, 1.0, "Evelynn W");
        Cast150(match, eve, 2, annie.Position, annie); Run150(match, 1.5, "Evelynn E");
        Cast150(match, eve, 3, annie.Position); Run150(match, 1.5, "Evelynn R");
        annie.Position = new Position2(eve.Position.X + 120.0, eve.Position.Z);
        Attack150(match, 0, annie); Run150(match, 2.0, "Evelynn attacks");
        annie.Position = new Position2(eve.Position.X + 3000.0, eve.Position.Z);
        Run150(match, 7.0, "Evelynn stealth");
        annie.Position = new Position2(eve.Position.X + 900.0, eve.Position.Z); Run150(match, 1.0, "Evelynn enemy at 900");
        annie.Position = new Position2(eve.Position.X + 500.0, eve.Position.Z); Run150(match, 1.0, "Evelynn enemy at 500");
        annie.Position = new Position2(eve.Position.X + 3000.0, eve.Position.Z); Run150(match, 1.0, "Evelynn enemy gone");
    }

    [Check("trace150.diana")]
    public static void TraceDiana()
    {
        using var match = new Match("Diana", Team.Order, enemyChampion: "Annie");
        var diana = match.Hero(0); var annie = match.Hero(1);
        diana.SkinId = TraceSkin150;
        annie.Position = new Position2(diana.Position.X + 600.0, diana.Position.Z);
        match.Runtime.Tick(0.2); match.Clear();
        Cast150(match, diana, 0, annie.Position); Run150(match, 1.5, "Diana Q");
        Cast150(match, diana, 3, annie.Position, annie); Run150(match, 1.0, "Diana R (Moonlight)");
        Cast150(match, diana, 1, diana.Position); Run150(match, 1.5, "Diana W");
        annie.Position = new Position2(diana.Position.X + 350.0, diana.Position.Z);
        Cast150(match, diana, 2, diana.Position); Run150(match, 1.5, "Diana E");
        Attack150(match, 0, annie); Run150(match, 1.5, "Diana attack");
    }

    [Check("trace150.rengar")]
    public static void TraceRengar()
    {
        using var match = new Match("Rengar", Team.Order, enemyChampion: "Annie");
        var rengar = match.Hero(0); var annie = match.Hero(1);
        rengar.SkinId = TraceSkin150;
        annie.Position = new Position2(rengar.Position.X + 400.0, rengar.Position.Z);
        rengar.Mana = 0; match.Runtime.Tick(0.2); match.Clear();
        Cast150(match, rengar, 2, annie.Position, annie); Run150(match, 1.5, "Rengar E");
        Cast150(match, rengar, 1, rengar.Position); Run150(match, 1.0, "Rengar W");
        Cast150(match, rengar, 0, rengar.Position); Run150(match, 0.5, "Rengar Q");
        annie.Position = new Position2(rengar.Position.X + 120.0, rengar.Position.Z);
        Attack150(match, 0, annie); Run150(match, 1.5, "Rengar Q attack");
        annie.Position = new Position2(rengar.Position.X + 500.0, rengar.Position.Z);
        Cast150(match, rengar, 3, rengar.Position); Run150(match, 1.5, "Rengar R");
        Attack150(match, 0, annie); Run150(match, 1.5, "Rengar leap");
    }

    [Check("trace150.varus")]
    public static void TraceVarus()
    {
        using var match = new Match("Varus", Team.Order, enemyChampion: "Annie");
        var varus = match.Hero(0); var annie = match.Hero(1);
        varus.SkinId = TraceSkin150;
        annie.Position = new Position2(varus.Position.X + 450.0, varus.Position.Z);
        match.Runtime.Tick(0.2); match.Clear();
        Attack150(match, 0, annie); Run150(match, 2.5, "Varus attacks (W)");
        Cast150(match, varus, 2, annie.Position); Run150(match, 2.0, "Varus E");
        Attack150(match, 0, annie); Run150(match, 1.5, "Varus attack");
        Cast150(match, varus, 0, annie.Position); Run150(match, 0.8, "Varus Q charge");
        Charge150(match, 0, 0, annie.Position, true); Run150(match, 1.5, "Varus Q release");
        Cast150(match, varus, 3, annie.Position); Run150(match, 3.0, "Varus R");
    }

    [Check("trace150.zyra")]
    public static void TraceZyra()
    {
        using var match = new Match("Zyra", Team.Order, enemyChampion: "Annie");
        var zyra = match.Hero(0); var annie = match.Hero(1);
        zyra.SkinId = TraceSkin150;
        annie.Position = new Position2(zyra.Position.X + 500.0, zyra.Position.Z);
        match.Runtime.Tick(0.2); match.Clear();
        Cast150(match, zyra, 1, new Position2(annie.Position.X - 100.0, annie.Position.Z)); Run150(match, 1.0, "Zyra W seed");
        Cast150(match, zyra, 0, annie.Position); Run150(match, 3.0, "Zyra Q on seed");
        Cast150(match, zyra, 1, new Position2(annie.Position.X - 100.0, annie.Position.Z + 100.0)); Run150(match, 1.0, "Zyra W seed 2");
        Cast150(match, zyra, 2, annie.Position); Run150(match, 3.0, "Zyra E through seed");
        Cast150(match, zyra, 3, annie.Position); Run150(match, 3.5, "Zyra R");
        zyra.Health = 1.0;
        match.Runtime.Combat.ApplyHit(annie.NetId, zyra.NetId, 100.0, DamageType.True);
        Run150(match, 2.5, "Zyra dies: plant form");
        Cast150(match, zyra, 0, annie.Position); Run150(match, 2.0, "Zyra passive thorn");
    }

    [Check("trace150.ziggs")]
    public static void TraceZiggs()
    {
        using var match = new Match("Ziggs", Team.Order, enemyChampion: "Annie");
        var ziggs = match.Hero(0); var annie = match.Hero(1);
        ziggs.SkinId = TraceSkin150;
        annie.Position = new Position2(ziggs.Position.X + 500.0, ziggs.Position.Z);
        match.Runtime.Tick(0.2); match.Clear();
        Cast150(match, ziggs, 0, annie.Position); Run150(match, 2.0, "Ziggs Q");
        Cast150(match, ziggs, 1, annie.Position); Run150(match, 1.0, "Ziggs W");
        Cast150(match, ziggs, 1, annie.Position); Run150(match, 1.5, "Ziggs W detonate");
        Cast150(match, ziggs, 2, annie.Position); Run150(match, 3.0, "Ziggs E");
        Cast150(match, ziggs, 3, annie.Position); Run150(match, 3.0, "Ziggs R");
        annie.Position = new Position2(ziggs.Position.X + 400.0, ziggs.Position.Z);
        Attack150(match, 0, annie); Run150(match, 1.5, "Ziggs attack");
    }

    [Check("trace150.elise")]
    public static void TraceElise()
    {
        using var match = new Match("Elise", Team.Order, enemyChampion: "Annie");
        var elise = match.Hero(0); var annie = match.Hero(1);
        elise.SkinId = TraceSkin150;
        for (var slot = 0; slot < 4; slot++) elise.SpellRanks[slot] = Math.Max(1, elise.SpellRanks[slot]);
        annie.Position = new Position2(elise.Position.X + 450.0, elise.Position.Z);
        match.Runtime.Tick(0.2); match.Clear();
        Cast150(match, elise, 3, elise.Position); Run150(match, 1.0, "Elise R (spider form)");
        Cast150(match, elise, 0, annie.Position, annie); Run150(match, 1.5, "Elise spider Q on Annie");
        annie.Position = new Position2(elise.Position.X + 600.0, elise.Position.Z);
        Dump150("can cast E on Annie: " + match.Runtime.Spells.CanCast(elise, 2, annie.NetId, new Position3(annie.Position.X, 0, annie.Position.Z), match.Runtime.Spells.CurrentTime), []);
        Cast150(match, elise, 2, annie.Position, annie); Run150(match, 3.0, "Elise spider E on Annie");
        annie.Position = new Position2(elise.Position.X + 600.0, elise.Position.Z);
        elise.SpellCooldowns[2] = 0;
        Cast150(match, elise, 2, elise.Position); Run150(match, 0.8, "Elise spider E on the ground");
        Dump150("can cast descent on Annie: " + match.Runtime.Spells.CanCast(elise, 2, annie.NetId, new Position3(annie.Position.X, 0, annie.Position.Z), match.Runtime.Spells.CurrentTime), []);
        Cast150(match, elise, 2, annie.Position, annie); Run150(match, 1.5, "Elise spider E descent on Annie");
    }
    private static (Match match, Entity hero, Entity annie) Setup150(string champion, double gap)
    {
        var match = new Match(champion, Team.Order, enemyChampion: "Annie");
        var hero = match.Hero(0); var annie = match.Hero(1);
        hero.SkinId = TraceSkin150;
        for (var slot = 0; slot < 4; slot++) hero.SpellRanks[slot] = Math.Max(1, hero.SpellRanks[slot]);
        annie.Position = new Position2(hero.Position.X + gap, hero.Position.Z);
        // The spawn packets go to trace150.wire too (CreateHero names the units for 150/replays tools such as spellcompare.py).
        match.Runtime.Tick(0.2); match.Runtime.Delivery.Flush(); Trace150(match);
        return (match, hero, annie);
    }

    [Check("trace150.lulu")]
    public static void TraceLulu()
    {
        var (match, lulu, annie) = Setup150("Lulu", 500.0);
        using var _ = match;
        Cast150(match, lulu, 0, annie.Position); Run150(match, 1.5, "Lulu Q");
        Cast150(match, lulu, 1, lulu.Position, lulu); Run150(match, 1.0, "Lulu W on herself");
        lulu.SpellCooldowns[1] = 0; Cast150(match, lulu, 1, annie.Position, annie); Run150(match, 1.5, "Lulu W on Annie");
        Cast150(match, lulu, 2, annie.Position, annie); Run150(match, 1.5, "Lulu E on Annie");
        lulu.Mana = lulu.MaxMana; lulu.SpellCooldowns[2] = 0; Cast150(match, lulu, 2, lulu.Position, lulu); Run150(match, 1.5, "Lulu E on herself");
        Attack150(match, 0, annie); Run150(match, 1.5, "Lulu attack (Pix)");
        lulu.Mana = lulu.MaxMana; Cast150(match, lulu, 3, lulu.Position, lulu); Run150(match, 2.0, "Lulu R on herself");
    }

    [Check("trace150.fiora")]
    public static void TraceFiora()
    {
        var (match, fiora, annie) = Setup150("Fiora", 400.0);
        using var _ = match;
        Cast150(match, fiora, 0, annie.Position, annie); Run150(match, 1.0, "Fiora Q");
        fiora.SpellCooldowns[0] = 0; Cast150(match, fiora, 0, annie.Position, annie); Run150(match, 1.0, "Fiora Q2");
        Cast150(match, fiora, 1, fiora.Position); Run150(match, 0.5, "Fiora W");
        Attack150(match, 1, fiora); Run150(match, 1.5, "Fiora W parry (Annie attacks)");
        Cast150(match, fiora, 2, fiora.Position); Run150(match, 0.3, "Fiora E");
        Attack150(match, 0, annie); Run150(match, 1.5, "Fiora attack");
        Cast150(match, fiora, 3, annie.Position, annie); Run150(match, 2.5, "Fiora R");
    }

    [Check("trace150.khazix")]
    public static void TraceKhazix()
    {
        var (match, khazix, annie) = Setup150("Khazix", 350.0);
        using var _ = match;
        // Away from the fountains, so Annie is isolated (no unit of her team within 350) for the isolation marks.
        khazix.Position = new Position2(7000.0, 7000.0); annie.Position = new Position2(7350.0, 7000.0);
        Run150(match, 1.0, "Khazix near an isolated Annie");
        Attack150(match, 0, annie); Run150(match, 1.5, "Khazix attack");
        Cast150(match, khazix, 0, annie.Position, annie); Run150(match, 1.0, "Khazix Q");
        Cast150(match, khazix, 1, annie.Position); Run150(match, 1.5, "Khazix W");
        Cast150(match, khazix, 2, new Position2(annie.Position.X - 50.0, annie.Position.Z)); Run150(match, 1.5, "Khazix E");
        khazix.Mana = khazix.MaxMana; Cast150(match, khazix, 3, khazix.Position); Run150(match, 2.0, "Khazix R");
        Attack150(match, 0, annie); Run150(match, 1.5, "Khazix attack from stealth");
    }

    [Check("trace150.jayce")]
    public static void TraceJayce()
    {
        // Not Setup150: the spawn packets (0x4C CreateHero) stay in the trace, so spellcompare.py knows which unit is Jayce.
        // Everything happens along the middle lane (Ahead: a point that far up the lane from Jayce), so no effect point falls behind a wall
        // the team does not see (an effect on no unit reaches the teams that see its point).
        using var match = new Match("Jayce", Team.Order, enemyChampion: "Annie");
        var jayce = match.Hero(0); var annie = match.Hero(1);
        jayce.SkinId = TraceSkin150;
        for (var slot = 0; slot < 4; slot++) jayce.SpellRanks[slot] = Math.Max(1, jayce.SpellRanks[slot]);
        jayce.Position = new Position2(5000.0, 5000.0);
        Position2 Ahead(double distance) => new(jayce.Position.X + distance / Math.Sqrt(2.0), jayce.Position.Z + distance / Math.Sqrt(2.0));
        annie.Position = Ahead(150.0);
        Run150(match, 0.2, "Jayce spawn");
        Attack150(match, 0, annie); Run150(match, 1.5, "Jayce hammer attack");
        Attack150(match, 0, annie); Run150(match, 1.5, "Jayce hammer attack 2");
        jayce.Mana = jayce.MaxMana; Cast150(match, jayce, 1, jayce.Position); Run150(match, 1.5, "Jayce W Lightning Field");
        Cast150(match, jayce, 2, annie.Position, annie); Run150(match, 1.5, "Jayce E Thundering Blow");
        annie.Position = Ahead(450.0);
        jayce.Mana = jayce.MaxMana; Cast150(match, jayce, 0, annie.Position, annie); Run150(match, 1.5, "Jayce Q To the Skies");
        Cast150(match, jayce, 3, jayce.Position); Run150(match, 1.5, "Jayce R to cannon");
        annie.Position = Ahead(400.0);
        Attack150(match, 0, annie); Run150(match, 1.5, "Jayce cannon charged attack");
        Attack150(match, 0, annie); Run150(match, 1.5, "Jayce cannon attack");
        jayce.Mana = jayce.MaxMana; Cast150(match, jayce, 1, jayce.Position); Run150(match, 0.5, "Jayce W Hyper Charge");
        Attack150(match, 0, annie); Run150(match, 2.5, "Jayce Hyper Charge attacks");
        jayce.Mana = jayce.MaxMana; Cast150(match, jayce, 2, Ahead(150.0)); Run150(match, 0.5, "Jayce E Acceleration Gate");
        jayce.Mana = jayce.MaxMana; jayce.SpellCooldowns[0] = 0; Cast150(match, jayce, 0, annie.Position); Run150(match, 2.0, "Jayce Q Shock Blast through the gate");
        Run150(match, 4.0, "Jayce gate closes");
        jayce.Mana = jayce.MaxMana; jayce.SpellCooldowns[0] = 0; Cast150(match, jayce, 0, annie.Position); Run150(match, 1.5, "Jayce Q Shock Blast");
        jayce.SpellCooldowns[3] = 0; Cast150(match, jayce, 3, jayce.Position); Run150(match, 1.0, "Jayce R to hammer");
        annie.Position = Ahead(150.0);
        Attack150(match, 0, annie); Run150(match, 1.5, "Jayce hammer charged attack");
    }

    [Check("trace150.katarina")]
    public static void TraceKatarina()
    {
        var (match, katarina, annie) = Setup150("Katarina", 450.0);
        using var _ = match;
        Cast150(match, katarina, 0, annie.Position, annie); Run150(match, 1.5, "Katarina Q");
        Cast150(match, katarina, 2, annie.Position, annie); Run150(match, 1.0, "Katarina E");
        Cast150(match, katarina, 1, katarina.Position); Run150(match, 1.0, "Katarina W");
        Cast150(match, katarina, 3, katarina.Position); Run150(match, 3.0, "Katarina R");
    }

    [Check("trace150.nautilus-r")]
    public static void TraceNautilusR()
    {
        using var match = new Match("Nautilus", Team.Order, enemyChampion: "Annie", extraEnemy: true, extraEnemyChampion: "Ashe");
        var nautilus = match.Hero(0); var annie = match.Hero(1); var ashe = match.Hero(2);
        nautilus.SkinId = TraceSkin150;
        nautilus.SpellRanks[3] = Math.Max(1, nautilus.SpellRanks[3]);
        annie.Position = new Position2(nautilus.Position.X + 750.0, nautilus.Position.Z);
        ashe.Position = new Position2(nautilus.Position.X + 350.0, nautilus.Position.Z + 50.0);
        match.Runtime.Tick(0.2); match.Clear();
        Cast150(match, nautilus, 3, annie.Position, annie);
        var log = new List<string>();
        for (var t = 0.0; t < 2.5; t += 1.0 / 30.0)
        {
            match.Runtime.Tick(1.0 / 30.0); match.Runtime.Delivery.Flush(); log.AddRange(Trace150(match));
            var seeker = match.Runtime.World.Entities.Values.FirstOrDefault(u => u.Placemarker && u.Alive);
            if (seeker is not null)
                log.Add(FormattableString.Invariant($"        seeker at {seeker.Position.X - nautilus.Position.X:0} / {seeker.Position.Z - nautilus.Position.Z:0}, Annie {annie.Position.X - nautilus.Position.X:0}"));
        }
        Dump150("Nautilus R on Annie at 750, Ashe on the way", log);
    }
    // Soraka, Sona, Xerath, Kog'Maw: compared with Riot's 1.0.0.151 traffic by
    // 150/replays/spellcompare.py (old champions, 132 scripts + 150 patches).
    [Check("trace150.soraka")]
    public static void TraceSoraka()
    {
        var (match, soraka, annie) = Setup150("Soraka", 500.0);
        using var _ = match;
        Cast150(match, soraka, 0, soraka.Position); Run150(match, 1.0, "Soraka Q");
        Cast150(match, soraka, 1, soraka.Position, soraka); Run150(match, 1.0, "Soraka W on herself");
        Cast150(match, soraka, 2, annie.Position, annie); Run150(match, 1.0, "Soraka E on Annie");
        for (var i = 0; i < 3; i++) { Attack150(match, 0, annie); Run150(match, 1.0, "Soraka attack"); }
        soraka.Mana = soraka.MaxMana; Cast150(match, soraka, 3, soraka.Position); Run150(match, 1.5, "Soraka R");
    }

    [Check("trace150.sona")]
    public static void TraceSona()
    {
        var (match, sona, annie) = Setup150("Sona", 500.0);
        using var _ = match;
        Cast150(match, sona, 0, sona.Position); Run150(match, 1.0, "Sona Q");
        for (var i = 0; i < 2; i++) { Attack150(match, 0, annie); Run150(match, 1.0, "Sona attack"); }
        Cast150(match, sona, 1, sona.Position); Run150(match, 1.0, "Sona W");
        Cast150(match, sona, 2, sona.Position); Run150(match, 1.0, "Sona E");
        sona.Mana = sona.MaxMana; Cast150(match, sona, 3, annie.Position); Run150(match, 1.5, "Sona R");
    }

    [Check("trace150.xerath")]
    public static void TraceXerath()
    {
        var (match, xerath, annie) = Setup150("Xerath", 600.0);
        using var _ = match;
        Cast150(match, xerath, 0, annie.Position); Run150(match, 1.5, "Xerath Q");
        Cast150(match, xerath, 2, annie.Position, annie); Run150(match, 2.0, "Xerath E");
        Cast150(match, xerath, 1, xerath.Position); Run150(match, 1.0, "Xerath W");
        for (var i = 0; i < 3; i++) { Attack150(match, 0, annie); Run150(match, 1.0, "Xerath attack"); }
        xerath.Mana = xerath.MaxMana; Cast150(match, xerath, 3, annie.Position); Run150(match, 1.5, "Xerath R");
    }

    [Check("trace150.kogmaw")]
    public static void TraceKogMaw()
    {
        var (match, kog, annie) = Setup150("KogMaw", 500.0);
        using var _ = match;
        Cast150(match, kog, 0, annie.Position, annie); Run150(match, 1.5, "KogMaw Q");
        Cast150(match, kog, 1, kog.Position); Run150(match, 0.5, "KogMaw W");
        for (var i = 0; i < 3; i++) { Attack150(match, 0, annie); Run150(match, 1.0, "KogMaw attack"); }
        Cast150(match, kog, 2, annie.Position); Run150(match, 1.5, "KogMaw E");
        kog.Mana = kog.MaxMana; Cast150(match, kog, 3, annie.Position); Run150(match, 1.5, "KogMaw R");
    }
}
