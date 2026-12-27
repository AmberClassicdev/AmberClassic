using Amberline.Core;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT RETAIL (owner, 22 December 2026: "able to play together, to coordinate, better wave management, better handling of situations").
/// One mind for the bots of a team: before it, each bot drew the team's plan on its own, so five bots could hold five opinions, enter a
/// fight one by one or leave a siege in the middle. It knows only what its team sees (the observations its bots are given), what a player
/// reads off the scoreboard, and what it remembers of where the enemies were last seen. It decides the fights (<c>TeamMind.Fight.cs</c>)
/// and hands each bot its errand on the map (<c>TeamMind.Map.cs</c>, by game mode); each bot's own brain keeps the hands: last hits, spells,
/// dodges, camps.
/// </summary>
public sealed partial class TeamMind(Team team, WalkGrid? walk, BotTuning? tuning = null)
{
    private readonly Team _team = team;
    private readonly BotTuning _tuning = tuning ?? BotTuning.Normal;

    /// <summary>An enemy hero as last seen.</summary>
    private sealed class Track
    {
        public required UnitView Last;
        public double Seen;
        public bool Dead;
        /// <summary>When it comes back, as the scoreboard's timer shows.</summary>
        public double Back;
    }

    private readonly Dictionary<uint, Track> _foes = new();
    private double _fightsAt = -100.0, _mapAt = -100.0;

    /// <summary>The walk between two points over the map's grid.</summary>
    public double Walk(Position2 from, Position2 to) => walk?.Walk(from, to) ?? MinimalBrain.Distance(from, to);

    private readonly Dictionary<uint, (double Draw, double Until, double Asked)> _heeded = new();

    /// <summary>
    /// Whether players of this skill take up the team's call for a structure or a boss: one draw for all of them. A call let pass is drawn
    /// again after 40 s; one taken up is seen through for as long as the team makes it.
    /// </summary>
    public bool Heeds(uint target, double chance, double now)
    {
        if (chance >= 1.0) return true;
        if (!_heeded.TryGetValue(target, out var was) || now - was.Asked > 10.0 || now >= was.Until && was.Draw >= chance)
        {
            var h = unchecked((target ^ (uint)_team * 0x9E3779B9u) * 2654435761u + (uint)Math.Max(0.0, now) * 2246822519u);
            h ^= h >> 15;
            h = unchecked(h * 2654435761u);
            h ^= h >> 13;
            was = ((h & 0xFFFF) / 65536.0, now + 40.0, now);
        }
        _heeded[target] = was with { Asked = now };
        return was.Draw < chance;
    }

    /// <summary>Takes in what one of the team's bots sees; the fights are read again every 0.2 s and the map every second.</summary>
    public void See(Observation o)
    {
        RecallStructures(o);
        if (o.Time < _fightsAt) return;
        _fightsAt = o.Time + 0.2;
        foreach (var e in o.Enemies)
        {
            if (e.Kind != UnitKind.Hero || e.Dead) continue;
            if (!_foes.TryGetValue(e.Id, out var track)) _foes[e.Id] = track = new Track { Last = e };
            // One bot's glance at the map does not undo what another has before its eyes.
            if (track.Dead || e.SeenAt >= track.Last.SeenAt) track.Last = e;
            track.Seen = o.Time;
            track.Dead = false;
        }
        foreach (var (id, track) in _foes)
        {
            if (o.DeadEnemies.Contains(id))
            {
                track.Dead = true;
                track.Back = o.Time + (o.EnemyRespawns.TryGetValue(id, out var left) ? left : 10.0);
                track.Last.Health = track.Last.MaxHealth;
                track.Last.Mana = track.Last.MaxMana;
                track.Last.Position = o.EnemyFountain;
                track.Seen = track.Back;
            }
            else if (track.Dead && o.Time >= track.Back - 0.5) track.Dead = false;
        }
        var ours = new List<UnitView>(o.Allies.Count + 1) { o.Self.Unit };
        ours.AddRange(o.Allies);
        ours.Sort((a, b) => a.Id.CompareTo(b.Id));
        var own = o.Enemies;
        if (_tuning.Rework) o.Enemies = own.Select(e => e.Dead || !_foes.TryGetValue(e.Id, out var track) ? e : track.Last).ToList();
        try { Read(o, ours); }
        finally { o.Enemies = own; }
    }

