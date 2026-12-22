// NOT SUNDIAL (Amber Classic). Teamwork between the brain seats of a team, and mistakes by difficulty.
using Amberline.Core;
using static Amberline.Simulation.Bots.Brains.MinimalBrain;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// Owner, 18 December 2026: "they each think alone; they don't think about what their teammates see or do, and do nothing together. With a
/// shared memory and each seeing the other's actions they could be very strong: know the other champions' spells, which combo to do;
/// Caitlyn could set a trap for Blitzcrank to grab into" (team fights and lane duos, both); "the bots should be aware of the jungler's
/// trouble: leash a camp if needed, help on ganks instead of waiting, talk with the jungler so it ganks a lane that is ready, not after the
/// cooldowns are spent"; "the jungler should walk the river, the brush, the fog, not the lanes: not be seen"; "each difficulty should bring
/// its mistakes: moving, calculating, judging".
/// </summary>
public sealed partial class UtilityBrain
{
    // --- Allies' kits (BrainSeats fills UnitView.Kit for an allied brain seat: its spells as of its last decision) ---

    /// <summary>A spell that holds a hero (stun, root, suppression, knock-up) for half a second or more.</summary>
    private static bool Holds(SpellView s) => s.Effect.Hold >= OpenerHold || s.Facts.Hold >= OpenerHold;
    private static double HoldTime(SpellView s) => Math.Max(s.Effect.Hold, s.Facts.Hold);

    /// <summary>Spells that drag an enemy hero to the caster, and traps a teammate can set where that hero will land.</summary>
    private static readonly HashSet<string> Pullers = new(StringComparer.OrdinalIgnoreCase) { "RocketGrab" };
    private static readonly HashSet<string> SetupTraps = new(StringComparer.OrdinalIgnoreCase) { "CaitlynYordleTrap", "JackInTheBox", "BantamTrap" };
    /// <summary>Seconds a trap is assumed to take before it can spring (not read from the scripts).</summary>
    private const double TrapArm = 0.5;

    /// <summary>Whether it plays a team rule on this occasion (<see cref="BotTuning.Teamwork"/>), drawn once per occasion for 8 s
    /// (<paramref name="lasts"/>).</summary>
    private bool Cooperates(string rule, uint id, double now, double lasts = 8.0)
    {
        if (Tuning.Teamwork >= 1.0) return true;
        if (Tuning.Teamwork <= 0.0) return false;
        var key = (rule, id);
        if (_rolls.TryGetValue(key, out var roll) && now < roll.Until) return roll.Yes;
        var yes = Uniform() < Tuning.Teamwork;
        _rolls[key] = (yes, now + lasts);
        return yes;
    }
    private readonly Dictionary<(string, uint), (bool Yes, double Until)> _rolls = new();

    // --- Crowd control chains: no two holds at once on the same hero; the next one lands as the last one ends ---

    private readonly Dictionary<uint, (double Lands, double Ends)> _allyCc = new();
    private const double ChainOverlap = 0.25;

    private void HearCc(TeamEvent e)
    {
        var known = _allyCc.TryGetValue(e.Enemy, out var held) ? held : (Lands: e.Start, Ends: 0.0);
        _allyCc[e.Enemy] = (Math.Min(known.Lands, e.Start), Math.Max(known.Ends, e.Until));
        // The hero a teammate holds is the team's focus until the hold ends and 2 s more.
        _teamFocus = e.Enemy;
        _teamFocusUntil = Math.Max(_teamFocusUntil, e.Until + 2.0);
    }

    /// <summary>
    /// Its hold spell waits while a teammate's hold on the same hero is on its way or running, until its own would land as that one ends
    /// (cast time and flight). A hold that missed (the hero not held a quarter second after it should have landed) is forgotten.
    /// </summary>
    private bool ChainWait(Observation o, SpellView s, UnitView target)
    {
        if (!_allyCc.TryGetValue(target.Id, out var held)) return false;
        if (o.Time > held.Ends || (o.Time > held.Lands + 0.25 && !target.Immobile))
        {
            _allyCc.Remove(target.Id);
            return false;
        }
        if (!Cooperates("chain", target.Id, o.Time)) return false;
        var me = o.Self.Unit;
        var flight = s.MissileSpeed is > 0.0 and < 10000.0 ? Distance(me.Position, target.Position) / s.MissileSpeed : 0.0;
        return o.Time + s.CastTime + flight < held.Ends - ChainOverlap;
    }

    /// <summary>Its own hold on its way to a hero: told to the team (when it lands and when it ends).</summary>
    private void TellCc(Observation o, SpellView s, UnitView target)
    {
        var me = o.Self.Unit;
        var flight = s.MissileSpeed is > 0.0 and < 10000.0 ? Distance(me.Position, target.Position) / s.MissileSpeed : 0.0;
        var lands = o.Time + s.CastTime + flight;
        _events.Add(new TeamEvent("cc", 0, target.Id, target.Position, lands, lands + HoldTime(s)));
    }

    // --- Peel: a hold on the hero diving its carry ---

    /// <summary>
    /// An enemy hero striking an allied marksman, mage or player from within 500, in reach of this hold spell, with the ally within 1200:
    /// the spell goes to it, whatever the rest between trades says. Not the ultimate.
    /// </summary>
    private UnitView? PeelTarget(Observation o, SpellView s, int slot)
    {
        var me = o.Self.Unit;
        if (slot == Ultimate || !Holds(s) || me.HealthFraction < 0.3 || _option == Option.Retreat) return null;
        foreach (var a in o.Allies)
        {
            if (a.Dead || !(a.Class is ChampionClass.Marksman or ChampionClass.Mage || a.Player) || Distance(a.Position, me.Position) > 1200.0) continue;
            foreach (var e in o.Enemies)
                if (!e.Dead && e.Targetable && e.Kind == UnitKind.Hero && e.AttackTarget == a.Id && Distance(e.Position, a.Position) < 500.0 &&
                    Distance(e.Position, me.Position) <= EffectiveRange(s) + e.Radius && Cooperates("peel", e.Id, o.Time))
                    return e;
        }
        return null;
    }

