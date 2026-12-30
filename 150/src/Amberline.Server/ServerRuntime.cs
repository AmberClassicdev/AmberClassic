using System.Diagnostics;
using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Network.Sessions;
using Amberline.Network.Transport;

namespace Amberline.Server;

/// <summary>Required production composition boundary for the executable.</summary>
public interface IServerMatchFactory
{
    MatchRuntimeNetwork Create(ServerOptions options, IServerLogger logger);
}

/// <summary>Built-in composition root used by the supported executable.</summary>
public sealed class BuiltinServerMatchFactory : IServerMatchFactory
{
    private readonly int? _rngSeed;

    /// <param name="rngSeed">
    /// DIAGNOSTICS: tool-only (the scenario director, Amberline.Tools). Retail draws from an unseeded RNG, so the shipped
    /// executable passes nothing and every match draws a fresh logged seed from the OS entropy source.
    /// </param>
    public BuiltinServerMatchFactory(int? rngSeed = null) => _rngSeed = rngSeed;

    /// <summary>The fixed seed this factory was given; null for the shipped server, which draws one per match.</summary>
    public int? RngSeed => _rngSeed;

    private static LegacyBlowfishCipher MatchCipher()
    {
        var key = Environment.GetEnvironmentVariable("AMBERLINE_MATCH_KEY");
        if (key is null) return LegacyBlowfish.CreateDefault();
        if (key.Length != 16 || key.Any(c => !char.IsAsciiLetterOrDigit(c)))
            throw new ArgumentException("AMBERLINE_MATCH_KEY must contain exactly 16 ASCII letters or digits.");
        return new LegacyBlowfishCipher(System.Text.Encoding.ASCII.GetBytes(key));
    }
    /// <summary>Validate the staged production graph without binding a live port.</summary>
    public static void ValidateComposition(ServerOptions options, IServerLogger logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        // Map3's mode before its files are read (Program.Main sets it too, before the process default).
        GameMaps.AramMatch = GameMaps.IsAram(options.MapId, options.GameMode);
        var paths = new GameDataPaths(options.GameDataRoot).ForMap(options.MapId);
        var data = new GameData(paths);
        var navigation = NavigationGrid.Load(paths);
        using var host = new LeagueEnetHost(0, options.PeerLimit,
            options.ChannelLimit, options.BindAddress,
            maximumPacketSize: LeagueEnetHost.ProductionMaximumPacketSize,
            maximumWaitingData: LeagueEnetHost.ProductionMaximumWaitingData);
        var runtime = MatchRuntime.CreateProduction(
            navigation, data, options.OrderChampion, options.ChaosChampion,
            solo: options.Mode == ServerMatchMode.Solo,
            mapId: options.MapId,
            gameMode: options.GameMode,
            visibilityBaseline: options.VisibilityBaseline,
            minionFidelity: options.MinionFidelity,
            sessionLog: logger,
            cipher: MatchCipher(),
            roster: options.Players is null ? null : MatchRoster.ToParticipants(options.Players));
        runtime.Session.CreateWorld();
        logger.Information("SESSION", "composition.validated", new Dictionary<string, object?>
        {
            ["mode"] = options.Mode.ToString(),
            ["dataRoot"] = paths.Root,
        });
    }

