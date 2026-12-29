using Amberline.Core;

namespace Amberline.Simulation.Bots.Brains;

public sealed partial class TeamMind
{
    /// <summary>
    /// What the team asks of a bot: its own lane phase (None), the waves of a lane (Lane), a structure with the others (Press), a structure
    /// of its own to hold (Defend), Dragon or Baron (Boss), a capture point to take or keep (Take, Keep), a place a person asked them to come to (Come).
    /// </summary>
    public enum Errand { None, Lane, Press, Defend, Boss, Take, Keep, Come }

    /// <param name="Depth">How far along its lane it may go without the team (1: no limit).</param>
    /// <param name="Bare">The turret falls to those sent before its shots take half their health, sooner than with a wave (BareSeconds).</param>
    public readonly record struct Orders(Errand Kind, int Lane = -1, uint Target = 0, Position2 At = default, double Depth = 1.0, string Why = "", bool Bare = false);

    private readonly Dictionary<uint, Orders> _orders = new();
    private readonly Dictionary<uint, double> _orderedAt = new();

    public Orders OrdersOf(uint hero) => _orders.TryGetValue(hero, out var orders) ? orders : default;

    /// <summary>The lane phase is over for the whole team at once: 14 minutes (10 on the Twisted Treeline), or two outer turrets down.</summary>
    public bool Laning { get; private set; } = true;

    /// <summary>Living heroes, ours less theirs, and the seconds until the first of their dead is back.</summary>
    public int Lead { get; private set; }
    public double Window { get; private set; }

    /// <summary>
    /// A fight won outright on the Rift: two more of ours alive, and no more than three of theirs. Until they are back everyone takes what there is
    /// to take. The window above ends with the first of them: with all five dead, two of ours in full health went home to spend their gold.
    /// </summary>
    public bool Rout { get; private set; }

    /// <summary>The Rift's end of game (BotTuning.Closes); the Twisted Treeline's is set in TeamMind.Treeline.cs, the Proving Grounds and the Crystal Scar have none.</summary>
    public bool Closes { get; private set; }

    private uint _press;
    private int _pressLane = -1;
    private double _pressWorth;
    private double _pressUntil = -100.0;
    private int _groupLane = -1;
    private double _groupSince = -100.0;

    /// <summary>
    /// On the Rift after the lane phase the team keeps to a plan. Every second it weighed the map afresh, and a sight lost or won turned
    /// it: an order lasted four seconds, one in three came back within twelve, and nothing begun was finished.
    /// </summary>
    private bool _steady;
    /// <summary>How long a plan that was good stands when it no longer looks so, those in sight not being the reason.</summary>
    private double Grace => _tuning.PressGrace;
    /// <summary>How long after ours one of theirs may come and still be of the same fight (BotTuning.Closes).</summary>
    private double Soon => _tuning.PressSoon;
    private double _pressSure = -100.0, _bossSure = -100.0;

    private sealed class LaneNow
    {
        public required int Id;
        public required List<Position2> Route;
        /// <summary>The furthest of our minions and the nearest of theirs, as shares of the lane from our side.</summary>
        public double Ours, Theirs = 1.0;
        public int OurMinions, TheirMinions;
        /// <summary>The lane's next enemy structure and our own foremost one.</summary>
        public UnitView? Next, Own;
        public Position2 Meeting;
    }

    private void ReadMap(Observation o, List<UnitView> ours)
    {
        Lead = ours.Count(u => !u.Dead) - (ours.Count - o.EnemiesDead);
        var back = _foes.Values.Where(t => t.Dead).Select(t => t.Back - o.Time).DefaultIfEmpty(0.0).Min();
        Window = Math.Max(0.0, back);
        if (o.Map == GameMaps.CrystalScar) { ReadPoints(o, ours); return; }
        var lanes = Lanes(o);
        if (lanes.Count == 0) { _orders.Clear(); return; }
        if (Laning)
        {
            var outer = o.Structures.Count(s => s.Kind == UnitKind.Turret && s.Dead && s.RoleLane >= 0);
            var small = lanes.Count == 2;
            if (o.Time >= (small ? 600.0 : _tuning.LaneEnd) || (o.Time >= (small ? 420.0 : 600.0) && outer >= 2) || lanes.Count == 1) Laning = false;
        }
        // Each mode has its own plan and its own file; the lane plan (Assign) is what they share.
        if (GameMaps.IsTreeline(o.Map)) ReadTreeline(o, ours, lanes);
        else if (lanes.Count == 1) ReadAbyss(o, ours, lanes);
        else
        {
            Closes = _tuning.Closes && !Laning && lanes.Count == 3;
            Rout = Closes && Lead >= 2 && ours.Count - o.EnemiesDead <= 3;
            Assign(o, ours, lanes);
        }
        if (BotTrace.On)
            BotTrace.Line($"{o.Time:0} {_team} lanes {string.Join(" ", lanes.Select(l => $"{l.Id}:us{l.Ours:0.00}x{l.OurMinions} them{l.Theirs:0.00}x{l.TheirMinions} next {l.Next?.Kind} hp{l.Next?.Health:0} armor{l.Next?.Armor:0}"))} press {_press} boss {_boss} group {_groupLane} together {Together}");
    }

    // ---- The Rift, the Twisted Treelines and the Proving Grounds: lanes, turrets, a nexus ----

    private List<LaneNow> Lanes(Observation o)
    {
        var lanes = new List<LaneNow>();
        if (o.Lanes.Count == 3) for (var i = 0; i < 3; i++) { if (o.Lanes[i].Count >= 2) lanes.Add(new LaneNow { Id = i, Route = o.Lanes[i] }); }
        else if (o.SideLanes.Count > 0) foreach (var (id, route) in o.SideLanes.OrderBy(l => l.Key)) { if (route.Count >= 2) lanes.Add(new LaneNow { Id = id, Route = route }); }
        else if (o.Lane.Count >= 2) lanes.Add(new LaneNow { Id = o.LaneId, Route = o.Lane.ToList() });
        foreach (var lane in lanes)
        {
            foreach (var m in o.Minions)
            {
                if (m.Dead || (m.Lane != lane.Id && lanes.Count > 1)) continue;
                var along = Along(lane.Route, m.Position);
                if (m.Team == _team) { lane.OurMinions++; lane.Ours = Math.Max(lane.Ours, along); }
                else { lane.TheirMinions++; lane.Theirs = Math.Min(lane.Theirs, along); }
            }
            foreach (var s in o.Structures)
            {
                if (s.Dead || s.Guardian || s.Shrine || (s.RoleLane != lane.Id && lanes.Count > 1)) continue;
                var along = Along(lane.Route, s.Position);
                if (s.Team == _team) { if (lane.Own is null || along > Along(lane.Route, lane.Own.Position)) lane.Own = s; }
                else if (lane.Next is null || along < Along(lane.Route, lane.Next.Position)) lane.Next = s;
            }
            // The lane is open: what is left of the base, its turrets before the nexus.
            lane.Next ??= o.Structures.Where(s => s.Team != _team && !s.Dead && !s.Guardian && !s.Shrine && s.RoleLane < 0)
                .OrderBy(s => s.Kind == UnitKind.Nexus ? 1 : 0).ThenBy(s => MinimalBrain.Distance(s.Position, o.OwnFountain)).FirstOrDefault();
            var meeting = lane.TheirMinions > 0 && lane.OurMinions > 0 ? (lane.Ours + lane.Theirs) / 2.0
                : lane.TheirMinions > 0 ? lane.Theirs : lane.OurMinions > 0 ? lane.Ours : 0.45;
            lane.Meeting = PointAt(lane.Route, meeting);
        }
        return lanes;
    }

    private static double Worth(UnitView s, bool openLane) => s.Kind switch
    {
        UnitKind.Nexus => 12.0,
        UnitKind.Inhibitor => 3.0,
        _ => s.RoleLane < 0 ? 4.0 : openLane ? 1.6 : 1.0,
    };