    private void Read(Observation o, List<UnitView> ours)
    {
        if (o.Map == GameMaps.Tutorial) ReadBrawl(o, ours);
        else ReadFights(o, ours);
        StrikeFirst(o);
        if (o.Time < _mapAt) return;
        _mapAt = o.Time + 1.0;
        ReadMap(o, ours);
        HeedAsks(o, ours);
        RecordPlan(o, ours);
        TellPlan(o, ours);
        if (BotTrace.On && (int)o.Time % 2 == 0) Trace(o, ours);
    }

    /// <summary>The health of their structures as last seen, as the client's own bars keep it: out of sight they read as whole (BrainSeats.View).</summary>
    private readonly Dictionary<uint, double> _struck = new();

    private void RecallStructures(Observation o)
    {
        foreach (var s in o.Structures)
        {
            if (s.Team == _team || s.Guardian) continue;
            if (s.Dead) _struck.Remove(s.Id);
            else if (s.Visible) _struck[s.Id] = s.Health;
            else if (_struck.TryGetValue(s.Id, out var health)) s.Health = s.HealthAtAttack = health;
        }
    }

    private void Trace(Observation o, List<UnitView> ours)
    {
        var bots = ours.Select(u =>
        {
            var (order, fight) = (OrdersOf(u.Id), FightOf(u.Id));
            var where = u.Dead ? "dead" : $"{u.HealthFraction * 100:0}% {u.Position.X:0},{u.Position.Z:0}";
            return $"{u.Champion}[{where} {order.Kind}{order.Lane}:{order.Why} {fight.Stance}{fight.Edge:0.0} t={u.Task}]";
        });
        var down = o.Structures.Where(s => s.Dead).Select(s => $"{s.Team}{s.Kind}{s.RoleLane}");
        BotTrace.Line($"{o.Time:0} {_team} lead {Lead} window {Window:0} laning {Laning} hidden {Unseen(o).Count()} | {string.Join(" ", bots)} | down {string.Join(",", down)}");
    }

    /// <summary>The living enemies out of sight, and for how long.</summary>
    private IEnumerable<(UnitView Foe, double Since)> Unseen(Observation o)
    {
        foreach (var track in _foes.Values)
            if (!track.Dead && track.Seen < o.Time - 0.25)
            {
                // Out of sight it heals: a tenth of its health every ten seconds, all of it after a trip home.
                var since = o.Time - track.Seen;
                var healed = track.Last.Copy();
                healed.Health = Math.Min(healed.MaxHealth, healed.Health + healed.MaxHealth * since * 0.01);
                yield return (healed, since);
            }
    }

    /// <summary>The living enemies, and the soonest each could stand at a point (seconds); hidden: out of sight, so it may be anywhere near or far.</summary>
    private List<(UnitView Foe, double Eta, bool Hidden)> Answers(Observation o, Position2 at)
    {
        var list = new List<(UnitView, double, bool)>();
        foreach (var e in o.Enemies)
            if (!e.Dead && e.Kind == UnitKind.Hero) list.Add((e, Math.Max(0.0, Walk(e.Position, at) - 700.0) / Math.Max(300.0, e.MoveSpeed), false));
        foreach (var (foe, since) in Unseen(o))
            list.Add((foe, Math.Max(0.0, (Walk(foe.Position, at) - 700.0) / Math.Max(300.0, foe.MoveSpeed) - since), true));
        foreach (var track in _foes.Values)
            if (track.Dead) list.Add((track.Last, track.Back - o.Time + Math.Max(0.0, Walk(o.EnemyFountain, at) - 700.0) / Math.Max(300.0, track.Last.MoveSpeed), false));
        return list;
    }
}
