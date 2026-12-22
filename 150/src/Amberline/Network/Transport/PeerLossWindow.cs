namespace Amberline.Network.Transport;

/// <summary>
/// What one client was sent and what had to be sent again, summed over a log window. ENet clears its own two counters about every 10 s
/// (protocol.c, ENET_PEER_PACKET_LOSS_INTERVAL), so the differences between one-second samples are summed; what was counted between the
/// last sample and a clear is missed, which makes <see cref="Sent"/> and <see cref="Lost"/> lower bounds. ENet counts every command as
/// sent, reliable or not, but only a reliable one can be found lost (no acknowledgement in time, or an acknowledgement that was itself
/// lost): the rate to read is <see cref="Lost"/> over <see cref="ReliableQueued"/>. A route goes out unreliable, so its loss is never
/// counted; the reliable packets travel the same way and give its order of magnitude.
/// </summary>
public sealed class PeerLossWindow
{
    private long _lastQueued;
    private uint _lastSent;
    private uint _lastLost;

    public PeerLossWindow(long now, long reliableQueued, uint sent, uint lost)
    {
        Since = now;
        (_lastQueued, _lastSent, _lastLost) = (reliableQueued, sent, lost);
    }

    /// <summary>When the window started, on the caller's clock.</summary>
    public long Since { get; private set; }
    public long ReliableQueued { get; private set; }
    public long Sent { get; private set; }
    public long Lost { get; private set; }

    public void Sample(long reliableQueued, uint sent, uint lost)
    {
        // Either counter going down means ENet cleared both since the last sample.
        var cleared = sent < _lastSent || lost < _lastLost;
        ReliableQueued += reliableQueued - _lastQueued;
        Sent += cleared ? sent : sent - _lastSent;
        Lost += cleared ? lost : lost - _lastLost;
        (_lastQueued, _lastSent, _lastLost) = (reliableQueued, sent, lost);
    }

    public void Restart(long now) => (Since, ReliableQueued, Sent, Lost) = (now, 0, 0, 0);
}
