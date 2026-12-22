using Amberline.Core;

namespace Amberline.Simulation.Bots.Brains;

public sealed partial class TeamMind
{
    // ---- The waves: who takes which lane when nothing is to be pressed or held ----

    private readonly HashSet<uint> _junglers = new();

    /// <summary>
    /// Every enemy wave that comes has a bot to take it. After the lane phase six enemy minions out of ten died with nobody near: the team
    /// walked together in one lane while the two others emptied themselves. The bots are shared out over the lanes, all ways of doing it
    /// weighed at once: the wave a lane brings, what the walk to it costs, whether one alone may reach it safely, and the group's lane for
    /// those left over. A siege (Press), a defence (Hold) or a Dragon (Boss) calls them together again.
    /// </summary>
    private void Spread(Observation o, List<UnitView> bots, List<LaneNow> lanes, Dictionary<uint, Orders> orders, HashSet<uint> free)
    {
        if (!_tuning.Waves || lanes.Count == 1) { Gather(o, bots, lanes, orders, free); return; }
        if (o.Jungler) _junglers.Add(o.Self.Unit.Id);
        foreach (var a in o.Allies) if (a.Jungler) _junglers.Add(a.Id);
        // The jungler keeps his camps until twenty minutes on the Rift.
        var left = bots.Where(b => free.Contains(b.Id) && !(lanes.Count == 3 && o.Time < 1200.0 && _junglers.Contains(b.Id))).OrderBy(b => b.Id).ToList();
        if (left.Count == 0) return;
        PickGroupLane(o, left, lanes);
        // Those already busy on a lane (a person, a bot on another errand there) hold its wave.
        var there = lanes.Select(l => o.Allies.Append(o.Self.Unit).Count(u => !u.Dead && !u.Recalling && left.All(b => b.Id != u.Id) && !_junglers.Contains(u.Id) &&
            MinimalBrain.Distance(u.Position, l.Meeting) < 2000.0)).ToArray();
        var worth = new double[left.Count, lanes.Count];
        var income = new double[left.Count, lanes.Count];
        for (var l = 0; l < lanes.Count; l++)
        {
            var lane = lanes[l];
            var wave = NextWave(o, lane);
            // Their minions on our half strike our turret as well.
            var pressing = lane.TheirMinions > 0 && lane.Theirs < 0.4 ? 0.08 * Math.Min(8, lane.TheirMinions) : 0.0;
            for (var b = 0; b < left.Count; b++)
            {
                var unit = left[b];
                var depth = SafeDepth(o, lane, [unit]);
                income[b, l] = (wave <= depth + 0.04 ? 1.0 : 0.35) + pressing;
                var walk = Math.Max(0.0, Walk(unit.Position, lane.Meeting) - 900.0) / Math.Max(200.0, unit.MoveSpeed);
                worth[b, l] = -0.024 * Math.Min(50.0, walk) + (OrdersOf(unit.Id) is { Kind: Errand.Lane } was && was.Lane == lane.Id ? 0.3 : 0.0);
                // Alone on a side lane: a fighter or a marksman, not a support, nor one nearly dead.
                income[b, l] *= unit.Class is ChampionClass.Support ? 0.55 : unit.Class is ChampionClass.Tank ? 0.8 : unit.Class is ChampionClass.Fighter ? 1.05 : 1.0;
                if (unit.HealthFraction < 0.4) income[b, l] *= 0.7;
            }
        }
        var ways = (int)Math.Pow(lanes.Count, left.Count);
        var best = double.MinValue;
        var picked = 0;
        for (var way = 0; way < ways; way++)
        {
            var score = 0.0;
            for (var l = 0; l < lanes.Count; l++)
            {
                double first = 0.0;
                var count = there[l];
                for (int b = 0, code = way; b < left.Count; b++, code /= lanes.Count)
                {
                    if (code % lanes.Count != l) continue;
                    score += worth[b, l];
                    first = Math.Max(first, income[b, l]);
                    count++;
                }
                if (count == 0) continue;
                score += there[l] > 0 ? 1.0 : first;
                score += (count - 1) * (lanes[l].Id == _groupLane ? 0.45 : 0.12);
            }
            if (score > best) (best, picked) = (score, way);
        }
        for (var l = 0; l < lanes.Count; l++)
        {
            var on = new List<UnitView>();
            for (int b = 0, code = picked; b < left.Count; b++, code /= lanes.Count) if (code % lanes.Count == l) on.Add(left[b]);
            foreach (var b in on)
            {
                var with = o.Allies.Append(o.Self.Unit).Where(u => !u.Dead && !u.Recalling && Gap(u, b) < 1800.0).ToList();
                if (with.All(u => u.Id != b.Id)) with.Add(b);
                var together = with.Count >= (lanes.Count == 2 ? 2 : 3);
                orders[b.Id] = new Orders(Errand.Lane, lanes[l].Id, 0, lanes[l].Meeting, Steady(o, b.Id, lanes[l].Id, SafeDepth(o, lanes[l], with)), together && on.Count > 1 ? "group" : "wave");
            }
        }
    }

