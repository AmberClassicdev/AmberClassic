using Amberline.Core;
using Amberline.Network.Protocol;

namespace Amberline.Network.Replication;

/// <summary>
/// NOT RETAIL (the owner's choice, 21 December 2026): the route a player's own click gets goes to that player at once, instead of with the next
/// simulation step (0 to 33 ms later, 17 on average, plus the step's own time). Riot's 1.0.0.150 server answered on its frames (~32 ms), as this
/// one did. Every other client gets the route with the step, as before.
/// <para>
/// Only a click whose whole answer is that one route leaves early: a click that also ends an attack, a recall or a cast clip, or one that finds
/// other news of the hero still queued, waits for the step, so no packet of the hero is overtaken. The hero stands between two steps where
/// the last step left it, which is the route's first point. AMBERLINE_CLICK_ROUTES=0 in the server's environment turns it off.
/// </para>
/// </summary>
public sealed partial class ReplicationDelivery
{
    public static bool ClickRoutesEnabled { get; set; } = System.Environment.GetEnvironmentVariable("AMBERLINE_CLICK_ROUTES") != "0";

    /// <summary>Clicks whose route left at once, and clicks whose answer waited for the step (diagnostics, server.health).</summary>
    public static long ClickRoutesSent { get; private set; }

    public static long ClickRoutesHeld { get; private set; }

    // The queued routes the hero's own client already has; the step's flush sends them to every other observer.
    private readonly Dictionary<ReplicationMessage, ReplicationObserver> _sentToOwner = new(ReferenceEqualityComparer.Instance);

    /// <summary>The queue's length before a click is handled (<see cref="SendClickRoute"/>).</summary>
    public int QueueMark => _pending.Count;

    /// <summary>
    /// After a click of <paramref name="owner"/>'s player was handled: sends the hero's route to that client now if it is the only packet the
    /// click queued (from <paramref name="mark"/> on). True when it went out.
    /// </summary>
    public bool SendClickRoute(ReplicationObserver owner, int mark)
    {
        ArgumentNullException.ThrowIfNull(owner);
        if (!ClickRoutesEnabled || !owner.Ready || mark < 0 || _pending.Count <= mark) return false;
        if (_pending.Count == mark + 1 && _pending[mark] is PacketReplicationMessage { ObserverId: null } route &&
            route.Packet.Plaintext.Length >= 9 + 2 * 8 && route.Packet.Plaintext.Span[0] == VisionPackets.WaypointListOpcode &&
            Names(route.Packet, owner.HeroNetId) && !HeroHasQueuedNews(owner.HeroNetId, mark) &&
            owner.View.Known.Contains(owner.HeroNetId) && owner.View.Visible.Contains(owner.HeroNetId))
        {
            Send(owner, route.Packet);
            _sentToOwner[route] = owner;
            ClickRoutesSent++;
            return true;
        }
        ClickRoutesHeld++;
        return false;
    }

    // Anything queued before the click that may concern the hero, but for the routes of earlier clicks that left the same way.
    private bool HeroHasQueuedNews(uint hero, int mark)
    {
        for (var index = 0; index < mark; index++)
        {
            var message = _pending[index];
            if (_sentToOwner.ContainsKey(message)) continue;
            if (message is not PacketReplicationMessage packet || Names(packet.Packet, hero)) return true;
        }
        return World.Get(hero)?.PendingHealAnnouncements.Count > 0;
    }

    private static bool Names(PlaintextPacket packet, uint netId)
    {
        foreach (var reference in packet.EntityReferences)
            if (reference.NetId == netId) return true;
        return false;
    }
}
