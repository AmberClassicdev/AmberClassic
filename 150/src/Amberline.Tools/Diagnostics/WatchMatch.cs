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
/// <see cref="SpectatorFeed"/>. The match is computed to its end first, as fast as the machine can; the client then plays it at its own clock,
/// real time. The folder keeps the stream, so <c>--again</c> shows the same match once more without playing it.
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
        using var feed = new SpectatorFeed(recording, kept.GameId, port, from);
        Say($"match {kept.Mode}, seed {kept.Seed}: {kept.A} (blue) {string.Join(' ', kept.Roster.Take(kept.Roster.Count / 2))} against {kept.B} (purple) {string.Join(' ', kept.Roster.Skip(kept.Roster.Count / 2))}");
        Say($"kept in {folder}");
        if (match is not null) Play(match, folder, kept, recording);
        if (!SpectatorRecording.Read(recording).Chunks.Any(chunk => !chunk.Startup)) throw new InvalidOperationException("no match was recorded in " + folder);

        string[] launch = [MaestroPort, "", "", $"spectator 127.0.0.1:{port} {SpectatorChunk.WrapKey(kept.GameId, kept.Key)} {kept.GameId} {PlatformId}"];
        if (client is null)
        {
            Say("launch: " + string.Join(' ', launch.Select(word => $"\"{word}\"")));
            Say("serving until this program is stopped");
            Thread.Sleep(Timeout.Infinite);
        }
        var start = new ProcessStartInfo(client!) { WorkingDirectory = WorkingDirectory(Path.GetDirectoryName(client!)!), UseShellExecute = false };
        foreach (var word in launch) start.ArgumentList.Add(word);
        using var game = Process.Start(start) ?? throw new InvalidOperationException("the game client did not start");
        Say("the game client is starting");
        var watching = Stopwatch.StartNew();
        game.WaitForExit();
        Say($"the game client closed after {watching.Elapsed.TotalMinutes:0} min");
        if (!feed.Asked) throw new InvalidOperationException("the game client closed without asking for the match");
        return 0;
    }

    /// <summary>Plays the match to its end, telling only how far it is: its report names the winner, and this is for somebody about to watch.</summary>
    private static void Play(HeadlessMatchOptions match, string folder, Kept kept, string recording)
    {
        Directory.CreateDirectory(folder);
        HeadlessMatchReport? report = null;
        Exception? failed = null;
        var console = Console.Out;
        Console.SetOut(TextWriter.Null);
        try
        {
            var playing = new Thread(() =>
            {
                try { report = HeadlessMatch.Run(match); }
                catch (Exception exception) { failed = exception; }
            }) { IsBackground = true, Name = "match" };
            playing.Start();
            for (var told = 0; !playing.Join(500);)
            {
                var minutes = SpectatorRecording.Read(recording).Chunks.Where(chunk => !chunk.Startup).Sum(chunk => (long)chunk.DurationMs) / 60_000;
                if (minutes < told + 5) continue;
                told = (int)(minutes - minutes % 5);
                console.WriteLine($"computing the match: {told} min");
                console.Flush();
            }
        }
        finally { Console.SetOut(console); }
        if (failed is not null) throw new InvalidOperationException($"the match failed: {failed.GetType().Name}: {failed.Message}", failed);
        if (report!.Outcome == "crash") throw new InvalidOperationException("the match crashed; see session.jsonl in " + folder);
        // Last, so that --again never takes a match that was cut short by closing the program.
        File.WriteAllText(Path.Combine(folder, MatchFile), JsonSerializer.Serialize(kept));
    }

    private static void Say(string line) { Console.Out.WriteLine(line); Console.Out.Flush(); }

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
/// No keyframes: the client plays from the first chunk on and cannot jump back. This PC only.
/// <para>
/// Once it has loaded, the client winds the match forward to what it takes for live, as somebody who joins a running match: the end of the
/// newest chunk - <c>clientAddedLag</c>. The lag is therefore the length of the match, so that it starts at 0:00 (or less, for <c>--from</c>). The match is whole before
/// the client asks: with a match still growing, that sum moves while the client loads, and the client stops downloading for good when no new
/// chunk comes for a minute and a half (both seen in the real client).
/// </para>
/// </summary>
public sealed class SpectatorFeed : IDisposable
{
    private const string BasePath = "/observer-mode/rest/consumer/";
    private readonly string _folder;
    private readonly long _gameId;
    private readonly TimeSpan _from;
    private readonly TcpListener _listener;
    private volatile bool _asked;

    public SpectatorFeed(string folder, long gameId, int port, TimeSpan from = default)
    {
        (_folder, _gameId, _from) = (folder, gameId, from);
        _listener = new TcpListener(IPAddress.Loopback, port) { ExclusiveAddressUse = true };
        try { _listener.Start(); }
        catch (SocketException exception) { throw new IOException($"port {port} is taken ({exception.SocketErrorCode}): another match is being watched, or an Amberline server on this PC uses it; --port takes another"); }
        new Thread(Accept) { IsBackground = true, Name = "spectator feed" }.Start();
    }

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
        var chunks = SpectatorRecording.Read(_folder).Chunks;
        var startup = chunks.Count(chunk => chunk.Startup);
        var interval = (long)SpectatorRecording.ChunkInterval.TotalMilliseconds;
        switch (parts[0])
        {
            case "getGameMetaData":
                return Json(new
                {
                    gameKey = new { gameId = _gameId, platformId = parts[1] }, gameServerAddress = "", port = 0, encryptionKey = "", chunkTimeInterval = interval,
                    gameEnded = false, lastChunkId = chunks.Count, lastKeyFrameId = 0, endStartupChunkId = startup, delayTime = 0, keyFrameTimeInterval = 2 * interval,
                    decodedEncryptionKey = "", startGameChunkId = startup + 1, gameLength = 0, clientAddedLag = Math.Max(0, chunks.Where(chunk => !chunk.Startup).Sum(chunk => (long)chunk.DurationMs) - (long)_from.TotalMilliseconds), clientBackFetchingEnabled = false, clientBackFetchingFreq = 1000,
                });
            case "getLastChunkInfo":
                return Json(new
                {
                    chunkId = chunks.Count, availableSince = interval, nextAvailableChunk = 0, keyFrameId = 0, nextChunkId = 0, endStartupChunkId = startup,
                    startGameChunkId = startup + 1, endGameChunkId = chunks.Count, duration = chunks.Count == 0 ? 0 : chunks[^1].DurationMs,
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
