// Watching a match of bots in the 1.0.0.150 client: the tool's "match watch".
using System.Diagnostics;
using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace PartiesRobots;

public sealed class Watch
{
    private Process? _process;
    private readonly Queue<string> _said = new();

    /// <summary>The profiles of the bots from before the rework, one per level: the built-in numbers without what the rework adds on the Rift.</summary>
    private static readonly string[] Levels = ["hard", "normal", "easy"], OldLevels = ["old", "oldnormal", "oldeasy"];
    private static readonly string[] LevelNames = ["difficile", "normal", "facile"];

    /// <summary>The tool's profile for a team. Off the Rift the rework changes nothing, so there is one kind of bot only.</summary>
    public static string Profile(string mode, bool old, int level) => old && mode == "rift" ? OldLevels[level] : Levels[level];

    /// <summary>A team's bots in the program's words.</summary>
    public static string Who(string mode, string profile)
    {
        var (old, level) = (Array.IndexOf(OldLevels, profile), Array.IndexOf(Levels, profile));
        if (old >= 0) return $"anciens robots, {LevelNames[old]}";
        if (level < 0) return profile;
        return (mode == "rift" ? "nouveaux robots (refonte), " : "robots d'avant la refonte, ") + LevelNames[level];
    }

    /// <summary>Which build of the robots a new match is played with.</summary>
    public static string Version(Settings set)
    {
        var updated = Update.Robots(set.Folder);
        if (updated > 0) return $"Version des robots : mise à jour n° {updated}.";
        var tool = set.Resolve(set.WatchTool);
        return File.Exists(tool) ? $"Version des robots : celle posée sur ce PC, construite le {File.GetLastWriteTime(tool):dd/MM 'à' HH:mm}." : "";
    }

    /// <summary>reglages.json's profiles, if any, and the old bots'; written beside the watched matches.</summary>
    private static string Tuning(Settings set)
    {
        var profiles = set.WatchTuning.Length > 0 ? JsonNode.Parse(File.ReadAllText(set.Resolve(set.WatchTuning)))!["profiles"]!.DeepClone().AsObject() : new JsonObject();
        for (var i = 0; i < Levels.Length; i++) profiles[OldLevels[i]] = new JsonObject { ["base"] = Levels[i] };
        var file = Path.Combine(Directory.CreateDirectory(Store(set)).FullName, "profils.json");
        File.WriteAllText(file, new JsonObject { ["profiles"] = profiles }.ToJsonString());
        return file;
    }

    public bool Running => _process is { HasExited: false };
    public int? ExitCode => _process is { HasExited: true } p ? p.ExitCode : null;
    /// <summary>The tool's last lines, as they are: shown when it fails.</summary>
    public string Said { get { lock (_said) return string.Join(Environment.NewLine, _said); } }
    private string _teams = "", _step = "";

    /// <summary>What the tool says, in the program's words: the teams, then where it stands.</summary>
    public string Status
    {
        get
        {
            lock (_said) return string.Join("\n\n", new[] { _teams, _step }.Where(t => t.Length > 0));
        }
    }

    private void Note(string line)
    {
        // The profiles are read from the tool's own line, so a match watched again is told as it was played.
        if (Regex.Match(line, @"^match (\S+), seed \d+: (\S+) \(blue\) (.+) against (\S+) \(purple\) (.+)$") is { Success: true } m)
        {
            string Team(string side, int profile) => $"Équipe {side} : {Who(m.Groups[1].Value, m.Groups[profile].Value)}\n    {m.Groups[profile + 1].Value.Replace(" ", ", ")}";
            _teams = $"{Team("bleue", 2)}\n{Team("violette", 4)}";
        }
        else if (Regex.Match(line, @"^computing the match: (\d+) min") is { Success: true } done) _step = $"Calcul en cours : {done.Groups[1].Value} minutes de jeu calculées.";
        else if (line == "the game client is starting") _step = "Le jeu s'ouvre.";
        else if (line.StartsWith("the game client closed", StringComparison.Ordinal)) _step = "Le jeu est fermé. « Revoir la dernière » rejoue la même partie.";
    }

