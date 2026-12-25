using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Amberline.Network.Spectator;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tools.Diagnostics;

/// <summary>
/// NOT RETAIL (owner, 24 December 2026: watch the bots play each other). <c>match watch</c> plays one match of bots, records it as a spectator
/// stream (<see cref="SpectatorRecorder"/>) and shows it in the 1.0.0.150 game client started as a spectator, which downloads the stream from
/// <see cref="SpectatorFeed"/>. The client starts once the match's first half minute is computed and plays at its own clock, real time; the
/// rest is computed meanwhile, several times faster. The folder keeps the stream, so <c>--again</c> shows the same match once more without playing it.
/// </summary>
public static class WatchMatch
{
    private const string Usage =
        "usage: match watch --client <folder of 'League of Legends.exe'> [--mode rift] [--a hard] [--b hard] [--bot-tuning <file with the profiles>] [--seed <int>]\n" +
        "                   [--roster <champions, comma separated: the blue team, then the purple one>] [--minutes <cap>] [--folder <where the match is kept>]\n" +
        "       match watch --client <folder> --again <folder of a match watched before>\n" +
        "       --from <minutes>: start there instead of at 0:00.\n" +
        "       --client none prints the launch line and starts nothing. --port <n>: the port the client downloads from (8098).\n" +
        "modes: rift, treeline, oldtreeline, aram, dominion. A plays the blue side, B the purple one.\n" +
        "exit: 0 watched, 1 usage error, 3 the match or the client failed";

    private const string MatchFile = "watch.json", PlatformId = "BOTS";
    /// <summary>The client's Maestro port: nobody listens there, and the client plays on without it.</summary>
    private const string MaestroPort = "8394";
    private const string LauncherVariable = "AMBERLINE_WATCH_LAUNCHER";

    /// <summary>What <c>--again</c> needs. The key guards nothing here: the match had no player.</summary>
    private sealed record Kept(string Key, long GameId, string Mode, int Seed, string A, string B, IReadOnlyList<string> Roster);

    public static int RunCli(string[] args)
    {
        try { return Run(args); }
        catch (Exception exception) when (exception is ArgumentException or FormatException)
        {
            Console.Error.WriteLine("match watch: " + exception.Message);
            Console.Error.WriteLine(Usage);
            return 1;
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException or JsonException or System.ComponentModel.Win32Exception)
        {
            Console.Error.WriteLine("match watch: " + exception.Message);
            return 3;
        }
    }

    private static int Run(string[] args)
    {
        var given = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 1; i < args.Length; i += 2)
            given[args[i].StartsWith("--", StringComparison.Ordinal) && i + 1 < args.Length ? args[i][2..] : throw new ArgumentException($"'{args[i]}' has no value")] = args[i + 1];
        string? Text(string name) => given.Remove(name, out var v) ? v : null;
        var client = ClientOf(Text("client") ?? throw new ArgumentException("--client is missing"));
        var port = int.Parse(Text("port") ?? "8098", CultureInfo.InvariantCulture);
        var from = TimeSpan.FromMinutes(double.Parse(Text("from") ?? "0", CultureInfo.InvariantCulture));
        HeadlessMatchOptions? match = null;
        Kept kept;
        string folder;
        if (Text("again") is { } again)
        {
            folder = Path.GetFullPath(again);
            var file = Path.Combine(folder, MatchFile);
            if (!File.Exists(file)) throw new ArgumentException($"no match to watch in {folder}");
            kept = JsonSerializer.Deserialize<Kept>(File.ReadAllText(file)) ?? throw new JsonException($"{file} is empty");
        }
        else
        {
            var mode = SelfPlayMode.Of(Text("mode") ?? "rift");
            var file = Text("bot-tuning");
            var tuning = BotTuning.Load(file);
            if (tuning.Error is { } error) throw new ArgumentException(error);
            string Profile(string option)
            {
                var name = Text(option) ?? "hard";
                return tuning.Names.Contains(name, StringComparer.OrdinalIgnoreCase) ? name : throw new ArgumentException($"no profile '{name}'");
            }
            var (a, b) = (Profile("a"), Profile("b"));
            var seed = Text("seed") is { } s ? int.Parse(s, CultureInfo.InvariantCulture) : Random.Shared.Next(1, int.MaxValue);
            var roster = Text("roster")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [.. SelfPlayDraw.Of("watch", seed, 0, mode.Side).Roster];
            if (roster.Length != 2 * mode.Side) throw new ArgumentException($"{mode.Name} takes {2 * mode.Side} champions, not {roster.Length}");
            folder = Path.GetFullPath(Text("folder") ?? Path.Combine(Path.GetTempPath(), "amberline-watch", $"{DateTime.Now:yyyyMMdd-HHmmss}"));
            if (File.Exists(Path.Combine(folder, MatchFile))) throw new ArgumentException($"{folder} already holds a match; use --again to watch it");
            kept = new Kept(SpectatorChunk.NewChunkKey(), Random.Shared.Next(1, int.MaxValue), mode.Name, seed, a, b, HeadlessMatch.ResolveRoster(roster));
            match = new HeadlessMatchOptions(seed, folder, Text("minutes") is { } m ? double.Parse(m, CultureInfo.InvariantCulture) : mode.Minutes, kept.Roster)
            {
                MapId = mode.Map, GameMode = mode.GameMode, Brain = "utility", PlatformSpells = true, OrderProfile = a, ChaosProfile = b,
                TuningFile = file is null ? null : Path.GetFullPath(file),
                SpectatorStream = Path.Combine(folder, SpectatorRecording.FolderName), SpectatorKey = kept.Key, SpectatorWire150 = true,
            };
        }
        if (given.Count > 0) throw new ArgumentException($"unknown option --{given.Keys.First()}");

