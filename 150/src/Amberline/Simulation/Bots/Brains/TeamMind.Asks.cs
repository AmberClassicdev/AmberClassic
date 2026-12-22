using Amberline.Core;
using static Amberline.Simulation.Bots.Brains.MinimalBrain;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT RETAIL (owner, 22 December 2026: "that the players' pings and chat commands no longer make them do nonsense"). What the people of the
/// team ask, weighed by its mind. An ask used to be an order: "push top" took all five for 45 seconds whatever was there, any ping drew the
/// two nearest, a fall back ping too. A good player looks first: who is concerned, can it be done now, is it worth it. He follows a call
/// that makes sense, says why he does not follow another, and does not run after every ping. Nobody is taken from a fight, a flight, a
/// structure about to fall or a base to hold. The errand of those who follow is replaced for as long as it stays reasonable.
/// </summary>
public sealed partial class TeamMind
{
    /// <summary>What a bot answers a person.</summary>
    public readonly record struct Answer(uint Speaker, string Key, string English, string French);

    /// <summary>An ask the team follows, by whom, and until when.</summary>
    private sealed class Followed
    {
        public required Ask Ask;
        public required Verdict Now;
        public double Since, Until, Sure, Arrived = -1.0;
        public bool Same(Ask ask) => Alike(Ask, ask);
    }

    /// <summary>How an ask was judged: who goes and with what errand, or why not.</summary>
    private sealed class Verdict(bool Yes, string Why = "", Dictionary<uint, Orders>? Crew = null, Position2 At = default, string Place = "", string PlaceFr = "", double Lasts = 45.0)
    {
        public bool Yes { get; } = Yes;
        public string Why { get; } = Why;
        public Dictionary<uint, Orders> Crew { get; } = Crew ?? new();
        public Position2 At { get; } = At;
        public string Place { get; } = Place;
        public string PlaceFr { get; } = PlaceFr;
        public double Lasts { get; } = Lasts;
    }

    /// <summary>What the mind remembers of a person's asks.</summary>
    private sealed class Asker
    {
        public readonly List<(double Time, Ask Ask)> Lately = new();
        public readonly List<(double Time, Ask Ask)> Refused = new();
        public double DeafUntil = -100.0, Changed = -100.0, Warned = -100.0, PingSaid = -100.0;
    }

    /// <summary>
    /// Pings to different places within <see cref="NoiseSeconds"/> that make noise of them all, and how long pings go unheard then; how long
    /// a refused ask is not weighed again; how long a person's ask is followed before another of theirs replaces it.
    /// </summary>
    private const int NoisePlaces = 4;
    private const double NoiseSeconds = 12.0, Deaf = 10.0, RefusedFor = 15.0, ChangeAfter = 20.0, SamePlace = 1500.0, CarefulFor = 6.0, CarefulAgain = 20.0,
        CarefulReach = 1800.0;

    private readonly List<Ask> _asked = new();
    private readonly List<Followed> _followed = new();
    private readonly Dictionary<uint, Asker> _askers = new();
    private readonly List<Answer> _answers = new();
    private (Position2 At, double Until, double Reach) _careful = (default, -100.0, 0.0);
    private (uint Id, double Until) _struckFirst = (0, -100.0);

    /// <summary>A person's ping or chat line, weighed when the mind next reads the map (within a second).</summary>
    public void Hear(Ask ask)
    {
        if (_asked.Count < 16) _asked.Add(ask);
    }

    /// <summary>The answers given since the last call.</summary>
    public List<Answer> TakeAnswers()
    {
        if (_answers.Count == 0) return [];
        var answers = _answers.ToList();
        _answers.Clear();
        return answers;
    }

    /// <summary>What the bots of the team follow now, for the trace and the tests.</summary>
    public IReadOnlyList<(AskKind Kind, int Crew)> Following => _followed.Select(f => (f.Ask.Kind, f.Now.Crew.Count)).ToList();

    /// <summary>A person has just called them back from here: a fight that is not being won is left.</summary>
    public bool Warned(Position2 at, double now) => now < _careful.Until && Distance(at, _careful.At) < _careful.Reach;

    private static bool Alike(Ask a, Ask b) => a.Kind == b.Kind && a.Lane == b.Lane && (a.Lane >= 0 || a.At == b.At || Distance(a.At, b.At) < SamePlace);