    public MatchRuntimeNetwork Create(ServerOptions options, IServerLogger logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        // NOT RETAIL: the gameplay methods compile on a background thread from server start, before any client connects (JitWarmup).
        JitWarmup.Start();
        // Map3's mode before its files are read (Program.Main sets it too, before the process default).
        GameMaps.AramMatch = GameMaps.IsAram(options.MapId, options.GameMode);
        var paths = new GameDataPaths(options.GameDataRoot).ForMap(options.MapId);
        var data = new GameData(paths);
        var navigation = NavigationGrid.Load(paths);
        // DIAGNOSTICS: retail draws from an unseeded server RNG. One logged seed per match feeds every
        // roll (combat, Shaco boxes, bots, fear wander), so a recorded live game can be replayed with it.
        var random = new SeededRandomSource(_rngSeed ?? SeededRandomSource.NewSeed());
        var runtime = MatchRuntime.CreateProduction(
            navigation, data, options.OrderChampion, options.ChaosChampion,
            solo: options.Mode == ServerMatchMode.Solo,
            mapId: options.MapId,
            gameMode: options.GameMode,
            visibilityBaseline: options.VisibilityBaseline,
            minionFidelity: options.MinionFidelity,
            sessionLog: logger,
            cipher: MatchCipher(),
            roster: options.Players is null ? null : MatchRoster.ToParticipants(options.Players),
            random: random,
            // Batch 222 (item 7): the shipped server's os.time is the wall clock, as retail's. A seeded tool or check match (a seed given
            // to the factory) keeps its seed as the script clock, the labelled test seam of ProductionMatchComposition.Build.
            scriptClock: _rngSeed is null ? () => DateTimeOffset.UtcNow.ToUnixTimeSeconds() : null);
        // NOT RETAIL: the host gave each client its own seat's key (GameManager.SeatKeys).
        if (Environment.GetEnvironmentVariable(SeatKey.Variable) == "1")
            runtime.Session.UseSeatKeys(Environment.GetEnvironmentVariable("AMBERLINE_MATCH_KEY")
                ?? throw new ArgumentException($"{SeatKey.Variable} needs AMBERLINE_MATCH_KEY."));
        // NOT RETAIL (Amber Classic): "!bug" chat lines go to the platform that started this server (GameManager writes the file). A server
        // started by hand collects none, and the player is told so.
        if (options.ManagedStatus)
            runtime.Session.BugReported = report =>
            {
                Console.WriteLine(ManagedBugReport.Prefix + System.Text.Json.JsonSerializer.Serialize(new ManagedBugReport(report.Text,
                    report.Account, report.Champion, report.Map, report.Mode, report.GameSeconds)));
                Console.Out.Flush();
                logger.Information("SESSION", "bug.report", new Dictionary<string, object?>
                {
                    ["account"] = report.Account, ["champion"] = report.Champion, ["game_seconds"] = report.GameSeconds,
                    ["length"] = report.Text.Length,
                });
            };
        // Batch 617: the movement helper starts now, while the players load, not on the first movement frame of the game.
        runtime.Movement.PrewarmEngine();
        MatchFilesAhead.Read(data, runtime.Session.Participants);
        runtime.Lifecycle.AttachReporter(violation =>
        {
            logger.Error("SESSION", "lifecycle violation",
                new InvalidOperationException(violation.Detail),
                new Dictionary<string, object?>
                {
                    ["hero"] = violation.Hero,
                    ["team"] = violation.Team.ToString(),
                    ["netid"] = violation.NetId,
                    ["component"] = violation.Component,
                    ["timer"] = violation.Timer,
                    ["position"] = new[] { violation.Position.X, violation.Position.Z },
                    ["god_mode"] = violation.GodMode,
                    ["cooldowns_disabled"] = violation.CooldownsDisabled,
                    ["detail"] = violation.Detail,
                    ["token"] = violation.Token,
                });
        });
        runtime.SimulationSpeed = options.SimulationSpeed;
        // Batch 847: the spectator stream, only when the Platform asked for one (S1's switch, the chunk key beside AMBERLINE_MATCH_KEY). A bad key
        // or a folder that already holds a stream stops the server here, before any client connects.
        if (options.SpectatorStream is { } stream)
            Amberline.Network.Spectator.SpectatorRecorder.Attach(runtime, stream,
                Environment.GetEnvironmentVariable(Amberline.Network.Spectator.SpectatorRecording.KeyVariable) ?? throw new ArgumentException(
                    $"{Amberline.Network.Spectator.SpectatorRecording.StreamSwitch} needs the chunk key in {Amberline.Network.Spectator.SpectatorRecording.KeyVariable}."),
                logger, clientWire150: true,
                // The first chunk of the match is short: a spectator there from the start plays it at once.
                firstChunk: TimeSpan.FromSeconds(4));
        var host = new LeagueEnetHost(options.Port, options.PeerLimit,
            options.ChannelLimit, options.BindAddress,
            maximumPacketSize: LeagueEnetHost.ProductionMaximumPacketSize,
            maximumWaitingData: LeagueEnetHost.ProductionMaximumWaitingData);
        logger.Information("SESSION", "match.composed", new Dictionary<string, object?>
        {
            ["port"] = host.Port,
            ["mode"] = options.Mode.ToString(),
            ["navigationRoot"] = paths.Root,
            ["rng_seed"] = random.Seed,
        });
        return new MatchRuntimeNetwork(runtime, host, ownsHost: true, log: logger);
    }
}

