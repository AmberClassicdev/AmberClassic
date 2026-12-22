// NOT SUNDIAL (Amber Classic). The new Twisted Treeline's Shadow Altars (map 10, 1.0.0.150).
using Amberline.Core;
using static Amberline.Simulation.Bots.Brains.MinimalBrain;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// The Shadow Altars (<see cref="Maps.TwistedTreelineScript"/>: unlocked at 2:00, taken by 8 s alone on them, then locked 90 s). There is no
/// 2012 bot rule to copy (Riot's bots of the time ran on the classic Twisted Treeline); this is the port's own, in the brain's manner: each
/// altar is scored (what taking or holding it is worth, against the walk), and only a bot whose job allows it goes. The jungler takes an
/// altar near its route; a laner detours to one near its lane while its wave holds and its lane partner stays on lane, so a team never
/// leaves both lanes for the altars (the jungler is off them already); every one of them goes only healthy and with no enemy champion in
/// sight near it or the altar, stands on it until it is theirs, and goes back to its job. An enemy capture of an altar is stepped on
/// (which pauses it) by a bot near it when the fight there is even or better.
/// </summary>
public sealed partial class UtilityBrain
{
    /// <summary>The altar it is walking to or standing on (its index), -1 for none.</summary>
    private int _altar = -1;
    private double _altarSince = -100, _altarOn = -100, _altarProgress;
    private readonly double[] _altarRetry = [-100, -100];
    /// <summary>Teammates on an altar trip (their "altar" events): which altar, until when the call holds.</summary>
    private readonly Dictionary<uint, (int Altar, double Until)> _altarMates = new();

    /// <summary>How far a jungler, a laner and a defender go for an altar; the trip's limit and the wait before another try.</summary>
    private const double AltarJungleReach = 2600.0, AltarLaneReach = 2400.0, AltarDefendReach = 2600.0, AltarTripLimit = 35.0, AltarRetry = 30.0;
    /// <summary>No enemy champion in sight within these of the altar (or of the bot) for a capture of its own.</summary>
    private const double AltarClear = 1400.0, AltarClearSelf = 1000.0;
    private const double AltarHealthy = 0.5;

    private void HearAltar(TeamEvent e, uint from) => _altarMates[from] = (e.Camp, e.Until);

    private void LeaveAltar(Observation o, bool retry)
    {
        if (_altar >= 0 && retry) _altarRetry[_altar] = o.Time + AltarRetry;
        _altar = -1;
    }

    /// <summary>
    /// The altar step of a decision: picks the altar worth the walk, walks onto it and stands there until its team holds it. False when no
    /// altar calls for it (the decision goes on as usual), or when an enemy champion comes into reach on a contested altar (it fights).
    /// </summary>
    private bool Altars(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        if (!Tt(o) || o.Altars.Count == 0 || me.Dead || _plan == Plan.Defend || me.Recalling)
        {
            LeaveAltar(o, retry: false);
            return false;
        }
        var enemy = me.Team == Team.Order ? Team.Chaos : Team.Order;
        var hp = me.HealthFraction;
        AltarView? best = null;
        var bestScore = 0.0;
        var defend = false;
        foreach (var a in o.Altars)
        {
            var d = Distance(me.Position, a.Position);
            var mine = _altar == a.Index;
            if (!mine && o.Time < _altarRetry[a.Index]) continue;
            // An enemy capture running on it: stepping on it pauses the capture (and an own altar is kept), when the fight there is even.
            var stop = a.Capturing == enemy && a.Progress > 0.0;
            var take = !stop && a.Owner != me.Team && (o.Time >= a.LockedUntil || Minded(o));
            if (!stop && !take) continue;
            double score;
            if (stop)
            {
                if (!mine && d > AltarDefendReach) continue;
                if (!AltarFightEven(o, a)) continue;
                score = (a.Owner == me.Team ? 2.0 : 1.2) / (1.0 + d / 1500.0);
            }
            else if (Minded(o))
            {
                // 1.0.0.150 (22 December 2026): the team's mind says who takes which altar (TeamMind.ShareAltars).
                if (o.Mind!.AltarOf(me.Id) != a.Index) continue;
                score = 1.0;
            }
            else
            {
                if (!mine && d > (o.Jungler ? AltarJungleReach : AltarLaneReach)) continue;
                if (hp < AltarHealthy || o.Enemies.Any(e => !e.Dead && (Distance(e.Position, a.Position) < AltarClear ||
                                                                         Distance(e.Position, me.Position) < AltarClearSelf))) continue;
                // A teammate already on its way to it takes it alone.
                if (!mine && _altarMates.Any(m => m.Value.Altar == a.Index && m.Value.Until > o.Time)) continue;
                if (!mine && !AltarJobAllows(o)) continue;
                // Taking the enemy's altar also takes its tier from them.
                score = (a.Owner == enemy ? 1.5 : 1.0) / (1.0 + d / 1500.0);
            }
            // Its own trip is kept rather than switched for a slightly better one.
            if (mine) score *= 1.3;
            if (score > bestScore)
            {
                best = a;
                bestScore = score;
                defend = stop;
            }
        }
        if (best is null)
        {
            LeaveAltar(o, retry: false);
            return false;
        }
        if (_altar != best.Index)
        {
            _altar = best.Index;
            _altarSince = o.Time;
            _altarOn = -100;
        }
        var reach = best.Radius;
        var distance = Distance(me.Position, best.Position);
        // A trip that drags on, or a capture of its own that does not move while it stands there (someone unseen on it), is given up.
        if (o.Time - _altarSince > AltarTripLimit + (defend ? 0.0 : best.CaptureSeconds))
        {
            LeaveAltar(o, retry: true);
            return false;
        }
        if (distance <= reach - 60.0)
        {
            if (_altarOn < _altarSince || o.Time < best.LockedUntil) { _altarOn = o.Time; _altarProgress = best.Progress; }
            else if (!defend && best.Capturing != me.Team && o.Time - _altarOn > 3.0)
            {
                LeaveAltar(o, retry: true);
                return false;
            }
        }
        // Defending, an enemy champion in its reach: the fight is on, the ordinary decision plays it (it stays by the altar).
        if (defend && o.Enemies.FirstOrDefault(e => !e.Dead && e.Targetable && Distance(e.Position, me.Position) <= me.AttackRange + me.Radius + e.Radius + 150.0) is { })
        {
            Task = "altar-fight";
            return false;
        }
        _events.Add(new TeamEvent("altar", best.Index, 0, best.Position, o.Time, o.Time + 3.0));
        Task = defend ? "altar-defend" : "altar";
        if (o.Self.Casting || o.Self.AttackWindup) return true;
        // It walks to a spot well inside the altar's reach, on its own side of the middle, and stands there.
        var stand = Toward(best.Position, me.Position, reach * 0.35);
        if (distance > reach - 60.0 || me.Path.Count == 0 && Distance(me.Position, stand) > reach * 0.5)
            Move(o, stand, acts, avoidTurrets: false);
        return true;
    }

