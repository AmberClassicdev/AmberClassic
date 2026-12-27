// The logic of the program, without any window: settings, the loop of the work folder, the program's own series, the score, the zip.
using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace PartiesRobots;

public sealed record Version(string Name, string Profile, JsonObject? Changes, string[] Maps);

/// <summary>reglages.json, the same file as the scripts' version.</summary>
public sealed class Settings
{
    public string Folder = "", Tool = "", Dotnet = "dotnet", Tuning = "", Keep = "", WorkFolder = "", Page = "";
    public string WatchTool = "", WatchClient = "", WatchTuning = "", WatchFolder = "";
    /// <summary>Where publications are read; "" in reglages.json: no update.</summary>
    public string UpdateAddress = "https://files.amberclassic.dev/parties-robots/";
    /// <summary>What "regarder" adds to or replaces in "environnement": its tool is another build, with its own scripts.</summary>
    public Dictionary<string, string> WatchEnvironment = new();
    public Dictionary<string, string> Environment = new();
    public int Jobs, Machine;
    public double MaxGB = 20, MinFreeGB = 15;
    public List<Version> Versions = new();

    public string Resolve(string path) => path.Length == 0 || Path.IsPathRooted(path) ? path : Path.GetFullPath(Path.Combine(Folder, path.Replace('\\', Path.DirectorySeparatorChar)));
    /// <summary>The whole work folder (the loop's), above the program's own.</summary>
    public string Work => WorkFolder.Length > 0 ? Resolve(WorkFolder) : Folder;

    public static Settings Load(string folder)
    {
        var file = Path.Combine(folder, "reglages.json");
        if (!File.Exists(file)) throw new InvalidOperationException($"Le fichier reglages.json manque dans {folder}.");
        var o = JsonNode.Parse(File.ReadAllText(file).Replace("{jeu}", GameKit.Folder.Replace('\\', '/')).Replace("{dossier}", Path.GetFullPath(Path.Combine(folder, "..")).Replace('\\', '/')))!.AsObject();
        string Text(JsonNode? n) => n?.ToString() ?? "";
        double Number(JsonNode? n, double otherwise) => double.TryParse(Text(n), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && v > 0 ? v : otherwise;
        var s = new Settings
        {
            Folder = folder, Tool = Text(o["outil"]), Tuning = Text(o["profils"]), Keep = Text(o["garder"]), WorkFolder = Text(o["dossier_travail"]), Page = Text(o["page"]),
            Jobs = (int)Number(o["parties_en_meme_temps"], 0), Machine = (int)Number(o["machine"], 0), MaxGB = Number(o["place_max_go"], 20), MinFreeGB = Number(o["place_libre_min_go"], 15),
        };
        if (Text(o["dotnet"]).Length > 0) s.Dotnet = Text(o["dotnet"]);
        if (o["mise_a_jour"] is { } address) s.UpdateAddress = Text(address);
        if (o["environnement"] is JsonObject env) foreach (var (k, v) in env) s.Environment[k] = Text(v);
        if (o["regarder"] is JsonObject watch)
        {
            (s.WatchTool, s.WatchClient, s.WatchTuning, s.WatchFolder) = (Text(watch["outil"]), Text(watch["client"]), Text(watch["profils"]), Text(watch["dossier"]));
            if (watch["environnement"] is JsonObject own) foreach (var (k, v) in own) s.WatchEnvironment[k] = Text(v);
        }
        foreach (var n in o["versions"]?.AsArray() ?? new JsonArray())
            s.Versions.Add(new Version(Text(n!["nom"]), Text(n["profil"]), n["changements"] is JsonObject { Count: > 0 } changes ? changes : null, (n["cartes"] as JsonArray)?.Select(Text).ToArray() ?? Array.Empty<string>()));
        if (s.Versions.Count < 2) throw new InvalidOperationException("reglages.json doit lister au moins deux versions de robots.");
        return s;
    }
}

public sealed record Game(int Seed, bool AIsOrder, bool Crashed, bool? AWon, double Minutes, string Build = "");

/// <summary>The finished games of a journal; only what is new is read. The tool appends while we read.</summary>
public sealed class Journal(string file)
{
    private long _offset;
    private readonly List<Game> _games = new();