        var recording = Path.Combine(folder, SpectatorRecording.FolderName);
        // Before the match is computed: a taken port is told at once.
        using var feed = new SpectatorFeed(recording, kept.GameId, port, from, finished: match is null);
        Say($"match {kept.Mode}, seed {kept.Seed}: {kept.A} (blue) {string.Join(' ', kept.Roster.Take(kept.Roster.Count / 2))} against {kept.B} (purple) {string.Join(' ', kept.Roster.Skip(kept.Roster.Count / 2))}");
        Say($"kept in {folder}");
        var playing = match is null ? null : new Playing(match, folder, kept, feed);
        if (match is not null) WaitUntilAhead(feed, from, TimeSpan.FromMinutes(match.Minutes));
        if (feed.Computed == TimeSpan.Zero) throw new InvalidOperationException(playing?.Failed ?? "no match was recorded in " + folder);

        string[] launch = [MaestroPort, "", "", $"spectator 127.0.0.1:{port} {SpectatorChunk.WrapKey(kept.GameId, kept.Key)} {kept.GameId} {PlatformId}"];
        if (client is null)
        {
            Say("launch: " + string.Join(' ', launch.Select(word => $"\"{word}\"")));
            Say("serving until this program is stopped");
            Thread.Sleep(Timeout.Infinite);
        }
        // Off Windows a program of the package starts the client (through Proton): it is given the client, then the client's own words.
        var launcher = Environment.GetEnvironmentVariable(LauncherVariable);
        var start = new ProcessStartInfo(launcher ?? client!) { WorkingDirectory = WorkingDirectory(Path.GetDirectoryName(client!)!), UseShellExecute = false };
        if (launcher is not null) start.ArgumentList.Add(client!);
        foreach (var word in launch) start.ArgumentList.Add(word);
        using var game = Process.Start(start) ?? throw new InvalidOperationException("the game client did not start");
        Say("the game client is starting");
        var watching = Stopwatch.StartNew();
        game.WaitForExit();
        Say($"the game client closed after {watching.Elapsed.TotalMinutes:0} min");
        if (playing?.Failed is { } failed) throw new InvalidOperationException(failed);
        if (!feed.Finished) Say("closed before the whole match was computed: it cannot be shown again");
        if (!feed.Asked) throw new InvalidOperationException("the game client closed without asking for the match");
        return 0;
    }

    /// <summary>
    /// Until the client can be opened: its start is computed, and the rest will be long before it is watched, even at half the speed measured
    /// since the first chunk. The client does not wait for a chunk that is late: the match stands still under a running clock, then jumps.
    /// Any PC that computes at twice real speed goes on after one chunk; one kept busy by other matches opens the game later.
    /// </summary>
    private static void WaitUntilAhead(SpectatorFeed feed, TimeSpan from, TimeSpan longest)
    {
        TimeSpan first;
        while ((first = feed.Computed) == TimeSpan.Zero && !feed.Finished) Thread.Sleep(50);
        var since = Stopwatch.StartNew();
        var said = false;
        for (; !feed.Finished; Thread.Sleep(50))
        {
            var computed = feed.Computed;
            if (computed > first && feed.Ready && IsAhead(computed, (computed - first) / since.Elapsed, from, longest)) return;
            if (said || since.Elapsed < TimeSpan.FromSeconds(20)) continue;
            said = true;
            Say("the game opens once enough of the match is computed to watch it without a break");
        }
    }

    /// <summary>Whether the rest of the longest match takes at most half the time to compute (<paramref name="speed"/>: seconds of the match a second) that it takes to watch.</summary>
    public static bool IsAhead(TimeSpan computed, double speed, TimeSpan from, TimeSpan longest) => longest - computed <= speed * (longest - from) / 2;

    /// <summary>The match being computed, on its own thread. It tells only how far it is: its report names the winner, and this is for somebody watching.</summary>
    private sealed class Playing
    {
        private volatile string? _failed;
        public string? Failed => _failed;

        public Playing(HeadlessMatchOptions match, string folder, Kept kept, SpectatorFeed feed)
        {
            Directory.CreateDirectory(folder);
            _said = Console.Out;
            Console.SetOut(TextWriter.Null);
            new Thread(() =>
            {
                try
                {
                    if (HeadlessMatch.Run(match).Outcome == "crash") _failed = "the match crashed; see session.jsonl in " + folder;
                    // Last, so that --again never takes a match that was cut short by closing the program.
                    else File.WriteAllText(Path.Combine(folder, MatchFile), JsonSerializer.Serialize(kept));
                }
                catch (Exception exception) { _failed = $"the match failed: {exception.GetType().Name}: {exception.Message}"; }
                finally { feed.Finished = true; }
            }) { IsBackground = true, Name = "match" }.Start();
            new Thread(() =>
            {
                for (var told = 0; !feed.Finished; Thread.Sleep(500))
                {
                    var minutes = (int)feed.Computed.TotalMinutes;
                    if (minutes < told + 5) continue;
                    told = minutes - minutes % 5;
                    Say($"computing the match: {told} min");
                }
                Say(_failed ?? "the match is computed");
            }) { IsBackground = true, Name = "progress" }.Start();
        }
    }

    private static TextWriter? _said;
    private static void Say(string line)
    {
        var to = _said ?? Console.Out;
        lock (to) { to.WriteLine(line); to.Flush(); }
    }

    private static string? ClientOf(string given)
    {
        if (given == "none") return null;
        var file = Path.GetFullPath(given.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? given : Path.Combine(given, "League of Legends.exe"));
        return File.Exists(file) ? file : throw new ArgumentException($"no game client at {file}");
    }

    /// <summary>As the player's app starts it (CompanionLine.GameWorkingDirectory): spelt so, rads.dll reads no release layout.</summary>
    private static string WorkingDirectory(string folder) =>
        folder.Replace(@"projects\", @"PROJECTS\", StringComparison.Ordinal).Replace(@"solutions\", @"SOLUTIONS\", StringComparison.Ordinal);
}