    /// <summary>
    /// Our minions that push on a structure: those by it, or the lane's foremost, and the seconds until those are there (their own minions in
    /// the way have to be cut down first). A wave is what takes turrets: it bears the shots, opens the armour, and twenty minions strike as
    /// hard as two heroes.
    /// </summary>
    private (int Count, double Eta, double Dps) Wave(Observation o, LaneNow lane, UnitView s)
    {
        var near = o.Minions.Where(m => m.Team == _team && !m.Dead && MinimalBrain.Distance(m.Position, s.Position) < 1100.0).ToList();
        static double Dps(IEnumerable<UnitView> wave) => wave.Sum(m => m.AttackDamage * (m.AttackPeriod > 0.05 ? 1.0 / m.AttackPeriod : 0.6) * 0.7);
        if (near.Count >= 2) return (near.Count, 0.0, Dps(near));
        // The lane's route ends at the door of the base, 3000 short of the nexus on the Rift: a wave there read as one already at the nexus's
        // turrets, and the team went to them without it. Inside, where the lanes meet, the nearest wave of any lane is the one that comes.
        if (Breaches(_tuning, o) && s.RoleLane < 0 && lane.Route.Count > 1)
        {
            var length = MinimalBrain.Distance(lane.Route[^1], s.Position);
            var ours = o.Minions.Where(m => m.Team == _team && !m.Dead && MinimalBrain.Distance(m.Position, s.Position) < length + 1500.0)
                .OrderBy(m => MinimalBrain.Distance(m.Position, s.Position)).ToList();
            if (ours.Count > 0)
            {
                var head = ours[0].Position;
                var with = ours.Where(m => MinimalBrain.Distance(m.Position, head) < 900.0).ToList();
                var against = o.Minions.Count(m => m.Team != _team && !m.Dead && MinimalBrain.Distance(m.Position, head) < 1300.0);
                return (with.Count, Math.Clamp(Math.Max(0.0, MinimalBrain.Distance(head, s.Position) - 900.0) / 325.0 + against * 1.2, 0.0, 60.0), Dps(with));
            }
        }
        var front = PointAt(lane.Route, lane.Ours);
        var first = o.Minions.Where(m => m.Team == _team && !m.Dead && m.Lane == lane.Id && MinimalBrain.Distance(m.Position, front) < 1300.0).ToList();
        if (first.Count == 0) return (0, 60.0, 0.0);
        var way = Math.Max(0.0, Along(lane.Route, s.Position) - lane.Ours) * RouteLength(lane.Route);
        var blocked = o.Minions.Count(m => m.Team != _team && !m.Dead && m.Lane == lane.Id && MinimalBrain.Distance(m.Position, front) < 1300.0);
        return (first.Count, Math.Clamp(way / 325.0 + blocked * 1.2, 0.0, 60.0), Dps(first));
    }

    /// <summary>The maps where a lane stops at the door of the base. The Proving Grounds' one lane leads to the nexus (no gain measured there), and
    /// the Crystal Scar has no base to open.</summary>
    internal static bool Breaches(BotTuning tuning, Observation o) => tuning.Breaches && o.Map is not (GameMaps.Tutorial or GameMaps.CrystalScar);

    /// <summary>For the checks: the seconds until the wave of the lane that leads to a structure is there.</summary>
    internal double WaveArrives(Observation o, UnitView s) => Wave(o, Lanes(o).First(l => l.Next?.Id == s.Id), s).Eta;

    /// <summary>Seconds a group and its wave take to bring a structure down with their attacks.</summary>
    private static double TakeSeconds(UnitView s, IReadOnlyCollection<UnitView> by, bool with, double wave = 0.0)
    {
        var dps = wave + by.Sum(u => (u.AttackDamage + 0.4 * u.AbilityPower) * (u.AttackPeriod > 0.05 ? 1.0 / u.AttackPeriod : 0.7) * 0.8);
        // A turret with none of our minions by it takes far less (TurretAssistManager's 150 of armour).
        var armor = Math.Max(0.0, s.Armor);
        if (s.Kind == UnitKind.Turret) armor = with ? Math.Min(armor, 120.0) : Math.Max(armor, 200.0);
        return s.Health * (100.0 + armor) / 100.0 / Math.Max(1.0, dps);
    }

    /// <summary>Seconds one of its minions stands under a turret, and from one wave to the next.</summary>
    private const double MinionLasts = 2.5, WaveEvery = 30.0;

    /// <summary>
    /// The seconds a structure takes with our waves: a wave that is dead before the turret is leaves the team waiting for the next one, out of
    /// its reach. No wave, no such siege.
    /// </summary>
    private static double WaveSeconds(UnitView s, IReadOnlyCollection<UnitView> by, int wave, double dps)
    {
        if (wave < 2) return 1e6;
        var take = TakeSeconds(s, by, with: true, dps);
        var lasts = Math.Max(4.0, wave * MinionLasts);
        return s.Kind != UnitKind.Turret ? take : take + Math.Floor(take / lasts) * Math.Max(0.0, WaveEvery - lasts);
    }

    /// <summary>
    /// The seconds a structure takes with none of our minions by it; endless when the turret would first take half the health (<paramref name="share"/>) of those who
    /// strike it. It bears 150 more armour then (TurretAssistManager), and each shot in a row on a hero is a fifth stronger, up to three
    /// times (TurretDamageManager).
    /// </summary>
    private double BareSeconds(UnitView s, IReadOnlyCollection<UnitView> by, double share = 0.5)
    {
        var take = TakeSeconds(s, by, with: false);
        if (s.Kind != UnitKind.Turret || by.Count == 0) return take;
        var shots = (_tuning.Gen1 ? take / 0.83 * s.AttackDamage * 1.35 * 100.0 / (100.0 + 0.8 * Math.Max(0.0, by.Average(u => u.Armor)))
            : take / 0.83 * 1.35 * MinimalBrain.TurretShot(s, by.Average(u => u.Armor)));
        return shots > share * by.Sum(u => u.Health) ? 1e6 : take;
    }

    /// <summary>How long heroes stand under others' damage.</summary>
    private static double Outlasts(IEnumerable<Fighter> us, List<Fighter> them)
    {
        var physical = them.Sum(f => f.Weight * (f.Physical + f.BurstPhysical / 5.0));
        var magic = them.Sum(f => f.Weight * (f.Magic + f.BurstMagic / 5.0));
        return us.Sum(f => f.Health / Math.Max(1.0, physical * 100.0 / (100.0 + f.Armor) + magic * 100.0 / (100.0 + f.Resist)));
    }

    /// <summary>
    /// Both bases struck at once: whether what is left of theirs, nexus included, falls to those of ours who stand there well before what is
    /// left of ours falls to those who stand here. Then nobody walks home from it: thirty seconds on the way are worth neither base.
    /// </summary>
    private bool Racing(Observation o, List<UnitView> alive)
    {
        double Falls(Team team, List<UnitView> by)
        {
            var nexus = o.Structures.FirstOrDefault(s => s.Kind == UnitKind.Nexus && s.Team == team && !s.Dead);
            if (nexus is null) return 1e6;
            var there = by.Where(u => MinimalBrain.Distance(u.Position, nexus.Position) < 2500.0).ToList();
            if (there.Count == 0) return 1e6;
            var wave = o.Minions.Where(m => m.Team != team && !m.Dead && MinimalBrain.Distance(m.Position, nexus.Position) < 2000.0).ToList();
            var dps = wave.Sum(m => m.AttackDamage * (m.AttackPeriod > 0.05 ? 1.0 / m.AttackPeriod : 0.6) * 0.7);
            return o.Structures.Where(s => s.Team == team && !s.Dead && !s.Guardian && !s.Shrine && s.RoleLane < 0)
                .Sum(s => Math.Min(WaveSeconds(s, there, wave.Count, dps), BareSeconds(s, there)));
        }
        var ours = Falls(_team == Team.Order ? Team.Chaos : Team.Order, alive);
        if (ours >= 60.0 || ours >= 0.8 * Falls(_team, o.Enemies.Where(e => !e.Dead && e.Kind == UnitKind.Hero).ToList())) return false;
        // Nor does it end by dying at their fountain: those there outlast whoever can be back in time.
        var goal = o.Structures.First(s => s.Kind == UnitKind.Nexus && s.Team != _team && !s.Dead);
        var them = Answers(o, goal.Position).Where(a => a.Eta < ours).Select(a => Strength(a.Foe)).ToList();
        return them.Count == 0 || ours < 0.8 * Outlasts(alive.Where(u => MinimalBrain.Distance(u.Position, goal.Position) < 2500.0).Select(u => Strength(u)), them);
    }