    /// <summary>After the plan of the mode is drawn: the new asks are weighed, those followed are weighed again, and their errands replace the plan's.</summary>
    private void HeedAsks(Observation o, List<UnitView> ours)
    {
        if (_asked.Count == 0 && _followed.Count == 0) return;
        var lanes = o.Map == GameMaps.CrystalScar ? [] : Lanes(o);
        foreach (var ask in _asked) Weigh(o, ours, lanes, ask);
        _asked.Clear();
        for (var i = _followed.Count - 1; i >= 0; i--)
        {
            var f = _followed[i];
            if (f.Since < o.Time)
            {
                if (o.Time >= f.Until || Done(o, ours, f)) { _followed.RemoveAt(i); continue; }
                var again = Consider(o, ours, lanes, f.Ask, f);
                if (again.Yes) (f.Now, f.Sure) = (again, o.Time);
                // A sight lost for a second or two is no reason to turn back.
                else if (o.Time - f.Sure >= 3.0 || again.Why == "done")
                {
                    if (f.Ask.Kind != AskKind.Come && again.Why == "many") Reply(o, ours, f.Ask, again, off: true);
                    _followed.RemoveAt(i);
                    continue;
                }
            }
        }
        foreach (var f in _followed)
            foreach (var (id, order) in f.Now.Crew)
                if (ours.FirstOrDefault(u => u.Id == id) is { Dead: false } u && Busy(o, u) is null or "fight") _orders[id] = order;
        // The plan's siege was drawn for all of them: one left alone at it keeps to where he may stand alone.
        foreach (var group in _orders.Where(x => x.Value is { Kind: Errand.Press or Errand.Boss, Why: not ("asked" or "end") }).GroupBy(x => x.Value.Target).ToList())
            if (_followed.Any(f => f.Now.Crew.Count >= 2) && group.Count() == 1 && ours.FirstOrDefault(u => u.Id == group.First().Key) is { } left && lanes.Count > 0)
            {
                var lane = lanes.OrderBy(l => Walk(left.Position, l.Meeting)).First();
                _orders[left.Id] = new Orders(Errand.Lane, lane.Id, 0, lane.Meeting, SafeDepth(o, lane, [left]), "wave");
            }
        if (BotTrace.On && _followed.Count > 0)
            BotTrace.Line($"{o.Time:0} {_team} asks {string.Join(" ", _followed.Select(f => $"{f.Ask.Kind}{f.Ask.Lane}@{f.Now.At.X:0},{f.Now.At.Z:0}x{f.Now.Crew.Count}"))}");
    }

    private bool Done(Observation o, List<UnitView> ours, Followed f)
    {
        if (f.Ask.Kind != AskKind.Come || f.Now.Crew.Values.Any(order => order.Kind != Errand.Come)) return false;
        // Come and look: there, and nothing to do there.
        var there = ours.Any(u => f.Now.Crew.ContainsKey(u.Id) && Distance(u.Position, f.Now.At) < 700.0);
        if (!there || o.Enemies.Any(e => !e.Dead && Distance(e.Position, f.Now.At) < 1400.0)) { f.Arrived = -1.0; return false; }
        if (f.Arrived < 0.0) f.Arrived = o.Time;
        return o.Time - f.Arrived >= 3.0;
    }

    private void Weigh(Observation o, List<UnitView> ours, List<LaneNow> lanes, Ask ask)
    {
        if (!_askers.TryGetValue(ask.From, out var asker)) _askers[ask.From] = asker = new Asker();
        if (ask.Kind == AskKind.Stop)
        {
            var off = _followed.RemoveAll(f => ask.Lane < 0 || f.Ask.Lane == ask.Lane || f.Now.Crew.Values.Any(order => order.Lane == ask.Lane));
            if (off > 0) Reply(o, ours, ask, new Verdict(true));
            return;
        }
        if (ask.Kind == AskKind.Focus)
        {
            // Those who fight near him strike him first; alone or far, nobody runs at him.
            _struckFirst = (ask.Target, o.Time + 5.0);
            if (ours.Any(u => !u.Player && _calls.TryGetValue(u.Id, out var call) && call.Stance != Stance.None && Distance(u.Position, ask.At) < 1300.0)) return;
            ask = ask with { Kind = AskKind.Come };
        }
        if (ask.Kind == AskKind.Careful)
        {
            // Called back again and again, they would never play: once in a while from each person.
            if (o.Time - asker.Warned < CarefulAgain) return;
            asker.Warned = o.Time;
            var at = ask.Lane >= 0 && lanes.FirstOrDefault(l => l.Id == ask.Lane) is { } named ? named.Meeting : ask.At;
            _careful = (at, o.Time + CarefulFor, ask.Ping ? CarefulReach : 2.0 * CarefulReach);
            _followed.RemoveAll(f => Distance(f.Now.At, at) < 2500.0 && !Winning(f));
            return;
        }
        if (ask.Ping)
        {
            // Pings all over the map ask for nothing.
            asker.Lately.RemoveAll(x => o.Time - x.Time > NoiseSeconds);
            if (!asker.Lately.Any(x => Alike(x.Ask, ask))) asker.Lately.Add((o.Time, ask));
            if (asker.Lately.Count >= NoisePlaces) asker.DeafUntil = o.Time + Deaf;
            if (o.Time < asker.DeafUntil) return;
        }
        if (_followed.Any(f => f.Same(ask))) return;
        asker.Refused.RemoveAll(x => o.Time - x.Time > RefusedFor);
        if (asker.Refused.Any(x => Alike(x.Ask, ask))) return;

        var verdict = Consider(o, ours, lanes, ask, null);
        // The same place by another name (a ping on the turret of the lane they push).
        if (verdict.Yes && _followed.Any(f => f.Now.Crew.Values.Any(a => verdict.Crew.Values.Any(b => a.Kind == b.Kind && a.Target == b.Target && Distance(a.At, b.At) < SamePlace)))) return;
        // Two asks at odds: the one begun stands while it is good, unless the base is at stake; and a person who changes their mind every few
        // seconds is followed once.
        if (verdict.Yes)
        {
            var mine = _followed.FirstOrDefault(f => f.Ask.From == ask.From);
            var odds = _followed.FirstOrDefault(f => f.Now.Crew.Keys.Any(verdict.Crew.ContainsKey) || Big(f.Ask.Kind) && Big(ask.Kind));
            if (odds is not null && verdict.Why != "base")
            {
                if (odds == mine && o.Time - asker.Changed >= ChangeAfter) _followed.Remove(mine);
                else verdict = new Verdict(false, "begun", Place: odds.Now.Place, PlaceFr: odds.Now.PlaceFr);
            }
            else if (odds is not null) _followed.Remove(odds);
            if (mine is not null && mine != odds && verdict.Yes && ask.Kind == AskKind.Come && mine.Ask.Kind == AskKind.Come) _followed.Remove(mine);
        }
        if (verdict.Yes)
        {
            asker.Changed = o.Time;
            _followed.Add(new Followed { Ask = ask, Now = verdict, Since = o.Time, Sure = o.Time, Until = o.Time + verdict.Lasts });
        }
        else asker.Refused.Add((o.Time, ask));
        if (ask.Ping && !verdict.Yes)
        {
            // A ping is refused in words now and then, not each time.
            if (verdict.Why is "nobody" or "empty" || o.Time - asker.PingSaid < 40.0) return;
            asker.PingSaid = o.Time;
        }
        Reply(o, ours, ask, verdict);
    }

