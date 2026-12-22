using Amberline.Core;
using static Amberline.Simulation.Bots.Brains.MinimalBrain;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT RETAIL (owner, 22 December 2026: "better wave management"). A bot's own lane phase as its wave asks for it: when a trip home is worth
/// the minions it costs, and when the wave has to be dealt with first.
/// </summary>
public sealed partial class UtilityBrain
{
    private const double TripEvery = 150.0, WaveWait = 25.0;
    private double _keptSince = -100.0, _keptAt = -100.0;

    /// <summary>
    /// A trip home from the lane costs a wave and a half: it is made for a real purchase, for its health or for its mana, not for each wave
    /// it has cleared.
    /// </summary>
    private bool HomeWorth(Observation o)
    {
        var me = o.Self.Unit;
        var mana = o.Self.UsesMana && me.MaxMana > 0.0 ? me.Mana / me.MaxMana : 1.0;
        if (!Laned(o) || !InLaningPhase(o)) return true;
        if (me.HealthFraction < 0.55 || mana < 0.2) return true;
        if (OpponentDead(o) && (me.HealthFraction < 0.7 || o.Self.Gold >= 800.0)) return true;
        return o.Self.Gold >= 1100.0 && o.Time - _lastTrip >= TripEvery && o.Shop is { } shop &&
            BrainBuilds.Next(BuildNow(o, shop), o.Self.Items, o.Self.Gold, shop) != 0;
    }

    /// <summary>
    /// Enemy minions at hand hold back a trip that can wait: left there they die on its turret or push its own wave in. It takes them first,
    /// <see cref="WaveWait"/> seconds at most; one hurt or without mana goes at once.
    /// </summary>
    private bool WaveKeeps(Observation o, double hp, bool dry)
    {
        if ((Tuning.LaneSight & 16) == 0 || dry || hp < 0.45 || o.Jungler || !Laned(o) || !InLaningPhase(o)) return false;
        // Those already under the enemy turret are out of its reach: nothing to wait for.
        var me = o.Self.Unit;
        if (o.Minions.Count(m => !m.Dead && m.Team != me.Team && m.Lane == o.LaneId && Distance(m.Position, me.Position) < 1200.0 &&
                !UnderEnemyTurret(o, m.Position, 0.0)) < 2) return false;
        if (o.Time - _keptAt > 5.0) _keptSince = o.Time;
        _keptAt = o.Time;
        return o.Time - _keptSince < WaveWait;
    }
}
