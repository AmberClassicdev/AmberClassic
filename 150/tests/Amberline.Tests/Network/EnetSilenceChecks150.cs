using System.Diagnostics;
using Amberline.Network.Transport;

namespace Amberline.Tests.Network;

/// <summary>
/// A player whose connection is silent for less time than the 1.0.0.150 client itself waits (15 s, shipped Game.cfg
/// <c>[Reconnect] NetworkTimeOutMin</c>) keeps the connection (enet.h, ENET_PEER_TIMEOUT_MINIMUM). ENet's own 5 s drops it here.
/// </summary>
public static class EnetSilenceChecks150
{
    [Check("network.enet-keeps-a-client-silent-for-less-than-its-own-limit", Serial = true)]
    public static void AShortSilenceDoesNotDropTheClient()
    {
        using var server = new LeagueEnetHost(0, 1, 8, bindHost: "127.0.0.1");
        using var client = new LeagueEnetHost(0, 1, 8, bindHost: "127.0.0.1");
        client.Connect("127.0.0.1", server.Port, 8);
        LeagueEnetPeer? peer = null;
        var dropped = false;
        var sent = 0;
        var received = 0;
        void Play(double seconds, bool clientAnswers)
        {
            for (var phase = Stopwatch.StartNew(); phase.Elapsed.TotalSeconds < seconds && !dropped;)
            {
                if (peer is not null)
                {
                    peer.Send(3, new byte[16], LeagueEnetPacketFlags.Reliable);
                    sent++;
                    server.Flush();
                }
                Thread.Sleep(20);
                if (clientAnswers)
                    for (var @event = client.Service(0); @event.Type != LeagueEnetEventType.None; @event = client.Service(0))
                        if (@event.Type == LeagueEnetEventType.Receive) received++;
                for (var @event = server.Service(0); @event.Type != LeagueEnetEventType.None; @event = server.Service(0))
                {
                    if (@event.Type == LeagueEnetEventType.Connect) peer = @event.Peer;
                    if (@event.Type == LeagueEnetEventType.Disconnect) dropped = true;
                }
            }
        }
        Play(5.0, clientAnswers: true);
        TestAssert.True(peer is not null, "the client connects");
        Play(12.0, clientAnswers: false);
        TestAssert.True(!dropped, "the server keeps the client through 12 s of silence");
        Play(3.0, clientAnswers: true);
        TestAssert.True(!dropped, "the client is still there after it answers again");
        TestAssert.True(received > sent * 9 / 10, $"the client gets what was sent during the silence ({received} of {sent})");
    }
}
