using System.Text.Json;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT SUNDIAL (Amber Classic, owner, 18 December 2026): what the bots learned, kept from game to game in <c>bots-memory.json</c> (the
/// platform's data folder, beside bots-tuning.json). Four parts, each merged into the file at every report (each minute and at the end)
/// with only what this game added since its last save, several games running at once:
/// <list type="bullet">
/// <item><b>Attacks</b>: per champion and items ("Jax|1001,3057"), what its attacks dealt on heroes against its prediction (factor,
/// attacks; 300 at most).</item>
/// <item><b>Engage</b>: per class or champion, kind and situation, and per lane duel ("Jax|vs|Renekton"), engagements judged good, bad
/// or neither on their outcome; 400 at most (older ones weigh less as newer come).</item>
/// <item><b>Cells</b>: per map, team and 1000-unit square, seconds the bots stood there and their avoidable deaths there (alone or
/// outnumbered; 36000 s at most).</item>
/// <item><b>Threat</b>: per kind of enemy hero (class, level band, person or bot), what it dealt in 3 s windows of fighting a bot
/// against the bots' threat estimate (300 windows at most).</item>
/// <item><b>Throws</b>: per aimed spell, distance and target moving or standing, the throws at heroes and the ones that hit.</item>
/// </list>
/// Owner's bounds ("bounded"): what is learned moves a setting by 30% at most, and only from 20 cases of the situation.
/// </summary>
public sealed class BotMemory
{
    public const int MaxSamples = 300;
    public const double MaxTally = 400.0, MaxSeconds = 36000.0, Bound = 0.3;
    public const int MinCases = 20;

    public sealed record Entry(double Factor, int Samples);
    public sealed record Tally(double N, double Good, double Bad);
    public sealed record Cell(double Seconds, double Deaths, double Minions);

    public sealed class Store
    {
        public Dictionary<string, Entry> Attacks { get; set; } = new(StringComparer.Ordinal);
        public Dictionary<string, Tally> Engage { get; set; } = new(StringComparer.Ordinal);
        public Dictionary<string, Cell> Cells { get; set; } = new(StringComparer.Ordinal);
        public Dictionary<string, Entry> Threat { get; set; } = new(StringComparer.Ordinal);
        /// <summary>Spell names compare without case: the game writes Lux's E as LuxLightStrikeKugel and as LuxLightstrikeKugel.</summary>
        public Dictionary<string, Tally> Throws { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    private readonly Store _known;
    private Store _pending = new();
    private readonly Dictionary<string, int> _saved = new(StringComparer.Ordinal);
    private readonly object _gate = new();

    public string? Path { get; }

    public BotMemory(string? path)
    {
        Path = path;
        _known = Read(path);
    }

    /// <summary>The memory file for a match: the folder holding bots-tuning.json, else the "data" folder above the match's log folder.</summary>
    public static string? Find(string? logFolder)
    {
        var directory = logFolder is null ? null : new DirectoryInfo(logFolder);
        for (var level = 0; directory is not null && level <= 6; level++, directory = directory.Parent)
            if (File.Exists(System.IO.Path.Combine(directory.FullName, "bots-tuning.json")) ||
                directory.Name.Equals("data", StringComparison.OrdinalIgnoreCase))
                return System.IO.Path.Combine(directory.FullName, "bots-memory.json");
        return null;
    }

    // --- attacks ---

    /// <summary>The champion and its items (finished and basic, consumables and wards aside), in order: the attacks' key.</summary>
    public static string Key(string champion, IEnumerable<int> items) =>
        champion + "|" + string.Join(",", items.Where(item => item is > 1000 and not (>= 2000 and < 3000)).Order());

    public Entry? Get(string key) => _known.Attacks.TryGetValue(key, out var entry) && entry.Samples >= 3 ? entry : null;

    /// <summary>This game's learning for a key, its whole sample count so far (the part not saved yet is merged at the next save).</summary>
    public void Learn(string key, double factor, int samples)
    {
        lock (_gate)
        {
            var fresh = samples - (_saved.TryGetValue(key, out var done) ? done : 0);
            if (fresh <= 0) return;
            _known.Attacks[key] = Merge(_known.Attacks.GetValueOrDefault(key), factor, fresh);
            var pending = _pending.Attacks.GetValueOrDefault(key);
            _pending.Attacks[key] = new Entry(factor, fresh + (pending?.Samples ?? 0));
            _saved[key] = samples;
        }
    }

    // --- engagements and duels ---

    /// <summary>An engagement's outcome: good (a kill, or it took a sixth more of the hero's health than it lost), bad (it died, or the
    /// other way), or neither.</summary>
    public void Judge(string key, bool good, bool bad)
    {
        lock (_gate)
        {
            var add = new Tally(1, good ? 1 : 0, bad ? 1 : 0);
            _known.Engage[key] = Add(_known.Engage.GetValueOrDefault(key), add);
            _pending.Engage[key] = Add(_pending.Engage.GetValueOrDefault(key), add, capped: false);
        }
    }

    /// <summary>
    /// How engagements of this kind went: 1 + 0.3 x (good - bad) / cases, from 20 cases; 1 before. Above 1 it goes in more readily,
    /// below more carefully.
    /// </summary>
    public double EngageFactor(string key)
    {
        lock (_gate)
            return _known.Engage.TryGetValue(key, out var t) && t.N >= MinCases ? 1.0 + Bound * Math.Clamp((t.Good - t.Bad) / t.N, -1.0, 1.0) : 1.0;
    }

    public Tally? Engagements(string key)
    {
        lock (_gate) return _known.Engage.GetValueOrDefault(key);
    }

    // --- the map's deaths ---

    public static string CellKey(int map, string team, double x, double z) => $"{map}|{team}|{(int)Math.Floor(x / 1000.0)}|{(int)Math.Floor(z / 1000.0)}";

    private Dictionary<string, (double Seconds, double Deaths)>? _totals;

    public void Stood(string cell, double seconds, int deaths)
    {
        lock (_gate)
        {
            var add = new Cell(seconds, deaths, 0);
            _known.Cells[cell] = Add(_known.Cells.GetValueOrDefault(cell), add);
            _pending.Cells[cell] = Add(_pending.Cells.GetValueOrDefault(cell), add, capped: false);
            if (_totals is not null)
            {
                var side = cell[..(cell.IndexOf('|', cell.IndexOf('|') + 1) + 1)];
                var sum = _totals.GetValueOrDefault(side);
                _totals[side] = (sum.Seconds + seconds, sum.Deaths + deaths);
            }
        }
    }

    private (double Seconds, double Deaths) Totals(string prefix)
    {
        if (_totals is null)
        {
            _totals = new Dictionary<string, (double, double)>(StringComparer.Ordinal);
            foreach (var (key, cell) in _known.Cells)
            {
                var side = key[..(key.IndexOf('|', key.IndexOf('|') + 1) + 1)];
                var sum = _totals.GetValueOrDefault(side);
                _totals[side] = (sum.Item1 + cell.Seconds, sum.Item2 + cell.Deaths);
            }
        }
        return _totals.GetValueOrDefault(prefix);
    }

    /// <summary>
    /// How deadly a square is for its team's bots: its deaths a minute against the map's (same map and team), as 1 + 0.3 x the gap
    /// (bounded to 0.7-1.3); 1 under 20 deaths on the map or 10 minutes stood in the square.
    /// </summary>
    public double Danger(int map, string team, double x, double z)
    {
        lock (_gate)
        {
            var (seconds, deaths) = Totals($"{map}|{team}|");
            if (deaths < MinCases || seconds <= 0.0) return 1.0;
            if (!_known.Cells.TryGetValue(CellKey(map, team, x, z), out var here) || here.Seconds < 600.0) return 1.0;
            var gap = here.Deaths / here.Seconds / (deaths / seconds) - 1.0;
            return 1.0 + Bound * Math.Clamp(gap, -1.0, 1.0);
        }
    }

    // --- the enemies' damage on it ---

    /// <summary>The kind of enemy hero a threat is learned for: its class, level band (1-5, 6-10, 11-18) and person or bot.</summary>
    public static string ThreatKey(string? @class, int level, bool human) =>
        $"{@class ?? "Fighter"}|{(level <= 5 ? "1-5" : level <= 10 ? "6-10" : "11-18")}|{(human ? "person" : "bot")}";

    /// <summary>A window of 3 s in which an enemy hero hit a bot: what it dealt against what the bots' threat estimate gave for it.</summary>
    public void Threatened(string key, double ratio)
    {
        lock (_gate)
        {
            ratio = Math.Clamp(ratio, 0.2, 5.0);
            _known.Threat[key] = Merge(_known.Threat.GetValueOrDefault(key), ratio, 1);
            var pending = _pending.Threat.GetValueOrDefault(key);
            _pending.Threat[key] = pending is null ? new Entry(ratio, 1) : Merge(pending, ratio, 1, cap: int.MaxValue);
        }
    }

    /// <summary>
    /// How far the threat estimate is from what heroes of this kind really dealt when they fought a bot: the average ratio from 20
    /// windows, kept to 0.5-2 (a measurement, not a behaviour: wider than the 30% of the learned settings); 1 before.
    /// </summary>
    public double ThreatFactor(string key)
    {
        lock (_gate)
            return _known.Threat.TryGetValue(key, out var e) && e.Samples >= MinCases ? Math.Clamp(e.Factor, 0.5, 2.0) : 1.0;
    }

    // --- its aimed spells ---

    /// <summary>An aimed spell's key: the spell, the distance (under 600, 600-900, beyond) and the target moving or standing.</summary>
    public static string ThrowKey(string spell, double distance, bool moving) =>
        $"{spell}|{(distance < 600.0 ? "near" : distance < 900.0 ? "mid" : "far")}|{(moving ? "moving" : "still")}";

    public void Thrown(string key, bool hit)
    {
        lock (_gate)
        {
            var add = new Tally(1, hit ? 1 : 0, hit ? 0 : 1);
            _known.Throws[key] = Add(_known.Throws.GetValueOrDefault(key), add);
            _pending.Throws[key] = Add(_pending.Throws.GetValueOrDefault(key), add, capped: false);
        }
    }

    /// <summary>The share of these throws that hit a hero, from 20 throws; null before.</summary>
    public double? HitRate(string key)
    {
        lock (_gate)
            return _known.Throws.TryGetValue(key, out var t) && t.N >= MinCases ? t.Good / t.N : null;
    }

    public Tally? Throws(string key)
    {
        lock (_gate) return _known.Throws.GetValueOrDefault(key);
    }

    // --- the file ---

    // Held for the whole read, merge and write; _gate, which the match's thread takes, only while the learning changes hands.
    private readonly object _fileGate = new();
    private Task _saving = Task.CompletedTask;

    /// <summary>
    /// <see cref="Save"/> away from the match's thread (server time, 22 December 2026: with the server's 577 KB file the merge took 13 to 16 ms
    /// of one step here, each minute, and the server is slower). One at a time: while one runs, the new learning waits for the next.
    /// </summary>
    public Task SaveInBackground()
    {
        if (_saving.IsCompleted) _saving = Task.Run(Save);
        return _saving;
    }

    /// <summary>Merges this game's new learning into the file as it stands now; returns once it is written, after any save already running.</summary>
    public void Save()
    {
        if (Path is null) return;
        lock (_fileGate)
        {
            Store fresh;
            lock (_gate)
            {
                fresh = _pending;
                if (fresh.Attacks.Count + fresh.Engage.Count + fresh.Cells.Count + fresh.Threat.Count + fresh.Throws.Count == 0) return;
                _pending = new Store();
            }
            try
            {
                var file = Read(Path);
                foreach (var (key, entry) in fresh.Attacks) file.Attacks[key] = Merge(file.Attacks.GetValueOrDefault(key), entry.Factor, entry.Samples);
                foreach (var (key, tally) in fresh.Engage) file.Engage[key] = Add(file.Engage.GetValueOrDefault(key), tally);
                foreach (var (key, cell) in fresh.Cells) file.Cells[key] = Add(file.Cells.GetValueOrDefault(key), cell);
                foreach (var (key, entry) in fresh.Threat) file.Threat[key] = Merge(file.Threat.GetValueOrDefault(key), entry.Factor, entry.Samples);
                foreach (var (key, tally) in fresh.Throws) file.Throws[key] = Add(file.Throws.GetValueOrDefault(key), tally);
                var temp = Path + "." + Environment.ProcessId + ".tmp";
                File.WriteAllText(temp, JsonSerializer.Serialize(file, new JsonSerializerOptions { WriteIndented = true }));
                File.Move(temp, Path, overwrite: true);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
            {
                KeepForNextSave(fresh);
            }
        }
    }

    /// <summary>A save that failed: its learning goes back with what was learned meanwhile.</summary>
    private void KeepForNextSave(Store fresh)
    {
        lock (_gate)
        {
            // An attack entry carries the game's latest factor, so the one learned meanwhile wins (Learn).
            foreach (var (key, entry) in fresh.Attacks)
                _pending.Attacks[key] = _pending.Attacks.GetValueOrDefault(key) is { } newer ? new Entry(newer.Factor, newer.Samples + entry.Samples) : entry;
            foreach (var (key, tally) in fresh.Engage) _pending.Engage[key] = Add(_pending.Engage.GetValueOrDefault(key), tally, capped: false);
            foreach (var (key, cell) in fresh.Cells) _pending.Cells[key] = Add(_pending.Cells.GetValueOrDefault(key), cell, capped: false);
            foreach (var (key, entry) in fresh.Threat)
                _pending.Threat[key] = Merge(_pending.Threat.GetValueOrDefault(key), entry.Factor, entry.Samples, cap: int.MaxValue);
            foreach (var (key, tally) in fresh.Throws) _pending.Throws[key] = Add(_pending.Throws.GetValueOrDefault(key), tally, capped: false);
        }
    }

    private static Entry Merge(Entry? old, double factor, int samples, int cap = MaxSamples)
    {
        if (old is null) return new Entry(factor, Math.Min(samples, cap));
        var total = old.Samples + samples;
        return new Entry(Math.Round((old.Factor * old.Samples + factor * samples) / total, 4), Math.Min(total, cap));
    }

    private static Tally Add(Tally? old, Tally add, bool capped = true)
    {
        var sum = old is null ? add : new Tally(old.N + add.N, old.Good + add.Good, old.Bad + add.Bad);
        if (!capped || sum.N <= MaxTally) return sum;
        var scale = MaxTally / sum.N;
        return new Tally(MaxTally, Math.Round(sum.Good * scale, 3), Math.Round(sum.Bad * scale, 3));
    }

    private static Cell Add(Cell? old, Cell add, bool capped = true)
    {
        var sum = old is null ? add : new Cell(old.Seconds + add.Seconds, old.Deaths + add.Deaths, old.Minions + add.Minions);
        if (!capped || sum.Seconds <= MaxSeconds) return sum;
        var scale = MaxSeconds / sum.Seconds;
        return new Cell(MaxSeconds, Math.Round(sum.Deaths * scale, 3), Math.Round(sum.Minions * scale, 3));
    }

    private static Store Read(string? path)
    {
        try
        {
            if (path is null || !File.Exists(path)) return new Store();
            var store = JsonSerializer.Deserialize<Store>(File.ReadAllText(path)) ?? new Store();
            store.Attacks = new Dictionary<string, Entry>(store.Attacks.Where(pair => pair.Value is { Samples: > 0 } entry &&
                double.IsFinite(entry.Factor) && entry.Factor is >= 0.3 and <= 4.0), StringComparer.Ordinal);
            store.Engage = new Dictionary<string, Tally>(store.Engage.Where(pair => pair.Value is { N: > 0 } t && t.Good >= 0 && t.Bad >= 0 &&
                t.Good + t.Bad <= t.N + 1e-6), StringComparer.Ordinal);
            store.Cells = new Dictionary<string, Cell>(store.Cells.Where(pair => pair.Value is { Seconds: >= 0, Deaths: >= 0 }), StringComparer.Ordinal);
            store.Threat = new Dictionary<string, Entry>(store.Threat.Where(pair => pair.Value is { Samples: > 0 } entry &&
                double.IsFinite(entry.Factor) && entry.Factor is >= 0.2 and <= 5.0), StringComparer.Ordinal);
            // A file written before may hold one spell under two spellings: added together.
            var throws = new Dictionary<string, Tally>(StringComparer.OrdinalIgnoreCase);
            foreach (var (key, t) in store.Throws)
                if (t is { N: > 0 } && t.Good >= 0 && t.Bad >= 0 && t.Good + t.Bad <= t.N + 1e-6)
                    throws[key] = Add(throws.GetValueOrDefault(key), t);
            store.Throws = throws;
            return store;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return new Store();
        }
    }
}
