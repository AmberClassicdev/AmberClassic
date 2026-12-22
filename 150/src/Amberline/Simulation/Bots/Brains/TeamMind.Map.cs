using Amberline.Core;

namespace Amberline.Simulation.Bots.Brains;

public sealed partial class TeamMind
{
    /// <summary>
    /// What the team asks of a bot: its own lane phase (None), the waves of a lane (Lane), a structure with the others (Press), a structure
    /// of its own to hold (Defend), Dragon or Baron (Boss), a capture point to take or keep (Take, Keep).
    /// </summary>
    public enum Errand { None, Lane, Press, Defend, Boss, Take, Keep }

    /// <param name="Depth">How far along its lane it may go without the team (1: no limit).</param>
    public readonly record struct Orders(Errand Kind, int Lane = -1, uint Target = 0, Position2 At = default, double Depth = 1.0, string Why = "");

    private readonly Dictionary<uint, Orders> _orders = new();
    private readonly Dictionary<uint, double> _orderedAt = new();

    public Orders OrdersOf(uint hero) => _orders.TryGetValue(hero, out var orders) ? orders : default;

    /// <summary>The lane phase is over for the whole team at once: 14 minutes (10 on the Twisted Treeline), or two outer turrets down.</summary>
    public bool Laning { get; private set; } = true;

    /// <summary>Living heroes, ours less theirs, and the seconds until the first of their dead is back.</summary>
    public int Lead { get; private set; }
    public double Window { get; private set; }