    private bool _racing;

    private void Assign(Observation o, List<UnitView> ours, List<LaneNow> lanes)
    {
        var orders = new Dictionary<uint, Orders>();
        var alive = ours.Where(u => !u.Dead).ToList();
        var bots = alive.Where(u => !u.Player).ToList();
        var fit = alive.Where(u => u.HealthFraction >= 0.4 && !u.Recalling).ToList();
        var free = new HashSet<uint>(bots.Select(b => b.Id));

        _racing = Racing(o, alive);
        _steady = !Laning && lanes.Count == 3;
        // One already on it stays on it, hurt or not, while he can fight.
        if (_steady) fit.AddRange(alive.Where(u => u.HealthFraction is >= 0.25 and < 0.4 && !u.Recalling && OrdersOf(u.Id).Kind is Errand.Press or Errand.Boss));
        if (_steady)
        {
            Guard(o, alive, lanes, orders, free);
            Sweep(o, bots, lanes, orders, free);
        }
        else Hold(o, alive, lanes, orders, free);
        Choose(o, fit, lanes, ref orders, ref free);
        if (!Laning) Spread(o, bots, lanes, orders, free);

        _orders.Clear();
        foreach (var (id, order) in orders)
        {
            _orders[id] = order;
            _orderedAt[id] = o.Time;
        }
    }

    private void Weigh(Observation o, List<UnitView> fit, List<LaneNow> lanes, Dictionary<uint, Orders> orders, HashSet<uint> free)
    {
        _options.Clear();
        var pressed = Press(o, fit, lanes, orders, free, out var apply);
        if (Boss(o, fit, orders, free, pressed)) return;
        if (_steady && apply is not null) _boss = -1;
        apply?.Invoke();
    }

    /// <summary>
    /// Its own structures under attack: as many defenders as it takes to win under the turret, the nearest first, and no more; an outer
    /// turret nobody can hold is given up rather than died for, the base never.
    /// </summary>
    private void Hold(Observation o, List<UnitView> alive, List<LaneNow> lanes, Dictionary<uint, Orders> orders, HashSet<uint> free)
    {
        AllHome = false;
        foreach (var s in o.Structures.Where(s => s.Team == _team && !s.Dead && !s.Guardian && !s.Shrine)
                     .OrderByDescending(s => s.Kind == UnitKind.Nexus ? 3 : s.RoleLane < 0 ? 2 : s.Kind == UnitKind.Inhibitor ? 1 : 0))
        {
            var reach = RaidReach(o, s, out var all);
            var raiders = o.Enemies.Where(e => !e.Dead && MinimalBrain.Distance(e.Position, s.Position) < reach).ToList();
            var basic = s.RoleLane < 0 || s.Kind == UnitKind.Inhibitor;
            if (raiders.Count == 0 || (Laning && raiders.Count < 3 && !basic)) continue;
            // Those who are here before it falls may meet out of reach and go in together; whoever comes later comes as he comes. Fourteen
            // seconds away counted as four, and the first one there fought alone.
            var waves = o.Minions.Where(m => m.Team != _team && !m.Dead && MinimalBrain.Distance(m.Position, s.Position) < 1100.0).ToList();
            var falls = TakeSeconds(s, raiders, with: waves.Count >= 2, waves.Sum(m => m.AttackDamage * (m.AttackPeriod > 0.05 ? 1.0 / m.AttackPeriod : 0.6) * 0.7));
            var held = new List<Fighter>();
            if (s.Kind == UnitKind.Turret) held.Add(Guard(s));
            var them = raiders.Select(e => Strength(e)).ToList();
            var sent = new List<uint>();
            var won = false;
            foreach (var (u, eta) in alive.Where(u => !u.Recalling && (u.HealthFraction > 0.35 || basic))
                         .Select(u => (u, Eta: Math.Max(0.0, Walk(u.Position, s.Position) - 700.0) / Math.Max(200.0, u.MoveSpeed))).OrderBy(x => x.Eta))
            {
                if (eta > (all ? 45.0 : basic ? 30.0 : _siege >= 0 && raiders.Count < 2 && sent.Count > 0 ? 7.0 : 14.0) || !(free.Contains(u.Id) || u.Player)) continue;
                if (_racing && o.Structures.Any(x => x.Kind == UnitKind.Nexus && x.Team != _team && MinimalBrain.Distance(u.Position, x.Position) < 2500.0)) continue;
                // Not one who stands at their turret: the one falling there is worth the one lost here.
                if (!basic && OrdersOf(u.Id) is { Kind: Errand.Press or Errand.Boss } busy && MinimalBrain.Distance(u.Position, busy.At) < 2500.0) continue;
                // (Not a team of three on its siege lane, _siege: with this and the rules below for the Rift, map 10 fell from 7 won of 8 to 2.)
                // Nor one who goes for more than is lost here, unless he is at hand: with five of them at our bottom turret, two of ours and fifteen
                // minions at the opposite inhibitor's turret turned back, and it stood.
                if (_siege < 0 && OrdersOf(u.Id).Kind == Errand.Press && _pressWorth >= (s.Kind == UnitKind.Turret && !basic ? 1.0 : Worth(s, false)) && eta > 8.0 &&
                    s.Kind != UnitKind.Nexus) continue;
                held.Add(Strength(u, _siege >= 0 ? Math.Min(eta, 4.0) : eta < falls - 4.0 ? 0.0 : eta));
                if (free.Contains(u.Id)) sent.Add(u.Id);
                if (!all && Judge(held, them) >= 0.2) { won = true; break; }
            }
            if (!won && !basic) continue;
            AllHome |= all;
            var lane = s.RoleLane >= 0 ? s.RoleLane : lanes.OrderBy(l => MinimalBrain.Distance(PointAt(l.Route, Along(l.Route, raiders[0].Position)), raiders[0].Position)).First().Id;
            foreach (var id in sent)
            {
                orders[id] = new Orders(Errand.Defend, lane, s.Id, s.Position, 1.0, "defend");
                free.Remove(id);
            }
        }
    }