    /// <summary>Null when a match can be watched here, else why not.</summary>
    public static string? Problem(Settings set)
    {
        if (!OperatingSystem.IsWindows()) return "Regarder une partie n'est pas encore disponible sur cette console : il faudrait faire tourner le client du jeu avec Proton, ce qui n'a pas été essayé.";
        var updated = Update.Robots(set.Folder) > 0;
        if (!updated && set.WatchTool.Length == 0 || set.WatchClient.Length == 0) return "Le mode spectateur n'est pas encore réglé sur ce PC (section « regarder » de reglages.json).";
        if (!updated && !File.Exists(set.Resolve(set.WatchTool))) return $"Outil introuvable : {set.Resolve(set.WatchTool)}";
        if (!File.Exists(Path.Combine(set.Resolve(set.WatchClient), "League of Legends.exe"))) return $"Client du jeu introuvable : {set.Resolve(set.WatchClient)}";
        return null;
    }

    private static string Store(Settings set) => set.WatchFolder.Length > 0 ? set.Resolve(set.WatchFolder) : Path.Combine(set.Folder, "matchs-regardes");

    /// <summary>The last match that was computed to its end, to watch again.</summary>
    public static string? Last(Settings set) => Directory.Exists(Store(set))
        ? Directory.EnumerateDirectories(Store(set)).Where(f => File.Exists(Path.Combine(f, "watch.json"))).OrderBy(f => File.GetLastWriteTimeUtc(Path.Combine(f, "watch.json"))).LastOrDefault() : null;

    /// <param name="roster">The blue team then the purple one; null: drawn by the tool.</param>
    public void Start(Settings set, string? mode, string? a, string? b, IReadOnlyList<string>? roster, string? again)
    {
        var robots = Update.Robots(set.Folder);
        var (tool, own) = robots > 0 ? Update.RobotsOf(set, robots) : (set.Resolve(set.WatchTool), new Dictionary<string, string>());
        var start = new ProcessStartInfo { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = set.Folder };
        if (tool.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) { start.FileName = set.Dotnet == "dotnet" ? "dotnet" : set.Resolve(set.Dotnet); start.ArgumentList.Add(tool); }
        else start.FileName = tool;
        foreach (var word in new[] { "match", "watch", "--client", set.Resolve(set.WatchClient) }) start.ArgumentList.Add(word);
        void Add(string name, string value) { start.ArgumentList.Add(name); start.ArgumentList.Add(value); }
        if (again is not null) Add("--again", again);
        else
        {
            Add("--mode", mode!);
            Add("--a", a!);
            Add("--b", b!);
            Add("--bot-tuning", Tuning(set));
            if (roster is not null) Add("--roster", string.Join(',', roster));
            Add("--folder", Path.Combine(Store(set), DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture)));
        }
        foreach (var (name, value) in set.Environment.Concat(robots > 0 ? [] : set.WatchEnvironment)) start.Environment[name] = set.Resolve(value);
        foreach (var (name, value) in own) start.Environment[name] = value;
        lock (_said) { _said.Clear(); _teams = ""; _step = ""; }
        _process = new Process { StartInfo = start };
        void Hear(string? line)
        {
            if (line is null) return;
            lock (_said) { Note(line); _said.Enqueue(line); while (_said.Count > 6) _said.Dequeue(); }
        }
        _process.OutputDataReceived += (_, e) => Hear(e.Data);
        _process.ErrorDataReceived += (_, e) => Hear(e.Data);
        _process.Start();
        _process.BeginOutputReadLine();
        _process.BeginErrorReadLine();
    }

    /// <summary>Stops the computing, and the game if it was opened.</summary>
    public void Stop()
    {
        if (Running) _process!.Kill(true);
    }
}