    public IReadOnlyList<Game> Read()
    {
        if (!File.Exists(file)) return _games;
        using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        if (stream.Length < _offset) { _offset = 0; _games.Clear(); }
        stream.Position = _offset;
        var bytes = new byte[stream.Length - _offset];
        stream.ReadExactly(bytes);
        var end = Array.LastIndexOf(bytes, (byte)10);
        if (end < 0) return _games;
        _offset += end + 1;
        foreach (var line in Encoding.UTF8.GetString(bytes, 0, end).Split('\n'))
            try
            {
                if (JsonNode.Parse(line) is not JsonObject row || row["game"] is not JsonObject g) continue;
                _games.Add(new Game(row["seed"]!.GetValue<int>(), g["AIsOrder"]!.GetValue<bool>(), g["Outcome"]?.GetValue<string>() == "crash",
                    g["AWon"]?.GetValue<bool>(), g["Minutes"]!.GetValue<double>(), row["build"]?.GetValue<string>() ?? ""));
            }
            catch (Exception e) when (e is JsonException or InvalidOperationException or NullReferenceException or FormatException) { }
        return _games;
    }

    /// <summary>The finished games of the build that wrote last: a series that another build took up again was played again from its start.</summary>
    public List<Game> Latest() => Read() is { Count: > 0 } all ? all.Where(g => !g.Crashed && g.Build == all[^1].Build).ToList() : [];
}

public sealed record Summary(int Played, int Crashed, int WonA, int WonB, int Unfinished, int Pairs, double? Share, double? Margin, double? Minutes)
{
    /// <summary>The unit is a pair (same draw, sides swapped). Below 12 pairs, or while the margin holds 50 %, nothing is concluded.</summary>
    public static Summary Of(IReadOnlyList<Game> games)
    {
        var good = games.Where(g => !g.Crashed).ToList();
        var pairs = good.GroupBy(g => g.Seed).Where(p => p.Count() == 2).Select(p => p.Average(g => g.AWon is { } won ? won ? 1.0 : 0.0 : 0.5)).ToList();
        var over = good.Where(g => g.AWon is not null).ToList();
        double? share = null, margin = null;
        if (pairs.Count >= 2)
        {
            var mean = pairs.Average();
            var variance = Math.Max(0.15 * 0.15, pairs.Sum(v => (v - mean) * (v - mean)) / (pairs.Count - 1));
            (share, margin) = (mean, Student95(pairs.Count - 1) * Math.Sqrt(variance / pairs.Count));
        }
        return new Summary(good.Count, games.Count - good.Count, good.Count(g => g.AWon == true), good.Count(g => g.AWon == false), good.Count - over.Count,
            pairs.Count, share, margin, over.Count > 0 ? over.Average(g => g.Minutes) : null);
    }

    public const int EnoughPairs = 12;

    /// <summary>What the games prove, in a sentence.</summary>
    public string Verdict(string a, string b) =>
        Pairs < EnoughPairs || Share is not { } s || Margin is not { } m ? $"Trop tôt pour conclure : {Pairs} paire{(Pairs > 1 ? "s" : "")} de parties sur les {EnoughPairs} nécessaires."
        : s - m > 0.5 ? $"{a} : meilleurs. L'écart dépasse la marge d'erreur."
        : s + m < 0.5 ? $"{b} : meilleurs. L'écart dépasse la marge d'erreur."
        : "Pas de différence prouvée : l'écart tient dans la marge d'erreur.";