    /// <summary>
    /// The Rift's own defence, played as a team does it. A group on its way to a structure is met there, not once it strikes (the five were seen
    /// in the middle thirty seconds before the inhibitor fell, and four of ours farmed the top); whether it can be held is judged with all who
    /// can be there before it falls; they meet behind it first and go in together (half stood in front of the base and half behind, each too
    /// weak alone, and the inhibitor fell between them); and there is one such place at a time.
    /// </summary>
    private void Guard(Observation o, List<UnitView> alive, List<LaneNow> lanes, Dictionary<uint, Orders> orders, HashSet<uint> free)
    {
        var seen = o.Enemies.Where(e => !e.Dead && e.Kind == UnitKind.Hero).ToList();
        // One who has just stepped out of sight is about there still.
        seen.AddRange(Unseen(o).Where(t => t.Since < 5.0).Select(t => t.Foe));
        if (seen.Count == 0) return;
        var own = o.Structures.Where(s => s.Team == _team && !s.Dead && !s.Guardian && !s.Shrine && s.Targetable).ToList();
        var next = seen.ToDictionary(e => e.Id, e => own.MinBy(s => MinimalBrain.Distance(s.Position, e.Position))?.Id ?? 0);
        var threats = new List<(UnitView S, List<UnitView> Raid, double Eta)>();
        foreach (var s in own)
        {
            var raid = seen.Where(e => MinimalBrain.Distance(e.Position, s.Position) < 1700.0).ToList();
            var eta = 0.0;
            if (raid.Count < 3)
            {
                var coming = seen.Where(e => next[e.Id] == s.Id).Select(e => (Foe: e, Way: Walk(e.Position, s.Position)))
                    .Where(x => x.Way < (Base(s) ? 4200.0 : 3000.0)).OrderBy(x => x.Way).ToList();
                if (coming.Count >= 3)
                {
                    raid = coming.Select(x => x.Foe).ToList();
                    eta = Math.Max(0.0, coming[2].Way - 900.0) / Math.Max(300.0, coming[2].Foe.MoveSpeed);
                }
            }
            if (raid.Count > 0) threats.Add((s, raid, eta));
        }
        var meeting = false;
        foreach (var (s, raid, coming) in threats.OrderByDescending(t => t.S.Kind == UnitKind.Nexus ? 3 : t.S.RoleLane < 0 ? 2 : t.S.Kind == UnitKind.Inhibitor ? 1 : 0)
                     .ThenByDescending(t => t.Raid.Count))
        {
            if (meeting && raid.Count >= 2) continue;
            var basic = Base(s);
            var waves = o.Minions.Where(m => m.Team != _team && !m.Dead && MinimalBrain.Distance(m.Position, s.Position) < 1100.0).ToList();
            var falls = coming + TakeSeconds(s, raid, with: waves.Count >= 2, waves.Sum(m => m.AttackDamage * (m.AttackPeriod > 0.05 ? 1.0 / m.AttackPeriod : 0.6) * 0.7));
            var held = new List<Fighter>();
            // A turret with a wave at it shoots minions and falls under them: it is no fighter. Counted as one that never dies, it made one
            // defender "win" against three, four or five of them, and he stood there alone until he died.
            var shoots = s.Kind == UnitKind.Turret && waves.Count < 2;
            if (shoots) held.Add(Guard(s));
            var them = raid.Select(e => Strength(e)).ToList();
            var bar = s.Kind == UnitKind.Turret && !shoots ? 0.05 + (_tuning.GuardOdds - 0.25) : _tuning.GuardOdds;
            // One seen at a turret is seldom alone late in a game: those out of sight who could be there count for a part.
            var maybe = Answers(o, s.Position).Where(a => a.Hidden && a.Eta <= 3.0 && raid.All(e => e.Id != a.Foe.Id)).Select(a => Strength(a.Foe, a.Eta, 0.4)).ToList();
            double Odds(List<Fighter> us) => us.All(f => f.Turret) ? -9.0 : maybe.Count == 0 ? Judge(us, them) : Expect(us, them, maybe);
            var sent = new List<UnitView>();
            var won = false;
            // The base is a Recall away from anywhere: counted on foot, four at the far end were never called, and lost the middle inhibitor
            // and both turrets of the nexus while they struck a turret.
            var home = 9.0 + Math.Max(0.0, Walk(o.OwnFountain, s.Position) - 700.0) / 340.0;
            double Eta(UnitView u)
            {
                var foot = Math.Max(0.0, Walk(u.Position, s.Position) - 700.0) / Math.Max(200.0, u.MoveSpeed);
                return basic && (u.Recalling || !seen.Any(e => MinimalBrain.Distance(e.Position, u.Position) < 1500.0)) ? Math.Min(foot, home) : foot;
            }
            var enemyPress = o.Structures.FirstOrDefault(x => x.Id == _press);
            // Three in the base take all there is, one structure after the other: only one worth an inhibitor or about to fall is finished first.
            bool Finishes(UnitView u, Orders busy) => raid.Count < 3 || MinimalBrain.Distance(u.Position, busy.At) < 1500.0 &&
                (_pressWorth >= 3.0 || enemyPress is not null && enemyPress.HealthFraction < 0.25);
            var due = 0;
            var limit = basic ? Math.Clamp(falls + 10.0, 15.0, 35.0) : Math.Clamp(falls - 1.0, 5.0, _tuning.DefendWalk);
            foreach (var (u, eta) in alive.Where(u => basic || !u.Recalling && u.HealthFraction > 0.35)
                         .Select(u => (u, Eta: Eta(u))).OrderBy(x => x.Eta))
            {
                // Already on the way home: he will be there, with nothing to be told.
                if (u.Recalling && eta <= limit)
                {
                    held.Add(Strength(u));
                    due++;
                    won = won || sent.Count + due >= raid.Count - 1 && Odds(held) >= bar;
                    continue;
                }
                if (eta > limit || !(free.Contains(u.Id) || u.Player)) continue;
                if (_racing && o.Structures.Any(x => x.Kind == UnitKind.Nexus && x.Team != _team && MinimalBrain.Distance(u.Position, x.Position) < 2500.0)) continue;
                // Not one who stands at their turret, nor one who goes for more than is lost here, unless he is at hand (Hold).
                if (OrdersOf(u.Id) is { Kind: Errand.Press or Errand.Boss } busy && (!basic && MinimalBrain.Distance(u.Position, busy.At) < 2500.0 ||
                        busy.Kind == Errand.Press && _pressWorth >= (basic ? Worth(s, false) : 1.0) && eta > 8.0 && s.Kind != UnitKind.Nexus && (!basic || Finishes(u, busy)))) continue;
                // Against a group, everyone at hand comes; for the rest, no more than it takes.
                if (won && (raid.Count < 3 || eta > 6.0)) break;
                held.Add(Strength(u));
                sent.Add(u);
                // Those who came for it stay for it unless it goes badly.
                won = won || sent.Count + due >= raid.Count - 1 && Odds(held) >= (On(u, Errand.Defend, s.Id) ? bar - 0.2 : bar);
            }
            if (sent.Count == 0 || !won && !basic) continue;
            var lane = s.RoleLane >= 0 ? s.RoleLane : lanes.OrderBy(l => MinimalBrain.Distance(PointAt(l.Route, Along(l.Route, raid[0].Position)), raid[0].Position)).First().Id;
            // Behind it, on our side, until those there win with it.
            var behind = Behind(o, lanes, s, 1000.0);
            // One who stands as near to them is there too: four walked back from two of them to the meeting place, and the inhibitor fell.
            var here = sent.Where(u => MinimalBrain.Distance(u.Position, s.Position) < 1500.0 || MinimalBrain.Distance(u.Position, behind) < 900.0 ||
                raid.Any(e => MinimalBrain.Distance(u.Position, e.Position) < 1500.0)).Select(u => Strength(u)).ToList();
            if (shoots) here.Add(Guard(s));
            var gathered = here.Count(f => !f.Turret) >= sent.Count + due;
            // Those who have gone in stay in unless it turns; and the nexus and its turrets are fought for by all there are, won or not:
            // there is nothing after them.
            var ready = won && (gathered || here.Count(f => !f.Turret) >= raid.Count - 1 && Odds(here) >= (sent.Any(u => OrdersOf(u.Id) is { Why: "defend" } was && was.Target == s.Id) ? -0.1 : 0.1)) ||
                gathered && (s.Kind == UnitKind.Nexus || s.RoleLane < 0);
            foreach (var u in sent)
            {
                if (!free.Remove(u.Id)) continue;
                orders[u.Id] = new Orders(Errand.Defend, lane, s.Id, ready ? s.Position : behind, 1.0, ready ? "defend" : "meet");
            }
            meeting |= raid.Count >= 2;
        }
    }