    /// <summary>
    /// Whether its job lets it leave for an altar: a jungler between camps (no monster it is fighting); a laner whose wave holds (no more
    /// enemy minions than its own around it) while another laner of its team is on a lane (alive, not recalling, out of its fountain), not
    /// on an altar trip itself.
    /// </summary>
    private bool AltarJobAllows(Observation o)
    {
        var me = o.Self.Unit;
        if (o.Jungler)
            return !o.Monsters.Any(m => !m.Dead && Distance(m.Position, me.Position) < 900.0 &&
                                        (m.Health < m.MaxHealth || m.AttackTarget == me.Id || m.Id == me.AttackTarget));
        if (_plan == Plan.Group) return false;
        var theirs = o.Minions.Count(m => !m.Dead && m.Team != me.Team && Distance(m.Position, me.Position) < 1500.0);
        var ours = o.Minions.Count(m => !m.Dead && m.Team == me.Team && Distance(m.Position, me.Position) < 1500.0);
        if (theirs > ours) return false;
        // Never all three off the lanes: the other laner stays.
        var partner = false;
        foreach (var a in o.Allies)
        {
            if (a.Jungler || a.Smite) continue;
            if (_altarMates.TryGetValue(a.Id, out var trip) && trip.Until > o.Time) return false;
            if (!a.Dead && !a.Recalling && OnALane(o, a.Position)) partner = true;
        }
        return partner;
    }

    /// <summary>A point within 1500 of one of the map's two lanes, out of its own fountain's reach (3000).</summary>
    private static bool OnALane(Observation o, Position2 p)
    {
        if (Distance(p, o.OwnFountain) < 3000.0) return false;
        foreach (var route in o.SideLanes.Values)
            for (var i = 1; i < route.Count; i++)
                if (SegmentDistance(p, route[i - 1], route[i]) < 1500.0) return true;
        return false;
    }

    private static double SegmentDistance(Position2 p, Position2 a, Position2 b)
    {
        var dx = b.X - a.X;
        var dz = b.Z - a.Z;
        var length = dx * dx + dz * dz;
        var t = length <= 0.0 ? 0.0 : Math.Clamp(((p.X - a.X) * dx + (p.Z - a.Z) * dz) / length, 0.0, 1.0);
        return Distance(p, new Position2(a.X + t * dx, a.Z + t * dz));
    }

    /// <summary>The fight at an altar is even or better: its side there (healthy, within 1500) at least matches the enemy champions in sight there.</summary>
    private bool AltarFightEven(Observation o, AltarView a)
    {
        var me = o.Self.Unit;
        if (me.HealthFraction < AltarHealthy) return false;
        var ours = 1 + o.Allies.Count(x => !x.Dead && x.HealthFraction >= 0.4 && Distance(x.Position, a.Position) < 1500.0);
        var theirs = o.Enemies.Count(e => !e.Dead && Distance(e.Position, a.Position) < 1500.0);
        return ours >= theirs && Threat(o, a.Position, 0, 1500.0) < me.Health * 1.2;
    }
}