/// <summary>
/// What a 1.0.0.150 client started as a spectator downloads a recorded match from: the answers of Riot's own service to that client, as two
/// LoLReplay recordings of October 2012 hold them (version, getGameMetaData, getLastChunkInfo with the keyframe fields, getGameDataChunk).
/// No keyframes: the client plays from the first chunk on and cannot jump back. This PC only. The match may still be played while it is watched.
/// <para>
/// How the 1.0.0.150 client takes these answers (read in its code, seen in its log):
/// </para>
/// <para>
/// - Once loaded it winds the match forward to live: the newest chunk's start + <c>availableSince</c> - <c>clientAddedLag</c>. So while it loads
/// it is offered the chunks up to the wanted start and no more, however many there are.
/// </para>
/// <para>
/// - It winds at 100 times real speed for one frame at least, which plays at once all it has of the next seconds (28 s after a frame of 0.3 s). So
/// the first game chunk is short (<see cref="FirstChunk"/>), and the rest is offered a moment after the winding.
/// </para>
/// <para>
/// - It says when it winds: the last number of its getLastChunkInfo path is <c>clientAddedLag</c> until then, 0 from then on.
/// </para>
/// <para>
/// - After that it plays on at real speed and never winds again, whatever is offered. Where no chunk is there in time the match stands still under a running clock,
/// and jumps to that clock when the chunk comes (<see cref="WatchMatch"/> opens the client only where that is not to be expected).
/// </para>
/// <para>
/// - It gives up downloading <c>chunkTimeInterval</c> + 60 s after the first chunk whose keyframe is missing, as here every one is. So that
/// number is <see cref="Ever"/>.
/// </para>
/// </summary>
public sealed class SpectatorFeed : IDisposable
{
    private const string BasePath = "/observer-mode/rest/consumer/";
    /// <summary>The first game chunk's length: what the client plays at once when it starts, and the time it has to get the next chunk.</summary>
    public static readonly TimeSpan FirstChunk = TimeSpan.FromSeconds(4);
    /// <summary>In milliseconds: longer than a match lasts. The client multiplies it by the number of chunks in 32 bits, so 99 minutes of the match fit.</summary>
    private const long Ever = 3 * 3600 * 1000;
    /// <summary>In milliseconds: how often the client asks for news (it adds 100).</summary>
    private const int AskAgain = 1000;
    /// <summary>In milliseconds, more than <see cref="AskAgain"/>: live moves on by itself between two questions, and must not pass the wanted start.</summary>
    private const int Slack = 1500;

