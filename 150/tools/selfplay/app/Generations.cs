// Which generation of the robots plays: "Gen 4 (difficile)". Numbers, what each one changes and the settings that play an earlier one again all
// come from generations.json, which every published robots package carries; nothing is guessed here.
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace PartiesRobots;

public sealed record Generation(int Number, string Name, string Change, JsonObject? Levels);

public sealed class Generations
{
    public static readonly string[] LevelNames = ["difficile", "normal", "facile"];
    private static readonly string[] Levels = ["hard", "normal", "easy"], OldLevels = ["old", "oldnormal", "oldeasy"];

    private readonly Dictionary<string, int> _builds = new(StringComparer.OrdinalIgnoreCase), _profiles = new();
    /// <summary>Settings under trial, which have no number yet, in words.</summary>
    private readonly Dictionary<string, string> _trials = new();
    /// <summary>The generation of the package's own robots; 0 without a file (nothing is numbered then).</summary>
    public int Package { get; }
    public List<Generation> All { get; } = new();

    /// <summary>The file of one robots package; without one, a file beside the program; without either, no number is shown.</summary>
    public static Generations Of(Settings set, int robots)
    {
        foreach (var folder in new[] { robots > 0 ? Update.RobotsFolder(set.Folder, robots) : "", set.Folder })
            if (folder.Length > 0 && File.Exists(Path.Combine(folder, "generations.json")))
                try { return new Generations(JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "generations.json")).Replace("{dossier}", set.Work.Replace('\\', '/')))!, set.Work); }
                catch (Exception e) when (e is IOException or JsonException or InvalidOperationException or NullReferenceException or FormatException) { }
        return new Generations(null, set.Work);
    }

    private Generations(JsonNode? file, string work)
    {
        if (file is null)
        {
            Package = 0;
            All.Add(new Generation(-1, "Anciens robots", "", new JsonObject(LevelNames.Select((n, i) => KeyValuePair.Create(n, (JsonNode?)new JsonObject { ["base"] = Levels[i] })))));
            All.Add(new Generation(0, "Nouveaux robots", "", null));
            return;
        }
        Package = file["robots"]!.GetValue<int>();
        foreach (var (profile, number) in file["reglages"]?.AsObject() ?? new JsonObject()) _profiles[profile] = number!.GetValue<int>();
        foreach (var g in file["generations"]!.AsArray())
        {
            var number = g!["numero"]!.GetValue<int>();
            // One that was learned plays with its file: without it here it is told, not played.
            var levels = g["niveaux"]?.AsObject();
            if (levels is not null && levels.Any(l => l.Value!["Advice"] is { } advice && !File.Exists(advice.GetValue<string>()))) levels = null;
            All.Add(new Generation(number, g["nom"]?.GetValue<string>() ?? $"Gen {number}", g["change"]!.GetValue<string>(), levels));
            foreach (var build in g["constructions"]?.AsArray() ?? new JsonArray()) _builds[build!.GetValue<string>()] = number;
        }
        foreach (var (profile, words) in file["essais"]?.AsObject() ?? new JsonObject()) _trials[profile] = words!.GetValue<string>();
        if (!PartiesRobots.Package.At(work)) return;
        // Those that the learning of this machine has found since, each with all its settings and what was learned.
        var folder = Path.Combine(work, "boucle");
        foreach (var kept in Directory.Exists(folder) ? Directory.GetFiles(folder, "gen-*-profile.json") : [])
        {
            var (number, advice) = (Regex.Match(Path.GetFileName(kept), @"^gen-(\d+)-profile\.json$") is { Success: true } m ? int.Parse(m.Groups[1].Value) : -1, "");
            if (number < 0 || All.Any(g => g.Number == number)) continue;
            advice = Path.Combine(folder, $"gen-{number}.json");
            // Half written: it is there the next time.
            try { Learned(number, JsonNode.Parse(File.ReadAllText(kept))!.AsObject(), advice); } catch (JsonException) { }
        }
        // One found by the learning of before, which kept no such file: the settings of the start.
        if (Learning.Read(work) is { } learned && Regex.Match(learned.Best, @"^Gen (\d+)$") is { Success: true } best && int.Parse(best.Groups[1].Value) is var last && All.All(g => g.Number != last))
        {
            var plain = Path.Combine(folder, "bots-choisis.json");
            var changes = File.Exists(plain) ? JsonNode.Parse(File.ReadAllText(plain))!.AsObject() : new JsonObject { ["base"] = "hard", ["FairEyes"] = true, ["DodgeReaction"] = 0.2 };
            foreach (var (name, value) in learned.Settings) changes[name] = value?.DeepClone();
            Learned(last, changes, learned.Advice);
        }
    }

    private void Learned(int number, JsonObject changes, string advice)
    {
        if (!File.Exists(advice)) return;
        changes["Advice"] = advice;
        All.Add(new Generation(number, $"Gen {number}", "Apprise sur ce PC, à partir des parties jouées.", new JsonObject { [LevelNames[0]] = changes }));
    }

    /// <summary>The generation of a build of the loop's queue, by its folder's name.</summary>
    public int? Build(string name) => _builds.TryGetValue(name, out var number) ? number : null;

    /// <summary>Those that this package can play: its own and the earlier ones that its settings bring back, the newest first.</summary>
    public List<Generation> Playable => All.Where(g => g.Number == Package || g.Levels is not null).OrderByDescending(g => g.Number).ToList();

    /// <summary>The package's own, the one that plays outside the Rift.</summary>
    public Generation Own => All.FirstOrDefault(g => g.Number == Package) ?? Playable[0];

    /// <summary>The levels a generation can be played at.</summary>
    public List<int> LevelsOf(Generation generation) => Enumerable.Range(0, 3).Where(i => generation.Number == Package || generation.Levels!.ContainsKey(LevelNames[i])).ToList();

    /// <summary>The tool's profile of a generation's level.</summary>
    public string Profile(Generation generation, int level) => generation.Number == Package ? Levels[level] : $"gen{generation.Number}-{LevelNames[level]}";

    /// <summary>The profiles that bring the earlier generations back, for the tool's --bot-tuning.</summary>
    public IEnumerable<(string Name, JsonObject Changes)> Profiles =>
        from g in All where g.Levels is not null && g.Number != Package from level in g.Levels select ($"gen{g.Number}-{level.Key}", level.Value!.DeepClone().AsObject());

    /// <summary>The same as versions for a series.</summary>
    public List<Version> Versions =>
        (from g in Playable from i in LevelsOf(g) let changes = g.Number == Package ? null : g.Levels![LevelNames[i]]!.DeepClone().AsObject()
         select new Version($"{g.Name} ({LevelNames[i]})", changes?["base"]!.GetValue<string>() ?? Levels[i], changes, g.Number == Package ? [] : ["rift"])).ToList();

    /// <summary>A team's bots in the program's words, for a match played with robots of generation "current". The generations differ on the Rift only.</summary>
    public string Who(string mode, string profile, int? current)
    {
        string Named(int? number, string otherwise) => number is { } n ? All.FirstOrDefault(g => g.Number == n)?.Name ?? $"Gen {n}" : otherwise;
        var (old, level) = (Array.IndexOf(OldLevels, profile), Array.IndexOf(Levels, profile));
        if (level >= 0) return $"{(mode == "rift" ? Named(current, "Nouveaux robots") : "Robots")} ({LevelNames[level]})";
        if (Regex.Match(profile, @"^gen(-?\d+)-(\S+)$") is { Success: true } m) return $"{Named(int.Parse(m.Groups[1].Value), "")} ({m.Groups[2].Value})";
        int? number = _profiles.TryGetValue(old >= 0 ? "old" : profile, out var own) ? own : null;
        if (old >= 0) return $"{Named(number, "Anciens robots")} ({LevelNames[old]})";
        if (_trials.TryGetValue(profile, out var trial)) return trial;
        return profile switch
        {
            "fairold" or "fair" => $"{Named(number, "Anciens robots")} (difficile, sans triche)",
            "noaim" => $"{Named(number, "Nouveaux robots")} (difficile)",
            _ => number is null ? profile : $"{Named(number, "")} (difficile)",
        };
    }

    /// <summary>Whether a profile stands for robots older than the generation "current".</summary>
    public bool Older(string profile, int? current)
    {
        if (profile.StartsWith("old", StringComparison.Ordinal) || profile == "fairold") return true;
        int? number = Regex.Match(profile, @"^gen(-?\d+)-") is { Success: true } m ? int.Parse(m.Groups[1].Value) : _profiles.TryGetValue(profile, out var own) ? own : null;
        return number < (current ?? int.MaxValue);
    }
}