/// <summary>
/// ENet and fixed-step simulation loop.  The gameplay graph is supplied by
/// <see cref="IServerMatchFactory"/>; this class never substitutes a fake
/// match or swallows an unattached gameplay callback.
/// </summary>
public sealed class ServerRuntimeHost
{
    private const double FixedStepSeconds = 1.0 / 30.0;

    /// <summary>Most owed steps run in one iteration (one send) after a slow step.</summary>
    internal const int CatchUpSteps = 8;
    private readonly MatchRuntimeNetwork _network;
    private readonly ServerOptions _options;
    private readonly IServerLogger _logger;
    private double _simulationAccumulator;
    private long _lastTimestamp;
    private bool _started;
    private long _nextStatus;
    private HealthWindow _health = HealthWindow.Start();

    public ServerRuntimeHost(MatchRuntimeNetwork network, ServerOptions options,
        IServerLogger logger)
    {
        _network = network ?? throw new ArgumentNullException(nameof(network));
        _options = options.Validate();
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _lastTimestamp = Stopwatch.GetTimestamp();
    }

    public MatchRuntimeNetwork Network => _network;

    /// <summary>
    /// DIAGNOSTICS: tool-only (the scenario director, Amberline.Tools). Retail has no such hook. When set, it is called
    /// once per fixed simulation step, right before the step runs, with the match runtime. The shipped server never
    /// sets it (Program.cs, <see cref="ServerApplication"/>); null leaves the step exactly as before. It is not called
    /// while the match is unstarted or paused, and its time does not count toward <c>tick.slow</c>.
    /// </summary>
    public Action<MatchRuntime>? BeforeTick { get; set; }

    /// <summary>NOT RETAIL: true when a fault ended this match (see Run). The process exit code then reports the fault.</summary>
    public bool Faulted { get; private set; }

    /// <summary>
    /// A simulation step this long (wall time) is logged as <c>tick.slow</c>. A step stops ENet servicing and every
    /// outbound packet for its duration: the stock client sees its RTT jump, then a burst of corrections (batch 20:
    /// 0.4 s hero-planner steps froze all units). The budget is 33.3 ms; checks lower this to force the line.
    /// </summary>
    internal double SlowTickMilliseconds { get; set; } = 100.0;

    /// <summary>Wall seconds between two <c>server.health</c> lines (see LogHealth); checks lower it to force the line.</summary>
    internal double HealthSeconds { get; set; } = 10.0;

    /// <summary>Current accumulated wall-to-simulation debt for the owning loop.</summary>
    internal double SimulationAccumulator => _simulationAccumulator;

    /// <summary>Accumulates one wall-clock interval without allowing non-finite debt.</summary>
    private static bool TryAccumulateSimulation(double accumulator, double elapsed,
        double multiplier, out double accumulated)
    {
        accumulated = accumulator + elapsed * multiplier;
        if (double.IsFinite(accumulated)) return true;
        accumulated = 0.0;
        return false;
    }

    /// <summary>Discards simulation debt observed while entering or leaving pause.</summary>
    private static double ClearSimulationDebt(double accumulator, bool wasPaused, bool paused) =>
        wasPaused || paused ? 0.0 : accumulator;