    private static bool Big(AskKind kind) => kind is AskKind.Push or AskKind.Dragon or AskKind.Baron;

    private bool Winning(Followed f) => f.Now.Crew.Keys.Any(id => _calls.TryGetValue(id, out var call) && call.Stance == Stance.Engage && call.Edge > 0.3);

    /// <summary>What keeps a bot from answering now, or null: a fight, a flight, a structure or a boss nearly down, a base or a point to hold.</summary>
    private string? Busy(Observation o, UnitView u)
    {
        if (_calls.TryGetValue(u.Id, out var call) && call.Stance is Stance.Engage or Stance.Gather or Stance.Leave) return "fight";
        if (u.Capturing != 0) return "point";
        var order = OrdersOf(u.Id);
        var away = Distance(u.Position, order.At);
        if (order.Why == "asked") return null;
        switch (order.Kind)
        {
            case Errand.Press:
                if (order.Why == "end") return "end";
                var s = o.Structures.FirstOrDefault(x => x.Id == order.Target);
                return s is not null && away < 1800.0 && s.Health < 0.5 * s.MaxHealth ? "structure" : null;
            case Errand.Defend:
                return o.Structures.FirstOrDefault(x => x.Id == order.Target) is not { } own ? null
                    : own.RoleLane < 0 || own.Kind != UnitKind.Turret ? "base" : away < 2500.0 ? "defend" : null;
            // The one sent back for a wave inside the base (Sweep).
            case Errand.Lane when order.Why == "side" && Distance(order.At, o.OwnFountain) < 4500.0: return "base";
            case Errand.Boss:
                return away < 1500.0 && o.Monsters.Any(m => m.Lane == (int)order.Target && !m.Dead && m.Health < 0.9 * m.MaxHealth) ? "boss" : null;
            case Errand.Keep:
                return away < 1500.0 && o.Enemies.Any(e => !e.Dead && Distance(e.Position, order.At) < 1300.0) ? "point" : null;
            default: return null;
        }
    }

    /// <summary>The bots who could answer, the soonest there first; each with the seconds it takes.</summary>
    private List<(UnitView Unit, double Eta)> Free(Observation o, List<UnitView> ours, Position2 at, double within, Followed? kept, double health = 0.4) =>
        ours.Where(u => !u.Dead && !u.Player && !u.Recalling && u.HealthFraction >= (kept?.Now.Crew.ContainsKey(u.Id) == true ? 0.3 : health) &&
                Busy(o, u) is var busy && (busy is null || busy == "fight" && kept?.Now.Crew.ContainsKey(u.Id) == true) &&
                !_followed.Any(f => f != kept && f.Now.Crew.ContainsKey(u.Id) && !Big(f.Ask.Kind)))
            .Select(u => (Unit: u, Eta: Eta(u, at, 600.0))).Where(x => x.Eta <= within * (kept is null ? 1.0 : 1.5))
            .OrderBy(x => x.Eta - (kept?.Now.Crew.ContainsKey(x.Unit.Id) == true ? 5.0 : 0.0) + (Laning && kept is null && !Jungles(o, x.Unit) ? 3.0 : 0.0)).ToList();

    private static bool Jungles(Observation o, UnitView u) => u.Id == o.Self.Unit.Id ? o.Jungler : u.Jungler;

    private double Eta(UnitView u, Position2 at, double less) => Math.Max(0.0, Walk(u.Position, at) - less) / Math.Max(250.0, u.MoveSpeed);

    /// <summary>
    /// What these heroes, with the people already there, can expect of a fight at a place against everyone who could be there while they are:
    /// those in sight for sure, those out of sight the less the longer ago they were seen, and the likelier the nearer their base.
    /// </summary>
    private double Odds(Observation o, List<UnitView> ours, IReadOnlyCollection<UnitView> crew, Position2 at, double stay, bool turret, out int seen)
    {
        var arrive = crew.Count == 0 ? 0.0 : crew.Average(u => Eta(u, at, 600.0));
        var us = crew.Select(u => Strength(u, Math.Clamp(Eta(u, at, 600.0) - arrive, 0.0, 5.0))).ToList();
        us.AddRange(ours.Where(u => !u.Dead && !crew.Contains(u) && u.HealthFraction > 0.35 && Distance(u.Position, at) < 1500.0).Select(u => Strength(u)));
        var theirs = Distance(at, o.EnemyFountain) < Distance(at, o.OwnFountain);
        var (them, maybe) = (new List<Fighter>(), new List<Fighter>());
        foreach (var (foe, eta, hidden) in Answers(o, at))
        {
            if (eta > arrive + stay) continue;
            var late = Math.Clamp(eta - arrive, 0.0, 6.0);
            if (!hidden) { them.Add(Strength(foe, late)); continue; }
            var since = _foes.TryGetValue(foe.Id, out var track) ? o.Time - track.Seen : 60.0;
            maybe.Add(Strength(foe, late, Math.Max(theirs ? 0.25 : 0.08, (theirs ? 0.6 : 0.4) * Math.Exp(-Math.Max(0.0, since - 4.0) / 12.0))));
        }
        seen = them.Count;
        if (us.Count == 0) return -9.0;
        if (them.Count + maybe.Count == 0) return 9.0;
        if (turret && o.Structures.FirstOrDefault(s => s.Team != _team && !s.Dead && s.Kind == UnitKind.Turret && Distance(s.Position, at) < s.AttackRange + 300.0) is { } t)
            them.Add(Turret(t));
        foreach (var t2 in o.Structures.Where(s => s.Team == _team && !s.Dead && s.Kind == UnitKind.Turret && Distance(s.Position, at) < s.AttackRange + 200.0)) us.Add(Turret(t2));
        return Expect(us, them, maybe);
    }