    private uint _press;
    private double _pressUntil = -100.0;
    private int _groupLane = -1;
    private double _groupSince = -100.0;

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
            if (o.Time >= (small ? 600.0 : 840.0) || (o.Time >= (small ? 420.0 : 600.0) && outer >= 2) || lanes.Count == 1) Laning = false;
        }
        // Each mode has its own plan and its own file; the lane plan (Assign) is what they share.
        if (GameMaps.IsTreeline(o.Map)) ReadTreeline(o, ours, lanes);
        else if (lanes.Count == 1) ReadAbyss(o, ours, lanes);
        else Assign(o, ours, lanes);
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
        var front = PointAt(lane.Route, lane.Ours);
        var first = o.Minions.Where(m => m.Team == _team && !m.Dead && m.Lane == lane.Id && MinimalBrain.Distance(m.Position, front) < 1300.0).ToList();
        if (first.Count == 0) return (0, 60.0, 0.0);
        var way = Math.Max(0.0, Along(lane.Route, s.Position) - lane.Ours) * RouteLength(lane.Route);
        var blocked = o.Minions.Count(m => m.Team != _team && !m.Dead && m.Lane == lane.Id && MinimalBrain.Distance(m.Position, front) < 1300.0);
        return (first.Count, Math.Clamp(way / 325.0 + blocked * 1.2, 0.0, 60.0), Dps(first));
    }

    /// <summary>Seconds a group and its wave take to bring a structure down with their attacks.</summary>
    private static double TakeSeconds(UnitView s, IReadOnlyCollection<UnitView> by, bool with, double wave = 0.0)
    {
        var dps = wave + by.Sum(u => (u.AttackDamage + 0.4 * u.AbilityPower) * (u.AttackPeriod > 0.05 ? 1.0 / u.AttackPeriod : 0.7) * 0.8);
        // A turret with none of our minions by it takes far less (TurretAssistManager's 150 of armour).
        var armor = Math.Max(0.0, s.Armor);
        if (s.Kind == UnitKind.Turret) armor = with ? Math.Min(armor, 120.0) : Math.Max(armor, 200.0);
        return s.Health * (100.0 + armor) / 100.0 / Math.Max(1.0, dps);
    }

    private void Assign(Observation o, List<UnitView> ours, List<LaneNow> lanes)
    {
        var orders = new Dictionary<uint, Orders>();
        var alive = ours.Where(u => !u.Dead).ToList();
        var bots = alive.Where(u => !u.Player).ToList();
        var fit = alive.Where(u => u.HealthFraction >= 0.45 && !u.Recalling).ToList();
        var free = new HashSet<uint>(bots.Select(b => b.Id));

        Hold(o, alive, lanes, orders, free);
        var pressed = Press(o, fit, lanes, orders, free, out var apply);
        if (!Boss(o, fit, orders, free, pressed)) apply?.Invoke();
        if (!Laning) Spread(o, bots, lanes, orders, free);

        _orders.Clear();
        foreach (var (id, order) in orders)
        {
            _orders[id] = order;
            _orderedAt[id] = o.Time;
        }
    }

    /// <summary>
    /// Its own structures under attack: as many defenders as it takes to win under the turret, the nearest first, and no more; an outer
    /// turret nobody can hold is given up rather than died for, the base never.
    /// </summary>
    private void Hold(Observation o, List<UnitView> alive, List<LaneNow> lanes, Dictionary<uint, Orders> orders, HashSet<uint> free)
    {
        foreach (var s in o.Structures.Where(s => s.Team == _team && !s.Dead && !s.Guardian && !s.Shrine)
                     .OrderByDescending(s => s.Kind == UnitKind.Nexus ? 3 : s.RoleLane < 0 ? 2 : s.Kind == UnitKind.Inhibitor ? 1 : 0))
        {
            var raiders = o.Enemies.Where(e => !e.Dead && MinimalBrain.Distance(e.Position, s.Position) < 1700.0).ToList();
            var basic = s.RoleLane < 0 || s.Kind == UnitKind.Inhibitor;
            if (raiders.Count == 0 || (Laning && raiders.Count < 3 && !basic)) continue;
            var held = new List<Fighter>();
            if (s.Kind == UnitKind.Turret) held.Add(Turret(s));
            var them = raiders.Select(e => Strength(e)).ToList();
            var sent = new List<uint>();
            var won = false;
            foreach (var (u, eta) in alive.Where(u => !u.Recalling && (u.HealthFraction > 0.35 || basic))
                         .Select(u => (u, Eta: Math.Max(0.0, Walk(u.Position, s.Position) - 700.0) / Math.Max(200.0, u.MoveSpeed))).OrderBy(x => x.Eta))
            {
                if (eta > (basic ? 30.0 : 14.0) || !(free.Contains(u.Id) || u.Player)) continue;
                // Not one who stands at their turret: the one falling there is worth the one lost here.
                if (!basic && OrdersOf(u.Id) is { Kind: Errand.Press or Errand.Boss } busy && MinimalBrain.Distance(u.Position, busy.At) < 2500.0) continue;
                held.Add(Strength(u, Math.Min(eta, 4.0)));
                if (free.Contains(u.Id)) sent.Add(u.Id);
                if (Judge(held, them) >= 0.2) { won = true; break; }
            }
            if (!won && !basic) continue;
            var lane = s.RoleLane >= 0 ? s.RoleLane : lanes.OrderBy(l => MinimalBrain.Distance(PointAt(l.Route, Along(l.Route, raiders[0].Position)), raiders[0].Position)).First().Id;
            foreach (var id in sent)
            {
                orders[id] = new Orders(Errand.Defend, lane, s.Id, s.Position, 1.0, "defend");
                free.Remove(id);
            }
        }
    }

    /// <summary>
    /// The structure the team goes for together: the one worth the most for the time it takes, among those whose fight, with everyone the
    /// enemy could bring before it falls, is won. With enemies dead it is taken in their absence; with none dead, only from a clear
    /// superiority. The rest of the map is left to one bot who holds the waves.
    /// </summary>
    private double Press(Observation o, List<UnitView> fit, List<LaneNow> lanes, Dictionary<uint, Orders> orders, HashSet<uint> free, out Action? apply)
    {
        apply = null;
        var baron = o.Self.Buffs.Contains("ExaltedWithBaronNashor") || o.Allies.Any(a => !a.Dead && a.Buffs.Contains("ExaltedWithBaronNashor"));
        UnitView? best = null;
        var bestLane = -1;
        var bestScore = 0.0;
        List<UnitView>? team = null;
        foreach (var lane in lanes)
        {
            if (lane.Next is not { } s) continue;
            var limit = Laning ? 9.0 : Math.Max(20.0, Window);
            var going = fit.Where(u => free.Contains(u.Id) || u.Player && MinimalBrain.Distance(u.Position, s.Position) < 2500.0)
                .Select(u => (Unit: u, Eta: Math.Max(0.0, Walk(u.Position, s.Position) - 900.0) / Math.Max(200.0, u.MoveSpeed)))
                .Where(x => x.Eta <= limit).OrderBy(x => x.Eta).ToList();
            if (going.Count == 0) continue;
            var arrive = going[going.Count / 2].Eta;
            var wave = Wave(o, lane, s);
            var units = going.Select(g => g.Unit).ToList();
            // With its wave from the moment it is there, or bare-handed at once, whichever is sooner done.
            var with = Math.Max(arrive, wave.Eta) + TakeSeconds(s, units, with: true, wave.Dps);
            var bare = arrive + TakeSeconds(s, units, with: false);
            var done = Math.Min(with, bare);
            var covered = wave.Count >= 4 && wave.Eta <= arrive + 6.0;
            var them = Answers(o, s.Position).Where(a => a.Eta <= done).Select(a => Strength(a.Foe, Math.Max(0.0, Math.Min(5.0, a.Eta - arrive)))).ToList();
            var heroes = them.Count;
            if (going.Count < (Laning ? 1 : 2) && Lead < 2 && heroes > 0) continue;
            // The wave bears the turret's shots until a hero strikes a hero.
            if (s.Kind == UnitKind.Turret) them.Add(Turret(s) with { Weight = covered ? 0.4 : 1.0 });
            var edge = Judge(going.Select(g => Strength(g.Unit, Math.Min(4.0, Math.Max(0.0, g.Eta - arrive)))).ToList(), them);
            // A siege behind a wave needs no fight won beforehand, only one not lost: who engages under it is judged when it comes
            // (ReadFights). Without a wave the fight has to be won.
            var group = lanes.Count == 3 ? 4 : lanes.Count == 1 ? 3 : 2;
            var needed = s.Id == _press ? covered ? -0.35 : 0.0
                : covered && !Laning && going.Count >= Math.Min(group, 3) ? -0.1
                : Lead > 0 || baron ? 0.3
                : !Laning && going.Count >= group ? 0.5 : 0.9;
            var sure = heroes == 0 ? wave.Count >= 2 && wave.Eta <= arrive + 10.0 || going.Count >= 2 || bare - arrive < 8.0 : edge >= needed;
            if (!sure) continue;
            var score = Worth(s, lane.Next.Kind == UnitKind.Turret && Along(lane.Route, s.Position) > 0.75) / (done + 12.0) * (s.Id == _press ? 1.4 : 1.0);
            if (score <= bestScore) continue;
            (best, bestLane, bestScore, team) = (s, lane.Id, score, going.Select(g => g.Unit).ToList());
        }
        if (best is null)
        {
            if (o.Time > _pressUntil) _press = 0;
            return 0.0;
        }
        apply = () => GoPress(o, best, bestLane, team!, baron, lanes, orders, free);
        return bestScore;
    }

    private void GoPress(Observation o, UnitView best, int bestLane, List<UnitView> team, bool baron, List<LaneNow> lanes, Dictionary<uint, Orders> orders,
        HashSet<uint> free)
    {
        _press = best.Id;
        _pressUntil = o.Time + 4.0;
        // One stays with the waves when there is no hurry and one of our own lanes is being pushed in.
        var keeper = team.Count >= 4 && Window < 15.0 && best.Kind != UnitKind.Nexus &&
            lanes.Any(l => l.Id != bestLane && l.TheirMinions >= 4 && l.Theirs < 0.35)
            ? team.Where(u => free.Contains(u.Id)).OrderBy(u => u.Class is ChampionClass.Fighter or ChampionClass.Marksman ? 0 : 1)
                .ThenByDescending(u => MinimalBrain.Distance(u.Position, best.Position)).FirstOrDefault() : null;
        foreach (var u in team)
        {
            if (!free.Contains(u.Id) || u.Id == keeper?.Id) continue;
            orders[u.Id] = new Orders(Errand.Press, bestLane, best.Id, best.Position, 1.0, Lead > 0 ? "numbers" : baron ? "baron" : "lead");
            free.Remove(u.Id);
        }
    }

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
        CampView? best = null;
        List<UnitView>? team = null;
        var bestScore = 0.0;
        foreach (var camp in o.Camps)
        {
            var baron = camp.Index == o.BaronCamp;
            if ((!baron && camp.Index != o.DragonCamp) || camp.Index < 0 || camp.DownUntil > o.Time + 5.0 || camp.Monsters.Count == 0) continue;
            if (o.Time < (baron ? 900.0 : 300.0)) continue;
            var kept = _boss == camp.Index && o.Time < _bossUntil;
            var going = fit.Where(u => free.Contains(u.Id) || (u.Player && MinimalBrain.Distance(u.Position, camp.Position) < 2000.0))
                .Select(u => (Unit: u, Eta: Math.Max(0.0, Walk(u.Position, camp.Position) - 500.0) / Math.Max(200.0, u.MoveSpeed)))
                .Where(x => x.Eta <= (Laning ? 9.0 : 14.0)).ToList();
            if (going.Count < (baron ? treeline ? 3 : 4 : treeline || Lead > 0 ? 2 : 3)) continue;
            var boss = camp.Monsters.OrderByDescending(m => m.Hp).First();
            var seen = o.Monsters.Where(m => m.Lane == camp.Index && !m.Dead).OrderByDescending(m => m.MaxHealth).FirstOrDefault();
            var health = seen is { Health: > 0.0 } ? seen.Health : boss.Hp;
            var dps = going.Sum(g => Strength(g.Unit) is var f ? f.Physical + 0.35 * (f.BurstPhysical + f.BurstMagic) / 3.0 : 0.0) * 100.0 / (100.0 + Math.Max(0.0, boss.Armor));
            var kill = health / Math.Max(1.0, dps);
            var taken = camp.Monsters.Sum(m => m.Ad * m.Hits) * kill * 0.7;
            if (kill > (baron ? 45.0 : 30.0) || taken > (kept ? 0.75 : 0.5) * going.Sum(g => g.Unit.Health)) continue;
            var arrive = going.Max(g => g.Eta);
            var them = Answers(o, camp.Position).Where(a => a.Eta <= arrive + kill).Select(a => Strength(a.Foe, Math.Max(0.0, Math.Min(5.0, a.Eta - arrive)))).ToList();
            if (them.Count > 0 && Judge(going.Select(g => Strength(g.Unit)).ToList(), them) < (kept ? 0.0 : baron ? 0.8 : 0.4)) continue;
            var score = (baron ? 4.0 : 1.1) / (arrive + kill + 12.0) * (kept ? 1.4 : 1.0);
            if (score <= bestScore) continue;
            (best, bestScore, team) = (camp, score, going.Select(g => g.Unit).ToList());
        }
        if (best is null || bestScore <= press) { if (o.Time > _bossUntil) _boss = -1; return false; }
        (_boss, _bossUntil) = (best.Index, o.Time + 4.0);
        foreach (var u in team!)
        {
            if (!free.Remove(u.Id)) continue;
            orders[u.Id] = new Orders(Errand.Boss, -1, (uint)best.Index, best.Position, 1.0, best.Index == o.BaronCamp ? "nashor" : "dragon");
        }
        return true;
    }

    /// <summary>
    /// Nothing to take or hold: the team walks together on one lane and pushes it, because a group beats the same heroes met one by one. A side
    /// lane's wave that comes over to our side is worth a trip: one bot catches it, clears it and comes back; it keeps that errand until it is
    /// done. The group goes past the middle only once it is together.
    /// </summary>
    private void Spread(Observation o, List<UnitView> bots, List<LaneNow> lanes, Dictionary<uint, Orders> orders, HashSet<uint> free)
    {
        var left = bots.Where(b => free.Contains(b.Id)).ToList();
        if (left.Count == 0) return;
        // The lane whose next structure is worth the most for the time until the team and a wave of ours are there: twenty minions of ours stood
        // at a side lane's turret while the team walked up and down the middle.
        if (_groupLane < 0 || lanes.All(l => l.Id != _groupLane) || o.Time - _groupSince > 8.0)
        {
            double Value(LaneNow l)
            {
                if (l.Next is not { } s) return 0.0;
                var walks = left.Select(b => Walk(b.Position, s.Position) / Math.Max(200.0, b.MoveSpeed)).Order().ToList();
                var wave = Wave(o, l, s);
                var there = Math.Max(walks[walks.Count / 2], wave.Eta + (wave.Count < 4 ? 15.0 : 0.0));
                return Worth(s, false) / (there + 20.0) * (l.Id == _groupLane ? 1.35 : 1.0) * (lanes.Count == 3 && l.Id == 1 ? 1.15 : 1.0);
            }
            var lane = lanes.OrderByDescending(Value).First().Id;
            if (lane != _groupLane) _togetherUntil = -100.0;
            _groupLane = lane;
            _groupSince = o.Time;
        }
        var hidden = Unseen(o).Count();
        var depth = hidden == 0 ? 0.75 : hidden == 1 ? 0.6 : 0.48;
        var catchers = lanes.Count == 1 ? 0 : left.Count >= 5 && lanes.Count == 3 ? 2 : left.Count >= 3 ? 1 : 0;
        foreach (var lane in lanes.Where(l => l.Id != _groupLane).OrderBy(l => l.Theirs))
        {
            if (catchers <= 0) break;
            var keeper = left.FirstOrDefault(b => Keeping(b.Id, lane.Id));
            var wave = lane.TheirMinions >= 1 && lane.Theirs < (keeper is null ? 0.42 : depth);
            if (!wave) continue;
            var side = keeper ?? left.OrderBy(b => Walk(b.Position, lane.Meeting) + b.Class switch
                { ChampionClass.Support => 6000.0, ChampionClass.Tank => 1500.0, ChampionClass.Fighter => -1500.0, _ => 0.0 } +
                (b.HealthFraction < 0.4 ? 4000.0 : 0.0)).First();
            orders[side.Id] = new Orders(Errand.Lane, lane.Id, 0, lane.Meeting, depth, "side");
            left.Remove(side);
            catchers--;
        }
        if (left.Count == 0) return;
        var group = lanes.First(l => l.Id == _groupLane);
        // Together: all but one of those not on their way back from home stand within 1600 of the foremost.
        var up = left.Where(b => Walk(b.Position, o.OwnFountain) > 2500.0).ToList();
        var lead = up.OrderByDescending(b => Along(group.Route, b.Position)).FirstOrDefault();
        var near = lead is null ? 0 : up.Count(b => Gap(b, lead) < 1600.0) + bots.Count(b => !left.Contains(b) && Gap(b, lead) < 1600.0);
        if (near >= Math.Max(2, Math.Min(left.Count, lanes.Count == 2 ? 2 : 3)) || lanes.Count == 1 && near >= 2) _togetherUntil = o.Time + 6.0;
        Together = o.Time < _togetherUntil;
        foreach (var b in left) orders[b.Id] = new Orders(Errand.Lane, _groupLane, 0, group.Meeting, Together ? 1.0 : 0.45, "group");
    }

    /// <summary>The group stands together.</summary>
    public bool Together { get; private set; }
    private double _togetherUntil = -100.0;

    private bool Keeping(uint id, int lane) => _orders.TryGetValue(id, out var was) && was.Kind == Errand.Lane && was.Lane == lane && was.Why == "side";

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
