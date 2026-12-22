using Amberline.Core;

namespace Amberline.Simulation.Bots.Brains;

public sealed partial class TeamMind
{
    // ---- The Crystal Scar: five points, no camps, no turret to siege ----
    //
    // The nexuses bleed by the points each side holds, so a point is worth the health it saves and costs over the next minute. Every second
    // the mind weighs every way to share its bots over the five points: for each point and each group it plays the minute ahead (who arrives
    // when, who wins there, whose the point is and when), and it takes the share whose minute ends best.

    /// <summary>The meter's pace under one champion (0.85 a tenth of a second, CapturePointMath), each one more, and the channel's wind-up.</summary>
    private const double CapturePace = 8.5, CaptureHand = 1.75, CaptureWindup = 1.5;

    /// <summary>The nexus damage of a neutralised point, a captured one and a quest.</summary>
    private const double NeutralWorth = 3.0, CaptureWorth = 2.0, QuestWorth = 20.0, LastBlow = 60.0;

    /// <summary>Under this health a bot goes home before anything else (its brain's rule), and what that takes: the recall and the fountain.</summary>
    private const double HurtBelow = 0.3, HealTrip = 13.0;

    /// <summary>When the fountains open.</summary>
    private const double ReleaseTime = 45.0;

    /// <summary>The minute ahead, in slices, and how long the fight for a point takes.</summary>
    private const double SliceSeconds = 5.0, ClashSeconds = 5.0;
    private const int Slices = 12;

    /// <summary>The cost of a walk (nexus health a second).</summary>
    private const double WalkCost = 0.08;

    /// <summary>Each share's worth as the seconds before gave it, for the same bots: one odd reading does not turn the team around.</summary>
    private double[] _shares = [];
    private int _sharers;

    /// <summary>One point's minute with one group of ours sent there.</summary>
    private sealed class Fate
    {
        public readonly double[] Ours = new double[Slices], Theirs = new double[Slices];
        public double Worth;
    }

    private readonly record struct Visitor(Fighter Fighter, double Arrives, double Chance);

    /// <summary>Nexus health a second for the points held: DominionScore.DrainAmount's table, a tick each two seconds, above 0 for us.</summary>
    private static double Drain(int ours, int theirs)
    {
        if (ours == theirs) return 0.0;
        var tick = BehaviorTrees.DominionScore.DrainAmount(Math.Max(ours, theirs), Math.Min(ours, theirs));
        return (ours > theirs ? tick : -tick) / BehaviorTrees.DominionScore.DrainIntervalSeconds;
    }

    private static double Drain(double ours, double theirs)
    {
        var a = Math.Clamp((int)ours, 0, 4);
        var b = Math.Clamp((int)theirs, 0, 4);
        var x = Math.Clamp(ours - a, 0.0, 1.0);
        var y = Math.Clamp(theirs - b, 0.0, 1.0);
        double At(int i, int j) => i + j <= 5 ? Drain(i, j) : i > j ? Drain(i, 5 - i) : j > i ? Drain(5 - j, j) : 0.0;
        return (1 - x) * (1 - y) * At(a, b) + x * (1 - y) * At(a + 1, b) + (1 - x) * y * At(a, b + 1) + x * y * At(a + 1, b + 1);
    }

    private double _ourNexus = 500.0, _theirNexus = 500.0;

    /// <summary>What a blow to a nexus is worth: nothing from a neutralised point under 100 health (its floor), the match when it is the last.</summary>
    private static double Blow(double nexus, double amount, bool floored) => floored && nexus <= 100.0 ? 0.0 : !floored && nexus <= amount ? amount + LastBlow : amount;

    private double PaceOf(int hands) => CapturePace + CaptureHand * Math.Max(0, hands - 1);