    /// <summary>What the jungler, with those already in the lane, can expect of the gank a person asks for.</summary>
    public double GankOdds(Observation o, Position2 at)
    {
        var ours = o.Allies.Append(o.Self.Unit).ToList();
        return Odds(o, ours, [o.Self.Unit], at, 5.0, turret: false, out _);
    }

    /// <summary>
    /// Whether an ask can be done now, by whom and how. One already followed (<paramref name="kept"/>) is held to less, so that it is not taken
    /// up and dropped in turns.
    /// </summary>
    private Verdict Consider(Observation o, List<UnitView> ours, List<LaneNow> lanes, Ask ask, Followed? kept)
    {
        if (ours.All(u => u.Dead || u.Player)) return new Verdict(false, "nobody");
        if (o.Map == GameMaps.CrystalScar && ask.Kind is AskKind.Push or AskKind.Defend) return PointAsked(o, ours, ask, kept);
        switch (ask.Kind)
        {
            case AskKind.Push:
                if (lanes.Count == 0) return new Verdict(false, "nobody");
                if (lanes.Count == 1) return Siege(o, ours, lanes, lanes[0], kept);
                if (ask.Lane >= 0) return lanes.FirstOrDefault(l => l.Id == ask.Lane) is { } lane ? Siege(o, ours, lanes, lane, kept) : new Verdict(false, "nobody");
                // No lane named: the one the team is at, else the one most of them are nearest to.
                var on = kept is not null ? kept.Now.Crew.Values.First().Lane : _press != 0 ? _pressLane : _groupLane;
                return Siege(o, ours, lanes, lanes.FirstOrDefault(l => l.Id == on) ??
                    lanes.OrderBy(l => ours.Where(u => !u.Dead).Sum(u => Walk(u.Position, l.Meeting))).First(), kept);
            case AskKind.Defend:
                var held = ask.Lane >= 0 && lanes.Count > 1 ? lanes.FirstOrDefault(l => l.Id == ask.Lane)?.Own
                    : Raided(o).Select(x => x.Structure).FirstOrDefault() ?? lanes.Select(l => l.Own).Where(s => s is not null).OrderBy(s => Distance(s!.Position, ask.At)).FirstOrDefault();
                held ??= o.Structures.FirstOrDefault(s => s.Team == _team && !s.Dead && s.Kind == UnitKind.Nexus);
                return held is null ? new Verdict(false, "nobody") : HoldAsked(o, ours, lanes, held, kept);
            case AskKind.Dragon: return Hunt(o, ours, o.DragonCamp, kept);
            case AskKind.Baron: return Hunt(o, ours, o.BaronCamp, kept);
            default: return Come(o, ours, lanes, ask, kept);
        }
    }

    private List<(UnitView Structure, int Raiders)> Raided(Observation o) =>
        o.Structures.Where(s => s.Team == _team && !s.Dead && !s.Guardian && !s.Shrine)
            .Select(s => (Structure: s, Raiders: o.Enemies.Count(e => !e.Dead && Distance(e.Position, s.Position) < 1700.0))).Where(x => x.Raiders > 0)
            .OrderByDescending(x => x.Raiders).ToList();

