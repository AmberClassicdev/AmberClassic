// The Linux package (tools/selfplay/linux): its series and its learning are played by robots.py, the game is installed and started by jeu.py.
// The window reads their files and calls them; both work without it.
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PartiesRobots;

public static class Package
{
    /// <summary>Whether a work folder is the Linux package's.</summary>
    public static bool At(string work) => File.Exists(Path.Combine(work, "robots.py"));

    public static ProcessStartInfo Script(string work, string name, params string[] words)
    {
        var start = new ProcessStartInfo("bash") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true, WorkingDirectory = work };
        start.ArgumentList.Add(Path.Combine(work, name));
        foreach (var word in words) start.ArgumentList.Add(word);
        return start;
    }

    /// <summary>What one of robots.py's commands answers, in its own words.</summary>
    public static async Task<string> Ask(string work, params string[] words)
    {
        using var process = Process.Start(Script(work, "robots.sh", words))!;
        process.StandardInput.Close();
        var (said, wrong) = (process.StandardOutput.ReadToEndAsync(), process.StandardError.ReadToEndAsync());
        await process.WaitForExitAsync();
        if (process.ExitCode != 0) throw new InvalidOperationException($"{(await wrong).Trim().Split('\n').Last()} {(await said).Trim()}".Trim());
        return (await said).Trim();
    }

    /// <summary>Games at once in the background; 0: chosen from the machine.</summary>
    public static int Jobs(string work)
    {
        try { return JsonNode.Parse(File.ReadAllText(Path.Combine(work, "reglages.json")))!["jobs"]!.GetValue<int>(); }
        catch (Exception e) when (e is IOException or JsonException or InvalidOperationException or NullReferenceException or FormatException) { return 0; }
    }
}

public sealed record Round(int Number, int Games, bool Kept, string Name);

/// <summary>Games won, lost and not over.</summary>
public sealed record Count(int Won, int Lost, int Open)
{
    public override string ToString() => $"{Won} gagnées, {Lost} perdues, {Open} sans vainqueur";
}

/// <summary>A trial version of the learning (state.json, "trials"): it becomes a generation only if it wins its duel, then holds against the bots of the start.</summary>
public sealed record Trial(int Number, int Round, string Against, string For, string State, Count? Duel, Count? Control, string? Generation)
{
    public bool Playing => State is "duel" or "control";

    public static Trial Read(JsonNode t, string folder)
    {
        var (round, state) = (t["round"]!.GetValue<int>(), t["state"]!.GetValue<string>());
        static Count? Told(JsonNode? c) => c is null ? null : new Count(c["won"]!.GetValue<int>(), c["lost"]!.GetValue<int>(), c["open"]!.GetValue<int>());
        // While it is played, off its journal: a line a game.
        Count Live(string name)
        {
            var games = new Journal(Path.Combine(folder, $"round-{round:000}", name + ".jsonl")).Latest();
            return new Count(games.Count(g => g.AWon == true), games.Count(g => g.AWon == false), games.Count(g => g.AWon is null));
        }
        return new Trial(t["number"]!.GetValue<int>(), round, t["against"]!.GetValue<string>(), t["for"]!.GetValue<string>(), state,
            Told(t["duel"]) ?? (state == "duel" ? Live("duel") : null), Told(t["control"]) ?? (state == "control" ? Live("control") : null), t["gen"]?.GetValue<string>());
    }
}

/// <summary>Where the learning stands (judge/cycle.py's state.json and its games).</summary>
/// <param name="Best">Empty: still the bots it began with.</param>
/// <param name="Aim">Games before the next trial version; 0: the state does not tell.</param>
public sealed record Learning(string Best, string Advice, JsonObject Settings, int Round, int Games, int Aim, IReadOnlyList<Trial> Trials, IReadOnlyList<Round> Past)
{
    public int Total => Games + Past.Sum(r => r.Games);

    /// <summary>One learning a map, each in a folder of its own.</summary>
    public static readonly (string Mode, string Name)[] Folders = [("rift", "boucle"), ("treeline", "boucle-tt"), ("aram", "boucle-aram"), ("dominion", "boucle-dominion")];

    /// <summary>The line of file.txt that plays it.</summary>
    public static string Line(string name) => name.Replace("boucle", "apprentissage", StringComparison.Ordinal);

