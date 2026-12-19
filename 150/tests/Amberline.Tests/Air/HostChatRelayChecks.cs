using System.Net;
using System.Net.Sockets;
using System.Text;
using Amberline.AirCompanion;
using Amberline.Platform;

namespace Amberline.Tests.Air;

/// <summary>
/// 1.0.0.150 line (19 December 2026): the host's own AIR 1.70 client dials its main chat on 5222 at <c>xmpp_server_url</c>; this line gives it
/// 127.0.0.150, where <see cref="HostChatRelay"/> copies each connection to the Platform's own chat port, so 127.0.0.1:5222 stays the
/// 1.0.0.132 line's.
/// </summary>
public static class HostChatRelayChecks
{
    [Check("air.p150-host-chat-relay-copies-both-ways")]
    public static void TheRelayCopiesBothWays()
    {
        // A stand-in chat on loopback that answers each line with "ok:" and the line.
        var chat = new TcpListener(IPAddress.Loopback, 0);
        chat.Start();
        var served = Task.Run(async () =>
        {
            using var client = await chat.AcceptTcpClientAsync();
            var stream = client.GetStream();
            var buffer = new byte[64];
            var read = await stream.ReadAsync(buffer);
            var reply = Encoding.ASCII.GetBytes("ok:" + Encoding.ASCII.GetString(buffer, 0, read));
            await stream.WriteAsync(reply);
        });
        var relay = new HostChatRelay(((IPEndPoint)chat.LocalEndpoint).Port, HostChatRelay.Address, 0);
        try
        {
            TestAssert.True(relay.Start(), "the relay listens on 127.0.0.150");
            TestAssert.Equal(HostChatRelay.Address, relay.LocalEndpoint.Address);
            using var client = new TcpClient();
            client.Connect(relay.LocalEndpoint);
            var stream = client.GetStream();
            stream.Write(Encoding.ASCII.GetBytes("<stream>"));
            var buffer = new byte[64];
            stream.ReadTimeout = 5000;
            var read = stream.Read(buffer);
            TestAssert.Equal("ok:<stream>", Encoding.ASCII.GetString(buffer, 0, read));
            TestAssert.True(served.Wait(TimeSpan.FromSeconds(5)), "the stand-in chat served the relayed connection");
        }
        finally
        {
            relay.DisposeAsync().AsTask().Wait();
            chat.Stop();
        }
    }

    [Check("air.p150-host-chat-relay-taken-address-is-reported")]
    public static void ATakenAddressIsReportedNotThrown()
    {
        var holder = new TcpListener(HostChatRelay.Address, 0);
        holder.Start();
        var relay = new HostChatRelay(5232, HostChatRelay.Address, ((IPEndPoint)holder.LocalEndpoint).Port);
        try
        {
            string? said = null;
            TestAssert.False(relay.Start(line => said = line), "a taken address does not start the relay");
            TestAssert.True(said is not null && said.Contains("no chat", StringComparison.Ordinal), $"the log line: {said}");
        }
        finally
        {
            relay.DisposeAsync().AsTask().Wait();
            holder.Stop();
        }
    }

    [Check("air.p150-overlay-names-the-host-chat-address")]
    public static void TheOverlayNamesTheChatHost()
    {
        var root = Path.Combine(Path.GetTempPath(), "amberline-p150-overlay-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            AirOverlay.Configure(root, AirOverlay.ParsePlatformUrl("http://127.0.0.1:8590"), 8393, 2299, 5232, "127.0.0.150");
            var properties = File.ReadAllText(Path.Combine(root, "lol.properties"));
            TestAssert.True(properties.Contains("xmpp_server_url=127.0.0.150\r\n", StringComparison.Ordinal), "the main chat goes to 127.0.0.150");
            TestAssert.True(properties.Contains("xmpp_muc_server_url=127.0.0.1\r\n", StringComparison.Ordinal), "the rooms stay on 127.0.0.1");
            TestAssert.True(properties.Contains("xmpp_muc_server_port=5232\r\n", StringComparison.Ordinal), "the rooms use the Platform's port");

            AirOverlay.Configure(root, AirOverlay.ParsePlatformUrl("http://127.0.0.1:8590"), 8393);
            TestAssert.True(File.ReadAllText(Path.Combine(root, "lol.properties")).Contains("xmpp_server_url=127.0.0.1\r\n", StringComparison.Ordinal),
                "a friend's copy keeps 127.0.0.1");

            var refused = false;
            try { AirOverlay.Configure(root, AirOverlay.ParsePlatformUrl("http://127.0.0.1:8590"), 8393, 2299, 5232, "10.0.0.5"); }
            catch (ArgumentException) { refused = true; }
            TestAssert.True(refused, "a chat host off loopback is refused");
        }
        finally { Directory.Delete(root, true); }
    }
}
