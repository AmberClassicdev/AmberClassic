using System.Text.Json;
using Amberline.Network.Replication;
using Amberline.Server;

namespace Amberline.Tests.Network;

/// <summary>
/// Owner, 19 December 2026 (~1.4 s ping for all ten players in big fights, nothing in the log: tick.slow names only steps over 100 ms
/// and the peers' round trip is logged only when they leave): a running match writes one net.health line every 10 s.
/// </summary>
public static class NetHealthLogChecks
{
    [Check("server.net-health-line-is-logged", Serial = true)]
    public static void NetHealthLineIsLogged()
    {
        var root = Path.Combine(Path.GetTempPath(), "amberline-nethealth-" + Guid.NewGuid().ToString("N"));
        try
        {
            var options = ServerOptions.Parse(["--solo", "--ephemeral", "--bind", "127.0.0.1", "--channel-limit", "8"]);
            using var logger = ServerLogger.Open(root, new StringWriter());
            using var network = new BuiltinServerMatchFactory().Create(options, logger);
            var runtime = network.Runtime;
            runtime.World.Clock.SetVirtual(0.0);
            var session = runtime.Session;
            var participant = session.Authenticate(1, session.BuildKeyCheck(1))
                ?? throw new InvalidOperationException("the solo seat did not authenticate");
            session.Spawn(1);
            session.MarkReady(1);
            runtime.World.Clock.Advance(2.5);
            TestAssert.True(session.Start(), "the solo session starts");
            runtime.Delivery.AddObserver(new ReplicationObserver(participant.PlayerId, participant.Team,
                participant.Hero!.NetId, new NullTransport(), ready: true, view: participant.View));
            var host = new ServerRuntimeHost(network, options, logger);
            TestAssert.Near(10.0, host.HealthIntervalSeconds, 1e-9, "the line comes every 10 s");
            host.RunIteration(0.01);
            host.RunIteration(0.05);
            logger.Flush();
            TestAssert.Equal(0, Records(root).Length, "no line before 10 s");

            host.HealthIntervalSeconds = 0.0;
            host.RunIteration(0.05);
            host.RunIteration(0.05);
            logger.Flush();
            var records = Records(root);
            TestAssert.True(records.Length >= 1, "a running match logs net.health");
            var record = records[0];
            TestAssert.Equal("INFO", record.GetProperty("lvl").GetString());
            TestAssert.Equal("GAMEPLAY", record.GetProperty("cat").GetString());
            foreach (var field in new[] { "ticks", "tick_avg_ms", "tick_max_ms", "ticks_over_33ms", "debt_max_ms", "pumps", "pump_max_ms",
                         "events", "events_max_per_pump", "pumps_left_events", "gc0", "gc1", "gc2", "gc_pause_ms", "heap_mb" })
                TestAssert.True(record.TryGetProperty(field, out _), "the line carries " + field);
            TestAssert.True(record.GetProperty("ticks").GetInt32() >= 1, "the line counts the steps");
            TestAssert.Equal(JsonValueKind.Array, record.GetProperty("peers").ValueKind, "and the connected seats (none here)");
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>
    /// Amber Classic, 20 December 2026 (game dd20498a fell up to 2.2 s behind in bursts of slow steps, and its log did not say which phase
    /// took the time): a tick.slow line names the step's phases over 1 ms and the collector's pause in it; net.health sums the phases.
    /// </summary>
    [Check("server.slow-step-line-names-its-phases", Serial = true)]
    public static void SlowStepLineNamesItsPhases()
    {
        var root = Path.Combine(Path.GetTempPath(), "amberline-tickphases-" + Guid.NewGuid().ToString("N"));
        try
        {
            var options = ServerOptions.Parse(["--solo", "--ephemeral", "--bind", "127.0.0.1", "--channel-limit", "8"]);
            using var logger = ServerLogger.Open(root, new StringWriter());
            using var network = new BuiltinServerMatchFactory().Create(options, logger);
            var runtime = network.Runtime;
            runtime.World.Clock.SetVirtual(0.0);
            var session = runtime.Session;
            var participant = session.Authenticate(1, session.BuildKeyCheck(1))
                ?? throw new InvalidOperationException("the solo seat did not authenticate");
            session.Spawn(1);
            session.MarkReady(1);
            runtime.World.Clock.Advance(2.5);
            TestAssert.True(session.Start(), "the solo session starts");
            runtime.Delivery.AddObserver(new ReplicationObserver(participant.PlayerId, participant.Team,
                participant.Hero!.NetId, new NullTransport(), ready: true, view: participant.View));
            var host = new ServerRuntimeHost(network, options, logger) { SlowTickMilliseconds = -1.0 };
            host.RunIteration(0.05);
            host.HealthIntervalSeconds = 0.0;
            for (var step = 0; step < 4; step++) host.RunIteration(0.05);
            logger.Flush();
            var slow = Records(root, "tick.slow");
            TestAssert.True(slow.Length >= 1, "every step counts as slow with a negative limit");
            foreach (var record in slow)
            {
                TestAssert.Equal(JsonValueKind.Object, record.GetProperty("phases").ValueKind, "a slow step names its phases");
                TestAssert.True(record.TryGetProperty("gc_ms", out _), "and the collector's pause inside it");
                foreach (var phase in record.GetProperty("phases").EnumerateObject())
                    TestAssert.True(Amberline.Simulation.Runtime.TickPhases.Names.Contains(phase.Name), "a known phase: " + phase.Name);
            }
            var health = Records(root, "net.health");
            TestAssert.True(health.Length >= 1, "a running match logs net.health");
            TestAssert.Equal(JsonValueKind.Object, health[^1].GetProperty("phase_ms").ValueKind, "net.health sums the phases");
            TestAssert.Equal(JsonValueKind.Object, health[^1].GetProperty("phase_max_ms").ValueKind, "and their slowest step");
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }

    private static JsonElement[] Records(string root, string message = "net.health")
    {
        var path = Path.Combine(Directory.GetDirectories(root).Single(), "session.jsonl");
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => JsonDocument.Parse(line).RootElement)
            .Where(row => row.TryGetProperty("msg", out var msg) && msg.GetString() == message).ToArray();
    }

    private sealed class NullTransport : IReplicationTransport
    {
        public void Send(Amberline.Network.Protocol.PlaintextPacket packet) { }
    }
}
