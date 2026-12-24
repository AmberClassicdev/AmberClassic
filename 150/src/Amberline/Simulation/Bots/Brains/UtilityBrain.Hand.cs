// Ported from the Sundial server (src/core/brain_human.cpp, brain_utility.cpp, brain_sr.cpp), https://git.riotzed.com/RiotZed/server-public
// Copyright (c) 2026 the Sundial authors. MIT License: see Brains/LICENSE-Sundial.txt.
using Amberline.Core;
using static Amberline.Simulation.Bots.Brains.MinimalBrain;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// Four Sundial rules not ported before (owner, 18 December 2026: "bring the 4 points"): Twisted Fate's card choice, Anivia's Flash Frost
/// detonation, the support's tether to its carry, and the human brain (the utility brain's decisions played through a person's limits).
/// </summary>
public sealed partial class UtilityBrain
{
    // --- Twisted Fate's cards (Sundial server.bot.utility.roster-hints, Use::card) ---

    /// <summary>
    /// While Pick a Card cycles, the 1.0.0.132 slot reads the card on show (GoldCardLock, BlueCardLock, RedCardLock: the PickACard
    /// buff sets the slot's spell, see BbTwistedFateChecks). It locks Gold Card in a fight, Blue Card under 40% mana, Red Card otherwise,
    /// or whichever shows two seconds after the draw, so a drawn card is never left to run out. Null: not a card lock.
    /// </summary>
    private bool? Card(Observation o, SpellView s, int slot, bool inFight, double mana, List<BrainAction> acts)
    {
        if (s.Name is not ("GoldCardLock" or "BlueCardLock" or "RedCardLock")) return null;
        var wanted = inFight ? "GoldCardLock" : mana < 0.4 ? "BlueCardLock" : "RedCardLock";
        if (!s.Ready || (s.Name != wanted && o.Time - _slotTried[slot] <= 2.0)) return false;
        var me = o.Self.Unit;
        acts.Add(BrainAction.Cast(slot, me.Position, me.Id));
        _slotTried[slot] = o.Time;
        Task = $"cast-{slot}";
        return true;
    }

    // --- Flash Frost (Sundial server.bot.utility.roster-hints, Use::detonate) ---

    private const string FlashFrost = "FlashFrost";
    private Position2 _frostFrom, _frostTo;
    private double _frostAt = -100;

    /// <summary>
    /// While the missile flies (the FlashFrost buff on Anivia, SpellToggleSlot 1), the second press detonates it once an enemy hero stands
    /// within the spell's CastRadius of where the missile has got to: the cast time, then MissileSpeed, along the line of the cast to its
    /// full range (the 1.0.0.132 missile flies to its range whatever the click: BbAniviaChecks "flight end detonates at its range").
    /// The toggled press costs nothing, so only the cooldown is asked. Null: not Flash Frost in flight.
    /// </summary>
    private bool? Detonate(Observation o, SpellView s, int slot, List<BrainAction> acts)
    {
        if (!s.Name.Equals(FlashFrost, StringComparison.OrdinalIgnoreCase) || !o.Self.Buffs.Contains(FlashFrost)) return null;
        if (s.Rank == 0 || s.Cooldown > 0.0 || o.Time - _frostAt > 10.0) return false;
        var flown = Math.Max(0.0, o.Time - _frostAt - s.CastTime) * s.MissileSpeed;
        var at = Toward(_frostFrom, _frostTo, Math.Min(flown, Distance(_frostFrom, _frostTo)));
        if (!o.Enemies.Any(e => !e.Dead && e.Targetable && e.Kind == UnitKind.Hero && Distance(e.Position, at) <= s.Radius + e.Radius))
            return false;
        var me = o.Self.Unit;
        acts.Add(BrainAction.Cast(slot, me.Position, me.Id));
        Task = $"cast-{slot}";
        return true;
    }

    /// <summary>Notes where a Flash Frost that went out flies (Sundial: detonate_from_ and detonate_to_ at the cast).</summary>
    private void Remember(Observation o, List<BrainAction> acts)
    {
        foreach (var a in acts)
        {
            if (a.Kind != BrainActionKind.Cast || a.Slot is < 0 or > 3) continue;
            var s = o.Self.Spells[a.Slot];
            RememberSphere(o, a);
            if (!s.Name.Equals(FlashFrost, StringComparison.OrdinalIgnoreCase) || o.Self.Buffs.Contains(FlashFrost)) continue;
            var me = o.Self.Unit.Position;
            _frostFrom = me;
            _frostTo = Distance(me, a.Point) > 1.0 ? Toward(me, a.Point, Math.Max(EffectiveRange(s), Distance(me, a.Point))) : a.Point;
            _frostAt = o.Time;
        }
    }