    public static double Student95(int freedom)
    {
        double[] small = [12.706, 4.303, 3.182, 2.776];
        if (freedom <= small.Length) return small[Math.Max(1, freedom) - 1];
        const double z = 1.959964;
        double n = freedom, z3 = z * z * z, z5 = z3 * z * z, z7 = z5 * z * z;
        return z + (z3 + z) / (4 * n) + (5 * z5 + 16 * z3 + 3 * z) / (96 * n * n) + (3 * z7 + 19 * z5 + 17 * z3 - 15 * z) / (384 * n * n * n);
    }
}

/// <summary>One series of the loop: a line of queue.txt (name | build | words of the tool | forever), or of the Linux package's file.txt (name | words | sans fin).</summary>
public sealed record LoopSeries(string Name, string Build, string Mode, string A, string B, int Pairs, bool Forever, bool Done);

/// <summary>The loop of the work folder (tools/selfplay/loop.ps1; on Linux linux/robots.py, with its own names), followed and driven through its own files; never started twice.</summary>
public static class Loop
{
    public const string StopName = "ARRETER les parties", ResumeName = "REPRENDRE les parties";

    private static string QueueFile(string work) => Path.Combine(work, Package.At(work) ? "file.txt" : "queue.txt");
    private static string LockFile(string work) => Path.Combine(work, Package.At(work) ? "verrou" : "loop.lock");
    private static string Results(string work) => Path.Combine(work, Package.At(work) ? "resultats" : "results");
    private static string LogFile(string work) => Path.Combine(Results(work), Package.At(work) ? "journal.txt" : "loop.log");

    public static bool Exists(string work) => File.Exists(QueueFile(work));

    /// <summary>
    /// The running loop holds loop.lock. After a "stop:" in loop.log the lock is not tried: a loop starting at that very moment would
    /// find it taken by us and give up. A new loop writes "start:" once it holds the lock, and is seen from then on.
    /// </summary>
    public static bool Running(string work)
    {
        if (LastEvent(work) is { What: "stop:" }) return false;
        var file = LockFile(work);
        if (!File.Exists(file)) return false;
        try { using var _ = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None); return false; }
        catch (IOException) { return true; }
        catch (UnauthorizedAccessException) { return true; }
    }

    /// <summary>Whether the queue is played to its end: the loop then waits for new lines, and says nothing meanwhile.</summary>
    public static bool Waiting(string work) => LastEvent(work) is not { What: "play" or "run" } && !Queue(work).Any(q => q.Forever || !q.Done);

    /// <summary>
    /// Since when nothing has come out of a loop that holds its lock, when that is too long: two minutes between two series, 25 while games are played. A console window
    /// with text selected in it holds the loop so.
    /// </summary>
    public static DateTime? Stuck(string work)
    {
        var log = LogFile(work);
        if (!File.Exists(log)) return null;
        var last = File.GetLastWriteTime(log);
        var happened = LastEvent(work);
        var playing = happened is { What: "play" };
        if (happened is { What: "run" } || Waiting(work)) return null;
        if (playing)
        {
            // A line of the queue that runs another program may keep no journal here: nothing can be said of it.
            var journal = Path.Combine(Results(work), happened!.Value.Name + ".jsonl");
            if (!File.Exists(journal)) return null;
            if (File.GetLastWriteTime(journal) is var written && written > last) last = written;
        }
        return DateTime.Now - last > TimeSpan.FromMinutes(playing || Package.At(work) ? 25 : 2) ? last : null;
    }