    public void Run(CancellationToken cancellationToken)
    {
        _logger.Information("server.start", new Dictionary<string, object?>
        {
            ["bind"] = _options.BindAddress,
            ["port"] = _network.Port,
            ["mode"] = _options.Mode.ToString(),
            ["orderChampion"] = _options.OrderChampion,
            ["chaosChampion"] = _options.Mode == ServerMatchMode.Duel
                ? _options.ChaosChampion : null,
            ["simulationSpeed"] = _options.SimulationSpeed,
            // NOT RETAIL: the owner's test switch (ClientReplicationStore.ReliableRoutes), so a game's log says which way its routes went.
            ["reliable_routes"] = Amberline.Network.Replication.ClientReplicationStore.ReliableRoutes,
            // True: ENet may drop routes and replication when a ping rises. Read by the ENet bridge itself (amberline_enet_bridge.c, amberline_enet_hold_throttle_open).
            ["enet_throttle"] = Environment.GetEnvironmentVariable("AMBERLINE_ENET_THROTTLE") == "1",
        });
        // The file sink writes at most every 0.25 s and only when a new line arrives, so match.composed and server.start, logged within
        // 0.25 s of exehost.started (3.4 s in on the 1.0.0.132 exe), stayed in memory while the server waited for its client: the
        // launchers that wait for match.composed in session.jsonl (START-132, restart.ps1) never saw it (owner's first START-132, 14 Nov).
        _logger.Flush();

        try
        {
            while (!cancellationToken.IsCancellationRequested)
                RunIteration(ReadElapsedSeconds());
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            // NOT RETAIL: server machinery (retail has no per-match containment). A fault ends this match alone: it is logged once
            // with the match's port and stack, and the shutdown below flushes and closes its peers. The simulation is not patched
            // around the fault, so a broken match never keeps running in a corrupt state.
            Faulted = true;
            _logger.Error("match.fault", error, new Dictionary<string, object?> { ["port"] = _network.Port });
        }
        finally
        {
            _network.Host.Flush();
            _logger.Information("server.stop");
            _logger.Flush();
        }
    }

    /// <summary>
    /// How long the network pump may wait for a packet before the next step is due: 0 when it is due, else the time left to it (whole
    /// milliseconds, rounded down), at most 16. The pump used to wait a flat 16 ms whenever a step was not yet due, so a step could start
    /// up to 16 ms late when no packet came in meanwhile, and the sends could fall 17 to 49 ms apart instead of 33 (a bound, not measured on the
    /// VPS); each late send is a
    /// unit the clients walk a little too far, then pull back at the next route (RouteDrift).
    /// </summary>
    internal static int WaitMilliseconds(double accumulator, double simulationSpeed)
    {
        if (accumulator >= FixedStepSeconds) return 0;
        var left = (FixedStepSeconds - accumulator) / Math.Max(simulationSpeed, 0.1) * 1000.0;
        return (int)Math.Clamp(Math.Floor(left), 0.0, 16.0);
    }