    // --- the support's tether (Sundial server.bot.utility.sr-roles, RiftPolicy::follow) ---

    /// <summary>Sundial's kSupportTether and kSupportStay.</summary>
    private const double SupportTether = 550.0, SupportStay = 450.0;
    private Position2? _tether;

    /// <summary>
    /// A support (<see cref="PlaysSupport"/>; Sundial's BotRole::support) with its marksman alive: beyond the tether it walks back to the
    /// carry's fountain side (the point returned); within it, the carry becomes its tether and its other moves stop 450 from it. Not on a
    /// camp trip, not with a person in its team (sr-coverage), and in the laning phase only with the carry close, on its lane (900) and
    /// away from its fountain (3500). The carry: the lane partner if a marksman, else the nearest allied marksman.
    /// </summary>
    private Position2? Follow(Observation o)
    {
        _tether = null;
        var me = o.Self.Unit;
        if (o.Jungler || _camp != 0 || !PlaysSupport(o) || o.Allies.Any(a => a.Player)) return null;
        var carry = LanePartner(o) is { Class: ChampionClass.Marksman, Dead: false } partner ? partner
            : o.Allies.Where(a => !a.Dead && !a.Jungler && a.Class == ChampionClass.Marksman)
                .OrderBy(a => Distance(a.Position, me.Position)).FirstOrDefault();
        if (carry is null) return null;
        // The lane phase over, the team's errand comes first: it walked home behind a recalling carry while the others were at a turret.
        if (Minded(o) && !o.Mind!.Laning && (carry.Recalling || Distance(carry.Position, o.OwnFountain) < 2500.0 ||
                o.Mind.OrdersOf(carry.Id) is var with && (with.Kind != _errand.Kind || with.Lane != _errand.Lane))) return null;
        var nearby = Distance(me.Position, carry.Position) <= SupportTether;
        if (InLaningPhase(o) &&
            (!nearby || Distance(LanePoint(o, Progress(o, carry.Position)), carry.Position) > 900.0 || Distance(carry.Position, o.OwnFountain) <= 3500.0))
            return null;
        if (nearby)
        {
            _tether = carry.Position;
            return null;
        }
        return Toward(carry.Position, o.OwnFountain, 250.0);
    }

    // --- the human brain (Sundial brain_human.cpp, server.bot.human.*) ---

    /// <summary>Sundial's tick, in which its human brain counts.</summary>
    private const double HandTick = 0.0325;

    // CLAIM(meta.replay.sr-path-figures), as Sundial: the time between a hero's consecutive new paths and stops, and the length of its
    // new walking paths, at these shares of the 16 Summoner's Rift spectator streams (4.17). The last gap is cut to 3 s.
    private static readonly double[] Share = [0.0, 0.025, 0.05, 0.1, 0.2, 0.3, 0.4, 0.5, 0.6, 0.7, 0.8, 0.9, 0.95, 0.975, 1.0];
    private static readonly double[] GapSeconds = [0.029, 0.033, 0.065, 0.097, 0.161, 0.193, 0.195, 0.227, 0.261, 0.327, 0.455, 0.713, 1.008, 1.36, 3.0];
    private static readonly double[] OrderLength = [4, 99, 143, 204, 302, 390, 480, 583, 714, 894, 1179, 1842, 3098, 5254, 17839];
    // server.bot.human.persona: one player's median gap and median path length against all players', 5th to 95th share.
    private static readonly double[] PlayerShare = [0.0, 0.05, 0.2, 0.4, 0.6, 0.8, 0.95, 1.0];
    private static readonly double[] PlayerTempo = [0.55, 0.64, 0.76, 0.88, 1.01, 1.01, 1.13, 1.3];
    private static readonly double[] PlayerReach = [0.6, 0.68, 0.83, 0.93, 1.07, 1.28, 1.46, 1.7];
    // server.bot.human.footwork: a goal that moves at most ShiftStep from the one it stands within ShiftAt of is followed ShiftPause to
    // ShiftPause + ShiftSpread seconds after the last such shift it followed.
    private const double ShiftStep = 300.0, ShiftAt = 200.0, ShiftPause = 0.4, ShiftSpread = 1.2;

    private const double StandingGap = 0.35;