    private readonly string _folder;
    private readonly long _gameId;
    private readonly TimeSpan _from;
    /// <summary>From the client's word that it winds the match forward until it is offered the rest: more too early, and it would wind on. It needs a hundredth of the way, and a frame.</summary>
    private readonly TimeSpan _winding;
    private readonly TcpListener _listener;
    private readonly object _gate = new();
    private volatile bool _finished, _asked;
    /// <summary>Since the client started to play; null while it loads.</summary>
    private Stopwatch? _playing;

    /// <param name="finished">False while the match is being recorded; see <see cref="Finished"/>.</param>
    public SpectatorFeed(string folder, long gameId, int port, TimeSpan from = default, bool finished = true)
    {
        (_folder, _gameId, _from, _finished) = (folder, gameId, from, finished);
        _winding = TimeSpan.FromSeconds(1) + from / 50;
        _listener = new TcpListener(IPAddress.Loopback, port) { ExclusiveAddressUse = true };
        try { _listener.Start(); }
        catch (SocketException exception) { throw new IOException($"port {port} is taken ({exception.SocketErrorCode}): another match is being watched, or an Amberline server on this PC uses it; --port takes another"); }
        new Thread(Accept) { IsBackground = true, Name = "spectator feed" }.Start();
    }

    /// <summary>No chunk is to come any more.</summary>
    public bool Finished { get => _finished; set => _finished = value; }
    /// <summary>The match's length so far.</summary>
    public TimeSpan Computed => TimeSpan.FromMilliseconds(SpectatorRecording.Read(_folder).Chunks.Where(chunk => !chunk.Startup).Sum(chunk => chunk.DurationMs));
    /// <summary>A client can be started: there is the wanted start, and what is watched from there while the client is offered no more.</summary>
    public bool Ready => Computed > _from + _winding;
    /// <summary>A client asked for the match.</summary>
    public bool Asked => _asked;

    public void Dispose() => _listener.Stop();

    private void Accept()
    {
        while (true)
        {
            Socket socket;
            try { socket = _listener.AcceptSocket(); }
            catch (Exception exception) when (exception is SocketException or ObjectDisposedException or InvalidOperationException) { return; }
            ThreadPool.QueueUserWorkItem(_ => Serve(socket));
        }
    }