    // --- Lane duo: a trap where the grab will land ---

    private (uint Enemy, Position2 At, double Start, double Until)? _setup;
    private double _setupWaitSince = -100;
    private uint _setupWaitOn;
    private const double SetupWaitLimit = 1.2;

    /// <summary>
    /// A trapper beside an allied bot whose pull is ready, with an enemy hero in that pull's reach: the trap goes 120 in front of the puller,
    /// on the enemy's side, and the team is told ("setup").
    /// </summary>
    private bool SetupTrap(Observation o, SpellView s, int slot, List<BrainAction> acts)
    {
        if (!SetupTraps.Contains(s.Name) || _option == Option.Retreat) return false;
        var me = o.Self.Unit;
        foreach (var ally in o.Allies)
        {
            if (ally.Dead || ally.Kit is null || Distance(ally.Position, me.Position) > 1000.0) continue;
            var pull = ally.Kit.FirstOrDefault(k => Pullers.Contains(k.Name) && k.Ready && k.Rank > 0);
            if (pull is null) continue;
            foreach (var e in o.Enemies)
            {
                if (e.Dead || !e.Targetable || e.Kind != UnitKind.Hero || UnderEnemyTurret(o, e.Position, 0.0)) continue;
                var gap = Distance(e.Position, ally.Position);
                if (gap < 300.0 || gap > EffectiveRange(pull) + 50.0) continue;
                var point = Toward(ally.Position, e.Position, ally.Radius + 120.0);
                if (Distance(point, me.Position) > EffectiveRange(s) || !Cooperates("setup", e.Id, o.Time)) continue;
                acts.Add(BrainAction.Cast(slot, point));
                _slotTried[slot] = o.Time;
                _events.Add(new TeamEvent("setup", 0, e.Id, point, o.Time + s.CastTime + TrapArm, o.Time + 4.0));
                Task = $"cast-{slot}";
                return true;
            }
        }
        return false;
    }

    /// <summary>The puller: the hero to grab onto a teammate's trap set at its feet, once the trap can spring.</summary>
    private UnitView? SetupGrab(Observation o, SpellView s)
    {
        if (!Pullers.Contains(s.Name) || _setup is not { } set || o.Time > set.Until || o.Time < set.Start) return null;
        if (Distance(set.At, o.Self.Unit.Position) > 450.0) return null;
        return Enemy(o, set.Enemy) is { Dead: false, Targetable: true } prey ? prey : null;
    }

    /// <summary>The puller waits up to 1.2 s for a trap from an allied bot beside it whose trap is ready.</summary>
    private bool WaitForSetup(Observation o, SpellView s, UnitView target)
    {
        if (!Pullers.Contains(s.Name) || target.Immobile || target.HealthFraction < 0.25) return false;
        var me = o.Self.Unit;
        var trapper = o.Allies.Any(a => !a.Dead && a.Kit is not null && Distance(a.Position, me.Position) < 800.0 &&
            a.Kit.Any(k => SetupTraps.Contains(k.Name) && k.Ready && k.Rank > 0));
        if (!trapper || !Cooperates("setup-wait", target.Id, o.Time)) return false;
        if (_setupWaitOn != target.Id || o.Time - _setupWaitSince > 5.0) { _setupWaitOn = target.Id; _setupWaitSince = o.Time; }
        return o.Time - _setupWaitSince < SetupWaitLimit;
    }

    // --- The jungler: leash, gank calls, gank help ---

    private int _leashCamp;
    private Position2 _leashAt;
    private int _openTold;
    private const double LeashFor = 6.0, LeashShare = 0.8;
    private (uint Prey, Position2 At, double Until)? _gankHelp;
    private uint _gankHolding;
    private double _gankHoldingUntil = -100;
    private const double GankArrive = 900.0;

    /// <summary>The jungler tells its team where it opens (once).</summary>
    private void TellOpening(int camp, Position2 at)
    {
        if (_openTold == camp) return;
        _openTold = camp;
        _events.Add(new TeamEvent("open", camp, 0, at));
    }

    /// <summary>
    /// The laner nearest the jungler's opening buff (allied bots only) helps start it: it walks there before the spawn and strikes the
    /// buff monster until it is down to 80%, for 6 s after the spawn at most, at 70% health or more and with no enemy hero within 1200.
    /// Owner (18 December 2026: "won't the laners hang around the buffs and forget their farm?"): it leaves as soon as its lane's
    /// waves meet (an allied and an enemy minion of its lane within 900 of each other), so no last hit of the first wave is given up.
    /// </summary>
    private bool Leash(Observation o, List<BrainAction> acts)
    {
        if (o.Jungler || _leashCamp == 0 || o.Lanes.Count != 3) return false;
        var me = o.Self.Unit;
        var spawn = FirstSpawn(o);
        if (!BuffCamp(o, _leashCamp) || o.Time > spawn + LeashFor || me.Dead || me.HealthFraction < 0.7 ||
            Distance(me.Position, _leashAt) > 4000.0 || o.Enemies.Any(e => !e.Dead && Distance(e.Position, _leashAt) < 1200.0) ||
            !o.Allies.Any(a => a.Jungler && !a.Dead))
        {
            _leashCamp = 0;
            return false;
        }
        var met = o.Minions.Any(m => !m.Dead && m.Team == me.Team && m.Lane == o.LaneId &&
            o.Minions.Any(x => !x.Dead && x.Team != me.Team && x.Lane == o.LaneId && Distance(x.Position, m.Position) < 900.0));
        if (met) { _leashCamp = 0; return false; }
        var mine = Distance(me.Position, _leashAt);
        if (o.Allies.Any(a => !a.Dead && !a.Jungler && a.Kit is not null && Distance(a.Position, _leashAt) < mine) ||
            !Cooperates("leash", (uint)_leashCamp, o.Time))
        {
            _leashCamp = 0;
            return false;
        }
        UnitView? monster = null;
        foreach (var m in o.Monsters)
            if (m.Lane == _leashCamp && !m.Dead && m.Targetable && (monster is null || m.MaxHealth > monster.MaxHealth)) monster = m;
        if (monster is not null)
        {
            if (monster.Health < LeashShare * monster.MaxHealth) { _leashCamp = 0; return false; }
            Task = "leash";
            Attack(o, monster.Id, monster.Position, acts);
            return true;
        }
        if (o.Time >= spawn + 3.0) { _leashCamp = 0; return false; }
        Task = "leash";
        Move(o, Toward(_leashAt, o.OwnFountain, 350.0), acts);
        return true;
    }

