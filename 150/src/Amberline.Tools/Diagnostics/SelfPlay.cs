using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Amberline.Data;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tools.Diagnostics;

/// <summary>One mode as self-play plays it.</summary>
public sealed record SelfPlayMode(string Name, int Map, string? GameMode, int Side, double Minutes)
{
    /// <summary>The cap leaves room for a slow end (Riot's Rift games of that month: median 35 minutes).</summary>
    public static readonly IReadOnlyList<SelfPlayMode> All =
    [
        new("rift", 1, null, 5, 45), new("treeline", 10, null, 3, 40), new("oldtreeline", 4, null, 3, 40),
        new("aram", 3, "ARAM", 5, 35), new("dominion", 8, null, 5, 30),
    ];

    public static SelfPlayMode Of(string name) => All.FirstOrDefault(m => m.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) ??
        throw new ArgumentException($"unknown mode '{name}'; use {string.Join(", ", All.Select(m => m.Name))}");
}

/// <summary>A draw: the seed of the match and its two teams. The two games of a pair share it, sides of the versions swapped.</summary>
public sealed record SelfPlayDraw(int Seed, IReadOnlyList<string> Roster)
{
    /// <summary>
    /// Draw <paramref name="index"/> of a set ("search", "duel", "control"): one champion of each role a side (top, jungle, mid, marksman,
    /// support; three a side: top, jungle, and a mid or a marksman), nobody twice. Two sets never share a draw.
    /// </summary>
    public static SelfPlayDraw Of(string set, int series, int index, int side)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{set}/{series}/{side}/{index}"));
        // Bit 30 tells the control draws' seeds from every other's, whatever the hash.
        var seed = (int)(BitConverter.ToUInt32(hash) & 0x3FFFFFFF) | (set == "control" ? 1 << 30 : 0);
        var random = new Random(BitConverter.ToInt32(hash, 4));
        var free = ChampionCatalog.PlayableRoles.GroupBy(c => c.Role).ToDictionary(g => g.Key, g => g.Select(c => c.Name).Order(StringComparer.Ordinal).ToList());
        string Pick(string role)
        {
            var names = free[role];
            var pick = names[random.Next(names.Count)];
            names.Remove(pick);
            return pick;
        }
        string[] Team() => (side == 5 ? new[] { "top", "jungle", "mid", "adc", "support" } : ["top", "jungle", random.Next(2) == 0 ? "mid" : "adc"]).Select(Pick).ToArray();
        return new SelfPlayDraw(seed, [.. Team(), .. Team()]);
    }
}

/// <summary>
/// One finished game, from version A's side. Structures: the turrets and inhibitors of the other side down at the end, whoever struck them
/// down (a champion, minions); kills: the champions' own.
/// </summary>
public sealed record SelfPlayGame(bool AIsOrder, string Outcome, bool? AWon, double Minutes, int KillsA, int KillsB, int StructuresA, int StructuresB, double GoldA, double GoldB)
{
    public bool Crashed => Outcome == "crash";

    /// <summary>How both sides played (<see cref="SelfPlayLook"/>); null when the match left no report.</summary>
    public SelfPlayLook? Look { get; init; }

    /// <summary>
    /// A's result: a win is worth 0.75 to 1 by how far ahead it ended, a game the cap cut short at most half a point for the side ahead in
    /// gold and structures. A side that leads and never ends is so always behind one that ends.
    /// </summary>
    public double Score
    {
        get
        {
            var gold = GoldA + GoldB > 0.0 ? Math.Clamp(5.0 * (GoldA - GoldB) / (GoldA + GoldB), -1.0, 1.0) : 0.0;
            var structures = Math.Clamp((StructuresA - StructuresB) / 6.0, -1.0, 1.0);
            var lead = 0.6 * gold + 0.4 * structures;
            return AWon is { } won ? (won ? 0.75 : -0.75) + 0.25 * lead : 0.5 * lead;
        }
    }

