using System.Net;
using System.Net.Sockets;

namespace Amberline.Platform;

/// <summary>
/// NOT RETAIL (1.0.0.150 line, 19 December 2026): the main chat connection of an AIR 1.70 client started on the host PC ("Play on this PC").
/// The client always dials port 5222 (ChatServiceImpl.connect: a port of 0 becomes 5222, 5223 with SSL) on the host named by
/// <c>xmpp_server_url</c> (InitializeMultiValuePropertiesAction, read from the 1.70 client's ClientLibSystem.dat and mod_ser.dat). The
/// 1.0.0.132 line's Platform holds 127.0.0.1:5222 and must stay as it is, so this line listens on its own loopback address,
/// <see cref="Address"/> port 5222, and the host's AIR copy names that address (<c>AirOverlay.Configure</c>'s chatHost). Each connection is
/// copied byte for byte to this line's own chat listener on 127.0.0.1:<see cref="PlatformLine.XmppPort"/>; the chat sees a loopback client,
/// as it would with a direct connection. Windows and Linux route the whole 127.0.0.0/8 range to loopback, so the address needs no setup.
/// A failure to listen (another program holds the address) is logged and the Platform runs on: only the host's own chat is missing then.
/// </summary>
public sealed class HostChatRelay : IAsyncDisposable
{
    /// <summary>This line's loopback address for the host's own chat; .150 names the line.</summary>
    public static readonly IPAddress Address = IPAddress.Parse("127.0.0.150");

    /// <summary>The port the AIR 1.70 client's main chat connection always uses.</summary>
    public const int ClientChatPort = 5222;

    private readonly TcpListener _listener;
    private readonly IPEndPoint _target;
    private readonly CancellationTokenSource _stop = new();
    private Task? _accepting;

    public HostChatRelay(int targetPort, IPAddress? listenAddress = null, int listenPort = ClientChatPort)
    {
        if (targetPort is < 1 or > 65535) throw new ArgumentOutOfRangeException(nameof(targetPort));
        _listener = new TcpListener(listenAddress ?? Address, listenPort);
        _target = new IPEndPoint(IPAddress.Loopback, targetPort);
    }

    /// <summary>The endpoint this relay listens on once started.</summary>
    public IPEndPoint LocalEndpoint => (IPEndPoint)_listener.LocalEndpoint;

    /// <summary>Starts listening; false (with the reason in <paramref name="log"/>) when the address cannot be taken.</summary>
    public bool Start(Action<string>? log = null)
    {
        try
        {
            _listener.Start(16);
        }
        catch (SocketException error)
        {
            log?.Invoke($"Host chat relay: {_listener.LocalEndpoint} is not available ({error.SocketErrorCode}); the AIR client on this PC will have no chat.");
            return false;
        }
        _accepting = AcceptAsync(_stop.Token);
        log?.Invoke($"Host chat relay: {LocalEndpoint} -> {_target} (the AIR 1.70 client on this PC).");
        return true;
    }

    private async Task AcceptAsync(CancellationToken stop)
    {
        while (!stop.IsCancellationRequested)
        {
            TcpClient client;
            try { client = await _listener.AcceptTcpClientAsync(stop); }
            catch (Exception error) when (error is OperationCanceledException or ObjectDisposedException or SocketException) { return; }
            _ = PipeAsync(client, stop);
        }
    }

    private async Task PipeAsync(TcpClient client, CancellationToken stop)
    {
        using (client)
        using (var upstream = new TcpClient())
        {
            try
            {
                client.NoDelay = true;
                upstream.NoDelay = true;
                await upstream.ConnectAsync(_target, stop);
                var down = client.GetStream();
                var up = upstream.GetStream();
                using var linked = CancellationTokenSource.CreateLinkedTokenSource(stop);
                var first = await Task.WhenAny(down.CopyToAsync(up, linked.Token), up.CopyToAsync(down, linked.Token));
                await linked.CancelAsync();
                await first;
            }
            catch (Exception error) when (error is IOException or SocketException or OperationCanceledException or ObjectDisposedException) { }
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        _listener.Stop();
        if (_accepting is not null) await _accepting;
        _stop.Dispose();
    }
}