    /// <summary>
    /// Whether the lane around an enemy hero is ready for a gank, as the jungler reads its allied laners' kits: no allied bot there (a
    /// person, or nobody) is taken as ready; an allied bot is not ready under 35% health (the hero above half), nor with every hold spell
    /// it has on cooldown (the hero above 40%).
    /// </summary>
    private static bool LaneReady(Observation o, UnitView e)
    {
        foreach (var a in o.Allies)
        {
            if (a.Dead || a.Jungler || a.Kit is null || Distance(a.Position, e.Position) > 1600.0) continue;
            if (a.HealthFraction < 0.35 && e.HealthFraction > 0.5) return false;
            var holds = a.Kit.Where(k => k.Rank > 0 && Holds(k)).ToList();
            if (holds.Count > 0 && !holds.Any(k => k.Ready) && e.HealthFraction > 0.4) return false;
        }
        return true;
    }

    /// <summary>
    /// A laner bot with a person jungling for its team calls its lane when it is gankable: in the laning phase, at 50% health or more, its
    /// hold ready (if it has one), the hero facing it within 1200 without Flash or under half health. Once every 90 s.
    /// </summary>
    private void CallGank(Observation o)
    {
        if (o.Jungler || !Laned(o) || !InLaningPhase(o) || !o.Allies.Any(a => a.Player && a.Jungler && !a.Dead)) return;
        var me = o.Self.Unit;
        if (me.HealthFraction < 0.5) return;
        var holds = o.Self.Spells.Where(s => s.Rank > 0 && Holds(s)).ToList();
        if (holds.Count > 0 && !holds.Any(s => s.Ready)) return;
        foreach (var e in o.Enemies)
        {
            if (e.Dead || Distance(e.Position, me.Position) > 1200.0 || UnderEnemyTurret(o, e.Position, 0.0)) continue;
            var why = e.FlashDown > 0.0 ? "no Flash" : e.HealthFraction < 0.5 ? "low" : null;
            if (why is null) continue;
            // Game 626 (owner: "Malzahar tells me 'gank bot' while we are top"): the lane named is the one the enemy stands in, not the
            // bot's assigned lane (Malzahar, assigned bottom, had gone top to help Mordekaiser).
            // Amber Classic (owner's game f70c57a3, 20 December 2026: Master Yi said "Gank top" at Kog'Maw by the bottom altar): on the
            // Twisted Treeline a hero off both lanes (the jungle) is on no lane to gank; LaneAt would name the bot's own lane.
            if (Tt(o) && SideLaneBeside(o, e.Position) < 0) continue;
            var at = LaneAt(o, e.Position);
            var lane = LaneLabel(o, at);
            Say(o, "gank-call-" + at, $"Gank {lane} possible: {Pretty(e.Champion)} {(why == "low" ? "low" : "sans Flash")}",
                $"Gank {lane}: {Pretty(e.Champion)} {why}", 90.0);
            return;
        }
    }

    // --- Score: collapse on a held hero, help the jungler's gank ---

    private void TeamPlay(Observation o, ref double bestAllin)
    {
        var me = o.Self.Unit;
        if (me.Dead || me.HealthFraction < Tuning.AllinHealthFloor) return;
        double Strike(UnitView e) => me.AttackRange + me.Radius + e.Radius;
        var mover = o.Self.Spells.Any(s => s.Ready && s.Rank > 0 && (s.Facts.Move & (SpellMove.Dash | SpellMove.Blink)) != 0);
        bool Odds(UnitView e) => 1 + o.Allies.Count(a => !a.Dead && Distance(a.Position, e.Position) < 1000.0) + 1 >=
            o.Enemies.Count(x => !x.Dead && Distance(x.Position, e.Position) < 1000.0);
        bool Safe(UnitView e) => !UnderEnemyTurret(o, e.Position, 0.0) || (o.Lanes.Count == 3 && Dive(o, e));
        // A hero a teammate holds (or is about to): the bots in reach join, as a player follows up an ally's stun.
        foreach (var (id, held) in _allyCc)
        {
            if (o.Time < held.Lands - 0.3 || o.Time > held.Ends + 0.5 || Enemy(o, id) is not { Dead: false, Targetable: true } prey) continue;
            if (Distance(prey.Position, me.Position) > Strike(prey) + (mover ? 700.0 : 450.0) || !Safe(prey) || !Odds(prey) ||
                !Cooperates("follow", id, o.Time)) continue;
            if (bestAllin < 0.87) { bestAllin = 0.87; _allinTarget = id; }
        }
        // The jungler's gank on its lane: its holds wait for the jungler; once the jungler is within 900 of the hero it goes in with it.
        if (!o.Jungler && _gankHelp is { } gank && o.Time < gank.Until)
        {
            var prey = Enemy(o, gank.Prey) ?? o.Enemies.Where(e => !e.Dead && Distance(e.Position, gank.At) < 1500.0)
                .OrderBy(e => Distance(e.Position, gank.At)).FirstOrDefault();
            var jungler = o.Allies.FirstOrDefault(a => a.Jungler && !a.Dead);
            if (prey is { Dead: false } && jungler is not null && Cooperates("gank", prey.Id, o.Time))
            {
                var near = Distance(jungler.Position, prey.Position);
                if (near < GankArrive && Distance(prey.Position, me.Position) < Strike(prey) + 600.0 && Safe(prey))
                {
                    if (bestAllin < 0.88) { bestAllin = 0.88; _allinTarget = prey.Id; }
                }
                else if (near < 3000.0)
                {
                    _gankHolding = prey.Id;
                    _gankHoldingUntil = o.Time + 0.6;
                }
            }
        }
        else if (_gankHelp is { } over && o.Time >= over.Until) _gankHelp = null;
    }

