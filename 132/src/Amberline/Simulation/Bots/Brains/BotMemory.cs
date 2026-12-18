using System.Text.Json;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT SUNDIAL (Amber Classic, owner, 18 December 2026): what the bots learned, kept from game to game in <c>bots-memory.json</c> (the
/// platform's data folder, beside bots-tuning.json). Four parts, each merged into the file at every report (each minute and at the end)
/// with only what this game added since its last save, several games running at once:
/// <list type="bullet">
/// <item><b>Attacks</b>: per champion and items ("Jax|1001,3057"), what its attacks dealt on heroes against its prediction (factor,
/// attacks; 300 at most).</item>
/// <item><b>Engage</b>: per champion, kind and situation, and per lane duel ("Jax|vs|Renekton"), engagements judged good, bad or neither
/// on their outcome; 400 at most (older ones weigh less as newer come).</item>
/// <item><b>Cells</b>: per map, team and 1000-unit square, seconds the bots stood there and their deaths there (36000 s at most).</item>
/// <item><b>Farm</b>: per champion and lane spacing (0.7, 1, 1.3 times its usual distance behind its wave), laning seconds, minions and
/// deaths.</item>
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
        public Dictionary<string, Cell> Farm { get; set; } = new(StringComparer.Ordinal);
    }

    private readonly Store _known;
    private readonly Store _pending = new();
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

    // --- spacing behind the wave ---

    public static readonly double[] Spacings = [0.7, 1.0, 1.3];

    public static string FarmKey(string champion, double spacing) => $"{champion}|{spacing:0.0}";

    public void Farmed(string key, double seconds, int minions, int deaths)
    {
        lock (_gate)
        {
            var add = new Cell(seconds, deaths, minions);
            _known.Farm[key] = Add(_known.Farm.GetValueOrDefault(key), add);
            _pending.Farm[key] = Add(_pending.Farm.GetValueOrDefault(key), add, capped: false);
        }
    }

    /// <summary>
    /// The spacing a champion farms at this game: one tried less than 20 minutes in lane first (the least tried), else the best: minions a
    /// minute, a death counted as 12 minions (the two waves it misses).
    /// </summary>
    public double Spacing(string champion)
    {
        lock (_gate)
        {
            var tried = Spacings.Select(s => (s, _known.Farm.GetValueOrDefault(FarmKey(champion, s)))).ToList();
            var young = tried.Where(t => (t.Item2?.Seconds ?? 0.0) < 1200.0).OrderBy(t => t.Item2?.Seconds ?? 0.0).ToList();
            if (young.Count > 0) return young[0].s;
            return tried.OrderByDescending(t => (t.Item2!.Minions - 2.0 * t.Item2.Deaths * 6.0) / (t.Item2.Seconds / 60.0)).First().s;
        }
    }

    public Cell? Farming(string key)
    {
        lock (_gate) return _known.Farm.GetValueOrDefault(key);
    }

    // --- the file ---

    /// <summary>Merges this game's new learning into the file as it stands now.</summary>
    public void Save()
    {
        lock (_gate)
        {
            if (Path is null) return;
            if (_pending.Attacks.Count + _pending.Engage.Count + _pending.Cells.Count + _pending.Farm.Count == 0) return;
            try
            {
                var file = Read(Path);
                foreach (var (key, entry) in _pending.Attacks) file.Attacks[key] = Merge(file.Attacks.GetValueOrDefault(key), entry.Factor, entry.Samples);
                foreach (var (key, tally) in _pending.Engage) file.Engage[key] = Add(file.Engage.GetValueOrDefault(key), tally);
                foreach (var (key, cell) in _pending.Cells) file.Cells[key] = Add(file.Cells.GetValueOrDefault(key), cell);
                foreach (var (key, cell) in _pending.Farm) file.Farm[key] = Add(file.Farm.GetValueOrDefault(key), cell);
                var temp = Path + "." + Environment.ProcessId + ".tmp";
                File.WriteAllText(temp, JsonSerializer.Serialize(file, new JsonSerializerOptions { WriteIndented = true }));
                File.Move(temp, Path, overwrite: true);
                _pending.Attacks.Clear();
                _pending.Engage.Clear();
                _pending.Cells.Clear();
                _pending.Farm.Clear();
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
            {
                // Kept for the next save.
            }
        }
    }

    private static Entry Merge(Entry? old, double factor, int samples)
    {
        if (old is null) return new Entry(factor, Math.Min(samples, MaxSamples));
        var total = old.Samples + samples;
        return new Entry(Math.Round((old.Factor * old.Samples + factor * samples) / total, 4), Math.Min(total, MaxSamples));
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
            store.Farm = new Dictionary<string, Cell>(store.Farm.Where(pair => pair.Value is { Seconds: >= 0, Deaths: >= 0, Minions: >= 0 }),
                StringComparer.Ordinal);
            return store;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return new Store();
        }
    }
}
