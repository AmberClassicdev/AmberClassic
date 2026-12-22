using Amberline.Core;

namespace Amberline.Simulation.Bots.Brains;

public sealed partial class TeamMind
{
    // ---- The two Twisted Treelines (maps 4 and 10): three a side, two lanes, one jungle ----

    /// <summary>
    /// The shared lane plan (hold, press, or the epic monster when it is worth more), and what only this map has: who takes which altar, and
    /// the camps, which the jungler takes between the team's errands all game (UtilityBrain.CampOnTheWay).
    /// </summary>
    private void ReadTreeline(Observation o, List<UnitView> ours, List<LaneNow> lanes)
    {
        SiegeLane(o, lanes);
        Assign(o, ours, lanes);
        ShareAltars(o, ours);
    }

    /// <summary>The lane a team of three breaks now, -1 for none (the lane phase, another map).</summary>
    internal int SiegeLaneNow => _siege;
    private int _siege = -1;
    private double _siegeSince = -100.0, _siegeHealth;
    private uint _siegeOn;

    /// <summary>
    /// The lane a team of three breaks, kept until its structure falls or a minute brings nothing: the two lanes lie 5000 apart, and chosen
    /// again every second, the siege changed lanes while the team was still walking to the last one. The other lane keeps one bot.
    /// </summary>
    private void SiegeLane(Observation o, List<LaneNow> lanes)
    {
        if (Laning || lanes.Count != 2 || _tuning.SiegeHold <= 0.0) { _siege = -1; return; }
        var now = lanes.FirstOrDefault(l => l.Id == _siege);
        if (now?.Next is { } at && at.Id == _siegeOn)
        {
            // What it has taken off the structure keeps it there.
            if (at.Health < _siegeHealth - 0.05 * at.MaxHealth) (_siegeHealth, _siegeSince) = (at.Health, o.Time);
            if (o.Time - _siegeSince < _tuning.SiegeHold) return;
        }
        double Open(LaneNow l) => l.Next is not { } s ? -1.0
            : Along(l.Route, s.Position) + 0.6 * (1.0 - s.Health / Math.Max(1.0, s.MaxHealth)) + 0.5 * l.Ours + (s.RoleLane < 0 ? 0.5 : 0.0);
        var pick = lanes.OrderByDescending(Open).First();
        (_siege, _siegeSince, _siegeOn, _siegeHealth) = (pick.Id, o.Time, pick.Next?.Id ?? 0, pick.Next?.Health ?? 0.0);
    }

    /// <summary>
    /// How near a structure of ours an enemy counts as on it. A team of three with its base open is called back while two of them are still on
    /// their way there: from the far lane it takes half a minute, and the last turret and the nexus fell in less.
    /// </summary>
    private double RaidReach(Observation o, UnitView s, out bool all)
    {
        all = false;
        const double at = 1700.0, coming = 3500.0;
        if (_siege < 0 || (s.RoleLane >= 0 && s.Kind != UnitKind.Inhibitor)) return at;
        var open = s.Kind == UnitKind.Inhibitor
            ? !o.Structures.Any(t => t.Team == _team && !t.Dead && t.Kind == UnitKind.Turret && t.RoleLane == s.RoleLane)
            : o.Structures.Any(t => t.Team == _team && t.Dead && t.Kind == UnitKind.Inhibitor);
        all = open && o.Enemies.Count(e => !e.Dead && MinimalBrain.Distance(e.Position, s.Position) < coming) >= 2;
        return all ? coming : at;
    }

    /// <summary>
    /// The epic monster takes all three (or two, the old Dragon) off the lanes for half a minute: not a hero down, nor while a wave of theirs
    /// is at a turret of ours or on its way past the middle of our half, which would take it meanwhile.
    /// </summary>
    private bool BossTime(Observation o) => Lead >= 0 && !o.Structures.Any(s => s.Team == _team && !s.Dead && !s.Shrine &&
        o.Minions.Count(m => !m.Dead && m.Team != _team && MinimalBrain.Distance(m.Position, s.Position) < 1800.0) >= 4);

    /// <summary>
    /// Who stands in their open base and brings the nexus down before the raiders bring ours: he stays, the walk home would lose both.
    /// </summary>
    private bool Racing(Observation o, UnitView u, List<UnitView> raiders)
    {
        double Left(Team side, List<UnitView> by)
        {
            var total = 0.0;
            foreach (var s in o.Structures)
            {
                if (s.Team != side || s.Dead || s.Shrine || s.Guardian || s.RoleLane >= 0) continue;
                var waves = o.Minions.Count(m => !m.Dead && m.Team != side && MinimalBrain.Distance(m.Position, s.Position) < 1100.0) >= 2;
                total += TakeSeconds(s, by, waves);
            }
            return total;
        }
        var theirs = _team == Team.Order ? Team.Chaos : Team.Order;
        if (!o.Structures.Any(s => s.Team == theirs && s.Dead && s.Kind == UnitKind.Inhibitor)) return false;
        if (o.Structures.FirstOrDefault(s => s.Team == theirs && !s.Dead && s.Kind == UnitKind.Nexus) is not { } goal) return false;
        if (o.Structures.FirstOrDefault(s => s.Team == _team && !s.Dead && s.Kind == UnitKind.Nexus) is not { } nexus) return false;
        if (MinimalBrain.Distance(u.Position, goal.Position) > 2000.0) return false;
        var with = o.Allies.Append(o.Self.Unit).Where(a => !a.Dead && MinimalBrain.Distance(a.Position, goal.Position) < 2000.0).ToList();
        // Someone who can stop him there: no race.
        if (o.Enemies.Any(e => !e.Dead && MinimalBrain.Distance(e.Position, goal.Position) < 2500.0)) return false;
        var walk = raiders.Min(e => MinimalBrain.Distance(e.Position, nexus.Position)) / 350.0;
        return Left(theirs, with) + 4.0 < Left(_team, raiders) + walk;
    }

