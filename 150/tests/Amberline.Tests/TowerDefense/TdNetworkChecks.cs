using System.Diagnostics;
using System.Text;
using Amberline.Network.Protocol;
using Amberline.Network.Sessions;
using Amberline.Network.Transport;

namespace Amberline.Tests;

/// <summary>The longer silence a loading client is allowed (MatchRuntimeNetwork), on real ENet connections over loopback.</summary>
public static class TdNetworkChecks
{
    [Check("td.network.a-frozen-loading-client-stays-until-the-limit-is-put-back", TimeoutSeconds = 120)]
    public static void FrozenClientStays()
    {
        using var server = new LeagueEnetHost(0, peerLimit: 2, bindHost: "127.0.0.1");
        using var first = new LeagueEnetHost(0, peerLimit: 1);
        using var second = new LeagueEnetHost(0, peerLimit: 1);
        var loading = Join(server, first);
        var ordinary = Join(server, second);
        loading.SetSilenceLimit(120_000);

        // Neither client is serviced from here on: both are frozen, with a reliable packet owed an answer.
        loading.Send(1, [1], LeagueEnetPacketFlags.Reliable);
        ordinary.Send(1, [1], LeagueEnetPacketFlags.Reliable);
        TestAssert.True(ReferenceEquals(ordinary, Dropped(server, 35)), "ENet's own limit drops the ordinary client");
        TestAssert.True(Dropped(server, 5) is null, "the loading client is kept");

        loading.SetSilenceLimit(0);
        TestAssert.True(ReferenceEquals(loading, Dropped(server, 35)), "ENet's own limit drops it once put back");
    }

    [Check("td.network.a-panel-line-comes-from-nobody-in-a-batch-of-its-own")]
    public static void PanelLineIsSilent()
    {
        var text = Encoding.UTF8.GetBytes("[TDA]tipcam|2710|1492|6103|0|-8290|5592");
        var packet = DuelSession.PanelLine(text);
        TestAssert.Equal(ChatPackets.Channel, packet.Channel, "the chat's channel");
        TestAssert.True(Patch150Batch.Split(packet.Plaintext.Span) is [var line] &&
            line.AsSpan().SequenceEqual(ChatPackets.Envelope(uint.MaxValue, false, text).Plaintext.Span), "one chat line, sent by nobody");
        DuelSession.PanelLine(new byte[ChatPackets.MaxTextBytes].Select(_ => (byte)'a').ToArray());
    }

    private static LeagueEnetPeer Join(LeagueEnetHost server, LeagueEnetHost client)
    {
        client.Connect("127.0.0.1", server.Port);
        LeagueEnetPeer? joined = null;
        var connected = false;
        for (var clock = Stopwatch.StartNew(); clock.Elapsed.TotalSeconds < 5 && (joined is null || !connected);)
        {
            if (server.Service(5) is { Type: LeagueEnetEventType.Connect } arrival) joined = arrival.Peer;
            connected |= client.Service(5).Type == LeagueEnetEventType.Connect;
        }
        TestAssert.True(joined is not null && connected, "the client connects");
        return joined!;
    }

    private static LeagueEnetPeer? Dropped(LeagueEnetHost server, double seconds)
    {
        for (var clock = Stopwatch.StartNew(); clock.Elapsed.TotalSeconds < seconds;)
            if (server.Service(20) is { Type: LeagueEnetEventType.Disconnect } gone) return gone.Peer;
        return null;
    }
}