    /// <summary>
    /// A wave inside our base is one bot's work whatever the team is at: with an inhibitor down, twenty minions and nobody took the nexus's
    /// turrets while four stood at the far end of the top lane, no enemy in sight.
    /// </summary>
    private void Sweep(Observation o, List<UnitView> bots, List<LaneNow> lanes, Dictionary<uint, Orders> orders, HashSet<uint> free)
    {
        if (_racing || Rout || _ending && o.Time < _pressUntil) return;
        foreach (var lane in lanes.OrderBy(l => l.Theirs))
        {
            var broken = o.Structures.Any(s => s.Team == _team && s.Dead && s.Kind == UnitKind.Inhibitor && s.RoleLane == lane.Id);
            if (lane.TheirMinions < 4 || lane.Theirs > (broken ? Math.Max(0.25, _tuning.SweepFrom) : _tuning.SweepFrom)) continue;
            var at = PointAt(lane.Route, lane.Theirs);
            if (o.Minions.Count(m => m.Team != _team && !m.Dead && MinimalBrain.Distance(m.Position, at) < 1500.0) < 4) continue;
            // Somebody is there already.
            if (o.Allies.Append(o.Self.Unit).Any(u => !u.Dead && MinimalBrain.Distance(u.Position, at) < 1500.0 && (u.Player || !free.Contains(u.Id)))) continue;
            // Back by Recall is ten seconds and the walk from the fountain.
            var home = Walk(o.OwnFountain, at) / 340.0 + 10.0;
            var one = bots.Where(b => free.Contains(b.Id)).OrderBy(b => Math.Min(home, Walk(b.Position, at) / Math.Max(200.0, b.MoveSpeed)) -
                (Keeping(b.Id, lane.Id) ? 6.0 : 0.0) + (b.Class is ChampionClass.Support ? 5.0 : 0.0)).FirstOrDefault();
            if (one is null) return;
            free.Remove(one.Id);
            orders[one.Id] = new Orders(Errand.Lane, lane.Id, 0, at, 0.35, "side");
        }
    }

    private static bool Base(UnitView s) => s.RoleLane < 0 || s.Kind == UnitKind.Inhibitor;

    /// <summary>A point behind a structure of ours: back along its lane, or toward the fountain within the base.</summary>
    private static Position2 Behind(Observation o, List<LaneNow> lanes, UnitView s, double by)
    {
        if (!Base(s) && lanes.FirstOrDefault(l => l.Id == s.RoleLane) is { } lane)
            return PointAt(lane.Route, Along(lane.Route, s.Position) - by / RouteLength(lane.Route));
        var (dx, dz) = (o.OwnFountain.X - s.Position.X, o.OwnFountain.Z - s.Position.Z);
        var share = Math.Min(1.0, 0.8 * by / Math.Max(1.0, Math.Sqrt(dx * dx + dz * dz)));
        return new Position2(s.Position.X + dx * share, s.Position.Z + dz * share);
    }