    /// <summary>Runs one production host iteration with an injected elapsed interval for checks.</summary>
    internal void RunIteration(double elapsed)
    {
        if (!double.IsFinite(elapsed) || elapsed < 0.0)
            throw new ArgumentOutOfRangeException(nameof(elapsed));

        var wasPaused = _network.Runtime.Session.Paused;
        if (!TryAccumulateSimulation(_simulationAccumulator, elapsed,
                _network.Runtime.SimulationSpeed, out var accumulated))
            _logger.Warning("server.simulation-accumulator-reset");
        _simulationAccumulator = accumulated;
        var due = _simulationAccumulator >= FixedStepSeconds;
        var timeout = WaitMilliseconds(_simulationAccumulator, _network.Runtime.SimulationSpeed);
        var pumpStarted = Stopwatch.GetTimestamp();
        _network.Pump(timeout, _options.MaxEvents, flushDelivery: false,
            drainBudgetMilliseconds: MatchRuntimeNetwork.DefaultDrainBudgetMilliseconds);
        // A pump that waited for packets is idle time, not work: only the pumps of a step already due count.
        if (due) _health.Pump(Stopwatch.GetElapsedTime(pumpStarted).TotalMilliseconds);
        if (_options.ManagedStatus && Stopwatch.GetTimestamp() >= _nextStatus)
        {
            var session = _network.Runtime.Session;
            Console.WriteLine("host.status " + System.Text.Json.JsonSerializer.Serialize(new ManagedMatchStatus(
                session.Started, session.Result is not null,
                session.Participants.Where(p => p.ConnectionId is not null).Select(p => (int)p.PlayerId).ToArray(),
                session.Participants.Where(p => p.Loaded).Select(p => (int)p.PlayerId).ToArray())));
            Console.Out.Flush();
            _nextStatus = Stopwatch.GetTimestamp() + Stopwatch.Frequency;
        }
        _simulationAccumulator = ClearSimulationDebt(
            _simulationAccumulator, wasPaused, _network.Runtime.Session.Paused);
        if (_network.Runtime.Session.Paused)
        {
            // Keep reconnect snapshots moving, without accumulating a
            // burst of simulation to replay when the pause ends.
            _network.FlushDelivery();
            return;
        }
        if (_network.Runtime.ConsumeClockResyncPending())
        {
            _network.Runtime.Delivery.Enqueue(
                _network.Runtime.Session.ClockPacket((float)(_network.Runtime.Session.HudTime ?? 0.0)),
                global: true);
            _network.FlushDelivery();
        }

        var started = _network.Runtime.Session.Started;
        if (!started)
        {
            // Time before the start barrier must not become a burst of
            // simulation after the second seat finishes loading.
            _simulationAccumulator = 0.0;
        }
        else if (!_started)
        {
            _started = true;
            // NOT RETAIL: the first step waits for the JIT warm-up only while it still runs (JitWarmup). It starts with the server and
            // normally finishes within seconds, before the first client connects.
            if (JitWarmup.AwaitFirstStep() is { } warm)
                _logger.Information("GAMEPLAY", "jit.warmup", new Dictionary<string, object?>
                {
                    ["methods"] = warm.Result.Methods,
                    ["failed"] = warm.Result.Failed,
                    ["prepare_ms"] = Math.Round(warm.Result.Milliseconds, 1),
                    ["waited_ms"] = Math.Round(warm.WaitedMilliseconds, 1),
                });
            _logger.Information("GAMEPLAY", "match.started", new Dictionary<string, object?>
            {
                // DIAGNOSTICS: the seed of every random roll in this match (see BuiltinServerMatchFactory).
                ["rng_seed"] = (_network.Runtime.Dependencies.Random as SeededRandomSource)?.Seed,
            });
            _network.FlushDelivery();
        }

        if (_started && _simulationAccumulator >= FixedStepSeconds)
        {
            BeforeTick?.Invoke(_network.Runtime);
            // After a slow step or a collector pause the steps owed run together and go out in one send (RiotZed server.loop.measured-dt:
            // Riot's server ran one frame of the measured time). One step per iteration sent each owed step on its own, 10-20 ms apart,
            // so the clients got the server's state late by the whole debt and in a stutter. At most CatchUpSteps at once; the rest waits
            // for the next iteration. BeforeTick (tools) keeps one step per call.
            var steps = BeforeTick is null
                ? Math.Clamp((int)Math.Floor(_simulationAccumulator / FixedStepSeconds + 1e-9), 1, CatchUpSteps)
                : 1;
            var tickStarted = Stopwatch.GetTimestamp();
            _network.Tick(FixedStepSeconds * steps, _simulationAccumulator);
            _simulationAccumulator -= FixedStepSeconds * steps;
            var tickMilliseconds = Stopwatch.GetElapsedTime(tickStarted).TotalMilliseconds;
            _health.Step(tickMilliseconds, steps);
            if (_health.WallSeconds >= HealthSeconds) LogHealth();
            // DIAGNOSTICS: owner playtest diagnostic. Retail logs no server step times.
            if (tickMilliseconds > SlowTickMilliseconds)
                _logger.Warning("GAMEPLAY", "tick.slow", new Dictionary<string, object?>
                {
                    ["ms"] = Math.Round(tickMilliseconds, 1),
                    ["debt_ms"] = Math.Round(_simulationAccumulator * 1000.0, 1),
                    ["hud"] = _network.Runtime.Session.HudTime,
                });
        }
    }

