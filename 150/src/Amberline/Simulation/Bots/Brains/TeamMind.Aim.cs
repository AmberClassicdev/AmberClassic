using Amberline.Core;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT RETAIL (owner, 23 December 2026: the bots' rework). One aim at a time, held. The team weighed all it could do again each second, and each
/// second's sight of an enemy turned it: in a game of 41 minutes it set out for something 100 times and reached 21. Now what it has chosen
/// is carried out by those who set out for it, until it falls, the fight there goes badly, or something else has looked better for a few seconds in a row
/// (<see cref="BotTuning.AimPatience"/>), as a team that has made its call does.
/// </summary>
public sealed partial class TeamMind
{
    private sealed class Aim
    {
        public required Errand Kind;
        public required uint Target;
        public required HashSet<uint> Team;
        public double Since, Moved, Health = 1.0, Bad = -1.0, Short = -1.0, Turning = -1.0;
        public bool There;
    }

    private Aim? _aim;
    private readonly Dictionary<(Errand Kind, uint Target), double> _left = new();

    /// <summary>The draw the team's leanings come from, one a match (<see cref="BotStyle"/>).</summary>
    public uint Draw { get; init; }

    private bool Holds => _tuning.Rework && _tuning.HoldsAim && _steady;
    private bool Paused(Errand kind, uint target, double now) => Holds && _left.TryGetValue((kind, target), out var until) && now < until;

    /// <summary>What this team is drawn to, so that two games of the same ten do not open alike: a lane, and turrets or bosses.</summary>
    private double Leaning(Errand kind, int lane) => !_tuning.Rework || !_steady || Draw == 0 ? 1.0
        : 1.0 + _tuning.StyleStrength * (kind == Errand.Boss ? 0.5 * (BotStyle.Roll(Draw, 11) - 0.4) : 0.3 * BotStyle.Roll(Draw, 12 + (uint)Math.Max(0, lane)));

    /// <summary>Goes on with the team's aim: true when it holds and the orders are given.</summary>
    private bool KeepAim(Observation o, List<UnitView> fit, List<LaneNow> lanes, Dictionary<uint, Orders> orders, HashSet<uint> free)
    {
        if (!Holds) _aim = null;
        if (_aim is not { } aim) return false;
        var structure = aim.Kind == Errand.Press ? o.Structures.FirstOrDefault(s => s.Id == aim.Target) : null;
        var lane = structure is null ? null : lanes.OrderBy(l => l.Id == _pressLane ? 0 : 1).FirstOrDefault(l => l.Next?.Id == aim.Target);
        var camp = aim.Kind == Errand.Boss ? o.Camps.FirstOrDefault(c => c.Index == (int)aim.Target) : null;
        // It has fallen, or another opened the way past it.
        if (aim.Kind == Errand.Press ? structure is not { Dead: false } || lane is null : camp is null || camp.DownUntil > o.Time) { _aim = null; return false; }
        var at = structure?.Position ?? camp!.Position;
        var baron = camp is not null && camp.Index == o.BaronCamp;
        var (health, _) = Left(o, aim.Kind, aim.Target, aim.Health);
        if (health < aim.Health - 0.004) aim.Moved = o.Time;
        aim.Health = health;

        // A won fight opens the base: what ends the game comes before an outer turret or Dragon, unless that one is about to fall.
        if (Rout && health > 0.35 && !(structure is not null && Base(structure)) && lanes.Any(l => l.Next is { } next && Base(next))) { _aim = null; return false; }

        var going = fit.Where(u => free.Contains(u.Id) || u.Player && MinimalBrain.Distance(u.Position, at) < 2500.0)
            .Select(u => (Unit: u, Eta: Math.Max(0.0, Walk(u.Position, at) - 900.0) / Math.Max(200.0, u.MoveSpeed)))
            .Where(x => aim.Team.Contains(x.Unit.Id) ? x.Eta < 60.0 : x.Eta < 14.0 && !Aside(x.Unit, x.Eta, lane?.Id ?? -1, structure is { RoleLane: < 0 })).ToList();
        var there = going.Where(x => x.Eta < 4.0).ToList();
        // Too few left to do it.
        var least = structure is not null ? 2 : baron ? 3 : 2;
        if (going.Count < least && health > 0.15) { if (aim.Short < 0.0) aim.Short = o.Time; }
        else aim.Short = -1.0;
        // The fight that would be had now: those of theirs who can be there within seconds of ours.
        var units = going.Select(x => x.Unit).ToList();
        var near = there.Count > 0 ? there : going;
        var soon = (near.Count > 0 ? near.Min(x => x.Eta) : 0.0) + 5.0;
        var them = Answers(o, at).Where(a => !a.Hidden && a.Eta <= soon).Select(a => Strength(a.Foe, Math.Min(4.0, a.Eta))).ToList();
        var wave = structure is null ? (Count: 0, Eta: 0.0, Dps: 0.0) : Wave(o, lane!, structure);
        var edge = 0.0;
        if (them.Count > 0 && units.Count > 0)
        {
            if (structure is { Kind: UnitKind.Turret }) them.Add(Turret(structure) with { Weight = wave.Count >= 2 && wave.Eta <= 3.0 ? 0.3 : 0.8 });
            edge = Judge(near.Select(x => Strength(x.Unit)).Concat(going.Except(near).Where(x => x.Eta < soon + 4.0).Select(x => Strength(x.Unit, Math.Min(5.0, x.Eta)))).ToList(), them);
        }
        if (edge < _tuning.AimGiveUp && health > 0.1) { if (aim.Bad < 0.0) aim.Bad = o.Time; }
        else aim.Bad = -1.0;
        if (!aim.There && there.Count >= least) (aim.There, aim.Moved) = (true, o.Time);
        var why = aim.Short >= 0.0 && o.Time - aim.Short >= 3.0 ? 10.0
            : aim.Bad >= 0.0 && o.Time - aim.Bad >= (edge < 2.0 * _tuning.AimGiveUp ? 1.0 : 3.0) ? 25.0
            // Nothing comes of it: no blow on it for the time of a wave and more, or nobody got there. (A team that may turn has turned by then.)
            : _tuning.AimPatience > 0.0 ? 0.0
            : aim.There && o.Time - aim.Moved > (camp is not null ? 15.0 : 42.0) ? 40.0
            : !aim.There && o.Time - aim.Since > 45.0 ? 20.0 : 0.0;
        if (why > 0.0)
        {
            _left[(aim.Kind, aim.Target)] = o.Time + why;
            _aim = null;
            (_press, _pressWorth, _boss) = (0, 0.0, -1);
            return false;
        }
        aim.Team.UnionWith(units.Select(u => u.Id));
        if (structure is not null)
        {
            _boss = -1;
            _pressSure = o.Time;
            var bare = BareSeconds(structure, there.Count > 0 ? there.Select(x => x.Unit).ToList() : units, Lead >= 2 ? 0.7 : 0.5);
            _pressBare = bare < 1e5 && (wave.Count < 2 || wave.Eta > 5.0);
            _ending = structure is { Kind: UnitKind.Nexus, Targetable: true } && (_racing || Math.Min(bare, WaveSeconds(structure, units, wave.Count, wave.Dps)) <
                0.6 * Outlasts(near.Select(x => Strength(x.Unit)), them.Count > 0 ? them : [new Fighter { Weight = 0.0 }]));
            var empowered = Empowered(o.Self.Buffs) || o.Allies.Any(a => !a.Dead && Empowered(a.Buffs));
            GoPress(o, structure, lane!.Id, units, empowered, lanes, orders, free);
            return true;
        }
        (_boss, _bossUntil, _bossSure, _press) = (camp!.Index, o.Time + 4.0, o.Time, 0);
        foreach (var u in units)
            if (free.Remove(u.Id)) orders[u.Id] = new Orders(Errand.Boss, -1, aim.Target, camp.Position, 1.0, baron ? "nashor" : "dragon");
        return true;
    }

    /// <summary>What most of the team is sent to, if two or more go together.</summary>
    private static (Errand Kind, uint Target)? Called(Dictionary<uint, Orders> orders)
    {
        var most = orders.Where(x => x.Value.Kind is Errand.Press or Errand.Boss && x.Value.Target != 0).GroupBy(x => (x.Value.Kind, x.Value.Target))
            .OrderByDescending(g => g.Count()).FirstOrDefault();
        return most is null || most.Count() < 2 ? null : most.Key;
    }

    /// <summary>
    /// The team's next move. It weighs all it could do each second; what it finds becomes its aim, and an aim it has gives way to another (or to none) only when
    /// that has been the better one for <see cref="BotTuning.AimPatience"/> seconds in a row.
    /// </summary>
    private void Choose(Observation o, List<UnitView> fit, List<LaneNow> lanes, ref Dictionary<uint, Orders> orders, ref HashSet<uint> free)
    {
        if (!Holds || _aim is null || _tuning.AimPatience <= 0.0)
        {
            if (KeepAim(o, fit, lanes, orders, free)) return;
            Decide(o, fit, lanes, ref orders, ref free);
            TakeAim(o, orders);
            return;
        }
        var before = (_press, _pressLane, _pressWorth, _pressUntil, _pressSure, _pressBare, _ending, _groupLane, _groupSince, _boss, _bossUntil, _bossSure);
        var (found, left) = (new Dictionary<uint, Orders>(orders), new HashSet<uint>(free));
        Weigh(o, fit, lanes, found, left);
        var next = Called(found);
        var same = next == (_aim.Kind, _aim.Target);
        if (same)
        {
            (_aim.Turning, _aim.Bad, _aim.Short) = (-1.0, -1.0, -1.0);
            _aim.Team.UnionWith(found.Where(x => x.Value.Kind == _aim.Kind && x.Value.Target == _aim.Target).Select(x => x.Key));
        }
        else if (_aim.Turning < 0.0) _aim.Turning = o.Time;
        if (!same && o.Time - _aim.Turning < _tuning.AimPatience)
        {
            var after = (_press, _pressLane, _pressWorth, _pressUntil, _pressSure, _pressBare, _ending, _groupLane, _groupSince, _boss, _bossUntil, _bossSure);
            (_press, _pressLane, _pressWorth, _pressUntil, _pressSure, _pressBare, _ending, _groupLane, _groupSince, _boss, _bossUntil, _bossSure) = before;
            if (KeepAim(o, fit, lanes, orders, free)) return;
            (_press, _pressLane, _pressWorth, _pressUntil, _pressSure, _pressBare, _ending, _groupLane, _groupSince, _boss, _bossUntil, _bossSure) = after;
        }
        (orders, free) = (found, left);
        if (same) return;
        _aim = null;
        TakeAim(o, orders);
    }

    /// <summary>What the team has just chosen becomes its aim, if two or more go.</summary>
    private void TakeAim(Observation o, Dictionary<uint, Orders> orders)
    {
        if (!Holds) return;
        if (Called(orders) is not { } called) return;
        var (kind, target) = called;
        var (health, _) = Left(o, kind, target, 1.0);
        _aim = new Aim
        {
            Kind = kind, Target = target, Team = orders.Where(x => x.Value.Kind == kind && x.Value.Target == target).Select(x => x.Key).ToHashSet(),
            Since = o.Time, Moved = o.Time, Health = health,
        };
    }
}