    /// <summary>A ping on the map means what is there: a boss, a structure of theirs or ours, a capture point, a fight, or only a place to look at.</summary>
    private Verdict Come(Observation o, List<UnitView> ours, List<LaneNow> lanes, Ask ask, Followed? kept)
    {
        var at = ask.At;
        if (ask.Lane >= 0 && lanes.FirstOrDefault(l => l.Id == ask.Lane) is { } named) at = named.Meeting;
        if (o.Map == GameMaps.CrystalScar && o.Points.Any(p => Distance(p.Position, at) < 1100.0)) return PointAsked(o, ours, ask with { At = at }, kept);
        if (kept is null || kept.Now.Crew.Values.Any(order => order.Kind == Errand.Boss))
            foreach (var camp in o.Camps)
                if ((camp.Index == o.DragonCamp || camp.Index == o.BaronCamp) && Distance(camp.Position, at) < 1200.0 && (kept is not null || Up(o, camp))) return Hunt(o, ours, camp.Index, kept);
        var foes = o.Enemies.Where(e => !e.Dead && Distance(e.Position, at) < 1400.0).ToList();
        if (o.Structures.Where(s => !s.Dead && !s.Guardian && !s.Shrine && (s.Id == ask.Target || Distance(s.Position, at) < 700.0)).OrderBy(s => Distance(s.Position, at)).FirstOrDefault() is { } struck)
        {
            if (struck.Team == _team) { if (foes.Count > 0 || o.Minions.Count(m => m.Team != _team && !m.Dead && Distance(m.Position, struck.Position) < 1200.0) >= 4) return HoldAsked(o, ours, lanes, struck, kept); }
            // Only the next structure of its lane can be struck.
            else return lanes.FirstOrDefault(l => l.Next?.Id == struck.Id) is { } lane ? Siege(o, ours, lanes, lane, kept) : new Verdict(false, "danger");
        }
        if (Distance(at, o.EnemyFountain) < 3500.0) return new Verdict(false, "danger");
        // A person alone against somebody, or the place they stand at.
        var asker = ours.FirstOrDefault(u => u.Id == ask.From);
        var people = ours.Any(u => u.Player && !u.Dead && Distance(u.Position, at) < 1500.0);
        var enemySide = Distance(at, o.EnemyFountain) < 0.9 * Distance(at, o.OwnFountain);
        if (foes.Count == 0 && enemySide && !people) return new Verdict(false, "empty");
        if (foes.Count == 0 && ours.Any(u => !u.Dead && !u.Player && Distance(u.Position, at) < 900.0) && kept is null) return new Verdict(false, "empty");
        var free = Free(o, ours, at, (Laning ? 9.0 : 14.0) + (foes.Count > 0 ? 2.0 : 0.0), kept);
        if (free.Count == 0) return new Verdict(false, WhyNot(o, ours));
        // One goes to look; to a fight, as many as win it, and no more than one over their number.
        var most = foes.Count == 0 ? (Laning || !people ? 1 : 2) : Math.Min(4, foes.Count + 1);
        var stay = foes.Count > 0 ? 5.0 : 3.0;
        var needed = kept is not null ? -0.5 : foes.Count > 0 ? 0.0 : -0.25;
        for (var n = 1; n <= Math.Min(most, free.Count); n++)
        {
            var crew = free.Take(n).Select(x => x.Unit).ToList();
            if (Odds(o, ours, crew, at, stay, turret: true, out _) < needed) continue;
            // With nobody to fight, one more comes along only if a person is there.
            if (foes.Count == 0 && n < most && free.Count > n && free[n].Eta < 6.0) continue;
            var order = new Orders(Errand.Come, -1, 0, at, 1.0, "asked");
            return new Verdict(true, Crew: crew.ToDictionary(u => u.Id, _ => order), At: at, Lasts: free[n - 1].Eta + (foes.Count > 0 ? 12.0 : 6.0));
        }
        return new Verdict(false, foes.Count > 1 ? "many" : "danger", Place: "there", PlaceFr: "la-bas");
    }

    private static readonly string[] LaneNames = ["top", "mid", "bot"];
    private static string LaneName(int lane, bool only) => only || lane is < 0 or > 2 ? "" : LaneNames[lane];

    /// <summary>Why nobody comes: most of them fight, hold or finish something, or they are too far.</summary>
    private string WhyNot(Observation o, List<UnitView> ours)
    {
        var bots = ours.Where(u => !u.Dead && !u.Player).ToList();
        if (bots.Count == 0) return "nobody";
        var why = bots.Select(u => Busy(o, u)).Where(w => w is not null).GroupBy(w => w!).OrderByDescending(g => g.Count()).FirstOrDefault();
        return why is not null && why.Count() * 2 >= bots.Count ? why.Key : "far";
    }

    /// <summary>
    /// "Push top": the structure at the end of the lane, if those who can be there win or avoid the fight for it. With no wave of ours there yet
    /// they take the lane together first, as deep as it is safe for them.
    /// </summary>
    private Verdict Siege(Observation o, List<UnitView> ours, List<LaneNow> lanes, LaneNow lane, Followed? kept)
    {
        var name = LaneName(lane.Id, lanes.Count == 1);
        Verdict No(string why) => new(false, why, Place: name, PlaceFr: name);
        if (lane.Next is not { } s) return No("nobody");
        // The structure asked for is down: the ask is done, and the team's plan goes on from there.
        if (kept is not null && kept.Now.Crew.Values.Any(order => order.Kind == Errand.Press && order.Target != s.Id)) return No("done");
        var mates = Laning ? 1 : Math.Min(2, ours.Count(u => !u.Dead));
        var free = Free(o, ours, lane.Meeting, Laning ? 8.0 : 30.0, kept);
        if (Laning) free = free.Where(x => Jungles(o, x.Unit) || (x.Unit.Id == o.Self.Unit.Id ? o.LaneId : x.Unit.RoleLane) == lane.Id || x.Eta < 3.0).ToList();
        if (free.Count + ours.Count(u => u.Player && !u.Dead && Distance(u.Position, lane.Meeting) < 3000.0) < mates || free.Count == 0) return No(Laning ? "early" : WhyNot(o, ours));
        var crew = free.Select(x => x.Unit).ToList();
        // One stays with the waves when another lane of ours is pushed in.
        if (crew.Count >= 4 && lanes.Any(l => l.Id != lane.Id && l.TheirMinions >= 4 && l.Theirs < 0.35)) crew.RemoveAt(crew.Count - 1);
        var wave = Wave(o, lane, s);
        var arrive = crew.Average(u => Eta(u, s.Position, 900.0));
        var ready = Math.Max(arrive, wave.Eta);
        var done = Math.Min(ready + WaveSeconds(s, crew, wave.Count, wave.Dps), arrive + BareSeconds(s, crew));
        var covered = wave.Count >= 3 && wave.Eta <= arrive + 10.0;
        // Those who could come while they strike; behind its wave the team sees them come and walks off.
        var edge = Odds(o, ours, crew, s.Position, Math.Min(12.0, done - arrive), turret: !covered, out var seen);
        var strike = done < 1e5 && ready - arrive < 15.0 && edge >= (covered ? -0.35 : 0.0) - (kept is null ? 0.0 : 0.35);
        if (!strike)
        {
            // Not the turret yet: is the lane itself theirs to walk?
            var meet = Odds(o, ours, crew, lane.Meeting, 6.0, turret: false, out seen);
            if (meet < (kept is null ? -0.2 : -0.6)) return No(seen >= crew.Count ? "many" : "danger");
        }
        var orders = new Dictionary<uint, Orders>();
        foreach (var u in crew)
        {
            var with = crew.Where(m => Gap(m, u) < 1800.0).ToList();
            var together = with.Count * 2 >= crew.Count;
            orders[u.Id] = strike ? new Orders(Errand.Press, lane.Id, s.Id, s.Position, together ? 1.0 : SafeDepth(o, lane, with), "asked")
                : new Orders(Errand.Lane, lane.Id, 0, lane.Meeting, SafeDepth(o, lane, with), "asked");
        }
        return new Verdict(true, Crew: orders, At: strike ? s.Position : lane.Meeting, Place: name, PlaceFr: name, Lasts: Laning ? 25.0 : 60.0);
    }