    /// <summary>
    /// The structure the team goes for together: the one worth the most for the time it takes, among those whose fight, with everyone the
    /// enemy could bring before it falls, is won. With enemies dead it is taken in their absence; with none dead, only from a clear
    /// superiority. The rest of the map is left to one bot who holds the waves.
    /// </summary>
    private double Press(Observation o, List<UnitView> fit, List<LaneNow> lanes, Dictionary<uint, Orders> orders, HashSet<uint> free, out Action? apply)
    {
        apply = null;
        var baron = Emboldened(o);
        UnitView? best = null;
        var bestLane = -1;
        var bestScore = 0.0;
        List<UnitView>? team = null;
        _pressBare = false;
        foreach (var lane in lanes)
        {
            if (lane.Next is not { } s || Paused(Errand.Press, s.Id, o.Time)) continue;
            // The open base ends the game: worth coming from farther, and by the middle, the short way, whichever lane opened it (the team
            // walked the whole bottom lane to a nexus its waves were already striking).
            var open = s.RoleLane < 0;
            if (open && lanes.Count == 3 && lane.Id != 1 && lanes.Any(l => l.Id == 1 && l.Next?.Id == s.Id)) continue;
            // A wave of ours already striking it is worth coming from farther too.
            var wave = Wave(o, lane, s);
            var limit = Laning ? 9.0 : Math.Max(open || Rout ? 40.0 : wave.Count >= 5 && wave.Eta <= 0.0 ? Math.Max(32.0, _tuning.PressWalk) : _tuning.PressWalk, Window);
            var going = fit.Where(u => free.Contains(u.Id) || u.Player && MinimalBrain.Distance(u.Position, s.Position) < 2500.0)
                .Select(u => (Unit: u, Eta: Math.Max(0.0, Walk(u.Position, s.Position) - 900.0) / Math.Max(200.0, u.MoveSpeed)))
                .Where(x => x.Eta <= limit + (On(x.Unit, Errand.Press, s.Id) ? 10.0 : 0.0) && !Aside(x.Unit, x.Eta, lane.Id, open)).OrderBy(x => x.Eta).ToList();
            if (going.Count == 0) continue;
            var arrive = going[going.Count / 2].Eta;
            var units = going.Select(g => g.Unit).ToList();
            // One its minions bring down before anybody is there needs nobody: the five walked half of a won window to a turret that fell without them.
            if (_steady && !open && wave.Count >= 4 && wave.Eta <= 0.0 && WaveSeconds(s, [], wave.Count, wave.Dps) < arrive - 4.0) continue;
            // With its wave from the moment it is there, or bare-handed at once, whichever is sooner done.
            var with = Math.Max(arrive, wave.Eta) + WaveSeconds(s, units, wave.Count, wave.Dps);
            // Two more than all who could come, at the open base: its turrets are struck at once. Five who waited there for a wave, or cleared
            // theirs, with one or none against them, were still there when the others came back to life.
            var won = Closes && (open || _three && Rout) && Breaches(_tuning, o) && going.Count >= (_three ? 2 : 3) &&
                going.Count >= 2 + Answers(o, s.Position).Count(a => a.Eta <= arrive + BareSeconds(s, units, 2.0));
            var bare = arrive + BareSeconds(s, units, won ? 0.7 : 0.5);
            var done = Math.Min(with, bare);
            var covered = wave.Count >= 4 && wave.Eta <= arrive + 6.0;
            var answers = Answers(o, s.Position).Where(a => a.Eta <= done).ToList();
            List<Fighter> Of(bool hidden) => answers.Where(a => a.Hidden == hidden).Select(a => Strength(a.Foe, Math.Max(0.0, Math.Min(5.0, a.Eta - arrive)))).ToList();
            var (them, maybe) = (Of(false), Of(true));
            var (all, ghosts) = (them.ToList(), maybe.ToList());
            // It is weighed against those who can be there as it begins or soon after. A siege lasts half a minute, in which anyone in sight at the far end
            // of the map could walk there: he was counted as five seconds late, so that each one sighted or lost turned the plan. Of 372 attacks that came to
            // nothing in 14 games, 221 were given up on the way and 56 by a team two more than theirs at the turret. The others are weighed when they come.
            if (_steady && Closes || _holds)
            {
                answers = answers.Where(a => a.Eta <= arrive + Soon).ToList();
                (them, maybe) = (Of(false), Of(true));
                answers = Answers(o, s.Position).Where(a => a.Eta <= done).ToList();
            }
            var heroes = answers.Count;
            // A team of three keeps to the lane it has chosen (SiegeLane); the other's structure only when nobody can answer, or the open base.
            if (_siege >= 0 && lane.Id != _siege && Lead <= 0 && !open && heroes > 0) continue;
            // A structure nearly down with a wave at it is finished in passing by whoever is by it, if no enemy in sight comes in time: a turret at
            // 108 health stood eleven minutes with fifteen minions round it and one bot of ours waiting out of its reach.
            bool Seen(double before) => o.Enemies.Any(e => !e.Dead && e.Kind == UnitKind.Hero && (Walk(e.Position, s.Position) - 700.0) / Math.Max(300.0, e.MoveSpeed) < before);
            var finish = wave.Count >= 4 && wave.Eta <= 0.0 && with - arrive < 8.0 && going[0].Eta < 8.0 && !Seen(going[0].Eta + TakeSeconds(s, [going[0].Unit], with: true, wave.Dps));
            // Nor is one left that falls to the team in a few blows, wave or not: four turned from the middle turret at 423 health, twice in a minute.
            var blows = (_steady || _three) && !finish && bare < 1e5 && bare - arrive < 6.0 && arrive < 8.0 && going.Count >= 2 && !Seen(bare);
            finish |= blows;
            // The nexus ends the game: it is struck to the end, whoever comes, if it falls before those who strike it do.
            var end = s.Kind == UnitKind.Nexus && s.Targetable && (_racing || done - arrive < 0.6 * Outlasts(units.Select(u => Strength(u)), [.. all, .. ghosts]));
            if (heroes > 0 && !finish && !end && Later(o, s, lanes)) continue;
            var alone = going.Count < (Laning ? 1 : 2) && Lead < 2 && heroes > 0 && !finish && !end;
            // Between two waves a siege begun waits out of the turret's reach: its shots are no loss, nor a reason to go elsewhere. Counted whole
            // against them each time a wave died, they turned a team of five from a turret to the next lane and back three times in fifteen seconds.
            var kept = (_steady || _holds) && s.Id == _press && o.Time < _pressUntil;
            covered |= kept && (wave.Count >= 2 && wave.Eta < 25.0 || bare < 1e5);
            // The wave bears the turret's shots until a hero strikes a hero.
            if (s.Kind == UnitKind.Turret) them.Add(Guard(s) with { Weight = covered ? 0.4 : 1.0 });
            // Those out of sight may be there or not; and a team that strikes from behind its wave sees them come and walks off, at a part of what
            // the whole fight would cost. With every one of them counted as there, fifteen minions stood ten minutes at a turret and nobody came.
            var us = going.Select(g => Strength(g.Unit, Math.Min(4.0, Math.Max(0.0, g.Eta - arrive)))).ToList();
            var calm = them.All(f => f.Turret) && (covered || them.Count == 0) ? 0.0 : Judge(us, them);
            var edge = maybe.Count == 0 ? calm : calm + (covered ? _tuning.FearCovered : _tuning.FearBare) * (Judge(us, [.. them, .. maybe]) - calm);
            // Won even with everyone out of sight there: nothing is left to fear. Three against one left alive counted as an even fight.
            if (_three && maybe.Count > 0) edge = Math.Max(edge, Judge(us, [.. them, .. maybe]));
            // Those in sight who come too late to stop it: it strikes behind its wave until they are near, and the health taken stays taken.
            var first = answers.Where(a => !a.Hidden).Select(a => a.Eta).DefaultIfEmpty(done).Min();
            var part = Math.Clamp((first - 4.0 - Math.Max(arrive, wave.Eta)) / Math.Max(1.0, TakeSeconds(s, units, with: true, wave.Dps)), 0.0, 1.0);
            var passing = !Laning && covered && part >= 0.25 && maybe.Count <= going.Count;
            // A siege behind a wave needs no fight won beforehand, only one not lost: who engages under it is judged when it comes
            // (ReadFights). Without a wave the fight has to be won.
            var group = lanes.Count == 3 ? 4 : lanes.Count == 1 ? 3 : 2;
            // What it may cost is weighed against what the structure is worth to the team: an outer turret about a hero, the base more.
            // With nobody of theirs dead the enemy base is defended by five who come back in seconds: a siege there has to be won, not only borne.
            // Four of five such sieges began without a man more, and cost the besiegers one dead each, the besieged half as many.
            var guarded = Closes && !_three && Lead <= 0 && !baron && Base(s);
            var stake = guarded ? 0.0 : -Math.Min(1.0, _tuning.PressStake * Worth(s, false));
            passing &= !guarded;
            var needed = s.Id == _press ? covered && !guarded ? Math.Min(-_tuning.PressHold, stake) : 0.0
                : covered && !Laning && going.Count >= Math.Min(group, 3) ? stake
                : Lead > 0 || baron ? _tuning.PressAhead
                : !Laning && going.Count >= group ? _tuning.PressOpen : _tuning.PressFew;
            // Nobody to defend it: with a wave that bears the shots, or bare-handed when it falls before its shots tell (BareSeconds).
            var sure = end || (heroes == 0 ? wave.Count >= 2 && wave.Eta <= arrive + 10.0 || bare < 1e5 : edge >= needed && done < 1e5 && !alone);
            // Begun, it goes on while those in sight do not win: ten seconds without a sight of them are no reason to go.
            if (BotTrace.On && !Laning)
                BotTrace.Line($"{o.Time:0} {_team} look {lane.Id} {(s.Id == _press ? "on" : "off")} sure {sure} finish {finish} passing {passing} calm {calm:0.00} edge {edge:0.00} needed {needed:0.00} done {done:0} arrive {arrive:0} wave {wave.Count}/{wave.Eta:0} bare {Math.Min(bare, 999):0} seen {them.Count} maybe {maybe.Count} going {going.Count} hp {s.Health:0}");
            if (sure) { if (kept) _pressSure = o.Time; }
            else if (kept && o.Time - _pressSure < Grace && calm >= (guarded ? 0.0 : Math.Min(-_tuning.PressHold, stake)) && (done < 1e5 || wave.Eta < 25.0)) sure = true;
            if (!sure && finish) going = going.Where(g => g.Eta < 8.0).ToList();
            var allowed = sure || finish || passing;
            if (!allowed && !Watched) continue;
            // The structure it is already at is finished before another is looked at: a team two steps from a turret with thirteen minions turned
            // to the middle and back within thirty seconds, and took neither.
            var score = Worth(s, lane.Next.Kind == UnitKind.Turret && Along(lane.Route, s.Position) > 0.75) / (done + 12.0) * (s.Id == _press ? arrive < 5.0 && (_siege < 0 || _holds) ? _tuning.PressStay : _steady || _holds ? _tuning.PressKeep : 1.6
                // One down, the next of its lane is the same siege.
                : _siege < 0 && lane.Id == _pressLane && o.Time < _pressUntil + 8.0 && arrive < 10.0 ? _tuning.PressNext
                // And one it already stands at is worth more than its time says: nobody has to walk.
                : _steady && arrive < 5.0 ? 1.5 : 1.0) * (sure || finish ? 1.0 : part) *
                // What falls before the first of theirs is back comes before what does not.
                (_three && Lead > 0 ? done <= Window ? 1.5 : 0.7 : 1.0) * Leaning(Errand.Press, lane.Id);
            score = end ? score : Weighed(Errand.Press, s.Id, $"{s.Kind} {lane.Id}", allowed, score, () => Match(o, s.Kind == UnitKind.Turret ? 1 : 0, s.Kind == UnitKind.Inhibitor ? 1 : 0,
                s.Kind == UnitKind.Nexus ? 1 : 0, 0, 0, Base(s) ? 1 : 0, lane.Id == 1 ? 1 : 0, Worth(s, false), s.HealthFraction, arrive, done, wave.Count, Math.Min(60.0, wave.Eta), going.Count,
                heroes, maybe.Count, edge, needed, covered ? 1 : 0, bare < 1e5 ? 1 : 0, part, s.Id == _press ? 1 : 0));
            if (score <= bestScore) continue;
            (best, bestLane, bestScore, team, _ending, _pressBare) = (s, lane.Id, score, going.Select(g => g.Unit).ToList(), end, sure && bare < 1e5 && (won || bare <= with + 2.0));
        }
        if (best is null)
        {
            if (o.Time > _pressUntil) (_press, _pressWorth) = (0, 0.0);
            return 0.0;
        }
        apply = () => GoPress(o, best, bestLane, team!, baron, lanes, orders, free);
        return bestScore;
    }