    private void Serve(Socket socket)
    {
        try
        {
            using var stream = new NetworkStream(socket, ownsSocket: true) { ReadTimeout = 10_000, WriteTimeout = 10_000 };
            var request = new byte[4096];
            var count = 0;
            while (count < request.Length && !Encoding.ASCII.GetString(request, 0, count).Contains("\r\n\r\n", StringComparison.Ordinal))
            {
                var read = stream.Read(request, count, request.Length - count);
                if (read == 0) break;
                count += read;
            }
            var words = Encoding.ASCII.GetString(request, 0, count).Split('\n')[0].Split(' ');
            var (type, body) = words is ["GET" or "POST", var target, ..] ? Answer(target) : ("text/plain", null);
            if (Trace) Console.Error.WriteLine($"{DateTime.Now:HH:mm:ss.f} {string.Join(' ', words).Trim()} -> {(body is null ? "404" : type == "application/json" ? Encoding.UTF8.GetString(body) : $"{body.Length} bytes")}");
            // One write, then a close: the client reads until the service hangs up.
            stream.Write([.. Encoding.ASCII.GetBytes($"HTTP/1.0 {(body is null ? "404 Not Found" : "200 OK")}\r\nContent-Type: {type}\r\nContent-Length: {body?.Length ?? 0}\r\nConnection: close\r\n\r\n"), .. body ?? []]);
            socket.Shutdown(SocketShutdown.Send);
        }
        catch (Exception exception) when (exception is IOException or SocketException or ObjectDisposedException) { }
    }

    private static readonly bool Trace = Environment.GetEnvironmentVariable("AMBERLINE_WATCH_TRACE") == "1";

    /// <summary>The answer to one request; a null body is a 404.</summary>
    public (string Type, byte[]? Body) Answer(string target)
    {
        (string, byte[]?) none = ("text/plain", null);
        if (!target.StartsWith(BasePath, StringComparison.Ordinal)) return none;
        var parts = target[BasePath.Length..].Split('/');
        if (parts[0] == "version") return ("text/plain", "1.80.35"u8.ToArray());
        if (parts.Length < 4 || parts[2] != _gameId.ToString(CultureInfo.InvariantCulture)) return none;
        _asked = true;
        // Read before the index: a match that ends in between is only told so at the next question.
        var finished = _finished;
        var chunks = SpectatorRecording.Read(_folder).Chunks;
        var startup = chunks.Count(chunk => chunk.Startup);
        var last = chunks.Count;
        // The chunks for the wanted start (see Ready), and where they end.
        var (first, firstEnd) = (startup, 0L);
        while (first < chunks.Count && firstEnd <= (long)(_from + _winding).TotalMilliseconds) firstEnd += chunks[first++].DurationMs;
        switch (parts[0])
        {
            case "getGameMetaData":
                lock (_gate) _playing = null;
                return Json(new
                {
                    gameKey = new { gameId = _gameId, platformId = parts[1] }, gameServerAddress = "", port = 0, encryptionKey = "", chunkTimeInterval = Ever,
                    gameEnded = false, lastChunkId = first, lastKeyFrameId = 0, endStartupChunkId = startup, delayTime = 0, keyFrameTimeInterval = Ever,
                    decodedEncryptionKey = "", startGameChunkId = startup + 1, gameLength = 0, clientAddedLag = Math.Max(1, firstEnd - (long)_from.TotalMilliseconds + Slack),
                    clientBackFetchingEnabled = false, clientBackFetchingFreq = 1000,
                });
            case "getLastChunkInfo":
                bool loading;
                lock (_gate)
                {
                    if (parts[3] == "0") _playing ??= Stopwatch.StartNew();
                    loading = _playing is null || _playing.Elapsed < _winding;
                }
                if (loading) last = first;
                var ended = finished && last == chunks.Count;
                var duration = last > 0 ? chunks[last - 1].DurationMs : 0;
                return Json(new
                {
                    // The client takes chunkTimeInterval - duration off the age of the chunk that ends the game.
                    chunkId = last, availableSince = ended ? Ever : duration, nextAvailableChunk = AskAgain, keyFrameId = 0, nextChunkId = 0, endStartupChunkId = startup,
                    startGameChunkId = startup + 1, endGameChunkId = ended ? last : 0, duration,
                });
            case "getGameDataChunk" when int.TryParse(parts[3], NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id >= 1 && id <= chunks.Count:
                return ("application/octet-stream", File.ReadAllBytes(SpectatorRecording.ChunkPath(_folder, id)));
            // Posted when the client leaves.
            case "end": return ("text/plain", []);
            default: return none;
        }
    }

    private static (string, byte[]?) Json(object value) => ("application/json", JsonSerializer.SerializeToUtf8Bytes(value));
}