    /// <summary>"Def mid": as many as hold it, the nearest first; nobody runs to a turret nobody is at, nor dies for an outer one already lost.</summary>
    private Verdict HoldAsked(Observation o, List<UnitView> ours, List<LaneNow> lanes, UnitView s, Followed? kept)
    {
        var basic = s.RoleLane < 0 || s.Kind != UnitKind.Turret;
        var name = basic ? "base" : LaneName(s.RoleLane, lanes.Count == 1);
        var nameFr = basic ? "la base" : name;
        Verdict No(string why) => new(false, why, Place: name, PlaceFr: nameFr);
        var raiders = o.Enemies.Where(e => !e.Dead && Distance(e.Position, s.Position) < 2500.0)
            .Concat(Unseen(o).Where(t => t.Since < 6.0 && Distance(t.Foe.Position, s.Position) < 2500.0).Select(t => t.Foe)).ToList();
        var minions = o.Minions.Count(m => m.Team != _team && !m.Dead && Distance(m.Position, s.Position) < 1800.0);
        if (raiders.Count == 0 && minions < 3) return No(kept is null ? "empty" : "done");
        var held = new List<Fighter>();
        if (s.Kind == UnitKind.Turret) held.Add(Turret(s));
        var here = ours.Where(u => !u.Dead && Distance(u.Position, s.Position) < 1500.0 && (u.Player || Busy(o, u) is not null)).ToList();
        held.AddRange(here.Select(u => Strength(u)));
        var them = raiders.Select(e => Strength(e)).ToList();
        var lane = s.RoleLane >= 0 ? s.RoleLane : lanes.Count == 0 ? 1 : lanes.OrderBy(l => Distance(PointAt(l.Route, Along(l.Route, s.Position)), raiders.Count > 0 ? raiders[0].Position : s.Position)).First().Id;
        var crew = new Dictionary<uint, Orders>();
        var free = Free(o, ours, s.Position, basic ? 30.0 : Laning ? 9.0 : 18.0, kept, basic ? 0.3 : 0.4);
        if (free.Count == 0) return No(here.Any(u => !u.Player) ? "done" : WhyNot(o, ours));
        var won = raiders.Count > 0 && here.Count > 0 && Judge(held, them) >= 0.3;
        foreach (var (u, eta) in free)
        {
            if (won) break;
            held.Add(Strength(u, Math.Min(10.0, eta)));
            crew[u.Id] = new Orders(Errand.Defend, lane, s.Id, s.Position, 1.0, "asked");
            won = raiders.Count == 0 || Judge(held, them) >= (kept is null ? 0.1 : -0.2);
        }
        if (crew.Count == 0) return No("done");
        return won || basic ? new Verdict(true, basic ? "base" : "", crew, s.Position, name, nameFr, 30.0) : No("many");
    }

    private bool Up(Observation o, CampView camp) => camp.Monsters.Count > 0 && camp.DownUntil <= o.Time + 5.0 && (camp.DownUntil > 0.0 || o.Time > 160.0) &&
        (camp.Index != o.BaronCamp || GameMaps.IsTreeline(o.Map) || o.Time >= 900.0 || o.Monsters.Any(m => m.Lane == camp.Index && !m.Dead));