    /// <summary>All that have begun.</summary>
    public static List<(string Mode, string Line, Learning State)> All(string work) =>
        [.. Folders.Select(f => (f.Mode, Line(f.Name), State: Read(Path.Combine(work, f.Name)))).Where(f => f.State is not null).Select(f => (f.Mode, f.Item2, f.State!))];

    public static Learning? Read(string folder)
    {
        try
        {
            var state = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "state.json")))!;
            var round = state["round"]!.GetValue<int>();
            var journal = Path.Combine(folder, $"round-{round:000}", "games.jsonl");
            return new Learning(state["name"]?.GetValue<string>() ?? "", state["best"]?.GetValue<string>() is { } best ? Path.Combine(folder, Path.GetFileName(best)) : "", state["profile"]?.AsObject() ?? new JsonObject(), round,
                new Journal(journal).Latest().Count, state["aim"]?.GetValue<int>() ?? 0,
                (state["trials"]?.AsArray() ?? new JsonArray()).Select(t => Trial.Read(t!, folder)).ToList(),
                state["history"]!.AsArray().Select(h => new Round(h!["round"]!.GetValue<int>(), h["games"]!.GetValue<int>(), h["kept"]!.GetValue<bool>(), h["name"]!.GetValue<string>())).ToList());
        }
        // Written again while it is read, or not there: nothing is shown this time.
        catch (Exception e) when (e is IOException or JsonException or InvalidOperationException or NullReferenceException or FormatException) { return null; }
    }
}

/// <summary>The game client on Linux (jeu.py): whether it is there, and its installation.</summary>
public sealed class GameKit(string work)
{
    /// <summary>Where jeu.py puts it; "{jeu}" in reglages.json.</summary>
    public static string Folder =>
        Path.Combine(Environment.GetEnvironmentVariable("XDG_DATA_HOME") is { Length: > 0 } data ? data : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share"), "parties-robots-jeu");

    private Process? _process;
    private bool _stopped;
    public bool Known { get; private set; }
    public bool Ready { get; private set; }
    /// <summary>The 150 player of this machine has the game: it is copied, not downloaded.</summary>
    public bool FromPlayer { get; private set; }
    /// <summary>The AIR client whose pictures can be shown: the kit's own, else that player's.</summary>
    public string Air { get; private set; } = "";
    public bool Installing => _process is { HasExited: false };
    public int Percent { get; private set; }
    public string Step { get; private set; } = "";
    public string Failed { get; private set; } = "";

    public async Task Look()
    {
        using var process = Process.Start(Package.Script(work, "jeu.sh", "etat"))!;
        var said = await process.StandardOutput.ReadToEndAsync();
        await process.WaitForExitAsync();
        if (JsonNode.Parse(said) is not { } state) return;
        (Ready, FromPlayer, Air, Known) = (state["pret"]!.GetValue<bool>(), state["joueur"]!.GetValue<bool>(), state["air"]!.GetValue<string>(), true);
    }

    public void Install()
    {
        if (Installing) return;
        (Percent, Step, Failed, _stopped) = (0, "L'installation commence.", "", false);
        _process = new Process { StartInfo = Package.Script(work, "jeu.sh", "installer") };
        _process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is not { Length: > 0 } line) return;
            if (line.StartsWith("ERREUR ", StringComparison.Ordinal)) Failed = line[7..];
            else if (line.Split(' ', 2) is [var number, var words] && int.TryParse(number, out var percent)) (Percent, Step) = (percent, words);
        };
        _process.ErrorDataReceived += (_, e) => { if (e.Data is { Length: > 0 } line) Failed = line; };
        _process.Start();
        _process.BeginOutputReadLine();
        _process.BeginErrorReadLine();
    }

    /// <summary>True once, when the installation has ended.</summary>
    public bool Ended()
    {
        if (_process is not { HasExited: true } done) return false;
        done.WaitForExit();
        if (done.ExitCode != 0 && Failed.Length == 0 && !_stopped) Failed = $"l'installation s'est arrêtée (code {done.ExitCode})";
        if (done.ExitCode == 0 || _stopped) Failed = "";
        _process = null;
        return true;
    }

    /// <summary>What was downloaded is kept: installing again goes on from there.</summary>
    public void Stop()
    {
        if (!Installing) return;
        _stopped = true;
        _process!.Kill(true);
        Close();
    }

    /// <summary>Ends the game and what Proton started for it; ending the tool leaves them running.</summary>
    public void Close()
    {
        using var process = Process.Start(Package.Script(work, "jeu.sh", "fermer"))!;
        process.WaitForExit(15000);
    }
}