    /// <summary>
    /// Where the enemy's next minions are met, as a share of the lane: their foremost ones in sight, else half way, where two waves that left
    /// together meet.
    /// </summary>
    private static double NextWave(Observation o, LaneNow lane) =>
        lane.TheirMinions > 0 ? lane.Theirs : Math.Max(0.5, Math.Min(0.62, lane.Ours));

    /// <summary>
    /// How far along a lane these heroes may take waves: up to where the enemies who could be on them within a few seconds, those out of
    /// sight counted for less the longer they are, would win the fight. Their own half up to their turret is always theirs to farm.
    /// </summary>
    private double SafeDepth(Observation o, LaneNow lane, List<UnitView> units)
    {
        var least = 0.42;
        if (lane.Own is { Kind: UnitKind.Turret } turret) least = Math.Max(0.3, Math.Min(0.46, Along(lane.Route, turret.Position) + 0.05));
        var ours = units.Select(u => Strength(u)).ToList();
        var hidden = Unseen(o).ToList();
        var deep = least;
        var alone = units.Count == 1;
        for (var share = least + 0.07; share < 0.9; share += 0.07)
        {
            var at = PointAt(lane.Route, share);
            var foes = new List<Fighter>();
            var maybe = new List<Fighter>();
            // The nearer their base, the likelier one of them out of sight is about.
            var about = Math.Clamp(0.15 + 0.9 * (share - 0.5), 0.15, 0.5);
            foreach (var e in o.Enemies)
            {
                if (e.Dead || e.Kind != UnitKind.Hero) continue;
                var eta = (1.15 * MinimalBrain.Distance(e.Position, at) - 900.0) / Math.Max(300.0, e.MoveSpeed);
                if (eta <= 5.0) foes.Add(Strength(e, Math.Max(0.0, eta)));
            }
            foreach (var (foe, since) in hidden)
            {
                var eta = (1.15 * MinimalBrain.Distance(foe.Position, at) - 900.0) / Math.Max(300.0, foe.MoveSpeed) - since;
                if (eta <= 5.0) maybe.Add(Strength(foe, Math.Max(0.0, eta), Math.Max(about, Math.Exp(-Math.Max(0.0, since - 4.0) / 20.0))));
            }
            // One alone holds its ground against one of its strength (who trades and who leaves is the fight's own question), not against two.
            if (foes.Count > 0 && Judge(ours, foes) < (alone && foes.Count > 1 ? -0.05 : -0.25)) break;
            // A hero lost for a wave is a bad trade, a small chance of it one worth taking.
            if (maybe.Count > 0 && Expect(ours, foes, maybe) < -0.22 * ours.Count) break;
            deep = share;
        }
        return deep;
    }

    private readonly Dictionary<uint, (int Lane, double Depth, double Until)> _depths = new();

    /// <summary>Back as soon as it is no longer safe; forward again only once it has been safe for three seconds, not at each flicker.</summary>
    private double Steady(Observation o, uint bot, int lane, double depth)
    {
        if (!_depths.TryGetValue(bot, out var was) || was.Lane != lane || depth <= was.Depth) _depths[bot] = (lane, depth, o.Time + 3.0);
        else if (o.Time < was.Until) return was.Depth;
        else _depths[bot] = (lane, depth, o.Time + 3.0);
        return depth;
    }

    private void PickGroupLane(Observation o, List<UnitView> left, List<LaneNow> lanes)
    {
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
                return Worth(s, false) / (there + 20.0) * (l.Id == _groupLane ? 1.35 : 1.0) * (lanes.Count == 3 && l.Id == 1 ? s.RoleLane < 0 ? 1.5 : 1.15 : 1.0);
            }
            var lane = lanes.OrderByDescending(Value).First().Id;
            if (lane != _groupLane) _togetherUntil = -100.0;
            _groupLane = lane;
            _groupSince = o.Time;
        }
    }

    /// <summary>
    /// Nothing to take or hold: the team walks together on one lane and pushes it, because a group beats the same heroes met one by one. A side
    /// lane's wave that comes over to our side is worth a trip: one bot catches it, clears it and comes back; it keeps that errand until it is
    /// done. The group goes past the middle only once it is together.
    /// </summary>
    private void Gather(Observation o, List<UnitView> bots, List<LaneNow> lanes, Dictionary<uint, Orders> orders, HashSet<uint> free)
    {
        var left = bots.Where(b => free.Contains(b.Id)).ToList();
        if (left.Count == 0) return;
        PickGroupLane(o, left, lanes);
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
}