    // --- The jungler's ways: the river, the brush and the fog, not the lanes ---

    private const double SneakCell = 150.0, SneakFrom = 1200.0;
    private List<Position2>? _sneakPath;
    private Position2 _sneakGoal;
    private double _sneakAt = -100;
    private double[]? _laneCost;
    private bool[]? _brushCell;
    private (double X0, double Z0, int W, int H) _grid;
    private object? _gridFor;

    /// <summary>
    /// The jungler's next waypoint toward a far goal (1200 or more, Summoner's Rift, the map's grid known): a path on a 150 grid where a
    /// step costs 3.5 times more within 500 of a lane, 4 times more within 1100 of a visible enemy hero or minion or 1300 of a standing enemy
    /// turret, and 0.7 times on brush; the next point 500 or more ahead on it. Recomputed when the goal moves or after 2 s.
    /// </summary>
    private Position2 Sneak(Observation o, Position2 goal)
    {
        var me = o.Self.Unit.Position;
        if (!o.Jungler || !Laned(o) || o.Walkable is null || Distance(me, goal) < SneakFrom) return goal;
        if (_sneakPath is null || Distance(_sneakGoal, goal) > 300.0 || o.Time - _sneakAt > 2.0)
        {
            _sneakPath = SneakPath(o, me, goal);
            _sneakGoal = goal;
            _sneakAt = o.Time;
        }
        if (_sneakPath is not { Count: > 1 } path) return goal;
        var nearest = 0;
        for (var i = 1; i < path.Count; i++)
            if (Distance(path[i], me) < Distance(path[nearest], me)) nearest = i;
        for (var i = nearest; i < path.Count; i++)
            if (Distance(path[i], me) >= 500.0) return path[i];
        return goal;
    }

    private void SneakGrid(Observation o)
    {
        if (_gridFor is int map && map == o.Map && _laneCost is not null) return;
        _gridFor = o.Map;
        var routes = Routes(o);
        var points = routes.SelectMany(r => r).ToList();
        var x0 = points.Min(p => p.X) - 1500.0;
        var z0 = points.Min(p => p.Z) - 1500.0;
        var w = (int)((points.Max(p => p.X) + 1500.0 - x0) / SneakCell) + 1;
        var h = (int)((points.Max(p => p.Z) + 1500.0 - z0) / SneakCell) + 1;
        _grid = (x0, z0, w, h);
        _laneCost = new double[w * h];
        _brushCell = new bool[w * h];
        for (var j = 0; j < h; j++)
            for (var i = 0; i < w; i++)
            {
                var p = new Position2(x0 + (i + 0.5) * SneakCell, z0 + (j + 0.5) * SneakCell);
                var off = double.MaxValue;
                foreach (var route in routes)
                    for (var k = 1; k < route.Count; k++) off = Math.Min(off, SegmentGap(p, route[k - 1], route[k]));
                _laneCost[j * w + i] = off < 500.0 ? 3.5 : 1.0;
            }
        foreach (var patch in o.Brush)
            foreach (var cell in patch)
            {
                var i = (int)((cell.X - x0) / SneakCell);
                var j = (int)((cell.Z - z0) / SneakCell);
                if (i >= 0 && j >= 0 && i < w && j < h) _brushCell[j * w + i] = true;
            }
    }

    /// <summary>Summoner's Rift (three lanes) or the Twisted Treeline (two): the maps with lanes the new habits read; not the Crystal Scar.</summary>
    private static bool Laned(Observation o) => o.Lanes.Count == 3 || (Tt(o) && o.SideLanes.Count > 0);
    private static List<List<Position2>> Routes(Observation o) => o.Lanes.Count == 3 ? o.Lanes : o.SideLanes.Values.ToList();

    private static double SegmentGap(Position2 p, Position2 a, Position2 b)
    {
        var (dx, dz) = (b.X - a.X, b.Z - a.Z);
        var squared = dx * dx + dz * dz;
        var t = squared > 0.0 ? Math.Clamp(((p.X - a.X) * dx + (p.Z - a.Z) * dz) / squared, 0.0, 1.0) : 0.0;
        return Distance(p, new Position2(a.X + t * dx, a.Z + t * dz));
    }

    /// <summary>For the checks: the jungler's sneaking path.</summary>
    internal List<Position2>? SneakPathFor(Observation o, Position2 from, Position2 to) => SneakPath(o, from, to);
    internal static bool LaneReadyFor(Observation o, UnitView e) => LaneReady(o, e);

