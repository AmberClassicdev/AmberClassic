using System.Text.Json;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT SUNDIAL (Amber Classic, owner, 18 December 2026: "why does the learning start from zero? a solution?"): what the bots learned
/// about their attacks, kept from one game to the next in <c>bots-memory.json</c> (the platform's data folder, beside bots-tuning.json).
/// One entry per champion and set of items ("Jax|1001,3057,3078"): the factor its attacks dealt on heroes against its prediction and
/// the attacks it rests on (at most <see cref="MaxSamples"/>, so newer games keep weighing in). Each game server merges what it added
/// since its last save into the file as it stands then (several games run at once); a file it cannot read or write is left alone.
/// </summary>
public sealed class BotMemory
{
    public const int MaxSamples = 300;
    private readonly Dictionary<string, Entry> _entries = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _saved = new(StringComparer.Ordinal);

    public sealed record Entry(double Factor, int Samples);

    public string? Path { get; }

    public BotMemory(string? path)
    {
        Path = path;
        foreach (var (key, entry) in Read(path)) _entries[key] = entry;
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

    /// <summary>The champion and its items (finished and basic, consumables and wards aside), in order: the memory's key.</summary>
    public static string Key(string champion, IEnumerable<int> items) =>
        champion + "|" + string.Join(",", items.Where(item => item is > 1000 and not (>= 2000 and < 3000)).Order());

    public Entry? Get(string key) => _entries.TryGetValue(key, out var entry) && entry.Samples >= 3 ? entry : null;

    /// <summary>This game's learning for a key, its whole sample count so far (the part not saved yet is merged at the next save).</summary>
    public void Learn(string key, double factor, int samples)
    {
        var saved = _saved.TryGetValue(key, out var done) ? done : 0;
        var fresh = samples - saved;
        if (fresh <= 0) return;
        _entries[key] = Merge(_entries.TryGetValue(key, out var old) ? old : null, factor, fresh);
        _pending[key] = (factor, fresh + (_pending.TryGetValue(key, out var p) ? p.Samples : 0));
        _saved[key] = samples;
    }

    private readonly Dictionary<string, (double Factor, int Samples)> _pending = new(StringComparer.Ordinal);

    /// <summary>Merges this game's new samples into the file as it stands now.</summary>
    public void Save()
    {
        if (Path is null || _pending.Count == 0) return;
        try
        {
            var file = Read(Path);
            foreach (var (key, (factor, samples)) in _pending)
                file[key] = Merge(file.TryGetValue(key, out var old) ? old : null, factor, samples);
            var temp = Path + "." + Environment.ProcessId + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(file, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, Path, overwrite: true);
            _pending.Clear();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            // Kept for the next save.
        }
    }

    private static Entry Merge(Entry? old, double factor, int samples)
    {
        if (old is null) return new Entry(factor, Math.Min(samples, MaxSamples));
        var total = old.Samples + samples;
        var merged = (old.Factor * old.Samples + factor * samples) / total;
        return new Entry(Math.Round(merged, 4), Math.Min(total, MaxSamples));
    }

    private static Dictionary<string, Entry> Read(string? path)
    {
        try
        {
            if (path is null || !File.Exists(path)) return new Dictionary<string, Entry>(StringComparer.Ordinal);
            return JsonSerializer.Deserialize<Dictionary<string, Entry>>(File.ReadAllText(path)) is { } read
                ? new Dictionary<string, Entry>(read.Where(pair => pair.Value is { Samples: > 0 } entry && double.IsFinite(entry.Factor) &&
                    entry.Factor is >= 0.3 and <= 4.0), StringComparer.Ordinal)
                : new Dictionary<string, Entry>(StringComparer.Ordinal);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return new Dictionary<string, Entry>(StringComparer.Ordinal);
        }
    }
}
