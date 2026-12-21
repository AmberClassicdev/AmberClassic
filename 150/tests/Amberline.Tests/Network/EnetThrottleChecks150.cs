using System.Diagnostics;
using Amberline.Network.Transport;

namespace Amberline.Tests.Network;

/// <summary>
/// The server's ENet does not drop unsequenced packets (routes, replication) to a client whose answers become slower all at once
/// (amberline_enet_bridge.c, amberline_enet_hold_throttle_open). Fails with AMBERLINE_ENET_THROTTLE=1, ENet's own behaviour.
/// </summary>
public static class EnetThrottleChecks150
{
    [Check("network.enet-keeps-unsequenced-packets-when-the-round-trip-rises", Serial = true)]
    public static void UnsequencedPacketsSurviveARiseOfTheRoundTrip()
    {
        using var server = new LeagueEnetHost(0, 1, 8, bindHost: "127.0.0.1");
        using var client = new LeagueEnetHost(0, 1, 8, bindHost: "127.0.0.1");
        client.Connect("127.0.0.1", server.Port, 8);
        LeagueEnetPeer? peer = null;
        var received = 0;
        void ServiceServer()
        {
            for (var @event = server.Service(0); @event.Type != LeagueEnetEventType.None; @event = server.Service(0))
                if (@event.Type == LeagueEnetEventType.Connect) peer = @event.Peer;
        }
        void ServiceClient()
        {
            for (var @event = client.Service(0); @event.Type != LeagueEnetEventType.None; @event = client.Service(0))
                if (@event.Type == LeagueEnetEventType.Receive && @event.Channel == 4) received++;
        }
        var clock = Stopwatch.StartNew();
        while (peer is null && clock.ElapsedMilliseconds < 5000) { ServiceClient(); ServiceServer(); }
        TestAssert.True(peer is not null, "the client connects");

        // One reliable and one unsequenced packet a round; the client answers after the given time, as a slower one would.
        int Play(double seconds, int answerMilliseconds)
        {
            var sent = 0;
            for (var phase = Stopwatch.StartNew(); phase.Elapsed.TotalSeconds < seconds;)
            {
                peer!.Send(3, new byte[16], LeagueEnetPacketFlags.Reliable);
                peer.Send(4, new byte[16], LeagueEnetPacketFlags.Unsequenced);
                sent++;
                server.Flush();
                Thread.Sleep(answerMilliseconds);
                ServiceClient();
                ServiceServer();
            }
            return sent;
        }
        // Longer than ENet's throttle interval (5 s), so that the calm round trip is the one it compares with.
        Play(11.0, 20);
        received = 0;
        var expected = Play(3.0, 80);
        TestAssert.Equal(expected, received, "every unsequenced packet reaches the client after its round trip rose from 20 to 80 ms");
    }
}