    public static SelfPlayGame Read(string file, bool aIsOrder)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(file));
        var root = json.RootElement;
        var (a, b) = aIsOrder ? ("Order", "Chaos") : ("Chaos", "Order");
        var winner = root.GetProperty("winner").GetString();
        int Kills(string team) => root.GetProperty("kills").GetProperty(team).GetInt32();
        int Lost(string team) => root.GetProperty("structures_lost").GetProperty(team).GetInt32();
        int Nexus(string team) => root.GetProperty("nexus_lost").GetProperty(team).GetInt32();
        // A tuned number is worth what its games are: without the client's own movement code the bots walk another game than the server's.
        if (root.GetProperty("outcome").GetString() != "crash" && root.GetProperty("movement_engine").GetString() != "client")
            throw new InvalidOperationException("the match ran without the client's movement code: set AMBERLINE_EXEHOST to exehost (native/exehost) and put 'League of Legends.exe' in the game data folder");
        // The winner is the side whose nexus stands.
        if (winner is not null && (Nexus(winner) != 0 || Nexus(winner == "Order" ? "Chaos" : "Order") != 1))
            throw new InvalidOperationException($"{file}: {winner} is said to have won, the nexuses say otherwise");
        double Gold(string team) => root.GetProperty("teams").GetProperty(team).GetProperty("GoldEarned").GetDouble();
        return new SelfPlayGame(aIsOrder, root.GetProperty("outcome").GetString()!, winner == a ? true : winner == b ? false : null,
            Math.Round(root.GetProperty("duration_seconds").GetDouble() / 60.0, 1), Kills(a), Kills(b), Lost(b), Lost(a), Gold(a), Gold(b));
    }
}

/// <summary>
/// NOT RETAIL (owner, 22 December 2026: bots tuned by playing themselves). Two versions of the bots' settings meet in complete headless
/// matches: every draw twice, sides swapped. <c>duel</c> says which of two profiles is better; <c>tune</c> searches the settings marked
/// <see cref="TunableAttribute"/> (<see cref="SelfPlaySearch"/>) and then judges the result against the start on control draws the search
/// never saw. Each game is a process of its own, so they run side by side; each result is kept in the journal, so a run that was cut off
/// takes up where it stopped, and the same games are never played twice for the same build, scripts and settings.
/// </summary>
public sealed class SelfPlay
{
    private const string Usage =
        "usage: match simulate [--mode rift] [--a hard] [--b hard] [--pairs 8] (bots against bots: who wins, how long, how varied, how well together, and that nobody cheats)\n" +
        "       match duel --mode <mode> --a <profile> --b <profile> [--pairs N (exactly N; default: until it is clear, at most --most 60)] [--edge 0.2]\n" +
        "                  [--risk 0.01 --miss 0.1] (only whether A is better: the odds of saying so when it is not, and of missing one better by the edge)\n" +
        "       match tune --mode <mode> [--base hard] [--settings TeamEngage,TeamKeep,...] [--explore 24] [--confirm 60] [--edge 0.2] [--reach 0.2]\n" +
        "                  [--rounds 12] [--control 40 (pairs)] [--write <bots-tuning.json>]\n" +
        "       match knobs --mode <mode> [--base hard] (the settings self-play may change, their ranges and the profile's values, as JSON)\n" +
        "       match meet --mode <mode> --meetings N --results <file.jsonl> (pair i of the draws: profile \"ia\" against profile \"ib\" of --bot-tuning; for judge/evolve.py)\n" +
        "       all: [--bot-tuning <file with the profiles>] [--journal <file.jsonl>] [--jobs <games at once, default: cores>] [--minutes <cap>] [--series 1] [--keep <folder: every game in numbers, to learn from>]\n" +
        "             [--fork-at 600 --fork N] (the same games up to that second, then other rolls: how much was settled by then)\n" +
        "modes: rift, treeline, oldtreeline, aram, dominion";

    private readonly SelfPlayMode _mode;
    private readonly double _minutes;
    private readonly int _series, _jobs;
    /// <summary>What the games depend on besides their settings: the simulation's code and the server's own scripts.</summary>
    private readonly string _build;
    private readonly string _scripts;
    private readonly string? _journal;
    private readonly ConcurrentDictionary<string, SelfPlayGame> _known = new();
    private readonly object _writing = new();
    private int _crashes, _played, _next;