    /// <summary>
    /// DIAGNOSTICS (owner playtest diagnostic, not retail): one <c>server.health</c> line every 10 s of wall time while the match runs. The
    /// Crystal Scar game of 20 December (7cecd02b) fell to half speed for its last minute with no <c>tick.slow</c> line: its steps were
    /// over the 33 ms budget but under the 100 ms mark, and nothing said whether the time went to the simulation step, the network pump,
    /// or the garbage collector. This line says it: steps run and their mean/max ms, network pump ms (pumps with no wait only), the .NET
    /// collections and their pause, the time spent waiting on the exehost movement helper, the bytes allocated, the live units, and the debt.
    /// </summary>
    private void LogHealth()
    {
        var window = _health;
        _health = HealthWindow.Start();
        var world = _network.Runtime.World.Entities.Values;
        var alive = 0;
        var minions = 0;
        foreach (var unit in world)
        {
            if (!unit.Alive) continue;
            alive++;
            if (unit.UnitType == UnitType.Minion) minions++;
        }
        _logger.Information("GAMEPLAY", "server.health", new Dictionary<string, object?>
        {
            ["hud"] = _network.Runtime.Session.HudTime,
            ["wall_s"] = Math.Round(window.WallSeconds, 2),
            ["steps"] = window.Steps,
            ["step_mean_ms"] = window.Steps == 0 ? 0.0 : Math.Round(window.StepMs / window.Steps, 2),
            ["step_max_ms"] = Math.Round(window.StepMaxMs, 1),
            ["steps_over_33ms"] = window.StepsOverBudget,
            ["pump_ms"] = Math.Round(window.PumpMs, 1),
            ["pump_max_ms"] = Math.Round(window.PumpMaxMs, 1),
            ["gc0"] = GC.CollectionCount(0) - window.Gc0,
            ["gc1"] = GC.CollectionCount(1) - window.Gc1,
            ["gc2"] = GC.CollectionCount(2) - window.Gc2,
            ["gc_pause_ms"] = Math.Round((GC.GetTotalPauseDuration() - window.GcPause).TotalMilliseconds, 1),
            ["sim_ms"] = Math.Round(StepPhaseTiming.Milliseconds(StepPhaseTiming.Phase.Simulation) - window.PhaseMs[0], 1),
            ["delivery_ms"] = Math.Round(StepPhaseTiming.Milliseconds(StepPhaseTiming.Phase.Delivery) - window.PhaseMs[1], 1),
            ["lifecycle_ms"] = Math.Round(StepPhaseTiming.Milliseconds(StepPhaseTiming.Phase.Lifecycle) - window.PhaseMs[2], 1),
            ["send_ms"] = Math.Round(StepPhaseTiming.Milliseconds(StepPhaseTiming.Phase.Send) - window.PhaseMs[3], 1),
            ["exehost_ms"] = Math.Round(Amberline.Simulation.Movement.ExeHostTiming.Milliseconds - window.ExeHostMs, 1),
            ["exehost_calls"] = Amberline.Simulation.Movement.ExeHostTiming.Calls - window.ExeHostCalls,
            // RouteDrift: routes sent again because a unit had left the clients' drawing by 40 units, and those found 100 or more off.
            ["route_resyncs"] = Amberline.Network.Replication.RouteDrift.Resyncs - window.RouteResyncs,
            ["route_gaps_100"] = Amberline.Network.Replication.RouteDrift.LargeGaps - window.RouteLargeGaps,
            // Clicks whose route left at once, and clicks whose answer waited for the step (ReplicationDelivery.SendClickRoute).
            ["click_routes"] = Amberline.Network.Replication.ReplicationDelivery.ClickRoutesSent - window.ClickRoutes,
            ["click_routes_held"] = Amberline.Network.Replication.ReplicationDelivery.ClickRoutesHeld - window.ClickRoutesHeld,
            // Instant casts whose packets left at once (MatchRuntimeNetwork.SendInstantCast).
            ["instant_casts"] = MatchRuntimeNetwork.InstantCastsSent - window.InstantCasts,
            ["alloc_mb"] = Math.Round((GC.GetTotalAllocatedBytes(precise: true) - window.Allocated) / 1048576.0, 1),
            ["heap_mb"] = Math.Round(GC.GetTotalMemory(false) / 1048576.0, 1),
            ["units"] = world.Count,
            ["alive"] = alive,
            ["minions"] = minions,
            ["debt_ms"] = Math.Round(_simulationAccumulator * 1000.0, 1),
        });
    }