    /// <summary>"Dragon", "baron": when it is up, those who can be there kill it in time and in health, and those who may come are not too many for them.</summary>
    private Verdict Hunt(Observation o, List<UnitView> ours, int index, Followed? kept)
    {
        var baron = index == o.BaronCamp;
        var name = !baron ? "Dragon" : GameMaps.IsTreeline(o.Map) ? "Vilemaw" : "Baron";
        Verdict No(string why) => new(false, why, Place: name, PlaceFr: name);
        if (index < 0 || o.Camps.FirstOrDefault(c => c.Index == index) is not { } camp) return No("nobody");
        if (!Up(o, camp)) return No(kept is null ? "down" : "done");
        var free = Free(o, ours, camp.Position, Laning ? 14.0 : 25.0, kept, 0.5);
        if (free.Count == 0) return No(WhyNot(o, ours));
        var crew = free.Select(x => x.Unit).ToList();
        var people = ours.Where(u => u.Player && !u.Dead && u.HealthFraction >= 0.4 && Eta(u, camp.Position, 600.0) < 15.0).ToList();
        var all = crew.Concat(people).ToList();
        var boss = camp.Monsters.OrderByDescending(m => m.Hp).First();
        var seen = o.Monsters.Where(m => m.Lane == index && !m.Dead).OrderByDescending(m => m.MaxHealth).FirstOrDefault();
        var health = seen is { Health: > 0.0 } ? seen.Health : boss.Hp;
        var dps = all.Sum(u => Strength(u) is var f ? f.Physical + 0.35 * (f.BurstPhysical + f.BurstMagic) / 3.0 : 0.0) * 100.0 / (100.0 + Math.Max(0.0, boss.Armor));
        var kill = health / Math.Max(1.0, dps);
        var taken = camp.Monsters.Sum(m => m.Ad * m.Hits) * kill * 0.7 / Math.Max(1.0, all.Sum(u => u.Health));
        if (kill > (kept is null ? 50.0 : 70.0) || taken > (kept is null ? 0.65 : 0.85)) return No("few");
        var worn = 1.0 - Math.Min(0.8, taken);
        var odds = Odds(o, ours, all.Select(u => { var tired = u.Copy(); tired.Health *= worn; return tired; }).ToList(), camp.Position, Math.Min(kill, 20.0), turret: false, out var foes);
        if (odds < (kept is null ? baron ? 0.0 : -0.25 : -0.6)) return No(foes >= all.Count ? "many" : "danger");
        var order = new Orders(Errand.Boss, -1, (uint)index, camp.Position, 1.0, "asked");
        return new Verdict(true, Crew: crew.ToDictionary(u => u.Id, _ => order), At: camp.Position, Place: name, PlaceFr: name, Lasts: 75.0);
    }

    /// <summary>On the Crystal Scar: the point pinged, or the one a lane word names (bot: the lowest ones, top: the highest).</summary>
    private Verdict PointAsked(Observation o, List<UnitView> ours, Ask ask, Followed? kept)
    {
        if (o.Points.Count == 0) return new Verdict(false, "nobody");
        UnitView? point;
        if (kept is not null) point = o.Points.FirstOrDefault(p => kept.Now.Crew.Values.Any(order => order.Target == p.Id));
        else if (ask.Kind == AskKind.Come) point = o.Points.OrderBy(p => Distance(p.Position, ask.At)).First();
        else
        {
            var wanted = o.Points.Where(p => p.Team == _team == (ask.Kind == AskKind.Defend));
            point = (ask.Lane switch { 0 => wanted.OrderByDescending(p => p.Position.Z), 2 => wanted.OrderBy(p => p.Position.Z), _ => wanted.OrderBy(p => Distance(p.Position, ask.At)) }).FirstOrDefault();
        }
        if (point is null) return new Verdict(false, kept is null ? "empty" : "done");
        var ourOwn = point.Team == _team;
        if (kept is not null && kept.Now.Crew.Values.First().Kind == Errand.Take == ourOwn) return new Verdict(false, "done");
        var foes = o.Enemies.Count(e => !e.Dead && Distance(e.Position, point.Position) < 1400.0);
        if (ourOwn && foes == 0) return new Verdict(false, kept is null ? "empty" : "done");
        // Somebody is on it already.
        var on = _orders.Count(x => x.Value.Target == point.Id && x.Value.Why != "asked" && ours.Any(u => u.Id == x.Key && !u.Dead && Eta(u, point.Position, 600.0) < 6.0));
        if (kept is null && on > foes) return new Verdict(false, "empty");
        var free = Free(o, ours, point.Position, 14.0, kept);
        if (free.Count == 0) return new Verdict(false, WhyNot(o, ours));
        for (var n = 1; n <= Math.Min(3, free.Count); n++)
        {
            var crew = free.Take(n).Select(x => x.Unit).ToList();
            var odds = Odds(o, ours, crew, point.Position, 6.0, turret: false, out _);
            if (odds < (kept is null ? 0.0 : -0.4)) continue;
            var order = new Orders(ourOwn ? Errand.Keep : Errand.Take, -1, point.Id, point.Position, 1.0, "asked");
            return new Verdict(true, Crew: crew.ToDictionary(u => u.Id, _ => order), At: point.Position, Lasts: ourOwn ? 20.0 : 35.0);
        }
        return new Verdict(false, foes > 1 ? "many" : "danger", Place: "there", PlaceFr: "la-bas");
    }

