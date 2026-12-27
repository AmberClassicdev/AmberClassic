using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Sessions;
using Amberline.Network.Transport;

namespace Amberline.Tests.Network;

/// <summary>The connection.health line: what a client was sent and what had to be sent again, every 10 s of the match.</summary>
public static class PeerHealthChecks150
{
    [Check("network.peer-loss-window")]
    public static void SumsAcrossEnetClears()
    {
        var window = new PeerLossWindow(5, 100, 50, 4);
        window.Sample(110, 70, 6);
        window.Sample(130, 8, 1);  // ENet cleared both counters: 8 sent and 1 lost since.
        window.Sample(131, 20, 1);
        TestAssert.Equal(31L, window.ReliableQueued);
        TestAssert.Equal(20L + 8 + 12, window.Sent);
        TestAssert.Equal(3L, window.Lost);
        window.Restart(9);
        window.Sample(131, 21, 2);
        TestAssert.Equal((9L, 0L, 1L, 1L), (window.Since, window.ReliableQueued, window.Sent, window.Lost));
    }

    [Check("network.peer-health-line", Serial = true)]
    public static void ALossyLinkShowsInTheLine()
    {
        var clean = 0L;
        foreach (var dropEvery in new[] { 0, 4 })
        {
            var runtime = MatchRuntime.CreateProduction(NavigationGrid.LoadDefault(), solo: true, readySettleSeconds: 0.0);
            runtime.World.Clock.SetVirtual(0.0);
            var log = new HealthLog();
            long ahead = 0;
            using var network = new MatchRuntimeNetwork(runtime, new LeagueEnetHost(0, 2, 8, bindHost: "127.0.0.1"), ownsHost: true,
                log: log, monotonicTimestamp: () => Stopwatch.GetTimestamp() + ahead);
            using var link = new LossyLink(network.Port, dropEvery);
            using var client = new LeagueEnetHost(0, 1, 8, bindHost: "127.0.0.1");
            var peer = client.Connect("127.0.0.1", link.Port, 8);
            void PumpUntil(Func<bool> done)
            {
                var deadline = DateTime.UtcNow.AddSeconds(20);
                while (!done())
                {
                    if (DateTime.UtcNow > deadline) throw new TimeoutException("peer health check timed out");
                    network.Pump(1, flushDelivery: false);
                    while (client.Service(0).Type != LeagueEnetEventType.None) { }
                }
            }
            PumpUntil(() => network.ConnectionIds.Count == 1);
            var connection = network.ConnectionIds.Single();
            var key = runtime.Session.BuildKeyCheck(1);
            peer.Send(0, key, LeagueEnetPacketFlags.Reliable);
            PumpUntil(() => runtime.Session.Participant(connection) is not null);
            // Every key check sent again is answered by a reliable packet: 60 of them, spread over the link's datagrams.
            for (var i = 0; i < 60; i++)
            {
                peer.Send(0, key, LeagueEnetPacketFlags.Reliable);
                client.Flush();
                var until = Stopwatch.GetTimestamp() + Stopwatch.Frequency / 50;
                PumpUntil(() => Stopwatch.GetTimestamp() >= until);
            }
            var wait = Stopwatch.GetTimestamp() + Stopwatch.Frequency * 3 / 2;
            PumpUntil(() => Stopwatch.GetTimestamp() >= wait);
            TestAssert.Equal(0, log.Lines.Count, "no line before 10 s");
            ahead = 11 * Stopwatch.Frequency;
            PumpUntil(() => log.Lines.Count > 0);
            var line = log.Lines[0];
            TestAssert.Equal(1UL, (ulong)line["player_id"]!);
            TestAssert.True((long)line["reliable_queued"]! >= 60, $"queued {line["reliable_queued"]}");
            var resent = (long)line["reliable_resent"]!;
            // A busy machine can acknowledge late, which ENet also counts: the lossy link is compared with the clean one.
            if (dropEvery == 0) clean = resent;
            else TestAssert.True(link.Dropped > 0 && resent > clean + 5, $"dropped {link.Dropped}, resent {resent}, {clean} without loss");
        }
    }

    private sealed class HealthLog : ISessionLogSink
    {
        public List<IReadOnlyDictionary<string, object?>> Lines { get; } = [];
        public void Write(string category, string level, string message, IReadOnlyDictionary<string, object?>? properties = null)
        {
            if (message == "connection.health" && properties is not null) Lines.Add(properties);
        }
    }

    /// <summary>A UDP relay that drops every n-th datagram on its way to the client, once the first ten are through.</summary>
    internal sealed class LossyLink : IDisposable
    {
        private readonly UdpClient _front = new(new IPEndPoint(IPAddress.Loopback, 0));
        private readonly UdpClient _back = new(new IPEndPoint(IPAddress.Loopback, 0));
        private IPEndPoint? _client;
        private int _seen;
        private int _dropped;
        public ushort Port => (ushort)((IPEndPoint)_front.Client.LocalEndPoint!).Port;
        public int Dropped => Volatile.Read(ref _dropped);

        public LossyLink(int serverPort, int dropEvery)
        {
            _back.Connect(IPAddress.Loopback, serverPort);
            _ = Relay(_front, (from, data) => { _client = from; _back.Send(data); });
            _ = Relay(_back, (_, data) =>
            {
                if (dropEvery > 0 && ++_seen > 10 && _seen % dropEvery == 0) { Interlocked.Increment(ref _dropped); return; }
                if (_client is { } client) _front.Send(data, client);
            });
        }

        private static async Task Relay(UdpClient socket, Action<IPEndPoint, byte[]> forward)
        {
            try
            {
                while (true)
                {
                    var received = await socket.ReceiveAsync().ConfigureAwait(false);
                    forward(received.RemoteEndPoint, received.Buffer);
                }
            }
            catch (Exception error) when (error is ObjectDisposedException or SocketException) { }
        }

        public void Dispose() { _front.Dispose(); _back.Dispose(); }
    }
}
