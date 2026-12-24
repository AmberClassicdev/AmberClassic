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
        if (old >= 0) return $"Anciens robots ({LevelNames[old]})";
        if (level < 0) return profile switch { "fairold" => "Anciens robots (sans triche)", "noaim" => "Nouveaux robots (sans but tenu)", _ => profile };
        return (mode == "rift" ? "Nouveaux robots" : "Robots") + $" ({LevelNames[level]})";
    }

    /// <summary>Which build of the robots a new match is played with.</summary>
    public static string Version(Settings set)
    {
        var updated = Update.Robots(set.Folder);
        if (updated > 0) return $"Robots : version {updated}, reçue par mise à jour.";
        var tool = set.Resolve(set.WatchTool);
        return File.Exists(tool) ? $"Robots : version posée sur ce PC, construite le {File.GetLastWriteTime(tool):dd/MM 'à' HH:mm}." : "";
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
    /// <summary>The match being prepared or shown, read from the tool's own line, so a match watched again is told as it was played.</summary>
    public Watched? Match { get; private set; }
    /// <summary>Where the tool stands, in the program's words.</summary>
    public string Step { get; private set; } = "";
    /// <summary>The match is computed and the game has been started.</summary>
    public bool Opened { get; private set; }

    private void Note(string line)
    {
        if (Regex.Match(line, @"^match (\S+), seed \d+: (\S+) \(blue\) (.+) against (\S+) \(purple\) (.+)$") is { Success: true } m)
            Match = new Watched("", DateTime.Now, m.Groups[1].Value, m.Groups[2].Value, m.Groups[4].Value, [.. m.Groups[3].Value.Split(' '), .. m.Groups[5].Value.Split(' ')]);
        else if (Regex.Match(line, @"^computing the match: (\d+) min") is { Success: true } done) Step = $"Calcul en cours : {done.Groups[1].Value} minutes de jeu calculées.";
        else if (line == "the game client is starting") (Step, Opened) = ("Le jeu s'ouvre.", true);
        else if (line.StartsWith("the game client closed", StringComparison.Ordinal)) Step = "Le jeu est fermé.";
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

    /// <summary>The matches computed to their end, the newest first: each can be watched again.</summary>
    public static List<Watched> Past(Settings set)
    {
        var list = new List<Watched>();
        if (Directory.Exists(Store(set)))
            foreach (var folder in Directory.EnumerateDirectories(Store(set)))
                try
                {
                    var file = Path.Combine(folder, "watch.json");
                    if (!File.Exists(file)) continue;
                    var o = JsonNode.Parse(File.ReadAllText(file))!;
                    list.Add(new Watched(folder, File.GetLastWriteTime(file), o["Mode"]!.GetValue<string>(), o["A"]!.GetValue<string>(), o["B"]!.GetValue<string>(), o["Roster"]!.AsArray().Select(n => n!.GetValue<string>()).ToArray()));
                }
                catch (Exception e) when (e is IOException or System.Text.Json.JsonException or InvalidOperationException or NullReferenceException) { }
        return list.OrderByDescending(w => w.When).ToList();
    }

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
        lock (_said) { _said.Clear(); Match = null; (Step, Opened) = ("La partie se prépare.", false); }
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

/// <summary>A match to watch: its folder, when it was computed, the bots of each team and the champions (the blue team, then the purple one).</summary>
public sealed record Watched(string Folder, DateTime When, string Mode, string A, string B, string[] Roster)
{
    public IEnumerable<string> Blue => Roster.Take(Roster.Length / 2);
    public IEnumerable<string> Purple => Roster.Skip(Roster.Length / 2);

    /// <summary>Who won, told only when asked for.</summary>
    public string Result()
    {
        try
        {
            var o = JsonNode.Parse(File.ReadAllText(Path.Combine(Folder, "match-result.json")))!;
            var winner = o["winner"]?.ToString() switch { "Order" => "Victoire de l'équipe bleue", "Chaos" => "Victoire de l'équipe violette", _ => "Pas de vainqueur" };
            return $"{winner} en {o["duration_seconds"]!.GetValue<double>() / 60:0} min. Éliminations : bleus {o["kills"]!["Order"]}, violets {o["kills"]!["Chaos"]}.";
        }
        catch (Exception e) when (e is IOException or System.Text.Json.JsonException or InvalidOperationException or NullReferenceException) { return "Le résultat de cette partie n'est pas lisible."; }
    }
}