    /// <summary>The counters of one <c>server.health</c> window.</summary>
    private sealed class HealthWindow
    {
        private long _started;
        public int Steps, StepsOverBudget, Gc0, Gc1, Gc2;
        public double StepMs, StepMaxMs, PumpMs, PumpMaxMs;
        public TimeSpan GcPause;
        public long Allocated, ExeHostCalls, RouteResyncs, RouteLargeGaps, ClickRoutes, ClickRoutesHeld, InstantCasts;
        public double ExeHostMs;
        public double[] PhaseMs = new double[4];

        public static HealthWindow Start() => new()
        {
            _started = Stopwatch.GetTimestamp(),
            Gc0 = GC.CollectionCount(0), Gc1 = GC.CollectionCount(1), Gc2 = GC.CollectionCount(2),
            GcPause = GC.GetTotalPauseDuration(), Allocated = GC.GetTotalAllocatedBytes(precise: true),
            ExeHostMs = Amberline.Simulation.Movement.ExeHostTiming.Milliseconds, ExeHostCalls = Amberline.Simulation.Movement.ExeHostTiming.Calls,
            RouteResyncs = Amberline.Network.Replication.RouteDrift.Resyncs, RouteLargeGaps = Amberline.Network.Replication.RouteDrift.LargeGaps,
            ClickRoutes = Amberline.Network.Replication.ReplicationDelivery.ClickRoutesSent, ClickRoutesHeld = Amberline.Network.Replication.ReplicationDelivery.ClickRoutesHeld,
            InstantCasts = MatchRuntimeNetwork.InstantCastsSent,
            PhaseMs = [.. Enum.GetValues<StepPhaseTiming.Phase>().Select(StepPhaseTiming.Milliseconds)],
        };

        public double WallSeconds => Stopwatch.GetElapsedTime(_started).TotalSeconds;

        public void Step(double ms, int steps = 1)
        {
            Steps += steps;
            StepMs += ms;
            if (ms / steps > StepMaxMs) StepMaxMs = ms / steps;
            if (ms > steps * FixedStepSeconds * 1000.0) StepsOverBudget += steps;
        }

        public void Pump(double ms)
        {
            PumpMs += ms;
            if (ms > PumpMaxMs) PumpMaxMs = ms;
        }
    }

    private double ReadElapsedSeconds()
    {
        var now = Stopwatch.GetTimestamp();
        var elapsed = (now - _lastTimestamp) / (double)Stopwatch.Frequency;
        _lastTimestamp = now;
        if (!double.IsFinite(elapsed) || elapsed < 0.0)
            throw new InvalidOperationException("The monotonic server clock returned an invalid interval.");
        return elapsed;
    }
}

public static class ServerApplication
{
    public static async Task<int> RunAsync(
        ServerOptions options,
        IServerMatchFactory factory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(factory);
        options = options.Validate();
        using var logger = ServerLogger.Open(options.LogDirectory,
            clientLogDirectory: options.GameDataRoot);
        MatchRuntimeNetwork? network = null;
        try
        {
            network = factory.Create(options, logger) ??
                throw new InvalidOperationException("The match factory returned no runtime.");
            if (options.LauncherControl)
            {
                Console.WriteLine("launcher.ready");
                Console.Out.Flush();
            }
            var host = new ServerRuntimeHost(network, options, logger);
            host.Run(cancellationToken);
            return host.Faulted ? 1 : 0;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return 0;
        }
        catch (Exception exception)
        {
            logger.Error("server.crash", exception);
            return 1;
        }
        finally
        {
            network?.Dispose();
            logger.Flush();
        }
    }
}
