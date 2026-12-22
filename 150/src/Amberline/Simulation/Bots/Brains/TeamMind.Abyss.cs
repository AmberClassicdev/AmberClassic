using Amberline.Core;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// The Proving Grounds (ARAM): one lane, no recall, a shop that opens only at death and four health relics. Two games of November 2012 (1.0.0.151)
/// ended at 20 and 23 minutes with 94 and 109 kills; the bots, playing them as a lane, ended theirs at the same time with 9 to 32, a third
/// of it spent standing behind their wave. Here the five are always in the same fight, so the team has one stance for all of them.
/// </summary>
public sealed partial class TeamMind
{
    /// <summary>The settings of the bots it leads (the last one that looked): <see cref="BotTuning"/>.</summary>
    public BotTuning Tuning { get; set; } = BotTuning.Normal;

    private const double BrawlReach = 1500.0, BrawlJoin = 7.0, BrawlMemory = 8.0;
    private Stance _brawl = Stance.None;
    private double _brawlSince = -100.0;

    /// <summary>
    /// ARAM's fight: everyone alive on either side who can be there in time, wherever they stand on the lane, and one stance for the whole
    /// team. Engage: all in on the same hero. Gather: it is won once those walking up are there. Even: strike from reach, spells and
    /// attacks, without running in. Leave: back under the next turret, which counts in the estimate once it covers them.
    /// </summary>
    private void ReadBrawl(Observation o, List<UnitView> ours)
    {
        var before = _calls.Values.FirstOrDefault();
        _calls.Clear();
        var mates = ours.Where(u => !u.Dead).ToList();
        var seen = o.Enemies.Where(e => !e.Dead && e.Kind == UnitKind.Hero).ToList();
        if (mates.Count == 0 || seen.Count == 0) { Turn(o, Stance.None); return; }
        var (gap, contact) = (double.MaxValue, default(Position2));
        foreach (var m in mates)
            foreach (var e in seen)
                if (Gap(m, e) is var g && g < gap)
                    (gap, contact) = (g, new Position2((m.Position.X + e.Position.X) / 2.0, (m.Position.Z + e.Position.Z) / 2.0));
        if (gap > BrawlReach) { Turn(o, Stance.None); return; }

        double Eta(UnitView u) => Math.Max(0.0, MinimalBrain.Distance(u.Position, contact) - Math.Max(u.AttackRange, 500.0) - 150.0) / Math.Max(200.0, u.MoveSpeed);
        var foes = seen.Select(e => (Unit: e, Eta: Eta(e))).Where(x => x.Eta <= BrawlJoin).Select(x => Strength(x.Unit, x.Eta)).ToList();
        foreach (var (foe, since) in Unseen(o))
        {
            if (since > BrawlMemory) continue;
            var eta = Math.Max(0.5, Eta(foe) - since);
            if (eta <= BrawlJoin) foes.Add(Strength(foe, eta, Math.Exp(-since / BrawlMemory)));
        }
        foreach (var t in o.Structures)
        {
            if (t.Dead || t.Kind != UnitKind.Turret || t.AttackDamage <= 0.0) continue;
            if (MinimalBrain.Distance(contact, t.Position) > t.AttackRange + t.Radius + (t.Team == _team ? 100.0 : 250.0)) continue;
            if (t.Team != _team) foes.Add(Turret(t));
        }
        var turrets = o.Structures.Where(t => t.Team == _team && !t.Dead && t.Kind == UnitKind.Turret && t.AttackDamage > 0.0 &&
            MinimalBrain.Distance(contact, t.Position) <= t.AttackRange + t.Radius + 100.0).Select(Turret).ToList();
        var etas = mates.Select(m => (Unit: m, Eta: Eta(m))).Where(x => x.Eta <= BrawlJoin).ToList();
        var here = etas.Where(x => x.Eta <= 1.2).ToList();
        var all = Judge([.. etas.Select(x => Strength(x.Unit, x.Eta)), .. turrets], foes);
        var now = here.Count == etas.Count ? all : Judge([.. here.Select(x => Strength(x.Unit, x.Eta)), .. turrets], foes);

        // One stance, with a gap between going in and coming out, so the five neither trickle in nor turn back at the first wound.
        var fighting = _brawl == Stance.Engage;
        var stance = fighting
            ? all >= Tuning.AbyssKeep || (o.Time - _brawlSince < 1.5 && all >= Tuning.AbyssLeave) ? Stance.Engage : all <= Tuning.AbyssLeave ? Stance.Leave : Stance.Even
            : now >= Tuning.AbyssEngage && gap < 1200.0 ? Stance.Engage
            : all >= Tuning.AbyssEngage && all > now + 0.15 ? Stance.Gather
            : all <= (_brawl == Stance.Leave ? Tuning.AbyssLeave + 0.35 : Tuning.AbyssLeave) ? Stance.Leave
            : Stance.Even;
        Turn(o, stance);
        var focus = Focus(etas.Count > 0 ? etas.Select(x => x.Unit).ToList() : mates, seen, before.Focus);
        var late = etas.Where(x => x.Eta > 1.2).Select(x => x.Unit).ToList();
        var rally = late.Count > 0 ? new Position2(late.Average(m => m.Position.X), late.Average(m => m.Position.Z)) : o.OwnFountain;
        foreach (var m in mates)
            if (Eta(m) <= BrawlJoin) _calls[m.Id] = new Call(stance, focus, all, contact, here.Count, foes.Count, rally);
    }

