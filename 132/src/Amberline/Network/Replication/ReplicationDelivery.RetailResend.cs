using Amberline.Core;
using Amberline.Network.Protocol;

namespace Amberline.Network.Replication;

public sealed partial class ReplicationDelivery
{
    // When each client last got each moving unit's route again, and its replication values in full (RetailNetwork.ResendSeconds).
    private readonly Dictionary<(ReplicationObserver Observer, uint NetId), double> _routeResentAt = new();
    private readonly Dictionary<ReplicationObserver, double> _valuesResentAt = new();

    /// <summary>
    /// With routes and 0xCD unsequenced (<see cref="RetailNetwork"/>), a lost packet is not resent by ENet. Retail resent a moving unit's
    /// route every 3 to 4 seconds (1.0.0.132 recordings), so a lost one lasted until then; this does the same: every
    /// <see cref="RetailNetwork.ResendSeconds"/> per client, the route of each moving unit it sees, from the unit's current position
    /// (<see cref="IReplicationServices.BuildWaypointReanchor"/>), and the whole of each unit's next 0xCD block
    /// (<see cref="ClientReplicationStore.ForgetAllValues"/>).
    /// </summary>
    private void ResendForUnsequencedLoss(ReplicationObserver[] active)
    {
        if (!RetailNetwork.Enabled) return;
        var now = SimulationTime();
        foreach (var observer in active)
        {
            if (observer.View.VisibilityRefreshSuppressed) continue;
            if (!_valuesResentAt.TryGetValue(observer, out var valuesAt))
                _valuesResentAt[observer] = now;
            else if (now - valuesAt >= RetailNetwork.ResendSeconds)
            {
                observer.View.Store.ForgetAllValues();
                _valuesResentAt[observer] = now;
                PruneRouteResends(active);
            }
            foreach (var netId in observer.View.Visible)
            {
                if (!observer.View.Known.Contains(netId)) continue;
                var key = (observer, netId);
                if (World.Get(netId) is not { Alive: true } entity || !IsMoving(entity) || HasLaneMarchOrders(entity))
                {
                    _routeResentAt.Remove(key);
                    continue;
                }
                if (!_routeResentAt.TryGetValue(key, out var routeAt))
                {
                    // First seen moving: its route has just gone out with the move or the reveal.
                    _routeResentAt[key] = now;
                    continue;
                }
                if (now - routeAt < RetailNetwork.ResendSeconds) continue;
                SendAll(observer, Services.BuildWaypointReanchor(entity, observer));
                _routeResentAt[key] = now;
            }
        }
    }

    /// <summary>
    /// A lane minion marching on its route already gets a short march order every 2.5 s from the minion AI (MinionAiSystem.LaneMarchOrderSeconds),
    /// which re-seats the client's copy; a second route every 3 s on top of it would only double the traffic. Its route is not resent here.
    /// </summary>
    private static bool HasLaneMarchOrders(Entity entity) =>
        entity.UnitType == UnitType.Minion && entity.MinionType is not null && entity.MinionLane is not null && !entity.LaneDone &&
        entity.AiState == "march";

    private static bool IsMoving(Entity entity) =>
        entity.Waypoints.Count > 0 ||
        entity.ForcedMove is { Completed: false, Speed: > 0 } move && entity.Position != move.Destination;

    private void PruneRouteResends(ReplicationObserver[] active)
    {
        var live = active.ToHashSet();
        foreach (var key in _routeResentAt.Keys.Where(key => !live.Contains(key.Observer) ||
                     !key.Observer.View.Visible.Contains(key.NetId)).ToArray())
            _routeResentAt.Remove(key);
        foreach (var observer in _valuesResentAt.Keys.Where(observer => !live.Contains(observer)).ToArray())
            _valuesResentAt.Remove(observer);
    }
}