    private List<Position2>? SneakPath(Observation o, Position2 from, Position2 to)
    {
        SneakGrid(o);
        var (x0, z0, w, h) = _grid;
        int Cell(Position2 p) => Math.Clamp((int)((p.Z - z0) / SneakCell), 0, h - 1) * w + Math.Clamp((int)((p.X - x0) / SneakCell), 0, w - 1);
        Position2 Center(int c) => new(x0 + (c % w + 0.5) * SneakCell, z0 + (c / w + 0.5) * SneakCell);
        var me = o.Self.Unit;
        var watchers = new List<(Position2 At, double Reach)>();
        foreach (var e in o.Enemies) if (!e.Dead) watchers.Add((e.Position, 1100.0));
        foreach (var m in o.Minions) if (!m.Dead && m.Team != me.Team) watchers.Add((m.Position, 1100.0));
        foreach (var t in o.Structures) if (!t.Dead && t.Team != me.Team && t.Kind == UnitKind.Turret) watchers.Add((t.Position, 1300.0));
        var start = Cell(from);
        var goal = Cell(to);
        var cost = new Dictionary<int, double> { [start] = 0.0 };
        var back = new Dictionary<int, int>();
        var open = new PriorityQueue<int, double>();
        open.Enqueue(start, 0.0);
        var steps = 0;
        while (open.TryDequeue(out var c, out _) && steps++ < 20000)
        {
            if (c == goal) break;
            var (ci, cj) = (c % w, c / w);
            for (var dj = -1; dj <= 1; dj++)
                for (var di = -1; di <= 1; di++)
                {
                    if (di == 0 && dj == 0) continue;
                    var (ni, nj) = (ci + di, cj + dj);
                    if (ni < 0 || nj < 0 || ni >= w || nj >= h) continue;
                    var n = nj * w + ni;
                    var at = Center(n);
                    if (n != goal && !o.Walkable!(at)) continue;
                    var weight = _laneCost![n] * (_brushCell![n] ? 0.7 : 1.0);
                    foreach (var (seen, reach) in watchers)
                        if (Distance(seen, at) < reach) { weight *= 4.0; break; }
                    var step = SneakCell * (di != 0 && dj != 0 ? 1.4142 : 1.0) * weight;
                    var total = cost[c] + step;
                    if (cost.TryGetValue(n, out var known) && known <= total) continue;
                    cost[n] = total;
                    back[n] = c;
                    open.Enqueue(n, total + 0.7 * Distance(at, to));
                }
        }
        if (!back.ContainsKey(goal)) return null;
        var path = new List<Position2> { to };
        for (var c = back[goal]; c != start; c = back[c]) path.Add(Center(c));
        path.Reverse();
        return path;
    }

    // --- Mistakes by difficulty (only with the human hand on: the raw brain of the checks and the bench stays exact) ---

    private double _readUntil = -100, _damageRead = 1.0, _dangerRead = 1.0;
    private Position2 _slop;
    private double _slopUntil = -100;
    private readonly Dictionary<uint, bool> _slips = new();

    /// <summary>
    /// Every 8 s: its reading of its own damage is off by up to <see cref="BotTuning.CalcError"/> either way, and with the chance
    /// <see cref="BotTuning.Misjudge"/> it misjudges danger for that time, half the times too bold (0.6 of the threat), half too
    /// careful (1.5).
    /// </summary>
    private void Mistakes(Observation o)
    {
        if (!Tuning.Human) return;
        if (o.Time >= _readUntil)
        {
            _readUntil = o.Time + 8.0;
            _damageRead = Tuning.CalcError > 0.0 ? 1.0 + Tuning.CalcError * (2.0 * Uniform() - 1.0) : 1.0;
            _dangerRead = Tuning.Misjudge > 0.0 && Uniform() < Tuning.Misjudge ? (Uniform() < 0.5 ? 0.6 : 1.5) : 1.0;
        }
        o.DamageRead = _damageRead;
        o.DangerRead = _dangerRead;
        if (_slips.Count > 400) _slips.Clear();
    }

    /// <summary>A minion whose last hit it gets wrong (<see cref="BotTuning.LastHitSlip"/>), drawn once per minion.</summary>
    private bool Slips(uint minion)
    {
        if (!Tuning.Human || Tuning.LastHitSlip <= 0.0) return false;
        if (!_slips.TryGetValue(minion, out var slip)) _slips[minion] = slip = Uniform() < Tuning.LastHitSlip;
        return slip;
    }

    /// <summary>A skillshot's point off by up to <see cref="BotTuning.AimError"/>.</summary>
    private Position2 AimSlop(Position2 point)
    {
        if (!Tuning.Human || Tuning.AimError <= 0.0) return point;
        var angle = 2.0 * Math.PI * Uniform();
        var off = Tuning.AimError * Uniform();
        return new Position2(point.X + off * Math.Cos(angle), point.Z + off * Math.Sin(angle));
    }

    /// <summary>Where it walks, off by up to <see cref="BotTuning.MoveSlop"/> (a new error every 1.5 s), for a goal 250 or more away.</summary>
    private Position2 MoveSlop(Observation o, Position2 point)
    {
        // Review (owner, 18 December 2026: "many changes had the opposite effect"): the error was on every walk, retreats and fights included,
        // which made escapes zigzag. Only calm walks (grouping, farming) now.
        if (!Tuning.Human || Tuning.MoveSlop <= 0.0 || Distance(o.Self.Unit.Position, point) < 250.0 || _option is not (Option.Group or Option.Farm))
            return point;
        if (o.Time >= _slopUntil)
        {
            _slopUntil = o.Time + 1.5;
            var angle = 2.0 * Math.PI * Uniform();
            var off = Tuning.MoveSlop * Uniform();
            _slop = new Position2(off * Math.Cos(angle), off * Math.Sin(angle));
        }
        var moved = new Position2(point.X + _slop.X, point.Z + _slop.Z);
        return o.Walkable is { } walkable && !walkable(moved) ? point : moved;
    }

    // --- Farm: crash the wave and go back (owner, 18 December 2026: "no downtime; farm comes first; manage their resources; crash a
    // wave with their spells if nobody is around, take it and back, to make the most of gold and spells"; "they must be able to do it") ---

    private bool _crash;
    private double _crashSince = -100;