    private ulong _rng;
    private bool _personaDrawn;
    private double _tempo = 1, _reach = 1, _scatter = 30, _reaction = 6 * HandTick, _commit = 9 * HandTick;
    private BrainAction? _intent, _turn;
    private double _turnSince, _nextShift, _nextClick, _nextCast, _lastClick = -100;
    private bool _clicked, _final, _direct;
    private Position2 _click;
    private readonly List<(double Time, List<UnitView> Enemies)> _history = new();
    private readonly List<BrainAction> _wanted = new();
    private readonly List<Position2> _forced = new();

    /// <summary>
    /// One decision. With <see cref="BotTuning.Human"/> off, the utility brain's acts go out as they are. On, they go through Sundial's
    /// human brain: the enemy heroes as they were a reaction time ago (5 to 8 Sundial ticks, 0.16 to 0.26 s), moves and attacks become
    /// what the hand works toward and are clicked at a player's intervals and as far ahead as a player clicks, a turn back is taken only
    /// once wanted for its commitment time (7 to 12 ticks), a small shift of the spot it stands at is followed now and then, and two keys
    /// are a gap of its hand apart. Forced steps (dodges), stops, and moves while it casts go out at once.
    /// </summary>
    public void Decide(Observation o, List<BrainAction> acts)
    {
        _forced.Clear();
        if (!Tuning.Human)
        {
            var first = acts.Count;
            Think(o, acts);
            HoldMirrorImage(o, acts, first);
            Remember(o, acts);
            return;
        }
        Persona();
        var me = o.Self.Unit;
        // Owner (18 December 2026, game 626: "Malzahar cancelled his R right after casting it; that was not supposed to happen any more"):
        // the brain sends nothing while it channels (UtilityBrain.Think), but the hand still clicked the walk it was on before the cast
        // (Casting is only the windup, the channel is not), which ended the channel. A dead bot or a channelling one (over 15% health,
        // where the brain keeps the channel) has no walk to click.
        if (me.Dead || (o.Self.Channeling && me.HealthFraction >= 0.15))
        {
            _intent = null;
            _turn = null;
            _clicked = _final = _direct = false;
        }
        _history.Add((o.Time, o.Enemies.Select(Snapshot).ToList()));
        if (_history.Count > (Tuning.Slower > 0.0 ? 12 : 8)) _history.RemoveAt(0);
        var seen = o.Enemies;
        o.Enemies = Perceived(o);
        _wanted.Clear();
        try { Think(o, _wanted); }
        finally { o.Enemies = seen; }
        HoldMirrorImage(o, _wanted, 0);
        var start = acts.Count;
        var fresh = false;
        var cast = false;
        foreach (var a in _wanted)
        {
            switch (a.Kind)
            {
                case BrainActionKind.Move or BrainActionKind.Attack:
                {
                    if (a.Kind == BrainActionKind.Move && (o.Self.Casting || _forced.Contains(a.Point)))
                    {
                        _intent = null;
                        _turn = null;
                        acts.Add(a);
                        break;
                    }
                    if (a.Kind == BrainActionKind.Move && _intent is { Kind: BrainActionKind.Move } walk)
                    {
                        var shift = Distance(walk.Point, a.Point);
                        if (shift > 1.0 && shift <= ShiftStep && Distance(me.Position, walk.Point) <= ShiftAt)
                        {
                            if (o.Time < _nextShift) break;
                            _nextShift = o.Time + ShiftPause + ShiftSpread * Uniform();
                        }
                        if (TurnsBack(me.Position, walk.Point, a.Point))
                        {
                            if (_turn is null) _turnSince = o.Time;
                            _turn = a;
                            break;
                        }
                    }
                    _turn = null;
                    Take(o, a, ref fresh);
                    break;
                }
                case BrainActionKind.Stop:
                    _turn = null;
                    _intent = null;
                    _clicked = _final = false;
                    acts.Add(a);
                    break;
                case BrainActionKind.Cast or BrainActionKind.Summoner or BrainActionKind.Use:
                    if (o.Time < _nextCast) break;
                    acts.Add(a);
                    // Amber Classic (owner, 18 December 2026, game 625: Ryze cast Recall every 4 s while walking home, 1035-1048 s, and the
                    // Crystal Scar game's Jarvan did the same): a channel (Recall, a capture) ends the walk it was on, or the hand's next
                    // click on that walk, before the channel shows as casting, broke it.
                    // Game 626: any spell cast (Malzahar's Nether Grasp, Katarina's Death Lotus, Nunu's Absolute Zero...) ends it too: the
                    // channel shows a tick after the key, and the brain asks for the walk again if it still wants it.
                    if (a.Kind is BrainActionKind.Use or BrainActionKind.Cast)
                    {
                        _intent = null;
                        _turn = null;
                    }
                    cast = true;
                    _nextCast = o.Time + Math.Clamp(Quantile(Share, GapSeconds, Uniform()), 0.13, 0.65) * _tempo;
                    break;
                default:
                    acts.Add(a);
                    break;
            }
        }
        if (_turn is BrainAction turn && o.Time - _turnSince >= _commit)
        {
            _turn = null;
            Take(o, turn, ref fresh);
        }
        // 1.0.0.150 (owner, 21 December 2026: bots stuck, junglers struggling): the walk it clicked is over and it still wants to be elsewhere:
        // the hand's idle gaps (up to 3 s) left it standing in the open between two clicks, every few hundred units of a jungle path.
        if (_intent is { Kind: BrainActionKind.Move } on && me.Path.Count == 0 && !me.Immobile && Distance(me.Position, on.Point) > 200.0)
            _nextClick = Math.Min(_nextClick, Math.Max(o.Time, _lastClick + StandingGap));
        // The hand was still on its way to an enemy that left its sight or fell: clicked now, it would strike what it cannot see, and at the very moment that
        // one came back.
        if (!Tuning.Gen1 && _intent is { Kind: BrainActionKind.Attack } gone && !Listed(o, gone.Target) &&
            !_wanted.Exists(w => w.Kind == BrainActionKind.Attack && w.Target == gone.Target))
        {
            _intent = null;
            _clicked = false;
        }
        if (cast)
            // The hand that just pressed a key does not click on the same instant (a move now would end the cast).
            _nextClick = Math.Max(_nextClick, o.Time + (2 + (int)(Next() % 3)) * HandTick);
        else if (_intent is not null && o.Time >= _nextClick && !me.Dead && !o.Self.Casting && (fresh || !o.Self.AttackWindup))
            Click(o, acts);
        Remember(o, acts.GetRange(start, acts.Count - start));
    }