    private void ReadPoints(Observation o, List<UnitView> ours)
    {
        var points = o.Points.OrderBy(p => p.Id).ToList();
        if (points.Count == 0) { _orders.Clear(); return; }
        // The dead are back soon and the badly hurt go home first: both are counted from their fountain, in full health, once they are there.
        var ready = new List<double>(ours.Count);
        var team = new List<UnitView>(ours.Count);
        foreach (var u in ours)
        {
            var home = u.Dead || u.HealthFraction < HurtBelow && u.Capturing == 0;
            ready.Add(u.Dead ? u.BackIn : home ? HealTrip : u.Recalling ? HealTrip * 0.6 : 0.0);
            var whole = u;
            if (home || u.Recalling)
            {
                whole = u.Copy();
                whole.Position = o.OwnFountain;
                whole.Health = whole.MaxHealth;
                whole.Mana = whole.MaxMana;
            }
            team.Add(whole);
        }
        (_ourNexus, _theirNexus) = (o.OwnNexus, o.EnemyNexus);
        var visitors = points.Select(_ => new List<Visitor>()).ToList();
        ReadVisitors(o, points, visitors);
        // A person goes where they go: the point they stand by or channel counts them.
        var given = new int[points.Count];
        for (var i = 0; i < team.Count; i++)
            if (team[i].Player)
                given[Enumerable.Range(0, points.Count).OrderBy(p => points[p].Id == team[i].Capturing ? -1.0 : Walk(team[i].Position, points[p].Position)).First()] |= 1 << i;
        var arrive = new double[team.Count, points.Count];
        for (var i = 0; i < team.Count; i++)
            for (var p = 0; p < points.Count; p++)
                arrive[i, p] = Math.Max(0.0, Walk(team[i].Position, points[p].Position) - 480.0) / Math.Max(250.0, team[i].MoveSpeed) + ready[i];
        var fates = new Fate?[points.Count, 1 << team.Count];
        Fate FateOf(int p, int group) => fates[p, group] ??= Foretell(points[p], team, group, visitors[p], arrive, p);

        var who = Enumerable.Range(0, team.Count).Where(i => !team[i].Player).ToArray();
        var groups = (int[])given.Clone();
        var pick = new int[who.Length];
        var best = double.MinValue;
        var chosen = new int[who.Length];
        var sharers = who.Aggregate(17, (h, i) => h * 31 + (int)team[i].Id);
        var fresh = _sharers != sharers || _shares.Length != (int)Math.Pow(points.Count, who.Length);
        if (fresh) (_sharers, _shares) = (sharers, new double[(int)Math.Pow(points.Count, who.Length)]);
        void Share(int at, double extra, int number)
        {
            if (at == who.Length)
            {
                var total = 0.0;
                Span<double> a = stackalloc double[Slices];
                Span<double> b = stackalloc double[Slices];
                a.Clear();
                b.Clear();
                for (var p = 0; p < points.Count; p++)
                {
                    var fate = FateOf(p, groups[p]);
                    total += fate.Worth;
                    for (var k = 0; k < Slices; k++) { a[k] += fate.Ours[k]; b[k] += fate.Theirs[k]; }
                }
                for (var k = 0; k < Slices; k++) total += Drain(a[k], b[k]) * SliceSeconds;
                if (!fresh) total += (_shares[number] - total) * _tuning.PointSmooth;
                _shares[number] = total;
                total += extra;
                if (total <= best) return;
                best = total;
                pick.CopyTo(chosen, 0);
                return;
            }
            var i = who[at];
            for (var p = 0; p < points.Count; p++)
            {
                var stay = OrdersOf(team[i].Id).Target == points[p].Id ? team[i].Capturing == points[p].Id ? _tuning.PointChannel : _tuning.PointHold : 0.0;
                groups[p] |= 1 << i;
                pick[at] = p;
                Share(at + 1, extra + stay - WalkCost * arrive[i, p], number * points.Count + p);
                groups[p] &= ~(1 << i);
            }
        }
        Share(0, 0.0, 0);
        _orders.Clear();
        for (var n = 0; n < who.Length; n++)
        {
            var p = points[chosen[n]];
            var keep = p.Team == _team;
            _orders[team[who[n]].Id] = new Orders(keep ? Errand.Keep : Errand.Take, -1, p.Id, p.Position, 1.0, keep ? "keep" : "take");
        }
        if (BotTrace.On)
            BotTrace.Line($"{o.Time:0} {_team} worth {best:0.0} nexus {o.OwnNexus:0}/{o.EnemyNexus:0} | " + string.Join(" ", points.Select((p, i) =>
                $"P{i + 1}:{p.Team}{Side(p):0}{(p.Quest ? "q" : "")}({string.Join(",", visitors[i].Select(v => $"{v.Chance:0.0}@{v.Arrives:0}"))})<{string.Join(",", who.Where((_, n) => chosen[n] == i).Select(u => team[u].Champion))}>")));
    }