    /// <summary>The base stands open with two of them on it: everyone comes home, from the far side of the map by Recall.</summary>
    public bool AllHome { get; private set; }

    /// <summary>The lasting buff of the map's epic monster: Baron's, Vilemaw's (map 10), the old Dragon's (map 4).</summary>
    internal static bool Empowered(IReadOnlyCollection<string> buffs) =>
        buffs.Contains("ExaltedWithBaronNashor") || buffs.Contains("TTBossBuff") || buffs.Contains("CrestofCrushingWrath");

    private readonly uint[] _altarTakers = new uint[2];
    private readonly double[] _altarUntil = [-100.0, -100.0];

    /// <summary>The altar the team sends this hero to take, -1 for none.</summary>
    public int AltarOf(uint hero) => _altarTakers[0] == hero ? 0 : _altarTakers[1] == hero ? 1 : -1;

    /// <summary>
    /// Each altar open for a capture goes to the one bot that is soonest there and lives through it: nobody who can come during the walk and
    /// the capture beats it and the teammates around. The jungler goes before a laner, a laner of the lane phase only from nearby and off a
    /// wave that holds; a structure being taken or defended, or the epic monster, comes first. A walk begun is finished unless it turns bad.
    /// </summary>
    private void ShareAltars(Observation o, List<UnitView> ours)
    {
        bool Jungles(UnitView u) => u.Jungler || (u.Id == o.Self.Unit.Id && o.Jungler);
        foreach (var a in o.Altars)
        {
            if (a.Index is not (0 or 1)) continue;
            var had = o.Time < _altarUntil[a.Index] ? _altarTakers[a.Index] : 0;
            _altarTakers[a.Index] = 0;
            // A person on it takes it.
            if (a.Owner == _team || ours.Any(u => u.Player && !u.Dead && MinimalBrain.Distance(u.Position, a.Position) < 900.0)) continue;
            uint pick = 0;
            var best = double.MaxValue;
            foreach (var u in ours)
            {
                if (u.Dead || u.Player || u.Recalling || AltarOf(u.Id) >= 0) continue;
                var mine = had == u.Id;
                var jungler = Jungles(u);
                // Not off a camp half cleared.
                if (jungler && !mine && o.Monsters.Any(m => !m.Dead && MinimalBrain.Distance(m.Position, u.Position) < 900.0 &&
                        (m.Health < m.MaxHealth || m.AttackTarget == u.Id))) continue;
                if (u.HealthFraction < (mine ? 0.35 : 0.5)) continue;
                if (OrdersOf(u.Id) is { Kind: Errand.Press or Errand.Defend or Errand.Boss } busy &&
                    MinimalBrain.Distance(u.Position, busy.At) < MinimalBrain.Distance(u.Position, a.Position) + 3000.0) continue;
                // Not out of a fight, nor from one its team is calling it to: a teammate short costs more than the altar gives.
                if (!mine && (FightOf(u.Id).Stance != Stance.None || JoinOf(u.Id, o.Time) is not null)) continue;
                // Not while a wave of theirs is his to clear at a turret of ours.
                if (!mine && !jungler && o.Structures.Any(s => s.Team == _team && !s.Dead && s.Kind == UnitKind.Turret &&
                        MinimalBrain.Distance(s.Position, u.Position) < 2500.0 &&
                        o.Minions.Count(m => !m.Dead && m.Team != _team && MinimalBrain.Distance(m.Position, s.Position) < 1200.0) >= 3)) continue;
                var walk = Math.Max(0.0, Walk(u.Position, a.Position) - a.Radius) / Math.Max(200.0, u.MoveSpeed);
                if (walk > (mine ? 20.0 : jungler || !Laning ? _tuning.AltarWalk : 0.6 * _tuning.AltarWalk) || a.LockedUntil > o.Time + walk + (mine ? 2.0 : 0.0)) continue;
                if (!mine && Laning && !jungler)
                {
                    int Near(bool own) => o.Minions.Count(m => !m.Dead && m.Team == _team == own && MinimalBrain.Distance(m.Position, u.Position) < 1500.0);
                    if (Near(false) > Near(true)) continue;
                    // The other laner stays on its lane.
                    if (_altarTakers.Any(id => id != 0 && ours.Any(x => x.Id == id && !Jungles(x))) ||
                        !ours.Any(x => x.Id != u.Id && !Jungles(x) && !x.Dead && !x.Recalling)) continue;
                }
                var stay = walk + a.CaptureSeconds;
                var them = Answers(o, a.Position).Where(x => x.Eta < stay).Select(x => Strength(x.Foe, Math.Clamp(x.Eta - walk, 0.0, 5.0))).ToList();
                if (them.Count > 0)
                {
                    var us = ours.Where(x => !x.Dead && !x.Recalling && x.HealthFraction > 0.35)
                        .Select(x => (Unit: x, Eta: Math.Max(0.0, Walk(x.Position, a.Position) - 700.0) / Math.Max(200.0, x.MoveSpeed)))
                        .Where(x => x.Eta < stay).Select(x => Strength(x.Unit, Math.Clamp(x.Eta - walk, 0.0, 5.0))).ToList();
                    if (Judge(us, them) < (mine ? -0.2 : 0.1)) continue;
                }
                var cost = walk - (jungler ? 4.0 : 0.0) - (mine ? 5.0 : 0.0);
                if (cost < best) (best, pick) = (cost, u.Id);
            }
            if (pick == 0) continue;
            _altarTakers[a.Index] = pick;
            _altarUntil[a.Index] = o.Time + 3.0;
        }
    }
}