    /// <summary>Its persona, drawn once from its seed: tempo and reach against the players', reaction, commitment and scatter.</summary>
    private void Persona()
    {
        if (_personaDrawn) return;
        _personaDrawn = true;
        _rng = 0x5EED0000_00000000UL ^ _seed;
        _tempo = Quantile(PlayerShare, PlayerTempo, Uniform());
        _reach = Quantile(PlayerShare, PlayerReach, Uniform());
        _reaction = (5 + (int)(Next() % 4)) * HandTick;
        _commit = (7 + (int)(Next() % 6)) * HandTick;
        _scatter = 15.0 + 30.0 * Uniform();
        if (Tuning.Rework && Tuning.Slower > 0.0) _reaction += Tuning.Slower * Uniform();
    }

    private static UnitView Snapshot(UnitView unit)
    {
        var copy = unit.Copy();
        copy.Path = new List<Position2>(unit.Path);
        return copy;
    }

    /// <summary>
    /// The enemy heroes as it saw them a reaction time ago: where they stood, how they walked and their health then. One it sees now but did
    /// not then is not noticed yet; whether it is dead, seen and targetable is today's, so that it does not cast at what the server refuses.
    /// </summary>
    private List<UnitView> Perceived(Observation o)
    {
        var old = _history[0];
        foreach (var h in _history)
            if (h.Time + _reaction <= o.Time + 1e-9) old = h;
        var perceived = new List<UnitView>(o.Enemies.Count);
        foreach (var now in o.Enemies)
        {
            var then = old.Enemies.FirstOrDefault(e => e.Id == now.Id);
            if (then is null) continue;
            var view = Snapshot(then);
            view.Dead = now.Dead;
            view.Visible = now.Visible;
            view.Targetable = now.Targetable;
            perceived.Add(view);
        }
        if (Tuning.Rework)
        {
            foreach (var view in perceived) view.SeenAt = old.Time;
            Glance(o, perceived);
            LearnFoes(o, perceived);
        }
        return perceived;
    }