    private void GoPress(Observation o, UnitView best, int bestLane, List<UnitView> team, bool baron, List<LaneNow> lanes, Dictionary<uint, Orders> orders,
        HashSet<uint> free)
    {
        if (best.Id != _press && (_steady || !_tuning.Gen1)) _pressSure = o.Time;
        if (_steady)
        {
            // The others make for the same lane.
            if (_groupLane != bestLane) (_groupLane, _groupSince) = (bestLane, o.Time);
        }
        (_press, _pressLane, _pressWorth) = (best.Id, bestLane, Worth(best, false));
        _pressUntil = o.Time + 12.0;
        // One stays with the waves when there is no hurry and one of our own lanes is being pushed in.
        var keeper = team.Count >= 4 && !Rout && Window < 15.0 && best.Kind != UnitKind.Nexus &&
            lanes.Any(l => l.Id != bestLane && l.TheirMinions >= 4 && l.Theirs < 0.35)
            ? team.Where(u => free.Contains(u.Id)).OrderBy(u => u.Class is ChampionClass.Fighter or ChampionClass.Marksman ? 0 : 1)
                .ThenByDescending(u => MinimalBrain.Distance(u.Position, best.Position)).FirstOrDefault() : null;
        foreach (var u in team)
        {
            if (!free.Contains(u.Id) || u.Id == keeper?.Id) continue;
            // They arrive together: one ahead of the others waits for half of them as far as he alone may go.
            var lane = lanes.First(l => l.Id == bestLane);
            var with = team.Where(m => Gap(m, u) < 1800.0).ToList();
            // One who comes up behind the others is not ahead of them. Counted so (game of 22 December 2026, 17:50 to 19:50), two stood 2300 short
            // of three who waited for them at the door of the base.
            var there = !Breaches(_tuning, o) ? with.Count
                : team.Count(m => Gap(m, u) < 1800.0 || MinimalBrain.Distance(m.Position, best.Position) < MinimalBrain.Distance(u.Position, best.Position));
            var ahead = there < Math.Max(2, (team.Count + 1) / 2) && with.Count < team.Count && !_ending;
            orders[u.Id] = new Orders(Errand.Press, bestLane, best.Id, best.Position, ahead ? SafeDepth(o, lane, with) : 1.0, _ending ? "end" : Lead > 0 ? "numbers" : baron ? "baron" : "lead", _pressBare);
            free.Remove(u.Id);
        }
    }

    private bool On(UnitView u, Errand kind, uint target) => (_steady || _holds) && OrdersOf(u.Id) is var order && order.Kind == kind && order.Target == target;

    /// <summary>The one who holds a side lane's waves keeps to them, unless the siege is by him or the enemy is short of heroes.</summary>
    private bool Aside(UnitView u, double eta, int lane, bool open) => _steady && !open && Lead <= 0 && eta > 6.0 && OrdersOf(u.Id) is { Kind: Errand.Lane, Why: "side" } side &&
        side.Lane != lane;

    /// <summary>
    /// The nexus's turrets wait for a man more while a turret of another lane stands: five defend them, and a team that went in on even terms came
    /// out of it with nothing 96 times of 100. In 42 Riot games two or three of those six turrets were down when the first inhibitor fell; here, mostly none.
    /// The inhibitor itself does not wait: its strong minions are what opens the rest. With it kept back too, the team lost ten games of 16.
    /// </summary>
    private bool Later(Observation o, UnitView s, List<LaneNow> lanes) => _tuning.Widens && _steady && Lead <= 0 && s.RoleLane < 0 &&
        !Emboldened(o) &&
        lanes.Any(l => l.Next is { Kind: UnitKind.Turret, RoleLane: >= 0 });

    /// <summary>
    /// The team asks less of a siege for the Baron or boss buff it has. Not on the Rift after the lane phase (BotTuning.Emboldens): what the buff gives is in the
    /// heroes' own damage already, and Judge weighs it there.
    /// </summary>
    private bool Emboldened(Observation o) => (!Closes || _three || _tuning.Emboldens) && (Empowered(o.Self.Buffs) || o.Allies.Any(a => !a.Dead && Empowered(a.Buffs)));

    /// <summary>The structure gone for is the nexus, and it falls first whoever comes.</summary>
    private bool _ending;
    /// <summary>The turret gone for is taken without waiting for a wave.</summary>
    private bool _pressBare;

    private int _boss = -1;
    private double _bossUntil = -100.0;