    /// <summary>One of them answers: who goes, else the nearest to the person who does not fight.</summary>
    private void Reply(Observation o, List<UnitView> ours, Ask ask, Verdict verdict, bool off = false)
    {
        var from = ours.FirstOrDefault(u => u.Id == ask.From)?.Position ?? ask.At;
        var speaker = ours.Where(u => !u.Player && (verdict.Crew.Count > 0 ? verdict.Crew.ContainsKey(u.Id) : !u.Dead))
            .OrderBy(u => Busy(o, u) == "fight" ? 1 : 0).ThenBy(u => Distance(u.Position, verdict.Crew.Count > 0 ? verdict.At : from)).FirstOrDefault();
        if (speaker is null) return;
        var (at, atFr) = (verdict.Place, verdict.PlaceFr);
        var (english, french) = off ? ($"Too many of them {at}, backing off", $"Trop nombreux {atFr}, on recule")
            : verdict.Yes ? ask.Kind switch
            {
                AskKind.Stop => ("ok", "ok"),
                _ when verdict.Crew.Values.All(order => order.Kind is Errand.Come or Errand.Take or Errand.Keep) => ("omw", "J'arrive"),
                _ => verdict.Crew.Values.First().Kind switch
                {
                    Errand.Boss => ($"ok, {at}", $"ok, {atFr}"),
                    Errand.Defend => ($"ok, defending {at}".TrimEnd(), $"ok, on defend {atFr}".TrimEnd()),
                    _ => ($"ok, going {at}".TrimEnd(), $"ok, on va {atFr}".TrimEnd()),
                },
            }
            : verdict.Why switch
            {
                "fight" => ("Can't, we're in a fight", "Pas maintenant, on se bat"),
                "structure" => ("Finishing this first", "On finit ca d'abord"),
                "end" => ("No, we end it now", "Non, on finit la partie"),
                "base" => ("Can't, holding the base", "Pas maintenant, on tient la base"),
                "defend" => ("Defending first", "On defend d'abord"),
                "boss" => ("Finishing the boss first", "On finit le monstre d'abord"),
                "point" => ("Can't leave this point", "Je ne peux pas laisser ce point"),
                "begun" => ($"One thing at a time, {(at.Length > 0 ? at : "that")} first", $"Une chose a la fois, {(atFr.Length > 0 ? atFr : "ca")} d'abord"),
                "down" => ($"{at} isn't up", $"{atFr} n'est pas la"),
                "few" => ($"Not enough of us for {at}", $"Pas assez pour {atFr}"),
                "many" => ($"Too many of them {at}".TrimEnd(), $"Ils sont trop {atFr}".TrimEnd()),
                "early" => ("Too early, lanes first", "Trop tot, les voies d'abord"),
                "danger" => ("Too risky now", "Trop risque maintenant"),
                "empty" => ($"Nobody there", "Il n'y a personne"),
                "far" => ("Too far", "Trop loin"),
                _ => ("", ""),
            };
        if (english.Length > 0) _answers.Add(new Answer(speaker.Id, verdict.Yes && ask.Ping ? "ping" : "order-" + ask.Kind, english, french));
    }

    /// <summary>The hero a person pinged is struck first by those who fight near him.</summary>
    private void StrikeFirst(Observation o)
    {
        if (o.Time >= _struckFirst.Until || o.Enemies.FirstOrDefault(e => e.Id == _struckFirst.Id) is not { Dead: false, Targetable: true } foe) return;
        foreach (var (id, call) in _calls.ToList())
            if (call.Stance is Stance.Engage or Stance.Even && (id == o.Self.Unit.Id ? o.Self.Unit : o.Allies.FirstOrDefault(a => a.Id == id)) is { } u && Gap(u, foe) < 1100.0)
                _calls[id] = call with { Focus = foe.Id };
    }

    // ---- What the team says of its own plan ----

    private (string Key, string English, string French, uint Speaker, double Since) _plan = ("", "", "", 0, -100.0);

    /// <summary>
    /// The team's plan in one line, once two or more of them have kept to it for three seconds: what they do, not what one of them thinks of doing. Empty: nothing
    /// to tell.
    /// </summary>
    public (string Key, string English, string French, uint Speaker)? Plan(double now) =>
        _plan.Key.Length > 0 && now - _plan.Since >= 3.0 ? (_plan.Key, _plan.English, _plan.French, _plan.Speaker) : null;

    private void TellPlan(Observation o, List<UnitView> ours)
    {
        var bots = ours.Where(u => !u.Dead && !u.Player).ToList();
        var group = Laning && o.Map != GameMaps.CrystalScar || bots.Count == 0 ? null : bots.Select(u => (Unit: u, Order: OrdersOf(u.Id)))
            .Where(x => x.Order.Kind is Errand.Press or Errand.Defend or Errand.Boss && x.Order.Why != "asked")
            .GroupBy(x => (x.Order.Kind, x.Order.Target)).OrderByDescending(g => g.Count()).FirstOrDefault(g => g.Count() >= 2);
        if (group is null) { _plan = ("", "", "", 0, o.Time); return; }
        var order = group.First().Order;
        var lane = o.Lanes.Count == 3 || o.SideLanes.Count > 0 ? LaneName(order.Lane, false) : "";
        var s = o.Structures.FirstOrDefault(x => x.Id == order.Target);
        var basic = s is not null && s.RoleLane < 0;
        var (key, english, french) = order.Kind switch
        {
            Errand.Boss when (int)order.Target == o.BaronCamp => GameMaps.IsTreeline(o.Map) ? ("boss", "Vilemaw now, come", "Vilemaw maintenant, venez") : ("boss", "Baron now, come", "Baron maintenant, venez"),
            Errand.Boss => ("dragon", "Dragon now, come", "Dragon maintenant, venez"),
            Errand.Defend when basic => ("hold-base", "Defend the base", "On defend la base"),
            Errand.Defend => ("hold" + lane, $"Defending {lane}".TrimEnd(), $"On defend {lane}".TrimEnd()),
            _ when order.Why == "end" || s?.Kind == UnitKind.Nexus => ("end", "We can end, hit the nexus", "On peut finir, le nexus"),
            _ when lane.Length == 0 => ("", "", ""),
            _ when Lead >= 2 => ("push" + lane, $"{o.EnemiesDead} dead, push {lane}", $"{o.EnemiesDead} morts, on pousse {lane}"),
            _ => ("push" + lane, $"Push {lane} together", $"On pousse {lane} ensemble"),
        };
        var speaker = group.OrderBy(x => Distance(x.Unit.Position, order.At)).First().Unit.Id;
        _plan = (key, english, french, speaker, key == _plan.Key ? _plan.Since : o.Time);
    }
}