    /// <summary>The utility brain's move or attack becomes what the hand works toward.</summary>
    private void Take(Observation o, BrainAction a, ref bool fresh)
    {
        var same = _intent is BrainAction was && was.Kind == a.Kind && was.Target == a.Target;
        var moved = _intent is BrainAction before ? Distance(before.Point, a.Point) : 1e9;
        if (!same || moved > 1.0) _clicked = _final = false;
        // A new thing to do does not wait out an idle hand: it is clicked within a few ticks, though no sooner after the last click than a hand can.
        if (!same || moved > 300.0)
        {
            _direct = _direct && same && moved <= 600.0;
            _nextClick = Math.Min(_nextClick, Math.Max(o.Time + (1 + (int)(Next() % 3)) * HandTick, _lastClick + 2 * HandTick));
        }
        _intent = a;
        fresh = true;
    }

    /// <summary>Going to <paramref name="next"/> from here is going back on the way to <paramref name="goal"/>: more than 120 degrees apart.</summary>
    private static bool TurnsBack(Position2 here, Position2 goal, Position2 next)
    {
        double ax = goal.X - here.X, az = goal.Z - here.Z, bx = next.X - here.X, bz = next.Z - here.Z;
        double na = Math.Sqrt(ax * ax + az * az), nb = Math.Sqrt(bx * bx + bz * bz);
        return na > 150.0 && nb > 150.0 && ax * bx + az * bz < -0.5 * na * nb;
    }

    private static bool Listed(Observation o, uint id) =>
        o.Enemies.Exists(u => u.Id == id) || o.Minions.Exists(u => u.Id == id) || o.Monsters.Exists(u => u.Id == id) || o.Structures.Exists(u => u.Id == id);

    /// <summary>One click toward what it wants: after a gap of its hand, as far ahead as a player clicks.</summary>
    private void Click(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        var want = _intent!.Value;
        _nextClick = o.Time + Math.Max(HandTick, Quantile(Share, GapSeconds, Uniform()) * _tempo);
        if (want.Kind == BrainActionKind.Attack)
        {
            // On its target it leaves the mouse alone; walking up to it, it clicks the target again now and then.
            if (_clicked && (me.AttackTarget == want.Target || Uniform() >= 0.35)) return;
            acts.Add(want);
            _clicked = true;
            _lastClick = o.Time;
            return;
        }
        var away = Distance(me.Position, want.Point);
        if (_clicked && !_final && !_direct)
        {
            // A click short of the goal lies on the straight line to it, which terrain may block: when the path the click got ends elsewhere
            // or winds, it clicks the goal itself from then on and lets the server path.
            var lost = me.Path.Count == 0 ? Distance(me.Position, _click) > 120.0 : Distance(me.Path[^1], _click) > 150.0;
            if (!lost && me.Path.Count > 2)
            {
                var walk = 0.0;
                for (var i = 1; i < me.Path.Count; i++) walk += Distance(me.Path[i - 1], me.Path[i]);
                lost = walk > 1.4 * Distance(me.Path[0], me.Path[^1]) + 50.0;
            }
            _direct = lost;
        }
        if (_clicked && away < 60.0)
        {
            _direct = false;
            return;
        }
        if (_clicked && _final && me.Path.Count != 0 && Uniform() >= 0.3) return;
        var reach = Math.Max(80.0, Quantile(Share, OrderLength, Uniform()) * _reach);
        var point = want.Point;
        var final = true;
        if (!_direct && away > reach && away > 300.0)
        {
            var t = reach / away;
            point = new Position2(me.Position.X + (want.Point.X - me.Position.X) * t, me.Position.Z + (want.Point.Z - me.Position.Z) * t);
            final = false;
        }
        if (away > 150.0)
            point = new Position2(point.X + (2.0 * Uniform() - 1.0) * _scatter, point.Z + (2.0 * Uniform() - 1.0) * _scatter);
        acts.Add(BrainAction.Move(point));
        _click = point;
        _clicked = true;
        _final = final;
        _lastClick = o.Time;
    }

    /// <summary>The value at share <paramref name="u"/> of a table of shares and values, linear between its points.</summary>
    private static double Quantile(double[] share, double[] value, double u)
    {
        for (var i = 1; i < share.Length; i++)
            if (u <= share[i]) return value[i - 1] + (value[i] - value[i - 1]) * ((u - share[i - 1]) / (share[i] - share[i - 1]));
        return value[^1];
    }

    /// <summary>SplitMix64 (Sundial's mix): its own stream from its seed, so a seat plays the same way for the same decisions.</summary>
    private ulong Next()
    {
        _rng += 0x9E3779B97F4A7C15UL;
        var z = _rng;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    /// <summary>Uniform in [0, 1) with 24 random bits.</summary>
    private double Uniform() => (Next() >> 40) * (1.0 / (1 << 24));
}