    private SelfPlay(SelfPlayMode mode, double minutes, int series, int jobs, string? journal)
    {
        (_mode, _minutes, _series, _jobs, _journal) = (mode, minutes, series, jobs, journal);
        // The scripts as they are now, for every game of the run: a checkout that moves on halfway would mix two servers in one series.
        var scripts = Environment.GetEnvironmentVariable("AMBERLINE_AUTHORED_SCRIPTS");
        if (string.IsNullOrEmpty(scripts) || !Directory.Exists(scripts)) throw new ArgumentException("AMBERLINE_AUTHORED_SCRIPTS must name the server's scripts folder (150/scripts)");
        _scripts = Directory.CreateTempSubdirectory("selfplay-scripts-").FullName;
        AppDomain.CurrentDomain.ProcessExit += (_, _) => { try { Directory.Delete(_scripts, true); } catch (IOException) { } };
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(File.ReadAllBytes(typeof(BotTuning).Assembly.Location));
        foreach (var file in Directory.EnumerateFiles(scripts, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var (name, bytes) = (Path.GetRelativePath(scripts, file), File.ReadAllBytes(file));
            var copy = Path.Combine(_scripts, name);
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            File.WriteAllBytes(copy, bytes);
            hash.AppendData(Encoding.UTF8.GetBytes(name));
            hash.AppendData(bytes);
        }
        _build = Convert.ToHexString(hash.GetHashAndReset())[..12];
        if (journal is null || !File.Exists(journal)) return;
        foreach (var line in File.ReadLines(journal))
            try
            {
                if (JsonNode.Parse(line) is JsonObject o && o["key"]?.GetValue<string>() is { } key && o["game"].Deserialize<SelfPlayGame>() is { Crashed: false } game) _known[key] = game;
            }
            // The last line of a run that was cut off may be half written.
            catch (JsonException) { }
    }

    // ---- One game ----

    private SelfPlayGame Play(SelfPlayDraw draw, BotTuning a, BotTuning b, bool aIsOrder, CancellationToken stop)
    {
        var profiles = new JsonObject { ["profiles"] = new JsonObject { ["a"] = Plain(a, "a"), ["b"] = Plain(b, "b") } }.ToJsonString();
        var (order, chaos) = aIsOrder ? ("a", "b") : ("b", "a");
        // The teams' settings name the game, not which version is called A: a game two searches share is played once.
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('|', _build, "spells", _mode.Name, _minutes.ToString(CultureInfo.InvariantCulture), draw.Seed,
            string.Join(',', draw.Roster), Plain(aIsOrder ? a : b, "").ToJsonString(), Plain(aIsOrder ? b : a, "").ToJsonString()) +
            (Fork > 0 ? $"|fork {Fork} at {ForkAt.ToString(CultureInfo.InvariantCulture)}" : ""))))[..24];
        if (_known.TryGetValue(key, out var known)) return known.AIsOrder == aIsOrder ? known : Turned(known);
        var folder = Directory.CreateTempSubdirectory("selfplay-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(folder, "tuning.json"), profiles);
            // The tool runs under dotnet, or as a program of its own (published with its runtime, on a machine that has none).
            var host = Environment.ProcessPath is { } path && !Path.GetFileNameWithoutExtension(path).Equals("dotnet", StringComparison.OrdinalIgnoreCase) ? path : null;
            var start = new ProcessStartInfo(host ?? Environment.ProcessPath ?? "dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            if (host is null) start.ArgumentList.Add(typeof(SelfPlay).Assembly.Location);
            foreach (var word in new[] { "match", "--platform-spells", "--seed", $"{draw.Seed}", "--minutes", _minutes.ToString(CultureInfo.InvariantCulture),
                "--map-id", $"{_mode.Map}", "--brain", "utility", "--order-profile", order, "--chaos-profile", chaos, "--bot-tuning", Path.Combine(folder, "tuning.json"),
                "--out", folder }) start.ArgumentList.Add(word);
            if (Fork > 0) foreach (var word in new[] { "--fork-at", ForkAt.ToString(CultureInfo.InvariantCulture), "--fork", $"{Fork}" }) start.ArgumentList.Add(word);
            if (_mode.GameMode is { } gameMode) { start.ArgumentList.Add("--game-mode"); start.ArgumentList.Add(gameMode); }
            start.ArgumentList.Add("--roster");
            foreach (var name in draw.Roster) start.ArgumentList.Add(name);
            // The version under test is the profiles', never a file or switch of this machine's.
            foreach (var name in new[] { "AMBERLINE_BOT_TUNING", "AMBERLINE_BOT_TRACE" }) start.Environment.Remove(name);
            start.Environment["AMBERLINE_AUTHORED_SCRIPTS"] = _scripts;
            using var process = Process.Start(start)!;
            // Killed when the run no longer needs the game, or after half an hour (a match that hangs).
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
            limit.CancelAfter(TimeSpan.FromMinutes(30));
            using var kill = limit.Token.Register(() => { try { process.Kill(true); } catch (InvalidOperationException) { } });
            var said = process.StandardOutput.ReadToEndAsync(CancellationToken.None);
            var errors = process.StandardError.ReadToEndAsync(CancellationToken.None);
            process.WaitForExit();
            stop.ThrowIfCancellationRequested();
            var file = Path.Combine(folder, "match-result.json");
            var game = !limit.IsCancellationRequested && File.Exists(file) ? SelfPlayGame.Read(file, aIsOrder)
                : new SelfPlayGame(aIsOrder, "crash", null, 0, 0, 0, 0, 0, 0, 0);
            if (!game.Crashed) game = game with { Look = SelfPlayLook.Read(Path.Combine(folder, "bots-report.json"), aIsOrder) };
            if (!game.Crashed && Keep is not null) KeepGame(Path.Combine(folder, "bots-report.json"), key, draw, game, a.Name, b.Name);
            if (!game.Crashed) CheckSeats(Path.Combine(folder, "bots-report.json"), order, chaos);
            if (game.Crashed)
            {
                Interlocked.Increment(ref _crashes);
                Say($"CRASH seed {draw.Seed} ({string.Join(' ', draw.Roster)}): {CrashOf(folder, limit.IsCancellationRequested ? "no end after half an hour" : errors.Result)}");
            }
            Interlocked.Increment(ref _played);
            _known[key] = game;
            if (_journal is not null)
                lock (_writing)
                    File.AppendAllText(_journal, new JsonObject
                    {
                        ["key"] = key, ["build"] = _build, ["mode"] = _mode.Name, ["seed"] = draw.Seed, ["roster"] = string.Join(' ', draw.Roster),
                        ["score"] = Math.Round(game.Score, 3), ["game"] = JsonSerializer.SerializeToNode(game),
                    }.ToJsonString() + "\n");
            return game;
        }
        finally { try { Directory.Delete(folder, true); } catch (IOException) { } }
    }

    /// <summary>The folder where every game is kept for learning (<c>--keep</c>): one small compressed file a game; null keeps none.</summary>
    private string? Keep { get; init; }

    /// <summary>Every game of the run as it would have gone with other rolls from that second on (<see cref="HeadlessMatchOptions.Fork"/>); 0: as it is.</summary>
    private int Fork { get; init; }
    private double ForkAt { get; init; }

    private static readonly JsonSerializerOptions Bare = new() { WriteIndented = false };

    private void KeepGame(string report, string key, SelfPlayDraw draw, SelfPlayGame game, string a, string b)
    {
        var root = JsonNode.Parse(File.ReadAllText(report))!;
        if (root["Trace"] is not { } trace) return;
        Directory.CreateDirectory(Keep!);
        var kept = new JsonObject
        {
            ["format"] = trace["Format"]?.DeepClone(), ["build"] = _build, ["mode"] = _mode.Name, ["seed"] = draw.Seed, ["roster"] = string.Join(' ', draw.Roster), ["minutes"] = game.Minutes,
            ["winner"] = game.AWon is null ? null : game.AWon == game.AIsOrder ? "Order" : "Chaos", ["aIsOrder"] = game.AIsOrder, ["a"] = a, ["b"] = b,
            ["fork"] = Fork, ["forkAt"] = Fork > 0 ? ForkAt : null,
            ["plans"] = root["Plans"]?.DeepClone(), ["trace"] = trace.DeepClone(),
            ["choices"] = root["Choices"]?.DeepClone(),
        };
        using var file = new System.IO.Compression.GZipStream(File.Create(Path.Combine(Keep!, key + ".json.gz")), System.IO.Compression.CompressionLevel.Optimal);
        file.Write(Encoding.UTF8.GetBytes(kept.ToJsonString(Bare)));
    }

    /// <summary>What the match's own log says of its crash; the end of its error output when it died before writing one.</summary>
    private static string CrashOf(string folder, string errors)
    {
        var log = Path.Combine(folder, "session.jsonl");
        var line = File.Exists(log) ? File.ReadLines(log).LastOrDefault(l => l.Contains("match.crash", StringComparison.Ordinal)) : null;
        return line ?? string.Join(" / ", errors.Split('\n').Where(l => l.Length > 0).TakeLast(3));
    }

    /// <summary>Every seat must have played its own side's version: a mix-up of the sides would turn every result round.</summary>
    private static void CheckSeats(string report, string order, string chaos)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(report));
        foreach (var seat in json.RootElement.GetProperty("Seats").EnumerateArray())
            if (seat.GetProperty("Profile").GetString() != (seat.GetProperty("Team").GetString() == "Order" ? order : chaos))
                throw new InvalidOperationException($"{report}: a seat of {seat.GetProperty("Team")} played '{seat.GetProperty("Profile")}'");
    }

    private static JsonObject Plain(BotTuning t, string name) => JsonSerializer.SerializeToNode(t with { Name = name })!.AsObject();

    private static SelfPlayGame Turned(SelfPlayGame g) => new(!g.AIsOrder, g.Outcome, g.AWon is { } won ? !won : null, g.Minutes, g.KillsB, g.KillsA, g.StructuresB, g.StructuresA, g.GoldB, g.GoldA)
        { Look = g.Look is { } look ? look with { A = look.B, B = look.A } : null };

    // ---- Pairs ----

    /// <summary>
    /// Plays the meetings side by side, each as one pair on its own draw, and yields them in the order of the draws: read as they finished,
    /// the short games (the one-sided ones) would come first and mislead a test that may stop at any pair.
    /// </summary>
    private IEnumerable<(SelfPlayGame First, SelfPlayGame Second)> Pairs(string set, int from, IEnumerable<(BotTuning A, BotTuning B)> meetings)
    {
        using var stop = new CancellationTokenSource();
        using var seats = new SemaphoreSlim(_jobs);
        var waiting = new Queue<Task<(SelfPlayGame, SelfPlayGame)>>();
        // The games asked for that are not over yet, played or waiting for a seat.
        var open = new List<Task>();
        async Task<SelfPlayGame> Seat(SelfPlayDraw draw, BotTuning a, BotTuning b, bool aIsOrder)
        {
            await seats.WaitAsync(stop.Token);
            try { return await Task.Run(() => Play(draw, a, b, aIsOrder, stop.Token), CancellationToken.None); }
            finally { seats.Release(); }
        }
        async Task<(SelfPlayGame, SelfPlayGame)> Pair(SelfPlayDraw draw, BotTuning a, BotTuning b)
        {
            var first = Seat(draw, a, b, true);
            open.Add(first);
            // Settings against themselves: the sides changed, it is the same game, second by second.
            if (Plain(a, "").ToJsonString() == Plain(b, "").ToJsonString()) return (await first, Turned(await first));
            var second = Seat(draw, a, b, false);
            open.Add(second);
            return (await first, await second);
        }
        using var next = meetings.GetEnumerator();
        try
        {
            for (var (index, more) = (from, true); ;)
            {
                // Counted by the games still open, not by the pairs: a pair of equal settings is one game, and a pair that is over while an
                // older one still plays keeps no seat busy. Two games more than the seats, so that no seat waits for the next draw.
                open.RemoveAll(game => game.IsCompleted);
                while (more && open.Count < _jobs + 2 && (more = next.MoveNext()))
                    waiting.Enqueue(Pair(SelfPlayDraw.Of(set, _series, index++, _mode.Side), next.Current.A, next.Current.B));
                if (waiting.Count == 0) yield break;
                // The oldest pair is told as soon as it is over; until then every game that ends makes room for another.
                if (!waiting.Peek().IsCompleted) Task.WaitAny(more ? [waiting.Peek(), .. open] : [waiting.Peek()]);
                if (waiting.Peek().IsCompleted) yield return waiting.Dequeue().GetAwaiter().GetResult();
            }
        }
        finally
        {
            stop.Cancel();
            try { Task.WaitAll([.. waiting]); } catch (AggregateException) { }
            foreach (var left in waiting) _ = left.Exception;
        }
    }

    private static double? ScoreOf((SelfPlayGame First, SelfPlayGame Second) pair) =>
        pair.First.Crashed || pair.Second.Crashed ? null : (pair.First.Score + pair.Second.Score) / 2.0;

    private IEnumerable<double?> SearchDuel(IEnumerable<(BotTuning A, BotTuning B)> meetings)
    {
        // Every draw of the search is a new one: what won once on a lucky draw has to win on others.
        var from = _next;
        IEnumerable<(BotTuning A, BotTuning B)> Counted() { foreach (var m in meetings) { _next++; yield return m; } }
        foreach (var pair in Pairs("search", from, Counted()))
        {
            if (_crashes >= 10 && _crashes * 5 > _played) throw new InvalidOperationException($"{_crashes} of {_played} games crashed");
            yield return ScoreOf(pair);
        }
    }

    // ---- What it says ----

    private static readonly Stopwatch Clock = Stopwatch.StartNew();
    private static void Say(string line) { lock (Clock) { Console.WriteLine($"[{Clock.Elapsed:hh\\:mm\\:ss}] {line}"); Console.Out.Flush(); } }
    private static string F(double v) => v.ToString("+0.00;-0.00;0.00", CultureInfo.InvariantCulture);

    /// <summary>A series of A against B, told pair by pair; <paramref name="edge"/> null plays exactly the pairs asked, and <paramref name="proof"/> asks
    /// only whether A is better: it ends as soon as that is proven, or as unlikely as told.</summary>
    private Verdict Series(string set, BotTuning a, BotTuning b, int pairs, double? edge, (double Risk, double Miss)? proof = null)
    {
        var scores = new List<double>();
        var games = new List<SelfPlayGame>();
        var verdict = Verdict.Open;
        foreach (var pair in Pairs(set, 0, Enumerable.Repeat((a, b), pairs)))
        {
            if (ScoreOf(pair) is not { } score) continue;
            scores.Add(score);
            foreach (var g in new[] { pair.First, pair.Second })
            {
                games.Add(g);
                Say(string.Create(CultureInfo.InvariantCulture, $"pair {scores.Count,3} A {(g.AIsOrder ? "Order" : "Chaos")} {(g.AWon is { } won ? won ? "WON " : "lost" : "cap "),4} {g.Minutes,5:0.0} min  kills {g.KillsA,2}-{g.KillsB,-2} structures {g.StructuresA}-{g.StructuresB} gold {g.GoldA / 1000:0.0}k-{g.GoldB / 1000:0.0}k  score {F(g.Score)}"));
            }
            if (edge is null) continue;
            if (proof is { } asked)
            {
                if ((verdict = SelfPlayStatistics.Judge(scores, edge.Value, asked.Risk, miss: asked.Miss).Verdict) != Verdict.Open) break;
                continue;
            }
            // Either way round: a duel must also tell that A is worse.
            if (SelfPlayStatistics.Judge(scores, edge.Value).Verdict == Verdict.Better) verdict = Verdict.Better;
            else if (SelfPlayStatistics.Judge(scores.Select(s => -s).ToList(), edge.Value).Verdict == Verdict.Better) verdict = Verdict.NotBetter;
            if (verdict != Verdict.Open) break;
        }
        var (low, high) = SelfPlayStatistics.Interval(scores);
        var decided = games.Where(g => g.AWon is not null).ToList();
        Say(string.Create(CultureInfo.InvariantCulture, $"{scores.Count} pairs: A won {decided.Count(g => g.AWon == true)}, lost {decided.Count(g => g.AWon == false)}, not over at {_minutes:0} min {games.Count - decided.Count}; ") +
            (decided.Count > 0 ? string.Create(CultureInfo.InvariantCulture, $"{decided.Average(g => g.Minutes):0.0} min on average when over; ") : "") + $"kills {games.Sum(g => g.KillsA)}-{games.Sum(g => g.KillsB)}; mean score {F(SelfPlayStatistics.Mean(scores))}" +
            (edge is null ? $" (95 %: {F(low)} to {F(high)})" : "") + (_crashes > 0 ? $"; {_crashes} games crashed, their pairs left out" : ""));
        foreach (var line in SelfPlayLook.Tell(games)) Say(line);
        return edge is not null ? verdict : low > 0.0 ? Verdict.Better : high < 0.0 ? Verdict.NotBetter : Verdict.Open;
    }

    public static int RunCli(string[] args)
    {
        try
        {
            var given = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 1; i < args.Length; i += 2)
                given[args[i].StartsWith("--", StringComparison.Ordinal) && i + 1 < args.Length ? args[i][2..] : throw new ArgumentException($"'{args[i]}' has no value")] = args[i + 1];
            string? Text(string name) => given.Remove(name, out var v) ? v : null;
            double Number(string name, double otherwise) => Text(name) is { } v ? double.Parse(v, CultureInfo.InvariantCulture) : otherwise;
            var mode = SelfPlayMode.Of(Text("mode") ?? (args[0] == "simulate" ? "rift" : throw new ArgumentException("--mode is missing")));
            var tuning = BotTuning.Load(Text("bot-tuning"));
            if (tuning.Error is { } error) throw new ArgumentException(error);
            BotTuning Profile(string name) => tuning.Names.Contains(name, StringComparer.OrdinalIgnoreCase) ? tuning[name, mode.Name] : throw new ArgumentException($"no profile '{name}'");
            if (args[0] == "knobs")
            {
                Console.WriteLine(Knobs(Profile(Text("base") ?? "hard")));
                return 0;
            }
            var play = new SelfPlay(mode, Number("minutes", mode.Minutes), (int)Number("series", 1), Math.Max(1, (int)Number("jobs", Environment.ProcessorCount)), Text("journal")) { Fork = (int)Number("fork", 0), ForkAt = Number("fork-at", 600), Keep = Text("keep") };
            void Done() { if (given.Count > 0) throw new ArgumentException($"unknown option --{given.Keys.First()}"); }
            if (args[0] is "duel" or "simulate")
            {
                var (a, b) = (Profile(Text("a") ?? "hard"), Profile(Text("b") ?? (args[0] == "simulate" ? "hard" : throw new ArgumentException("--b is missing"))));
                var (pairs, edge) = (Text("pairs") is { } fixedPairs ? int.Parse(fixedPairs, CultureInfo.InvariantCulture) : args[0] == "simulate" ? 8 : (int?)null, Number("edge", 0.2));
                var most = Math.Max(1, (int)Number("most", 60));
                (double, double)? proof = Text("risk") is { } risk ? (double.Parse(risk, CultureInfo.InvariantCulture), Number("miss", 0.1)) : null;
                Done();
                Say($"{mode.Name}, build {play._build}: A = {a.Name}, B = {b.Name}, unlike in {Unlike(a, b)}");
                var verdict = play.Series("duel", a, b, pairs ?? most, pairs is null ? edge : null, proof);
                Say(verdict switch { Verdict.Better => "A is better", Verdict.NotBetter when proof is not null => "A is not better", Verdict.NotBetter => "A is worse", _ => "no clear difference" });
                return 0;
            }
            if (args[0] == "meet")
            {
                var (count, results) = (int.Parse(Text("meetings") ?? throw new ArgumentException("--meetings is missing"), CultureInfo.InvariantCulture), Text("results") ?? throw new ArgumentException("--results is missing"));
                var meetings = Enumerable.Range(0, count).Select(i => (A: Profile($"{i}a"), B: Profile($"{i}b"))).ToList();
                Done();
                foreach (var (a, b) in meetings) Fit(a, b);
                play.Meet(meetings, results);
                return 0;
            }
            var basis = Text("base") ?? "hard";
            var start = Profile(basis);
            var knobs = Knob.Of((Text("settings") ?? "TeamEngage,TeamKeep,TeamLeave,TeamStay,TeamJoin").Split(',', StringSplitOptions.TrimEntries));
            var plan = new SearchPlan
            {
                Explore = (int)Number("explore", 24), Confirm = (int)Number("confirm", 60), Edge = Number("edge", 0.2), Reach = Number("reach", 0.2),
                Rounds = (int)Number("rounds", 12), Seed = play._series,
            };
            var (control, write) = ((int)Number("control", 40), Text("write"));
            Done();
            Say($"{mode.Name}, build {play._build}: tuning {string.Join(", ", knobs.Select(k => k.Name))} of '{basis}', {play._known.Count} games in the journal");
            var found = SelfPlaySearch.Run(start, knobs, plan, play.SearchDuel, Say);
            Say($"search over: {found.Kept} steps kept in {found.Pairs} pairs; {SelfPlaySearch.Differences(start, found.Best, knobs)}");
            if (found.Kept == 0) return 0;
            Say($"control: {control} pairs of draws the search never saw, against the start");
            if (play.Series("control", found.Best, start, control, null) != Verdict.Better)
            {
                Say("NOT CONFIRMED on the control draws: the start's settings stay");
                return 0;
            }
            // Winning against itself may be no more than a way round its own faults: the new settings must hold against another player too.
            var stranger = start with { TeamMind = false };
            Say($"stranger: the new settings and the start's each play {control} pairs of the same draws against bots without a team's mind");
            var gains = play.Pairs("control", 0, Enumerable.Repeat((found.Best, stranger), control)).Select(ScoreOf).ToList()
                .Zip(play.Pairs("control", 0, Enumerable.Repeat((start, stranger), control)).Select(ScoreOf).ToList(), (now, before) => now - before).OfType<double>().ToList();
            var (low, high) = SelfPlayStatistics.Interval(gains);
            Say($"stranger: {gains.Count} draws, the new settings score {F(SelfPlayStatistics.Mean(gains))} more than the start's (95 %: {F(low)} to {F(high)})");
            if (SelfPlayStatistics.Mean(gains) < 0.0)
            {
                Say("NOT CONFIRMED against another player: the start's settings stay");
                return 0;
            }
            var changes = new JsonObject();
            foreach (var knob in knobs.Where(k => k.Value(start) != k.Value(found.Best))) changes[knob.Name] = knob.Value(found.Best);
            Say("Before keeping it, say what each change does in a real situation and whether a good player would do the same (150/tools/selfplay/README.md)");
            Say($"CONFIRMED: \"{basis}@{mode.Name}\": {changes.ToJsonString()}");
            if (write is not null) Write(write, $"{basis}@{mode.Name}", changes);
            return 0;
        }
        catch (InvalidOperationException exception)
        {
            Console.Error.WriteLine("match " + args[0] + " stopped: " + exception.Message);
            return 3;
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException)
        {
            Console.Error.WriteLine("match " + args[0] + ": " + exception.Message);
            Console.Error.WriteLine(Usage);
            return 1;
        }
    }

    /// <summary>The settings self-play may change, as judge/evolve.py reads them.</summary>
    private static string Knobs(BotTuning at)
    {
        var all = new JsonObject();
        foreach (var knob in Knob.Of()) all[knob.Name] = new JsonObject { ["min"] = knob.Min, ["max"] = knob.Max, ["value"] = knob.Value(at) };
        return all.ToJsonString();
    }

    /// <summary>Two versions that meet to be learned from differ in settings self-play may change, inside their ranges, and in what was learned: a person's limits are no way to win.</summary>
    public static void Fit(BotTuning a, BotTuning b)
    {
        var knobs = Knob.Of();
        var open = knobs.Select(k => k.Name).Append(nameof(BotTuning.Advice)).ToHashSet();
        var (x, y) = (Plain(a, ""), Plain(b, ""));
        if (x.Where(p => p.Value?.ToJsonString() != y[p.Key]?.ToJsonString()).Select(p => p.Key).FirstOrDefault(name => !open.Contains(name)) is { } closed)
            throw new ArgumentException($"{a.Name} and {b.Name} differ in {closed}, which is not a setting self-play may change");
        foreach (var t in new[] { a, b })
        {
            if (knobs.FirstOrDefault(k => k.Value(a) != k.Value(b) && k.Share(t) is < -1e-9 or > 1.0 + 1e-9) is { } outside) throw new ArgumentException($"{t.Name}: {outside.Name} is outside its range ({outside.Value(t).ToString(CultureInfo.InvariantCulture)})");
            if (!Knob.Sound(t)) throw new ArgumentException($"{t.Name}: the settings contradict each other");
        }
    }

    /// <summary>
    /// One pair for each meeting, the i-th on draw i of the search's set, told in <paramref name="results"/> in that order as they end: A's score in both games and in the
    /// mean, or none for a pair a crash spoiled.
    /// </summary>
    private void Meet(IReadOnlyList<(BotTuning A, BotTuning B)> meetings, string results)
    {
        using var file = new StreamWriter(results, false, new UTF8Encoding(false)) { AutoFlush = true };
        var index = 0;
        foreach (var pair in Pairs("search", 0, meetings))
        {
            if (_crashes >= 10 && _crashes * 5 > _played) throw new InvalidOperationException($"{_crashes} of {_played} games crashed");
            var score = ScoreOf(pair);
            file.WriteLine(new JsonObject
            {
                ["meeting"] = index, ["build"] = _build, ["score"] = score is { } mean ? Math.Round(mean, 4) : null, ["first"] = Math.Round(pair.First.Score, 4), ["second"] = Math.Round(pair.Second.Score, 4),
                ["wins"] = (pair.First.AWon == true ? 1 : 0) + (pair.Second.AWon == true ? 1 : 0), ["losses"] = (pair.First.AWon == false ? 1 : 0) + (pair.Second.AWon == false ? 1 : 0),
            }.ToJsonString());
            Say($"meeting {++index} of {meetings.Count}: {(score is { } said ? F(said) : "crashed")}");
        }
    }

    private static string Unlike(BotTuning a, BotTuning b)
    {
        var (x, y) = (Plain(a, ""), Plain(b, ""));
        var names = x.Where(p => p.Value?.ToJsonString() != y[p.Key]?.ToJsonString()).Select(p => p.Key).ToList();
        return names.Count == 0 ? "nothing" : string.Join(", ", names);
    }

    /// <summary>Adds the confirmed settings to a tuning file, leaving the rest of it as it is.</summary>
    private static void Write(string file, string profile, JsonObject changes)
    {
        var root = File.Exists(file) ? JsonNode.Parse(File.ReadAllText(file))!.AsObject() : new JsonObject();
        if (root["profiles"] is not JsonObject profiles) root["profiles"] = profiles = new JsonObject();
        if (profiles[profile] is not JsonObject own) profiles[profile] = own = new JsonObject();
        foreach (var (name, value) in changes) own[name] = value?.DeepClone();
        File.WriteAllText(file, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
    }
}