    private void Turn(Observation o, Stance stance)
    {
        if (stance == _brawl) return;
        (_brawl, _brawlSince) = (stance, o.Time);
    }

    // ---- Dying for the shop ----

    private readonly Dictionary<uint, double> _spent = new();

    /// <summary>
    /// A bot nearly dead with the gold of an item asks to go down fighting: it comes back whole and with the item, where standing behind the
    /// wave at a fifth of its health it neither fights nor buys. One at a time, and not while the team has the numbers to push, unless it is a
    /// turret that takes it (<paramref name="execute"/>; owner, 22 December 2026: after an ace, without giving anyone the kill).
    /// </summary>
    public bool Spend(uint hero, double now, int alive, bool execute = false)
    {
        foreach (var gone in _spent.Where(s => now > s.Value).Select(s => s.Key).ToList()) _spent.Remove(gone);
        if (_spent.ContainsKey(hero)) return true;
        if (_spent.Count > 0 || (Lead > 0 && !execute) || alive < 3) return false;
        _spent[hero] = now + 20.0;
        return true;
    }

    // ---- The lane ----

    /// <summary>
    /// The one errand of the lane: the next structure when what the enemy can bring before it falls is beaten, else the wave, together. No
    /// defender is told off to a turret: the team's stance brings all of them back to it.
    /// </summary>
    private void ReadAbyss(Observation o, List<UnitView> ours, List<LaneNow> lanes)
    {
        Laning = false;
        var orders = new Dictionary<uint, Orders>();
        var alive = ours.Where(u => !u.Dead).ToList();
        var bots = alive.Where(u => !u.Player).ToList();
        var free = new HashSet<uint>(bots.Select(b => b.Id));
        var lane = lanes[0];
        var foes = Math.Max(0, o.EnemyChampions.Count - o.EnemiesDead);
        // Those who come back one by one wait for each other under their next turret: walked up alone, each met five.
        var post = lane.Own is { } own ? Along(lane.Route, own.Position) : 0.05;
        var up = alive.Count(u => Along(lane.Route, u.Position) >= post - 0.08);
        if (foes <= 1 || up >= foes || (Together ? up >= foes - 1 : up >= alive.Count && up >= foes - 1)) Together = true;
        else if (foes >= 2) Together = false;
        if (Together)
        {
            // Nobody left to defend it, the hurt go too: the turret's shots at them cost nothing.
            Press(o, alive.Where(u => u.HealthFraction >= 0.3 || foes == 0).ToList(), lanes, orders, free, out var apply);
            apply?.Invoke();
        }
        foreach (var b in bots.Where(b => free.Contains(b.Id)))
            orders[b.Id] = new Orders(Errand.Lane, lane.Id, 0, lane.Meeting, Together ? 1.0 : post - 0.005, Together ? "group" : "regroup");
        _orders.Clear();
        foreach (var (id, order) in orders) _orders[id] = order;
    }
}