    private static string[] Lines(string file)
    {
        if (!File.Exists(file)) return [];
        using var reader = new StreamReader(new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
        return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    public static List<LoopSeries> Queue(string work) => Parse(work, Lines(QueueFile(work)));

    private static List<LoopSeries> Parse(string work, IEnumerable<string> lines)
    {
        var list = new List<LoopSeries>();
        var package = Package.At(work);
        foreach (var line in lines)
        {
            var part = line.Split('|', StringSplitOptions.TrimEntries);
            // The package has one build, and "python" where the other loop has "run".
            if (package && part.Length > 1) part = [part[0], "", part[1].StartsWith("python ", StringComparison.Ordinal) ? "run " : part[1], part.Length > 2 && part[2] == "sans fin" ? "forever" : ""];
            // "run" plays another program, such as the learning one: no series to count.
            if (line.StartsWith('#') || part.Length < 3 || part[2].StartsWith("run ", StringComparison.Ordinal)) continue;
            string Word(string name, string otherwise) => Regex.Match(part[2], $@"--{name}\s+(\S+)") is { Success: true } m ? m.Groups[1].Value : otherwise;
            var forever = part.Length > 3 && part[3] == "forever";
            list.Add(new LoopSeries(part[0], part[1], Word("mode", "rift"), Word("a", "hard"), Word("b", "hard"), int.Parse(Word("pairs", "8"), CultureInfo.InvariantCulture),
                forever, !forever && File.Exists(Path.Combine(Results(work), part[0] + (package ? ".fini" : ".done")))));
        }
        return list;
    }

    /// <summary>
    /// Series that were taken out of the queue and left games behind, the newest first. The queue alone says who played, so its lines are kept, as they are, in
    /// "file" the first time they are seen; a name used again for another series is told by its newest line.
    /// </summary>
    public static List<LoopSeries> Past(string work, string file)
    {
        static string NameOf(string line) => line.Split('|')[0].Trim();
        var now = Lines(QueueFile(work)).Where(l => !l.StartsWith('#') && l.Contains('|')).ToList();
        var kept = Lines(file).ToList();
        var fresh = now.Except(kept).ToList();
        if (fresh.Count > 0) File.AppendAllLines(file, fresh);
        var names = now.Select(NameOf).ToHashSet();
        var gone = kept.Where(l => !names.Contains(NameOf(l))).GroupBy(NameOf).Select(g => g.Last());
        return Parse(work, gone).Where(s => Journals(work, s).Any()).Reverse().ToList();
    }

    /// <summary>The series being played: the last "play" of loop.log with nothing said after that ends it.</summary>
    public static string? Current(string work) => LastEvent(work) is { What: "play" } last ? last.Name : null;

    /// <summary>Whether another program of the queue has the loop: on Linux, the learning.</summary>
    public static string? Program(string work) => LastEvent(work) is { What: "run" } last ? last.Name : null;

    private static (string What, string Name)? LastEvent(string work)
    {
        var package = Package.At(work);
        foreach (var line in Lines(LogFile(work)).Reverse())
            if (package)
            {
                if (Regex.Match(line, @"^\S+ \S+ (début|fini|ÉCHEC \d+ de|arrêt :|départ)[ ,]*([^:\s]*)") is not { Success: true } own) continue;
                var name = own.Groups[2].Value;
                var played = Lines(QueueFile(work)).Any(l => Regex.IsMatch(l, "^" + Regex.Escape(name) + @"\s*\|\s*(simulate|duel)\s"));
                return own.Groups[1].Value switch { "début" => (played ? "play" : "run", name), "fini" => ("done", name), "arrêt :" => ("stop:", ""), "départ" => ("start:", ""), _ => ("FAILED", name) };
            }
            else if (Regex.Match(line, @"^\S+ \S+ (play|run|done|FAILED|stop:|start:)\s*([^:\s]*)") is { Success: true } m)
                return (m.Groups[1].Value, m.Groups[2].Value);
        return null;
    }

    /// <summary>The names in results\ of one line of the queue (a "forever" one has a round number).</summary>
    public static IEnumerable<string> Journals(string work, LoopSeries s)
    {
        var results = Results(work);
        if (!Directory.Exists(results)) return [];
        return Directory.EnumerateFiles(results, "*.jsonl").Where(f =>
            Path.GetFileNameWithoutExtension(f) is var n && (n == s.Name || s.Forever && Regex.IsMatch(n, "^" + Regex.Escape(s.Name) + @"-\d+$"))).Order();
    }

    /// <summary>The double-click file of the work folder that does it, whatever its extension.</summary>
    public static string? Command(string work, string name) => Directory.Exists(work)
        ? Directory.EnumerateFiles(work, name + ".*").FirstOrDefault(f => Path.GetExtension(f).ToLowerInvariant() is ".cmd" or ".bat" or ".lnk") : null;
}

public sealed record Choice(string A, string B, string Mode, int Games, double Minutes, int Jobs, double Spent, int Robots = 0);

/// <summary>A series of the program's own: one run of "match duel", kept in its folder so that it can be taken up again.</summary>
public sealed class Session
{
    public Process Process = null!;
    public string Folder = "";
    public Choice Choice = null!;
    public Journal Journal = null!;
    public DateTime Started;
    public int PlayedBefore;

    public double SpentMinutes => Choice.Spent + (DateTime.Now - Started).TotalMinutes;
    public bool TimeOver => Choice.Games == 0 && SpentMinutes >= Choice.Minutes;

    public double? PerHour(Summary s)
    {
        var played = s.Played + s.Crashed - PlayedBefore;
        var hours = (DateTime.Now - Started).TotalHours;
        return played > 0 && hours > 0 ? played / hours : null;
    }

    public static Session Start(Settings set, Version a, Version b, string mode, int games, double minutes, int jobs, string? resume)
    {
        // A series keeps the robots it began with, whatever has been downloaded since.
        var robots = resume is null ? Update.Robots(set.Folder) : ReadChoice(resume)?.Robots ?? 0;
        var (tool, own) = Update.RobotsOf(set, robots);
        if (!File.Exists(tool)) throw new InvalidOperationException($"L'outil de parties est introuvable : {tool}");
        var folder = resume ?? Path.Combine(set.Folder, "parties", DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture));
        var temp = Path.Combine(folder, "tmp");
        Directory.CreateDirectory(temp);

        var profiles = new JsonObject();
        if (set.Tuning.Length > 0)
        {
            var file = set.Resolve(set.Tuning);
            if (!File.Exists(file)) throw new InvalidOperationException($"Le fichier des versions est introuvable : {file}");
            foreach (var (name, value) in JsonNode.Parse(File.ReadAllText(file))!["profiles"]!.AsObject()) profiles[name] = value!.DeepClone();
        }
        string Name(Version v, string own)
        {
            if (v.Changes is null) return v.Profile;
            var changes = v.Changes.DeepClone().AsObject();
            changes["base"] = v.Profile;
            profiles[own] = changes;
            return own;
        }
        var (nameA, nameB) = (Name(a, "versionA"), Name(b, "versionB"));
        var tuning = Path.Combine(folder, "versions.json");
        File.WriteAllText(tuning, new JsonObject { ["profiles"] = profiles }.ToJsonString());

        // Draws of its own for every series, and a range for every machine that has a number.
        var seriesFile = Path.Combine(folder, "serie.txt");
        var series = File.Exists(seriesFile) ? int.Parse(File.ReadAllText(seriesFile), CultureInfo.InvariantCulture)
            : set.Machine > 0 ? set.Machine * 100_000_000 + Random.Shared.Next(100_000_000) : Random.Shared.Next(10_000, 100_000_000);
        File.WriteAllText(seriesFile, series.ToString(CultureInfo.InvariantCulture));

        var journalFile = Path.Combine(folder, "parties.jsonl");
        var journal = new Journal(journalFile);
        var before = journal.Read().Count;
        var spent = 0.0;
        if (resume is not null)
        {
            File.Delete(Path.Combine(folder, "envoye"));
            spent = ReadChoice(folder)?.Spent ?? 0.0;
        }

        var start = new ProcessStartInfo { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = temp, RedirectStandardOutput = true, RedirectStandardError = true };
        if (tool.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
        {
            start.FileName = set.Dotnet == "dotnet" ? "dotnet" : set.Resolve(set.Dotnet);
            start.ArgumentList.Add(tool);
        }
        else start.FileName = tool;
        var pairs = games > 0 ? (games + 1) / 2 : 100_000;
        foreach (var word in new[] { "match", "duel", "--mode", mode, "--a", nameA, "--b", nameB, "--pairs", $"{pairs}", "--series", $"{series}",
            "--jobs", $"{jobs}", "--bot-tuning", tuning, "--journal", journalFile }) start.ArgumentList.Add(word);
        if (set.Keep.Length > 0)
        {
            start.ArgumentList.Add("--keep");
            start.ArgumentList.Add(set.Keep == "session" ? Path.Combine(folder, "apprentissage") : set.Resolve(set.Keep));
        }
        foreach (var (name, value) in set.Environment) start.Environment[name] = set.Resolve(value);
        foreach (var (name, value) in own) start.Environment[name] = value;
        start.Environment["TEMP"] = start.Environment["TMP"] = start.Environment["TMPDIR"] = temp;

        var session = new Session
        {
            Folder = folder, Journal = journal, Started = DateTime.Now, PlayedBefore = before,
            Choice = new Choice(a.Name, b.Name, mode, games > 0 ? pairs * 2 : 0, minutes, jobs, spent, robots),
        };
        var output = TextWriter.Synchronized(new StreamWriter(new FileStream(Path.Combine(folder, "outil.txt"), FileMode.Create, FileAccess.Write, FileShare.ReadWrite)) { AutoFlush = true });
        var errors = TextWriter.Synchronized(new StreamWriter(new FileStream(Path.Combine(folder, "erreurs.txt"), FileMode.Create, FileAccess.Write, FileShare.ReadWrite)) { AutoFlush = true });
        session.Process = new Process { StartInfo = start, EnableRaisingEvents = true };
        session.Process.OutputDataReceived += (_, e) => { if (e.Data is null) output.Dispose(); else output.WriteLine(e.Data); };
        session.Process.ErrorDataReceived += (_, e) => { if (e.Data is null) errors.Dispose(); else errors.WriteLine(e.Data); };
        session.Process.Start();
        session.Process.BeginOutputReadLine();
        session.Process.BeginErrorReadLine();
        try { session.Process.PriorityClass = ProcessPriorityClass.BelowNormal; } catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { }
        session.Save(false);
        return session;
    }

    /// <summary>Stops the tool and the games it started, nothing else.</summary>
    public void Stop(bool done)
    {
        if (!Process.HasExited)
        {
            Process.Kill(true);
            Process.WaitForExit(30000);
        }
        Save(done);
        try { Directory.Delete(Path.Combine(Folder, "tmp"), true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    public void Save(bool done)
    {
        File.WriteAllText(Path.Combine(Folder, "choix.json"), new JsonObject
        {
            ["a"] = Choice.A, ["b"] = Choice.B, ["mode"] = Choice.Mode, ["parties"] = Choice.Games, ["minutes"] = Choice.Minutes, ["en_meme_temps"] = Choice.Jobs, ["deja"] = SpentMinutes, ["robots"] = Choice.Robots,
        }.ToJsonString());
        if (done) File.WriteAllText(Path.Combine(Folder, "fini"), "");
    }

    public static Choice? ReadChoice(string folder)
    {
        var file = Path.Combine(folder, "choix.json");
        if (!File.Exists(file)) return null;
        try
        {
            var o = JsonNode.Parse(File.ReadAllText(file))!;
            return new Choice(o["a"]!.GetValue<string>(), o["b"]!.GetValue<string>(), o["mode"]!.GetValue<string>(), o["parties"]!.GetValue<int>(),
                o["minutes"]!.GetValue<double>(), o["en_meme_temps"]!.GetValue<int>(), o["deja"]!.GetValue<double>(), o["robots"]?.GetValue<int>() ?? 0);
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or NullReferenceException or FormatException) { return null; }
    }

    public static IEnumerable<string> Folders(Settings set)
    {
        var root = Path.Combine(set.Folder, "parties");
        return Directory.Exists(root) ? Directory.EnumerateDirectories(root).Order(StringComparer.Ordinal) : [];
    }

    /// <summary>The newest series that was stopped or cut off before its end.</summary>
    public static (string Folder, Choice Choice)? Unfinished(Settings set)
    {
        var last = Folders(set).LastOrDefault(f => File.Exists(Path.Combine(f, "choix.json")));
        return last is null || File.Exists(Path.Combine(last, "fini")) || ReadChoice(last) is not { } choice ? null : (last, choice);
    }
}

/// <summary>Room on the disk and the zip to send.</summary>
public static class Files
{
    public static double FolderGB(string folder)
    {
        var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
        long total = 0;
        foreach (var file in new DirectoryInfo(folder).EnumerateFiles("*", options))
            try { total += file.Length; } catch (IOException) { }
        return total / (double)(1L << 30);
    }

    /// <summary>Of the drive (Windows) or of the mount that holds the folder (SteamOS keeps /home apart from /).</summary>
    public static double FreeGB(string folder)
    {
        var full = Path.GetFullPath(folder);
        return new DriveInfo(OperatingSystem.IsWindows() ? Path.GetPathRoot(full)! : full).AvailableFreeSpace / (double)(1L << 30);
    }

    public static string? SpaceProblem(Settings set)
    {
        var size = FolderGB(set.Work);
        if (size > set.MaxGB) return $"le dossier occupe {size:0.0} Go (limite {set.MaxGB} Go)";
        var free = FreeGB(set.Work);
        return free < set.MinFreeGB ? $"il ne reste que {free:0.0} Go sur le disque (minimum {set.MinFreeGB} Go)" : null;
    }

    /// <summary>Paths, the user's and the machine's name never leave in the zip.</summary>
    public static string Hide(string text)
    {
        text = Regex.Replace(text, @"[A-Za-z]:(\\\\|\\|/)[^\r\n""'<>|]*", "<chemin>");
        text = Regex.Replace(text, @"/(home|Users|run/media)/[^\s""']*", "<chemin>");
        foreach (var word in new[] { Environment.UserName, Environment.MachineName })
            if (word.Length >= 3 && word is not ("deck" or "root")) text = text.Replace(word, "<masqué>", StringComparison.OrdinalIgnoreCase);
        return text;
    }

    private static string ReadShared(string file)
    {
        using var reader = new StreamReader(new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
        return reader.ReadToEnd();
    }

    /// <summary>The program's series not sent yet, and the loop's results. Null when there is nothing.</summary>
    public static string? SendZip(Settings set)
    {
        var sessions = Session.Folders(set).Where(f => File.Exists(Path.Combine(f, "parties.jsonl")) && !File.Exists(Path.Combine(f, "envoye"))).ToList();
        var results = Path.Combine(set.Work, "results");
        var loop = Loop.Exists(set.Work) && Directory.Exists(results)
            ? Directory.EnumerateFiles(results).Where(f => Path.GetExtension(f) is ".jsonl" or ".txt" or ".log").ToList() : new List<string>();
        if (sessions.Count == 0 && loop.Count == 0) return null;
        var folder = Directory.CreateDirectory(Path.Combine(set.Folder, "envois")).FullName;
        var zipFile = Path.Combine(folder, $"resultats-{DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture)}.zip");
        using (var zip = ZipFile.Open(zipFile, ZipArchiveMode.Create))
        {
            void Text(string name, string file)
            {
                using var writer = new StreamWriter(zip.CreateEntry(name, CompressionLevel.Optimal).Open());
                writer.Write(Hide(ReadShared(file)));
            }
            foreach (var session in sessions)
            {
                var name = Path.GetFileName(session);
                foreach (var file in new[] { "parties.jsonl", "outil.txt", "erreurs.txt", "choix.json", "versions.json" })
                    if (File.Exists(Path.Combine(session, file))) Text($"{name}/{file}", Path.Combine(session, file));
                // The games in numbers hold champions and figures only: added as they are.
                var kept = Path.Combine(session, "apprentissage");
                if (Directory.Exists(kept))
                    foreach (var file in Directory.EnumerateFiles(kept)) zip.CreateEntryFromFile(file, $"{name}/apprentissage/{Path.GetFileName(file)}", CompressionLevel.NoCompression);
            }
            foreach (var file in loop) Text($"boucle/{Path.GetFileName(file)}", file);
        }
        foreach (var session in sessions) File.WriteAllText(Path.Combine(session, "envoye"), "");
        return zipFile;
    }
}
