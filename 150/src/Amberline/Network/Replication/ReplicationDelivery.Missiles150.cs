namespace Amberline.Network.Replication;

public sealed partial class ReplicationDelivery
{
    // Patch 150: the 1.0.0.150 MissileReplication carries the missile's age (timeFromCreation, Patch150Wire.MissileReplication), which the
    // 132 packet has no field for. A missile's flight refreshes it every step from its launch step on (BbLineMissile, BbCircleMissile,
    // BbSpellProjectile through ChampionSpellSupport.RefreshMissile), so the step of its first MissileReplicationMessage is its launch.
    // Reconstruction: the age is counted from that step, so it can be short by up to one simulation step.
    private readonly Dictionary<uint, double> _missileLaunch = new();

    private void NoteMissile(uint missileNetId)
    {
        if (missileNetId != 0) _missileLaunch.TryAdd(missileNetId, SimulationTime());
    }

    /// <summary>Seconds since the missile's launch step, 0 for a missile this delivery has not seen.</summary>
    public float MissileAge(uint missileNetId) =>
        _missileLaunch.TryGetValue(missileNetId, out var launch) ? (float)Math.Max(0.0, SimulationTime() - launch) : 0f;
}