    /// <summary>A point's meter from our side: 100 ours, -100 theirs.</summary>
    private double Side(UnitView p) => _team == Team.Order ? p.Meter : -p.Meter;

    /// <summary>
    /// Where each enemy could be next: at the point it channels or stands by, else shared over the points it can reach soonest, the ones its
    /// team does not hold first, and the one it is walking to. An enemy out of sight has had the time since to walk.
    /// </summary>
    private void ReadVisitors(Observation o, List<UnitView> points, List<List<Visitor>> visitors)
    {
        Span<double> shares = stackalloc double[points.Count];
        Span<double> etas = stackalloc double[points.Count];
        // An enemy out of sight is not by a point of ours, nor by one of us: it would be seen.
        var watched = points.Select(p => p.Team == _team || !o.Self.Unit.Dead && MinimalBrain.Distance(o.Self.Unit.Position, p.Position) < 700.0 ||
            o.Allies.Any(a => !a.Dead && MinimalBrain.Distance(a.Position, p.Position) < 700.0)).ToArray();
        void Place(UnitView foe, Position2 from, double delay, double since, double sure, Span<double> share, Span<double> eta)
        {
            var speed = Math.Max(300.0, foe.MoveSpeed);
            var sum = 0.0;
            var at = -1;
            for (var p = 0; p < points.Count; p++)
            {
                eta[p] = Math.Max(0.0, delay + Math.Max(0.0, Walk(from, points[p].Position) - 500.0) / speed - since);
                if (since >= 1.0 && watched[p]) eta[p] = Math.Max(eta[p], 2.0);
                if (foe.Capturing == points[p].Id || (since < 1.0 && delay <= 0.0 && MinimalBrain.Distance(from, points[p].Position) < 1000.0)) at = p;
                share[p] = Math.Exp(-eta[p] / 7.0) * (points[p].Team == foe.Team ? 0.45 : 1.0);
                if (foe.Path.Count > 0 && since < 1.0 && Walk(foe.Path[^1], points[p].Position) < Walk(from, points[p].Position) - 200.0) share[p] *= 1.8;
                sum += share[p];
            }
            var strength = Strength(foe);
            for (var p = 0; p < points.Count; p++)
            {
                var chance = at >= 0 ? p == at ? 1.0 : 0.0 : sum <= 0.0 ? 0.0 : sure * share[p] / sum;
                if (foe.HealthFraction < 0.3) chance *= 0.5;
                if (chance >= 0.08) visitors[p].Add(new Visitor(strength, eta[p], chance));
            }
        }
        foreach (var e in o.Enemies)
            if (!e.Dead && e.Kind == UnitKind.Hero) Place(e, e.Position, 0.0, 0.0, 0.95, shares, etas);
        foreach (var (foe, since) in Unseen(o)) { var gone = foe; gone.Capturing = 0; gone.Path = []; Place(gone, gone.Position, 0.0, since, 0.85, shares, etas); }
        foreach (var track in _foes.Values)
            if (track.Dead) { var back = track.Last.Copy(); back.Capturing = 0; back.Path = []; Place(back, o.EnemyFountain, track.Back - o.Time, 0.0, 0.85, shares, etas); }
        // One never seen left its fountain as we left ours, and has had the time since to walk.
        for (var n = _foes.Count; n < o.EnemyChampions.Count; n++)
        {
            var stranger = o.Self.Unit.Copy();
            stranger.Team = _team == Team.Order ? Team.Chaos : Team.Order;
            stranger.Capturing = 0;
            stranger.Path = [];
            stranger.Health = stranger.MaxHealth;
            Place(stranger, o.EnemyFountain, 0.0, Math.Max(0.0, o.Time - ReleaseTime), 0.85, shares, etas);
        }
    }