    /// <summary>
    /// A laner with a reason to go home (a purchase it can make with 900 gold or more, under 60% health, or under 35% mana) and its lane's
    /// enemy wave within 1200, with no enemy hero in sight within 1600 nor one gone missing within 2500, 35 s after its last trip.
    /// </summary>
    private bool CrashWanted(Observation o)
    {
        var me = o.Self.Unit;
        if (o.Jungler || me.Dead || _rest != Rest.Lane || o.Time - _lastTrip < 35.0 || (o.Lanes.Count != 3 && !Tt(o))) return false;
        var mana = o.Self.UsesMana && me.MaxMana > 0.0 ? me.Mana / me.MaxMana : 1.0;
        var buy = o.Shop is { } shop && o.Self.Gold >= 900.0 &&
            BrainBuilds.Next(BuildNow(o, shop), o.Self.Items, o.Self.Gold, shop) != 0;
        // Amber Classic (owner, 18 December 2026): its lane opponent dead (shove, then shop while he is away), or its lane partner going home.
        // Game 625 at 24:30: any teammate's recall counted here, so Wukong's trip sent Urgot and Anivia home at full health from a siege with
        // a big wave; only its lane partner's now (LanePartner: laning phase only).
        var partnerHome = o.Time - _partnerRecalledAt < 8.0 && LanePartner(o) is { } partner && partner.Id == _recallPartner;
        var reason = buy || me.HealthFraction < 0.6 || mana < 0.35 || partnerHome ||
            (OpponentDead(o) && (o.Self.Gold >= 500.0 || me.HealthFraction < 0.85 || mana < 0.6));
        if ((Tuning.LaneSight & 16) != 0 && Laned(o) && InLaningPhase(o)) reason = partnerHome || HomeWorth(o);
        if (!reason || Sieging(o) || o.Self.Buffs.Contains("ExaltedWithBaronNashor")) return false;
        if (o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 1600.0)) return false;
        if (_danger.Any(d => o.Time < d.Value.Until && Distance(d.Value.At, me.Position) < 2500.0)) return false;
        var wave = o.Minions.Any(m => !m.Dead && m.Team != me.Team && m.Lane == o.LaneId && Distance(m.Position, me.Position) < 1200.0);
        if (wave) _crashSince = o.Time;
        return wave;
    }

    /// <summary>
    /// A siege under way: an enemy turret within 1500 with at least 3 of its side's minions within 900 of it, the bot over half its health.
    /// No trip home that is not urgent then (game 625 at 24:30: three bots went home from an undefended bottom turret with a big wave).
    /// </summary>
    private static bool Sieging(Observation o)
    {
        var me = o.Self.Unit;
        if (me.HealthFraction < 0.5) return false;
        // Game 625 at 34:10 (owner: "they were 5 in our base with Baron and minions, they could kill Sona alone and end"): Urgot, Anivia
        // and Ryze went home at 80-100% from the enemy base during the inhibitor push. Any enemy structure (turret, inhibitor, nexus)
        // within 1500 counts, with 3 of its side's minions at it or 2 teammates within 1500 of the bot.
        var mates = o.Allies.Count(a => !a.Dead && !a.Recalling && Distance(a.Position, me.Position) < 1500.0);
        return o.Structures.Any(s => !s.Dead && !s.Guardian && s.Team != me.Team && s.Kind is UnitKind.Turret or UnitKind.Inhibitor or UnitKind.Nexus &&
            Distance(s.Position, me.Position) < 1500.0 &&
            (mates >= 2 || o.Minions.Count(m => !m.Dead && m.Team == me.Team && Distance(m.Position, s.Position) < 900.0) >= 3));
    }

    /// <summary>It was crashing a wave in the last 10 s and that wave is gone: the trip home.</summary>
    private bool Crashed(Observation o)
    {
        var me = o.Self.Unit;
        if (o.Time - _crashSince > 10.0 || _crash) return false;
        if (o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 1600.0)) return false;
        return !o.Minions.Any(m => !m.Dead && m.Team != me.Team && m.Lane == o.LaneId && Distance(m.Position, me.Position) < 1200.0);
    }

    /// <summary>A spell able to help clear a wave: its damage (at its rank, with its ability power ratio) at least 35% of the average health
    /// of the enemy minions within 1200.</summary>
    private static bool Clears(Observation o, SpellView s)
    {
        var me = o.Self.Unit;
        var foes = o.Minions.Where(m => !m.Dead && m.Team != me.Team && Distance(m.Position, me.Position) < 1200.0).ToList();
        if (foes.Count == 0) return false;
        var damage = (s.RankDamage >= 0.0 ? s.RankDamage : 0.6 * s.Facts.Damage) + s.Facts.ApRatio * me.AbilityPower;
        return damage >= 0.35 * foes.Average(m => m.Health);
    }

    // --- Sieges ---

    private double _stallSince = -100;

    /// <summary>
    /// Whether its side kills the turret before the turret's shots, shared between the attackers, take 60% of its health: the attackers'
    /// attacks (their attack damage at 0.7 a second where the period is unknown) against the turret's health, a shot every 0.83 s.
    /// </summary>
    private bool TurretFalls(Observation o, UnitView turret, int attackers)
    {
        var me = o.Self.Unit;
        double Rate(UnitView u) => u.AttackDamage * (u.AttackPeriod > 0.05 ? 1.0 / u.AttackPeriod : 0.7);
        var dps = Rate(me) + o.Allies.Where(a => !a.Dead && Distance(a.Position, turret.Position) < 1500.0).Sum(Rate);
        if (dps <= 0.0 || turret.Health <= 0.0) return false;
        // 1.0.0.150 (22 December 2026): 150 more armour with none of our minions by it (TurretAssistManager), and shots in a row on one hero that
        // grow by a fifth, up to three times (TurretDamageManager).
        var bare = Minded(o) && !o.Minions.Any(m => m.Team == me.Team && !m.Dead && Distance(m.Position, turret.Position) < turret.AttackRange + 50.0);
        var seconds = turret.Health * (100.0 + Math.Max(bare ? 200.0 : 0.0, turret.Armor)) / 100.0 / dps;
        var taken = seconds / 0.83 * turret.AttackDamage * 100.0 / (100.0 + Math.Max(0.0, me.Armor)) / Math.Max(1, attackers) * (Minded(o) ? 1.35 : 1.0);
        return taken <= 0.6 * me.Health;
    }

    /// <summary>A group of two or more standing 15 s within 2500 of a standing enemy structure, after 20 minutes or on the team's group plan,
    /// without pushing or fighting.</summary>
    private bool Stalled(Observation o)
    {
        var me = o.Self.Unit;
        var near = o.Structures.Any(s => !s.Dead && s.Team != me.Team && !s.Guardian && Distance(s.Position, me.Position) < 2500.0);
        var grouped = o.Allies.Count(a => !a.Dead && Distance(a.Position, me.Position) < 1500.0) >= 1;
        var idle = _option is Option.Group or Option.Farm;
        if (!(near && grouped && idle && (o.Time >= 1200.0 || _plan == Plan.Group))) { _stallSince = -100; return false; }
        if (_stallSince < 0) _stallSince = o.Time;
        return o.Time - _stallSince >= 15.0;
    }

    // --- Clones (owner, 18 December 2026: "LeBlanc should move her clone, Shaco too") ---

    private double _cloneOrdered = -100;

    /// <summary>
    /// Its clone (Shaco's hallucination, LeBlanc's image, Mordekaiser's ghost) gets an order once a second: on the run (retreat, or under
    /// 40% health) it walks 800 off its way home, to the side farther from the enemy heroes, as a decoy; in a fight it attacks the
    /// fight's hero; otherwise it goes for the nearest enemy hero within 1000 of it. Its own AI keeps it otherwise.
    /// </summary>
    private void DriveClone(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        if (o.Self.Clone == 0 || me.Dead || o.Time - _cloneOrdered < 1.0) return;
        if (_option == Option.Retreat || me.HealthFraction < 0.4)
        {
            var (dx, dz) = (o.OwnFountain.X - me.Position.X, o.OwnFountain.Z - me.Position.Z);
            var length = Math.Sqrt(dx * dx + dz * dz);
            if (length < 1.0) return;
            (dx, dz) = (dx / length, dz / length);
            Position2 Side(double sign) => new(me.Position.X + 800.0 * (0.5 * dx - sign * 0.866 * dz), me.Position.Z + 800.0 * (0.5 * dz + sign * 0.866 * dx));
            double Gap(Position2 p) => o.Enemies.Where(e => !e.Dead).Select(e => Distance(e.Position, p)).DefaultIfEmpty(1e9).Min();
            var left = Side(1.0);
            var right = Side(-1.0);
            var decoy = Gap(left) >= Gap(right) ? left : right;
            if (o.Walkable is { } walkable && !walkable(decoy)) decoy = decoy == left ? right : left;
            acts.Add(BrainAction.PetMove(o.Self.Clone, decoy));
            _cloneOrdered = o.Time;
            return;
        }
        UnitView? prey = _option is Option.Allin or Option.Trade ? Enemy(o, _focus) : null;
        prey ??= o.Enemies.Where(e => !e.Dead && e.Targetable && Distance(e.Position, o.Self.CloneAt) < 1000.0)
            .OrderBy(e => Distance(e.Position, o.Self.CloneAt)).FirstOrDefault();
        if (prey is not { Dead: false, Targetable: true }) return;
        acts.Add(BrainAction.PetAttack(o.Self.Clone, prey.Id, prey.Position));
        _cloneOrdered = o.Time;
    }

    // --- Crystal Scar: one captures, the others cover (owner, 18 December 2026) ---

    /// <summary>
    /// Its channel is covered: its teammates within 900 that are not channelling are at least as many as the enemy heroes within 900, and
    /// no enemy hero is striking it.
    /// </summary>
    private static bool Covered(Observation o)
    {
        var me = o.Self.Unit;
        var enemies = o.Enemies.Where(e => !e.Dead && Distance(e.Position, me.Position) < 900.0).ToList();
        if (enemies.Any(e => e.AttackTarget == me.Id)) return false;
        var guards = o.Allies.Count(a => !a.Dead && a.Capturing == 0 && Distance(a.Position, me.Position) < 900.0);
        return guards >= enemies.Count;
    }

    /// <summary>
    /// Under threat at its point, it channels anyway when no teammate channels this point yet, its cover holds (<see cref="Covered"/>), and
    /// it is the one of its side by the point (within 900 of it) with the lowest id: the others fight.
    /// </summary>
    private static bool CapturesUnderCover(Observation o)
    {
        var me = o.Self.Unit;
        if (o.Capture == 0 || Distance(me.Position, o.CaptureAt) > 900.0) return false;
        if (o.Allies.Any(a => !a.Dead && a.Capturing == o.Capture)) return false;
        if (!Covered(o)) return false;
        return !o.Allies.Any(a => !a.Dead && a.Id < me.Id && Distance(a.Position, o.CaptureAt) < 900.0);
    }

    /// <summary>
    /// Poppy's Diplomatic Immunity (1.0.0.132: an enemy champion; she takes no damage from the other enemy champions and deals more to it)
    /// only where it changes a fight: two or more enemy heroes within 1200. Fleeing under 40% health with two or more within 900, on the
    /// nearest in reach (the others cannot touch her); fighting (all in or trade), on the most fragile in reach (a marksman or mage first,
    /// then the lowest health). Never with a single enemy hero around.
    /// </summary>
    private UnitView? PoppyTarget(Observation o, SpellView s)
    {
        var me = o.Self.Unit;
        var reach = EffectiveRange(s);
        var near = o.Enemies.Where(e => !e.Dead && e.Targetable && e.Kind == UnitKind.Hero && Distance(e.Position, me.Position) < 1200.0).ToList();
        if (near.Count < 2) return null;
        var inReach = near.Where(e => Distance(e.Position, me.Position) <= reach + e.Radius).ToList();
        if (inReach.Count == 0) return null;
        if (me.HealthFraction < 0.4 && near.Count(e => Distance(e.Position, me.Position) < 900.0) >= 2)
            return inReach.OrderBy(e => Distance(e.Position, me.Position)).First();
        if (_option is not (Option.Allin or Option.Trade)) return null;
        return inReach.OrderBy(e => e.Class is ChampionClass.Marksman or ChampionClass.Mage ? 0 : 1).ThenBy(e => e.Health).First();
    }

    /// <summary>
    /// A dive for a sure kill, under a lane turret or a capture point: its damage once in contact kills the hero (1.25 times its health for a
    /// person), the hero is in reach (+400, or +700 with a dash or blink ready), no more enemy heroes stand by it than its side brings, and
    /// it keeps a quarter of its health after the structure's shots for the walk and 1.5 s more (a shot each 0.83 s, shared between the divers).
    /// </summary>
    private bool SureDive(Observation o, UnitView e, UnitView? structure)
    {
        var me = o.Self.Unit;
        if (structure is null || e.Dead || !e.Targetable || e.Kind != UnitKind.Hero) return false;
        var strike = me.AttackRange + me.Radius + e.Radius;
        var mover = o.Self.Spells.Any(s => s.Ready && s.Rank > 0 && (s.Facts.Move & (SpellMove.Dash | SpellMove.Blink)) != 0);
        var gap = Distance(e.Position, me.Position) - strike;
        if (gap > (mover ? 700.0 : 400.0)) return false;
        if (PlanOn(o, e, reached: true).Dealt < e.Health * (e.Human ? o.PersonBurst : 1.0)) return false;
        var divers = 1 + o.Allies.Count(a => !a.Dead && Distance(a.Position, e.Position) < 1500.0);
        var guards = o.Enemies.Count(x => !x.Dead && x.Id != e.Id && Distance(x.Position, e.Position) < 1200.0);
        if (guards > divers - 1) return false;
        var seconds = Math.Max(0.0, gap) / Math.Max(100.0, me.MoveSpeed) + 1.5;
        var taken = seconds / 0.83 * structure.AttackDamage * 100.0 / (100.0 + Math.Max(0.0, me.Armor)) / divers;
        return me.Health - taken >= 0.25 * me.MaxHealth;
    }

    private double _lastPoke = -100;

    /// <summary>
    /// A poke it can afford: outside the laning phase, or for a champion without mana, always; in it, half its mana or more, the cost of its
    /// other ready spells left after this one, and 6 s since its last poke.
    /// </summary>
    private bool PokeAffordable(Observation o, SpellView s)
    {
        var me = o.Self.Unit;
        if (!o.Self.UsesMana || me.MaxMana <= 0.0 || !Laned(o) || !InLaningPhase(o)) return true;
        // Review (owner: "passive, even in hard"): the spacing only below 70% mana, and 40% of it kept (not half).
        if (me.Mana < 0.7 * me.MaxMana && o.Time - _lastPoke < 5.0) return false;
        if (me.Mana < 0.4 * me.MaxMana) return false;
        var others = o.Self.Spells.Where(k => k.Slot != s.Slot && k.Ready && k.Rank > 0).Sum(k => k.ManaCost);
        return me.Mana - s.ManaCost >= others;
    }

    /// <summary>
    /// Kennen's combo around his marks (three Marks of the Storm stun): Electrical Surge only with a marked hero in its reach (800), cast at
    /// once on a hero with two marks (the stun) or in a fight; Slicing Maelstrom with two heroes or more within its radius (550), or in an all
    /// in on its hero within it, marked or dying to its burst; Lightning Rush in an all in to close on its hero (out of attack reach, within
    /// 700). Null for any other spell; a null target means not now.
    /// </summary>
    private (UnitView? Target, bool Kennen)? Kennen(Observation o, SpellView s, int slot)
    {
        var me = o.Self.Unit;
        var heroes = o.Enemies.Where(e => !e.Dead && e.Targetable && e.Kind == UnitKind.Hero).ToList();
        var focus = Enemy(o, _focus);
        switch (s.Name)
        {
            case "KennenBringTheLight":
            {
                var marked = heroes.Where(e => e.StormMarks > 0 && Distance(e.Position, me.Position) <= 800.0).OrderByDescending(e => e.StormMarks).FirstOrDefault();
                if (marked is null) return (null, true);
                return marked.StormMarks >= 2 || _option is Option.Allin or Option.Trade ? (marked, true) : (null, true);
            }
            case "KennenShurikenStorm":
            {
                var radius = Math.Max(s.Radius, 550.0);
                var inside = heroes.Where(e => Distance(e.Position, me.Position) <= radius).ToList();
                if (inside.Count >= 2) return (inside.OrderBy(e => e.Health).First(), true);
                // Two marks and Electrical Surge ready: the Surge stuns first, the Maelstrom after.
                var surge = o.Self.Spells.FirstOrDefault(k => k.Name == "KennenBringTheLight");
                if (focus is { StormMarks: >= 2 } && surge is { Ready: true, Rank: > 0 }) return (null, true);
                if (_option == Option.Allin && focus is { Dead: false } f && inside.Any(e => e.Id == f.Id) &&
                    (f.StormMarks > 0 || PlanOn(o, f).Kills(f, 1.0)))
                    return (f, true);
                return (null, true);
            }
            case "KennenLightningRush":
            {
                if (_option == Option.Allin && focus is { Dead: false, Targetable: true } f &&
                    Distance(f.Position, me.Position) is var gap && gap > me.AttackRange + me.Radius + f.Radius && gap < 700.0)
                    return (f, true);
                // On the run, its speed to get away from a hero within 600.
                if (_option == Option.Retreat && heroes.FirstOrDefault(e => Distance(e.Position, me.Position) < 600.0) is { } chaser)
                    return (chaser, true);
                return (null, true);
            }
        }
        return null;
    }
}
