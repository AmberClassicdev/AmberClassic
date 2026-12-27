using Amberline.Core;
using static Amberline.Simulation.Bots.Brains.MinimalBrain;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT RETAIL (owner, 23 December 2026: the bots' rework). What makes a bot one player among others (<see cref="BotStyle"/>) and holds it to a
/// person's attention: the far side of the map is known from glances at the minimap, a new call from the team is taken up after a moment, and what the
/// match has shown of an opponent changes how he is judged. All of it only with <see cref="BotTuning.Rework"/>.
/// </summary>
public sealed partial class UtilityBrain
{
    /// <summary>The player it is this match; null without the rework.</summary>
    public BotStyle? Style { get; }

    /// <summary>The draw its style came from: its team's leanings come from the first one's (<see cref="TeamMind"/>).</summary>
    public uint StyleSeed { get; }

    // ---- Glances at the map ----

    /// <summary>What a player's screen shows around his champion (the camera of 2012 shows some 1500 to 2000 a side).</summary>
    private const double Screen = 1800.0;
    private readonly Dictionary<uint, UnitView> _glimpsed = new();
    private double _nextGlance = -100.0;

    /// <summary>
    /// The enemies on its screen as its reaction has them; the others as they stood at its last look at the minimap, about every
    /// <see cref="BotTuning.Glance"/> seconds and half as often with a fight on the screen.
    /// </summary>
    private void Glance(Observation o, List<UnitView> perceived)
    {
        var me = o.Self.Unit;
        var look = o.Time >= _nextGlance;
        if (look)
        {
            var fight = perceived.Any(e => !e.Dead && Distance(e.Position, me.Position) < 1000.0 && (e.AttackTarget == me.Id || me.AttackTarget == e.Id));
            _nextGlance = o.Time + Tuning.Glance * (fight ? 2.0 : 1.0) * (0.6 + 0.8 * Uniform());
            _glimpsed.Clear();
        }
        for (var i = perceived.Count - 1; i >= 0; i--)
        {
            var e = perceived[i];
            // Dead or alive is on the scoreboard, and a teammate's fight is heard.
            if (e.Dead || me.Dead || Distance(e.Position, me.Position) <= Screen) continue;
            if (look) _glimpsed[e.Id] = e;
            else if (_glimpsed.TryGetValue(e.Id, out var was))
            {
                was.Targetable = e.Targetable;
                perceived[i] = was;
            }
            else perceived.RemoveAt(i);
        }
    }

    // ---- What it has learned of its opponents this match ----

    private readonly Dictionary<uint, int> _killedBy = new();
    private readonly List<double> _ownDeaths = new(), _ownKills = new();
    private bool _wasDead;
    private int _killsSeen;
    private uint _lastStriker;

    /// <summary>
    /// Who killed it is read as more dangerous than his numbers say, a tenth each time up to three; its last minutes' kills and deaths make it surer of
    /// itself or less (<see cref="Nerve"/>).
    /// </summary>
    private void LearnFoes(Observation o, List<UnitView> perceived)
    {
        var me = o.Self.Unit;
        if (!me.Dead)
        {
            var striker = perceived.Where(e => !e.Dead && e.AttackTarget == me.Id).OrderBy(e => Distance(e.Position, me.Position)).FirstOrDefault()
                ?? perceived.Where(e => !e.Dead && Distance(e.Position, me.Position) < 900.0).OrderBy(e => Distance(e.Position, me.Position)).FirstOrDefault();
            if (striker is not null) _lastStriker = striker.Id;
        }
        else if (!_wasDead)
        {
            _ownDeaths.Add(o.Time);
            if (_lastStriker != 0) _killedBy[_lastStriker] = _killedBy.GetValueOrDefault(_lastStriker) + 1;
        }
        _wasDead = me.Dead;
        for (; _killsSeen < me.Kills; _killsSeen++) _ownKills.Add(o.Time);
        if (Tuning.Adapt <= 0.0) return;
        foreach (var e in perceived)
            if (_killedBy.TryGetValue(e.Id, out var times))
            {
                var more = 1.0 + 0.1 * Tuning.Adapt * Math.Min(3, times);
                // A glimpse is the same view for several decisions: it is judged once.
                if (e.Judged) continue;
                (e.Judged, e.AttackDamage, e.AbilityPower) = (true, e.AttackDamage * more, e.AbilityPower * more);
            }
    }

    /// <summary>How sure of itself it is, in the heroes' worth of a fight: up a little after its kills of the last three minutes, down after its deaths.</summary>
    private double Nerve(double now)
    {
        if (Style is null) return 0.0;
        var mood = 0.05 * _ownKills.Count(t => now - t < 180.0) - 0.08 * _ownDeaths.Count(t => now - t < 180.0);
        return Tuning.StyleStrength * 0.08 * Style.Aggression + Tuning.Adapt * Math.Clamp(mood, -0.2, 0.15);
    }

    // ---- A call taken up ----

    private TeamMind.Orders _nextErrand;
    private double _errandDue = -100.0;

    /// <summary>
    /// The team's new call is taken up after the moment a player needs to hear it and leave what he is at (<see cref="BotTuning.Hesitate"/>); what
    /// ends the game, a base that falls and a person's own request are answered at once.
    /// </summary>
    private TeamMind.Orders Heard(Observation o, TeamMind.Orders order)
    {
        if (!Tuning.Rework || Tuning.Hesitate <= 0.0 || o.Mind!.Laning || o.Self.Unit.Dead) return _nextErrand = order;
        bool Same(TeamMind.Orders a, TeamMind.Orders b) => a.Kind == b.Kind && a.Target == b.Target && a.Lane == b.Lane;
        if (Same(order, _errand) || order.Why is "end" or "asked" || order.Kind is TeamMind.Errand.Defend or TeamMind.Errand.Come) return _nextErrand = order;
        if (!Same(order, _nextErrand)) _errandDue = o.Time + Tuning.Hesitate * (0.3 + 0.7 * Uniform());
        _nextErrand = order;
        if (o.Time >= _errandDue) return order;
        // What it was at is over: nothing to finish first.
        if (_errand.Kind == TeamMind.Errand.None || (_errand.Kind == TeamMind.Errand.Press && !o.Structures.Any(s => s.Id == _errand.Target && !s.Dead))) return order;
        return _errand;
    }

    /// <summary>The team is after this boss and holds to it: nobody weighs it again on his own.</summary>
    private bool Called(int camp) => (Tuning.Rework || Tuning.Finishes) && _errand.Kind == TeamMind.Errand.Boss && _errand.Target == camp;

    /// <summary>
    /// Everyone the team sent for this boss who still can is at the pit, or all but one after a moment there (BotTuning.Finishes): it begins. The team has
    /// weighed the kill with their spells and those who may come, and calls them off when that changes; weighed again here by basic attacks alone, for
    /// three at least, they stood before it for up to a minute.
    /// </summary>
    private bool Mustered(Observation o, UnitView boss)
    {
        if (!Tuning.Finishes || !Called(_camp) || o.Mind is not { } mind || o.Lanes.Count != 3) return false;
        var (sent, there) = (0, 0);
        foreach (var u in o.Allies.Append(o.Self.Unit))
        {
            if (u.Dead || mind.OrdersOf(u.Id) is not { Kind: TeamMind.Errand.Boss } order || order.Target != _errand.Target) continue;
            sent++;
            if (Distance(u.Position, boss.Position) < 1600.0) there++;
        }
        if (there < 2) return false;
        if (there == sent) return true;
        if (_pitWait < _campSince) _pitWait = o.Time;
        return there >= sent - 1 && o.Time - _pitWait > 4.0;
    }

    /// <summary>What it likes: a farmer looks at the next minion a little longer than the others, a roamer a little less.</summary>
    private void Taste(Observation o)
    {
        if (Style is null || Minded(o) && _errand.Kind is TeamMind.Errand.Press or TeamMind.Errand.Boss or TeamMind.Errand.Defend) return;
        _scores[(int)Option.Farm] *= 1.0 + 0.08 * Tuning.StyleStrength * Style.Greed;
    }
}
