using System.Buffers.Binary;
using System.Diagnostics;
using Amberline.Network.Transport;

namespace Amberline.Tests.Network;

/// <summary>
/// A client that loses packets is sent its game packets twice and receives each of them once (amberline_enet_bridge.c,
/// amberline_enet_echo_keep); a client that loses none is sent nothing more.
/// </summary>
public static class EnetEchoChecks150
{
    [Check("network.enet-sends-twice-to-a-client-that-loses-packets", Serial = true)]
    public static void OnlyALossyClientGetsSecondDatagrams()
    {
        foreach (var dropEvery in new[] { 0, 5 })
        {
            using var server = new LeagueEnetHost(0, 1, 8, bindHost: "127.0.0.1");
            using var link = new PeerHealthChecks150.LossyLink(server.Port, dropEvery);
            using var client = new LeagueEnetHost(0, 1, 8, bindHost: "127.0.0.1");
            client.Connect("127.0.0.1", link.Port, 8);
            LeagueEnetPeer? peer = null;
            var reliable = new List<int>();
            var unsequenced = new List<int>();
            void Service()
            {
                for (var @event = server.Service(0); @event.Type != LeagueEnetEventType.None; @event = server.Service(0))
                    if (@event.Type == LeagueEnetEventType.Connect) peer = @event.Peer;
                for (var @event = client.Service(0); @event.Type != LeagueEnetEventType.None; @event = client.Service(0))
                    if (@event.Type == LeagueEnetEventType.Receive)
                        (@event.Channel == 4 ? unsequenced : reliable).Add(BinaryPrimitives.ReadInt32LittleEndian(@event.Payload));
            }
            var clock = Stopwatch.StartNew();
            while (peer is null && clock.ElapsedMilliseconds < 5000) Service();
            TestAssert.True(peer is not null, "the client connects");

            // One reliable and one unsequenced packet a round, for longer than the 5 s the loss is measured over.
            var sent = 0;
            for (clock.Restart(); clock.Elapsed.TotalSeconds < 9.0; sent++)
            {
                var payload = new byte[16];
                BinaryPrimitives.WriteInt32LittleEndian(payload, sent);
                peer!.Send(3, payload, LeagueEnetPacketFlags.Reliable);
                peer.Send(4, payload, LeagueEnetPacketFlags.Unsequenced);
                server.Flush();
                for (var until = Stopwatch.GetTimestamp() + Stopwatch.Frequency / 40; Stopwatch.GetTimestamp() < until; Thread.Sleep(1))
                    Service();
            }
            for (clock.Restart(); reliable.Count < sent && clock.Elapsed.TotalSeconds < 10.0; Thread.Sleep(1)) Service();

            TestAssert.True(reliable.SequenceEqual(Enumerable.Range(0, sent)), $"every reliable packet once and in order: {reliable.Count} of {sent}");
            TestAssert.Equal(unsequenced.Count, unsequenced.Distinct().Count(), "no unsequenced packet twice");
            if (dropEvery == 0)
            {
                TestAssert.Equal(0u, peer!.Echoes, "no second datagram without loss");
                TestAssert.Equal(sent, unsequenced.Count, "nothing lost without loss");
            }
            else
            {
                TestAssert.True(link.Dropped > 0 && peer!.Echoes > 50, $"dropped {link.Dropped}, sent twice {peer!.Echoes}");
            }
        }
    }
}
