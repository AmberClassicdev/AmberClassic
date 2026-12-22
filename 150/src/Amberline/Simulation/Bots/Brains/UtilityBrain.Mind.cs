using Amberline.Core;
using static Amberline.Simulation.Bots.Brains.MinimalBrain;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT RETAIL (owner, 22 December 2026: the bots' overhaul). How a bot plays what its team's mind (<see cref="TeamMind"/>) decides: the
/// errand becomes its lane and plan, the team's call on a fight replaces its own guess at it, and its walks home go round the enemy.
/// </summary>
public sealed partial class UtilityBrain
{
    private TeamMind.Orders _errand;
    private TeamMind.Call _call;
    private double _siegedAt = -100.0;

    /// <summary>It plays with its team's mind (<see cref="BotTuning.TeamMind"/>).</summary>
    private bool Minded(Observation o) => Tuning.TeamMind && o.Mind is not null;

    /// <summary>The team's errand becomes its plan, its lane, or its capture point.</summary>
    private void MindPlan(Observation o)
    {
        var me = o.Self.Unit;
        _errand = o.Mind!.OrdersOf(me.Id);
        _call = o.Mind.FightOf(me.Id);
        // Weaker teams miss some of their chances (BotTuning.Teamwork), but together: drawn bot by bot, one or two of the five an easy team had
        // sent went to the turret and died there, and as few came to defend. A base that falls brings everybody home at any level.
        // (Not on the Proving Grounds: with one lane there is no other place to be, and a bot halfway down it only weakened every push.)
        if (o.Map != Aram && _errand.Kind is TeamMind.Errand.Press or TeamMind.Errand.Boss && _errand.Why is not ("asked" or "end") && !o.Mind.Heeds(_errand.Target, 0.5 + 0.5 * Tuning.Teamwork, o.Time))
            _errand = new TeamMind.Orders(TeamMind.Errand.Lane, _lane, 0, me.Position, 0.55, "own");
        _plan = Plan.None;
        _planLane = -1;
        // The Proving Grounds' towers carry the names of two lanes (T1_C, T2_L) on its only one.
        if (o.Map == Aram) foreach (var s in o.Structures) if (s.RoleLane >= 0) s.RoleLane = o.LaneId;
        if (o.Map == CrystalScar)
        {
            if (_errand.Target == 0) return;
            o.Capture = _errand.Kind == TeamMind.Errand.Take ? _errand.Target : 0;
            o.CaptureAt = _errand.At;
            o.Lane.Clear();
            o.Lane.Add(o.OwnFountain);
            o.Lane.Add(_errand.At);
            return;
        }
        if (_errand.Kind is TeamMind.Errand.None or TeamMind.Errand.Come) return;
        if (_errand.Kind == TeamMind.Errand.Boss)
        {
            var camp = (int)_errand.Target;
            _joinUntil[camp] = o.Time + 3.0;
            _retryUntil.Remove(camp);
            _checkedUntil.Remove(camp);
            _planWhy = _errand.Why;
            return;
        }
        _planWhy = _errand.Why;
        if (_errand.Kind == TeamMind.Errand.Defend) _plan = Plan.Defend;
        else if (_errand.Kind == TeamMind.Errand.Press || _errand.Why == "group") _plan = Plan.Group;
        TakeLane(o, _errand.Lane);
        _planLane = _plan == Plan.None ? -1 : _errand.Lane;
    }

    /// <summary>A person asked it to come somewhere: it walks there, and plays as usual on the way and once there.</summary>
    private bool AnswerCall(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        if (_errand.Kind != TeamMind.Errand.Come || o.Self.Casting || Distance(me.Position, _errand.At) < 500.0) return false;
        // A camp or a minion it is about to have is not left for it: it goes between two blows.
        if (_option is not (Option.Group or Option.Farm) || o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 900.0)) return false;
        Move(o, _errand.At, acts);
        Task = "ping";
        return true;
    }

    /// <summary>Its lane phase over, it clears waves as fast as it can: the wave pushed is what takes turrets, and the gold is the same.</summary>
    private bool Shoving(Observation o) => Minded(o) && o.Map != CrystalScar && !o.Mind!.Laning &&
        _errand.Kind is TeamMind.Errand.Lane or TeamMind.Errand.Press or TeamMind.Errand.Defend;

    /// <summary>On the Rift: called with the others to a structure of theirs (TeamMind.Guard).</summary>
    private bool Guards(Observation o) => Minded(o) && o.Lanes.Count == 3 && !o.Mind!.Laning && _errand is { Kind: TeamMind.Errand.Defend, Target: not 0 };

    /// <summary>The team's mind has given it a lane's waves to take.</summary>
    private bool Waved(Observation o) => Minded(o) && Tuning.Waves && !o.Mind!.Laning && _errand.Kind == TeamMind.Errand.Lane;

    /// <summary>A minion further along the lane than the team's mind holds safe for it; one it reaches from where it may stand is not.</summary>
    private bool TooDeep(Observation o, UnitView m) => Waved(o) &&
        Progress(o, m.Position) > _errand.Depth + (o.Self.Unit.AttackRange + 150.0) / LaneLength(o);

    private void TakeLane(Observation o, int lane)
    {
        var route = lane >= 0 && lane < o.Lanes.Count ? o.Lanes[lane] : o.SideLanes.TryGetValue(lane, out var side) ? side : null;
        if (route is null || route.Count < 2) return;
        if (o.Lanes.Count == 3 && _lane != lane) (_lane, _laneSince) = (lane, o.Time);
        o.LaneId = lane;
        o.Lane.Clear();
        o.Lane.AddRange(route);
    }

    /// <summary>How it reads the team's estimate: right or wrong by its difficulty (<see cref="BotTuning.FightRead"/>), six seconds at a time.</summary>
    private double ReadEdge(Observation o)
    {
        var h = unchecked((o.Self.Unit.Id ^ _seed) * 2654435761u + (uint)(o.Time / 6.0) * 2246822519u);
        h ^= h >> 15;
        h = unchecked(h * 2654435761u);
        h ^= h >> 13;
        return _call.Edge + Tuning.FightRead * (2.0 * (h & 0xFFFF) / 65535.0 - 1.0);
    }

    private static readonly HashSet<string> OwnGuess = new(StringComparer.Ordinal)
        { "outpowered", "outnumbered", "outpowered-hurt", "danger", "race", "person", "ahead", "pressed", "mobbed", "retreat-low", "losing" };

    /// <summary>
    /// The team's call on the fight it stands in, in place of its own head count: all go in on the same hero, all wait for those on their
    /// way, or all leave. Its own neck still counts: nearly dead and struck, it steps out of a fight its side is winning.
    /// </summary>
    private void MindFight(Observation o, ref double bestAllin, ref double bestTrade)
    {
        if (!Minded(o) || (_call.Stance == TeamMind.Stance.None && !Brawls(o))) return;
        if (BreakChannel(o, out var channeller))
        {
            if (OwnGuess.Contains(RetreatWhy)) { _scores[(int)Option.Retreat] = 0.0; RetreatWhy = ""; }
            bestAllin = 0.92;
            _allinTarget = channeller!.Id;
            return;
        }
        var me = o.Self.Unit;
        // The nexus falls first: nobody fights nor leaves.
        if (_errand is { Kind: TeamMind.Errand.Press, Why: "end" } && Distance(_errand.At, me.Position) < 1800.0)
        {
            bestAllin = bestTrade = 0.0;
            _scores[(int)Option.Retreat] = 0.0;
            RetreatWhy = "";
            return;
        }
        if (Brawls(o)) { AbyssFight(o, ref bestAllin, ref bestTrade); return; }
        var hp = me.HealthFraction;
        var edge = ReadEdge(o);
        var stance = _call.Stance;
        // A person has just called them back from here: a fight won is finished, any other is left.
        if (edge < 0.3 && stance is TeamMind.Stance.Engage or TeamMind.Stance.Even or TeamMind.Stance.Gather && o.Mind!.Warned(me.Position, o.Time)) stance = TeamMind.Stance.Leave;
        if (stance == TeamMind.Stance.Engage && edge < -0.1) stance = TeamMind.Stance.Even;
        else if (stance == TeamMind.Stance.Leave && edge > 0.1) stance = TeamMind.Stance.Even;
        else if (stance == TeamMind.Stance.Even && edge < -0.5) stance = TeamMind.Stance.Leave;
        else if (stance == TeamMind.Stance.Even && edge > 0.55) stance = TeamMind.Stance.Engage;
        // There is nothing after the nexus: struck and half down, it is fought for, won or not.
        if (stance is TeamMind.Stance.Leave or TeamMind.Stance.Gather or TeamMind.Stance.Even && o.Structures.FirstOrDefault(s => s.Team == me.Team && s is { Kind: UnitKind.Nexus, Dead: false }) is
                { Targetable: true, HealthFraction: < 0.5 } nexus && Distance(nexus.Position, me.Position) < 2500.0 &&
            o.Enemies.Any(e => !e.Dead && Distance(e.Position, nexus.Position) < 1100.0)) (stance, edge) = (TeamMind.Stance.Engage, Math.Max(edge, 0.0));
        double Strike(UnitView e) => me.AttackRange + me.Radius + e.Radius;
        var nearest = o.Enemies.Where(e => !e.Dead).Select(e => Distance(e.Position, me.Position) - Math.Max(e.AttackRange, 450.0)).DefaultIfEmpty(9999.0).Min();
        var retreat = (int)Option.Retreat;
        switch (stance)
        {
            case TeamMind.Stance.Engage:
            {
                var struck = o.Enemies.Any(e => !e.Dead && e.AttackTarget == me.Id) || TurretTargetsMe(o);
                var spent = !o.Self.Buffs.Contains("UndyingRage") && (hp < 0.15 || (hp < Tuning.TeamSpent && struck && _call.Edge < 1.2)) && !Finishing(o);
                if (spent) { bestAllin = 0.0; return; }
                if (OwnGuess.Contains(RetreatWhy)) { _scores[retreat] = 0.0; RetreatWhy = ""; }
                UnitView? pick = null;
                var best = double.MaxValue;
                foreach (var e in o.Enemies)
                {
                    if (e.Dead || !e.Targetable || e.Kind != UnitKind.Hero) continue;
                    var away = Math.Max(0.0, Distance(e.Position, me.Position) - Strike(e));
                    if (away > 900.0 || OffPoint(o, e) || (UnderEnemyTurret(o, e.Position, 0.0) && !(edge > 0.6 && hp > 0.5) && !Dive(o, e))) continue;
                    if (o.Lanes.Count == 3 && Distance(e.Position, o.EnemyFountain) < 1500.0) continue;
                    // A hero getting away for nothing is let go: only one it catches, one held, or one busy with a teammate.
                    var gone = away > 150.0 && !e.Immobile && e.Path.Count > 0 && e.MoveSpeed >= me.MoveSpeed - 10.0 &&
                        Distance(e.Path[^1], me.Position) > Distance(e.Position, me.Position) + 50.0;
                    if (gone && !(e.HealthFraction < 0.35 && away < 450.0)) continue;
                    var cost = e.Health * (1.0 + Math.Max(e.Armor, e.SpellBlock) / 100.0) * (1.0 + away / 500.0) * (e.Id == _call.Focus ? 0.55 : 1.0) *
                        (e.Class is ChampionClass.Tank ? 1.3 : 1.0) * (e.Id == _focus ? 0.85 : 1.0);
                    if (cost < best) (best, pick) = (cost, e);
                }
                if (pick is null) { bestAllin = 0.0; return; }
                // Alone against one in lane, a hero out of reach is poked before it is run at.
                if (_call.Ours == 1 && Distance(pick.Position, me.Position) > Strike(pick) + 200.0 && pick.HealthFraction > 0.5 && bestAllin < 0.5)
                {
                    if (bestTrade < 0.72) (bestTrade, _tradeTarget) = (0.72, pick.Id);
                    return;
                }
                bestAllin = 0.92;
                _allinTarget = pick.Id;
                return;
            }
            case TeamMind.Stance.Gather:
                if (Finishing(o)) return;
                bestAllin = bestTrade = 0.0;
                if (nearest < 450.0 && _scores[retreat] < 0.82) { _scores[retreat] = 0.82; RetreatWhy = "gather"; }
                return;
            case TeamMind.Stance.Leave:
                if (Finishing(o) && Enemy(o, _allinTarget) is { } last && Distance(last.Position, me.Position) <= Strike(last) + 100.0) return;
                bestAllin = bestTrade = 0.0;
                if (nearest < 700.0 && _scores[retreat] < 0.88) { _scores[retreat] = 0.88; RetreatWhy = "team-leave"; }
                return;
            case TeamMind.Stance.Even:
                // No fight to the death on a coin's toss; a kill it has in hand stays one.
                if (Enemy(o, _allinTarget) is { } foe && bestAllin < 0.95 && !Finishing(o) &&
                    !PlanOn(o, foe).Kills(foe, 1.0)) bestAllin = Math.Min(bestAllin, edge > 0.1 ? bestAllin : 0.0);
                return;
        }
    }

    /// <summary>The structure its team goes for now and that it may strike: its share of the turret's shots is counted in the team's estimate.</summary>
    private bool MindPresses(Observation o, UnitView s, int attackers, int defenders, int under)
    {
        if (!Minded(o) || _errand.Kind != TeamMind.Errand.Press || _errand.Target != s.Id) return false;
        if (_errand.Why == "end") return true;
        var me = o.Self.Unit;
        if (me.HealthFraction < (Brawls(o) ? 0.25 : 0.4)) return false;
        if (s.Kind != UnitKind.Turret) return attackers >= defenders;
        return under >= 2 || (attackers >= Math.Max(2, defenders + 1) && (TurretFalls(o, s, attackers) || under >= 1)) || (defenders == 0 && TurretFalls(o, s, attackers));
    }

    private uint _stormAt;
    private double _stormUntil = -100.0;

    /// <summary>
    /// On the Rift after the lane phase, a fight won is turned into the turret its team goes for: those there strike it down together, wave or
    /// not. Each used to judge the turret alone (its own share of the shots, the enemy wave first, out as soon as it was shot at), and five of
    /// ours against two walked in and out of a turret at 500 health for thirty seconds. They must be two more than its defenders, take it
    /// before the dead are back and for less than half of their health together; one it would bring down leaves.
    /// </summary>
    private bool PressesWon(Observation o, UnitView s, int defenders, int under)
    {
        if (!Minded(o) || o.Lanes.Count != 3 || o.Mind!.Laning || s.Kind != UnitKind.Turret || !s.Targetable) return false;
        if (_errand.Kind != TeamMind.Errand.Press || _errand.Target != s.Id || o.Mind.Lead <= 0) return false;
        if (_call.Stance is TeamMind.Stance.Leave or TeamMind.Stance.Gather) return false;
        var me = o.Self.Unit;
        var shot = 1.35 * s.AttackDamage * 100.0 / (100.0 + Math.Max(0.0, me.Armor));
        if (me.HealthFraction < 0.4 || me.Health < 3.0 * shot || Distance(me.Position, s.Position) > 2500.0) return false;
        var team = o.Allies.Where(a => !a.Dead && a.HealthFraction >= 0.4 &&
            (Distance(a.Position, me.Position) < 1500.0 || Distance(a.Position, s.Position) < 1500.0)).Append(me).ToList();
        var held = _stormAt == s.Id && o.Time < _stormUntil;
        if (team.Count < Math.Max(2, defenders + (held ? 1 : 2))) return false;
        var dps = team.Sum(u => u.AttackDamage * (u.AttackPeriod > 0.05 ? 1.0 / u.AttackPeriod : 0.7));
        var seconds = s.Health * (100.0 + Math.Max(under == 0 ? 200.0 : 0.0, s.Armor)) / 100.0 / Math.Max(1.0, dps);
        if (seconds + 2.0 > o.Mind.Window) return false;
        if (under < 2 && seconds / 0.83 * shot > 0.5 * team.Sum(u => u.Health)) return false;
        (_stormAt, _stormUntil) = (s.Id, o.Time + 4.0);
        return true;
    }

    /// <summary>A fight of its team it arrives in time to change: it goes there by the grid's way.</summary>
    private bool MindJoin(Observation o, List<BrainAction> acts)
    {
        if (!Minded(o) || o.Self.Casting || o.Self.Unit is not { Dead: false } me || me.HealthFraction < 0.4) return false;
        if (_option is Option.Retreat or Option.Allin or Option.Trade || _call.Stance != TeamMind.Stance.None) return false;
        if (o.Mind!.JoinOf(me.Id, o.Time) is not { } at || OffErrand(o, at) || !Cooperates("join", (uint)(at.X / 1500.0), o.Time)) return false;
        Task = "join";
        Move(o, at, acts);
        return true;
    }

    private Position2? _way;
    private double _wayAt = -100.0;

    /// <summary>
    /// The way out: over the map's grid to its nearest own turret behind it, or its fountain, each cell dearer the nearer the enemy heroes
    /// that see it coming and the enemy turrets are, so it goes round them rather than back along the lane through them.
    /// </summary>
    private bool MindFlee(Observation o, List<BrainAction> acts)
    {
        if (!Minded(o) || o.Walks is not { } grid) return false;
        var me = o.Self.Unit;
        var foes = o.Enemies.Where(e => !e.Dead && Distance(e.Position, me.Position) < 2500.0).ToList();
        if (foes.Count == 0) return false;
        if (o.Time - _wayAt >= 0.4 || _way is null || Distance(_way.Value, me.Position) < 150.0)
        {
            _wayAt = o.Time;
            var home = Distance(me.Position, o.OwnFountain);
            var goal = _call.Stance == TeamMind.Stance.Gather && Distance(_call.Rally, me.Position) > 300.0 ? _call.Rally
                : o.Structures.Concat(o.Points).Where(s => s.Team == me.Team && !s.Dead && s.Kind == UnitKind.Turret && Distance(s.Position, o.OwnFountain) < home - 200.0 &&
                        !foes.Any(e => Distance(e.Position, s.Position) + 300.0 < Distance(me.Position, s.Position)))
                    .OrderBy(s => Distance(s.Position, me.Position)).Select(s => (Position2?)Toward(s.Position, o.OwnFountain, 250.0)).FirstOrDefault()
                    ?? o.OwnFountain;
            if (Distance(goal, me.Position) < 400.0) goal = o.OwnFountain;
            var towers = o.Structures.Where(s => s.Team != me.Team && !s.Dead && s.Kind == UnitKind.Turret).ToList();
            _way = grid.Route(me.Position, goal, p =>
            {
                var price = 1.0;
                foreach (var e in foes)
                {
                    var reach = Math.Max(e.AttackRange, 500.0) + 350.0;
                    var gap = Distance(e.Position, p);
                    if (gap < reach) price += 8.0 * (1.0 - gap / reach) + 1.0;
                }
                foreach (var t in towers) if (Distance(t.Position, p) < t.AttackRange + 150.0) price += 6.0;
                return price;
            }, 600.0);
        }
        if (_way is not { } way) return false;
        Move(o, way, acts);
        return true;
    }
}