    /// <summary>The minute ahead at one point with one group of ours sent there.</summary>
    private Fate Foretell(UnitView point, List<UnitView> team, int group, List<Visitor> visitors, double[,] arrive, int index)
    {
        var fate = new Fate();
        var held = Side(point);
        var owner = point.Team == _team ? 1 : point.Team == Team.Neutral ? 0 : -1;
        var hands = 0;
        var first = double.MaxValue;
        for (var i = 0; i < team.Count; i++)
            if ((group & 1 << i) != 0) { hands++; first = Math.Min(first, arrive[i, index]); }
        var empty = 1.0;
        var foe = double.MaxValue;
        var channelled = false;
        foreach (var v in visitors)
        {
            empty *= 1.0 - v.Chance;
            foe = Math.Min(foe, v.Arrives);
            channelled |= v.Chance >= 0.99;
        }
        var press = 1.0 - empty;
        var win = 0.0;
        if (hands > 0 && visitors.Count > 0)
        {
            var us = new List<Fighter>(hands + 1);
            for (var i = 0; i < team.Count; i++)
                if ((group & 1 << i) != 0) us.Add(Strength(team[i], Math.Min(11.0, arrive[i, index] - first)));
            // Those who come, come whole: when somebody does, as many as the chances make on average, the likeliest ones. Three at a third are not
            // three heroes with a third of their health.
            var party = Math.Max(1, (int)Math.Round(visitors.Sum(v => v.Chance) / press));
            var them = visitors.OrderByDescending(v => v.Chance).Take(party)
                .Select(v => v.Fighter with { Arrives = Math.Min(11.0, Math.Max(0.0, v.Arrives - first)), Weight = 1.0 }).ToList();
            if (owner > 0) us.Add(Turret(point));
            else if (owner < 0) them.Add(Turret(point) with { Weight = 0.6 });
            var edge = Judge(us, them);
            win = 1.0 / (1.0 + Math.Exp(-edge / 0.45));
            fate.Worth += press * _tuning.PointLife * Math.Clamp(edge, -hands, 3.0);
        }
        // Three minutes to weigh: nobody comes, we win the point's fight, they do.
        Play(fate, 1.0 - press, held, owner, hands, first, double.MaxValue, true, false, point.Quest);
        if (press <= 0.0) return fate;
        // An own point left alone can still be answered in time once someone is seen going there.
        var lost = hands > 0 ? 1.0 - win : channelled || owner <= 0 ? 1.0 : 0.7;
        Play(fate, press * (1.0 - lost), held, owner, hands, first, foe, true, channelled, point.Quest);
        Play(fate, press * lost, held, owner, hands, first, foe, false, channelled, point.Quest);
        return fate;
    }

    /// <summary>One way the minute goes: the meter second by second, whose the point is at each slice, and the events on its way.</summary>
    private void Play(Fate fate, double chance, double held, int owner, int hands, double first, double foe, bool win, bool channelled, bool quest)
    {
        if (chance <= 0.005) return;
        var clash = hands > 0 && foe < double.MaxValue ? Math.Max(first, foe) : double.MaxValue;
        var over = clash + ClashSeconds;
        for (var second = 0; second < Slices * (int)SliceSeconds; second++)
        {
            double t = second;
            var pace = 0.0;
            if (t >= clash && t < over) pace = 0.0;
            else if (t >= over) pace = win ? t >= over + CaptureWindup ? PaceOf(hands) : 0.0 : t >= over + CaptureWindup ? -PaceOf(1) : 0.0;
            else if (hands > 0 && t >= first + CaptureWindup) pace = PaceOf(hands);
            else if (foe < double.MaxValue && !(win && hands == 0) && t >= foe + (channelled ? 0.0 : CaptureWindup)) pace = -PaceOf(1);
            if ((pace > 0.0 && owner < 1) || (pace < 0.0 && owner > -1))
            {
                var was = held;
                held = Math.Clamp(held + pace, -100.0, 100.0);
                if (owner == -1 && was < 0.0 && held >= 0.0) { owner = 0; fate.Worth += chance * Blow(_theirNexus, NeutralWorth, true); }
                else if (owner == 1 && was > 0.0 && held <= 0.0) { owner = 0; fate.Worth -= chance * Blow(_ourNexus, NeutralWorth, true); }
                else if (owner == 0 && held >= 100.0) { owner = 1; fate.Worth += chance * Blow(_theirNexus, CaptureWorth + (quest ? QuestWorth : 0.0), false); }
                else if (owner == 0 && held <= -100.0) { owner = -1; fate.Worth -= chance * Blow(_ourNexus, CaptureWorth + (quest ? QuestWorth : 0.0), false); }
            }
            var slice = second / (int)SliceSeconds;
            if (owner == 1) fate.Ours[slice] += chance / SliceSeconds;
            else if (owner == -1) fate.Theirs[slice] += chance / SliceSeconds;
        }
    }
}