    /// <summary>
    /// Dragon and Baron: called by the team, not by each bot, when those near enough kill it in good health before the enemies who could come
    /// do, and when it is worth more for the time than the structure at hand (<paramref name="press"/>).
    /// </summary>
    private bool Boss(Observation o, List<UnitView> fit, Dictionary<uint, Orders> orders, HashSet<uint> free, double press)
    {
        var treeline = o.Lanes.Count != 3;
        // On the Twisted Treeline a team with a person leaves the call to the person (owner, 18 December 2026).
        if (treeline && o.Allies.Any(a => a.Player)) return false;
        if (treeline && !BossTime(o)) return false;
        CampView? best = null;
        List<UnitView>? team = null;
        var bestScore = 0.0;
        foreach (var camp in o.Camps)
        {
            var baron = camp.Index == o.BaronCamp;
            if ((!baron && camp.Index != o.DragonCamp) || camp.Index < 0 || camp.DownUntil > o.Time + 5.0 || camp.Monsters.Count == 0 || Paused(Errand.Boss, (uint)camp.Index, o.Time)) continue;
            // The Treelines' own come up by the map's clock (Vilemaw at ten minutes): no camp is listed with monsters before.
            if (o.Time < (treeline ? 300.0 : baron ? 900.0 : 300.0)) continue;
            var kept = _boss == camp.Index && o.Time < _bossUntil;
            // With one more of theirs dead Baron is worth the walk: a fight won far from their base leaves no time to reach it, and Baron makes the
            // next siege. In 26 games of Riot's played to the nexus he fell in 16; to these teams in one of 16.
            var nashor = Closes && !_three && baron && Lead >= 1;
            var going = fit.Where(u => free.Contains(u.Id) || (u.Player && MinimalBrain.Distance(u.Position, camp.Position) < 2000.0))
                .Select(u => (Unit: u, Eta: Math.Max(0.0, Walk(u.Position, camp.Position) - 500.0) / Math.Max(200.0, u.MoveSpeed)))
                .Where(x => x.Eta <= (Laning ? 9.0 : treeline ? 14.0 : nashor ? 30.0 : 20.0) && !(x.Eta > 12.0 && !nashor && Aside(x.Unit, x.Eta, -1, false))).ToList();
            // Dragon falls to two who last (its damage and theirs are weighed below); Baron wants the team.
            // Begun by four he is ended by three: one who had to go took the other three from a Baron half dead.
            if (going.Count < (baron ? treeline || kept && Closes ? 3 : 4 : 2)) continue;
            var boss = camp.Monsters.OrderByDescending(m => m.Hp).First();
            var seen = o.Monsters.Where(m => m.Lane == camp.Index && !m.Dead).OrderByDescending(m => m.MaxHealth).FirstOrDefault();
            var health = seen is { Health: > 0.0 } ? seen.Health : boss.Hp;
            if (_tuning.SmallParty && _steady && !baron) going = Party(o, camp, going, health, boss.Armor, kept);
            var dps = going.Sum(g => Strength(g.Unit) is var f ? f.Physical + 0.35 * (f.BurstPhysical + f.BurstMagic) / 3.0 : 0.0) * 100.0 / (100.0 + Math.Max(0.0, boss.Armor));
            var kill = health / Math.Max(1.0, dps);
            var taken = camp.Monsters.Sum(m => m.Ad * m.Hits) * kill * 0.7;
            // Begun, it is not given up because one of them had to go and the rest need a few seconds more (BotTuning.Finishes).
            var longer = _tuning.Finishes && _steady && kept;
            if (kill > (baron && !treeline ? 45.0 : 30.0) * (longer ? 1.4 : 1.0) || taken > (longer ? 0.85 : kept ? 0.75 : nashor ? Math.Max(0.65, _tuning.BossHealth) : _tuning.BossHealth) * going.Sum(g => g.Unit.Health)) continue;
            var arrive = going.Max(g => g.Eta);
            var answers = Answers(o, camp.Position).Where(a => a.Eta <= arrive + kill).ToList();
            List<Fighter> Of(bool hidden) => answers.Where(a => a.Hidden == hidden).Select(a => Strength(a.Foe, Math.Max(0.0, Math.Min(5.0, a.Eta - arrive)), hidden ? 0.5 : 1.0)).ToList();
            // Those who come find the team as the boss leaves it, not whole; those in sight who come sooner find it less worn (BotTuning.Finishes).
            var share = _tuning.Finishes && _steady && answers.Any(a => !a.Hidden)
                ? Math.Clamp((answers.Where(a => !a.Hidden).Average(a => a.Eta) - arrive) / Math.Max(1.0, kill), 0.0, 1.0) : 1.0;
            var worn = 1.0 - Math.Min(0.8, share * taken / Math.Max(1.0, going.Sum(g => g.Unit.Health)));
            var us = going.Select(g => Strength(g.Unit) is var f ? f with { Health = Math.Max(1.0, f.Health * worn) } : f).ToList();
            var (them, maybe) = (Of(false), Of(true));
            var (edge, needed) = (them.Count > 0 ? Judge(us, them) : 2.0, kept ? _steady ? -0.2 : 0.0 : nashor ? _tuning.BaronAhead : baron ? _tuning.BaronEven : _tuning.DragonEdge);
            // One look at them does not turn back a team on its way, unless they are much the stronger.
            var allowed = them.Count == 0 || edge >= needed || (_tuning.Finishes && _steady && kept && edge > -1.0 && o.Time - _bossSure < Grace);
            if (!allowed && !Watched) continue;
            // Those out of sight may come: Baron is worth no such fight, Dragon an even one.
            var feared = maybe.Count > 0 && Expect(us, them, maybe) < (kept ? -0.4 : nashor ? -0.2 : baron ? 0.2 : -0.2);
            if (feared && !(_steady && kept && o.Time - _bossSure < Grace))
            {
                if (!Watched) continue;
                allowed = false;
            }
            if ((_tuning.Finishes ? them.Count == 0 || edge >= needed : allowed) && kept && !feared) _bossSure = o.Time;
            var score = Leaning(Errand.Boss, -1) * (nashor ? _tuning.BaronAheadWorth : baron ? _tuning.BaronWorth : _tuning.DragonWorth) / (arrive + kill + 12.0) * (!kept ? 1.0 : !_steady ? 1.4 : health < 0.95 * boss.Hp ? 5.0 : _tuning.Finishes ? 5.0 : 2.5);
            score = Weighed(Errand.Boss, (uint)camp.Index, baron ? "Baron" : "Dragon", allowed, score, () => Match(o, 0, 0, 0, baron ? 0 : 1, baron ? 1 : 0, 0, 0, 1.0,
                health / Math.Max(1.0, boss.Hp), arrive, arrive + kill, 0, 60.0, going.Count, answers.Count, maybe.Count, edge, needed, 0, 1, taken / Math.Max(1.0, going.Sum(g => g.Unit.Health)),
                kept ? 1 : 0));
            if (score <= bestScore) continue;
            (best, bestScore, team) = (camp, score, going.Select(g => g.Unit).ToList());
        }
        if (best is null || bestScore <= press) { if (o.Time > _bossUntil) _boss = -1; return false; }
        if (_steady)
        {
            if (_boss != best.Index) _bossSure = o.Time;
            _press = 0;
        }
        (_boss, _bossUntil) = (best.Index, o.Time + 4.0);
        foreach (var u in team!)
        {
            if (!free.Remove(u.Id)) continue;
            orders[u.Id] = new Orders(Errand.Boss, -1, (uint)best.Index, best.Position, 1.0, best.Index == o.BaronCamp ? "nashor" : "dragon");
        }
        return true;
    }

    /// <summary>
    /// The fewest of <paramref name="going"/> for Dragon (BotTuning.SmallParty): those already sent first, then the nearest, until they kill it within
    /// twenty seconds for less than two fifths of their health and stand against everyone who can be there by then. All of them when no fewer do.
    /// </summary>
    private List<(UnitView Unit, double Eta)> Party(Observation o, CampView camp, List<(UnitView Unit, double Eta)> going, double health, double armor, bool kept)
    {
        var order = going.OrderByDescending(g => kept && OrdersOf(g.Unit.Id).Kind == Errand.Boss).ThenBy(g => g.Eta).ToList();
        for (var count = 2; count < order.Count; count++)
        {
            var some = order.Take(count).ToList();
            var dps = some.Sum(g => Strength(g.Unit) is var f ? f.Physical + 0.35 * (f.BurstPhysical + f.BurstMagic) / 3.0 : 0.0) * 100.0 / (100.0 + Math.Max(0.0, armor));
            var kill = health / Math.Max(1.0, dps);
            var whole = some.Sum(g => g.Unit.Health);
            var taken = camp.Monsters.Sum(m => m.Ad * m.Hits) * kill * 0.7;
            if (kill > 20.0 || taken > 0.4 * whole) continue;
            var arrive = some.Max(g => g.Eta);
            var worn = 1.0 - taken / Math.Max(1.0, whole);
            var us = some.Select(g => Strength(g.Unit) is var f ? f with { Health = Math.Max(1.0, f.Health * worn) } : f).ToList();
            var them = Answers(o, camp.Position).Where(a => a.Eta <= arrive + kill)
                .Select(a => Strength(a.Foe, Math.Max(0.0, Math.Min(5.0, a.Eta - arrive)), a.Hidden ? 0.5 : 1.0)).ToList();
            if (them.Count == 0 || Judge(us, them) >= (kept ? 0.0 : 0.4)) return some;
        }
        return going;
    }

    // ---- Lane geometry ----

    internal static double RouteLength(List<Position2> route)
    {
        var length = 0.0;
        for (var i = 1; i < route.Count; i++) length += MinimalBrain.Distance(route[i - 1], route[i]);
        return Math.Max(1.0, length);
    }

    /// <summary>A point's place along a route, 0 at our end and 1 at theirs.</summary>
    internal static double Along(List<Position2> route, Position2 p)
    {
        double along = 0.0, at = 0.0, best = double.MaxValue;
        for (var i = 1; i < route.Count; i++)
        {
            var (a, b) = (route[i - 1], route[i]);
            var (dx, dz) = (b.X - a.X, b.Z - a.Z);
            var length = Math.Sqrt(dx * dx + dz * dz);
            var t = length > 0.0 ? Math.Clamp(((p.X - a.X) * dx + (p.Z - a.Z) * dz) / (length * length), 0.0, 1.0) : 0.0;
            var gap = MinimalBrain.Distance(p, new Position2(a.X + t * dx, a.Z + t * dz));
            if (gap < best) (best, at) = (gap, along + t * length);
            along += length;
        }
        return at / Math.Max(1.0, along);
    }

    internal static Position2 PointAt(List<Position2> route, double share)
    {
        var left = Math.Clamp(share, 0.0, 1.0) * RouteLength(route);
        for (var i = 1; i < route.Count; i++)
        {
            var length = MinimalBrain.Distance(route[i - 1], route[i]);
            if (left <= length && length > 0.0)
                return new Position2(route[i - 1].X + left / length * (route[i].X - route[i - 1].X), route[i - 1].Z + left / length * (route[i].Z - route[i - 1].Z));
            left -= length;
        }
        return route[^1];
    }
}
