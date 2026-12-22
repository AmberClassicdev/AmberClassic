// NOT SUNDIAL (Amber Classic). Habits of real players, the owner's list of 18 December 2026.
using Amberline.Core;
using static Amberline.Simulation.Bots.Brains.MinimalBrain;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// Owner, 18 December 2026 ("launch everything", "avoid blocking them; the aim is not to make the bots too fearful, nor suicidal and
/// stupid"): split push, defensive wards, bait, late peel, Flash discipline, smart reset, last-hit punish, enemy jungler reading (sightings
/// and its camps), score adaptation, giving up a lost turret, pressure after a kill, listening to people (chat and pings), recalls
/// with the wave pushed, objective trades, shove on a dead opponent, freezes, objective timing for laners, vision before an objective.
/// The bluff was taken out (owner: time lost against people; the bot cannot tell whether it is seen, and the siege lacks a player).
/// Each habit moves a weight or a goal for a short time; none forbids a won fight or forces a lost one.
/// </summary>
public sealed partial class UtilityBrain
{
    private const double SightingFade = 60.0;
    private double _lead;
    private double _wonAt = -100;
    private int _deadBefore;
    private uint _opponent;
    private double _opponentSeen = -100;
    private double _junglerTold = -100;

    /// <summary>Each decision: the enemy jungler's sightings shared and read, the score, a fight just won.</summary>
    private void Playbook(Observation o)
    {
        var me = o.Self.Unit;
        // The enemy jungler: a hero with Smite in sight, or one of their camps being cleared with none of ours near, is told to the team.
        foreach (var e in o.Enemies)
            if (!e.Dead && e.Smite && e.Visible) SeeJungler(o, e.Id, e.Position);
        foreach (var m in o.Monsters)
        {
            if (m.Dead || m.Health >= 0.95 * m.MaxHealth || m.Lane == o.DragonCamp || m.Lane == o.BaronCamp) continue;
            if (o.Camps.FirstOrDefault(c => c.Index == m.Lane) is not { Own: false }) continue;
            if (Distance(me.Position, m.Position) < 1500.0 || o.Allies.Any(a => !a.Dead && Distance(a.Position, m.Position) < 1500.0)) continue;
            SeeJungler(o, _enemyJungler, m.Position);
        }
        // Score: kills against deaths of its side, 10 apart at most counted; behind, a little more careful (up to 15%), ahead, a little bolder.
        var ours = me.Kills + o.Allies.Sum(a => a.Kills);
        var theirs = me.Deaths + o.Allies.Sum(a => a.Deaths);
        _lead = Math.Clamp((ours - theirs) / 10.0, -1.0, 1.0);
        // The habits' factors together stay within 0.8-1.3, and with the difficulty's misjudgement within 0.6-1.5: neither fearful nor
        // suicidal from several of them stacking.
        var misread = o.DangerRead;
        o.DangerRead = 1.0 - 0.15 * _lead;
        // The enemy jungler seen lately: within 3500 a little more careful, across the map (7000 and more) a little bolder; it fades in 60 s.
        var age = o.Time - _junglerSeen.Time;
        if (_enemyJungler != 0 && age < SightingFade && !o.DeadEnemies.Contains(_enemyJungler))
        {
            var weight = 1.0 - age / SightingFade;
            var gap = Distance(_junglerSeen.At, me.Position);
            if (gap < 3500.0) o.DangerRead *= 1.0 + 0.25 * weight;
            else if (gap > 7000.0) o.DangerRead *= 1.0 - 0.15 * weight;
        }
        else if (_enemyJungler != 0 && o.DeadEnemies.Contains(_enemyJungler)) o.DangerRead *= 0.9;
        // On its way to a pit it has no ward at: a little more careful there.
        if (_camp != 0 && (_camp == o.DragonCamp || _camp == o.BaronCamp)) o.DangerRead *= PitSight(o, _camp);
        // (The 8% more care on a pushed lane without its own ward was taken out: the bots ward little, so it held nearly always, owner:
        // "passive, even in hard".)
        o.DangerRead = Math.Clamp(misread * Math.Clamp(o.DangerRead, 0.8, 1.3), 0.6, 1.5);
        // A fight just won: an enemy hero died since the last decision.
        if (o.EnemiesDead > _deadBefore) _wonAt = o.Time;
        _deadBefore = o.EnemiesDead;
        // Its lane opponent: the last enemy hero without Smite seen within 1500 in the laning phase.
        if (InLaningPhase(o))
            foreach (var e in o.Enemies)
                if (!e.Dead && !e.Smite && Distance(e.Position, me.Position) < 1500.0) { _opponent = e.Id; _opponentSeen = o.Time; }
    }

    private void SeeJungler(Observation o, uint id, Position2 at)
    {
        if (id != 0) _enemyJungler = id;
        _junglerSeen = (at, o.Time);
        if (o.Time - _junglerTold < 3.0) return;
        _junglerTold = o.Time;
        _events.Add(new TeamEvent("jungler", 0, id, at));
    }

    private void HearJungler(TeamEvent e, double now)
    {
        if (e.Enemy != 0) _enemyJungler = e.Enemy;
        if (now >= _junglerSeen.Time) _junglerSeen = (e.At, now);
    }

    /// <summary>Its lane opponent died lately (seen within 60 s).</summary>
    private bool OpponentDead(Observation o) => _opponent != 0 && o.Time - _opponentSeen < 60.0 && o.DeadEnemies.Contains(_opponent);

    // --- Fights ---

    /// <summary>
    /// Late peel: an allied marksman, mage or person within 1200 struck by an enemy hero from within 500: the bots around it turn on that
    /// hero, unless their own target dies now.
    /// </summary>
    private void LatePeel(Observation o, ref double bestAllin)
    {
        var me = o.Self.Unit;
        if (me.HealthFraction < Tuning.AllinHealthFloor) return;
        if (Enemy(o, _allinTarget) is { } current && PlanOn(o, current).Kills(current, 1.0)) return;
        foreach (var a in o.Allies)
        {
            if (a.Dead || !(a.Class is ChampionClass.Marksman or ChampionClass.Mage || a.Player) || Distance(a.Position, me.Position) > 1200.0) continue;
            foreach (var e in o.Enemies)
            {
                if (e.Dead || !e.Targetable || e.AttackTarget != a.Id || Distance(e.Position, a.Position) > 500.0) continue;
                if (Distance(e.Position, me.Position) > me.AttackRange + me.Radius + e.Radius + 500.0 || UnderEnemyTurret(o, e.Position, 0.0)) continue;
                if (!Cooperates("late-peel", e.Id, o.Time)) continue;
                if (bestAllin < 0.88) { bestAllin = 0.88; _allinTarget = e.Id; }
                return;
            }
        }
    }

    /// <summary>
    /// Giving up a lost turret: at one of its own turrets with two more enemy heroes than its side within 1200, their strength over 1.3
    /// times its side's, and no teammate within 3500 on its way: it backs off instead of dying for it (a kill in reach now aside).
    /// </summary>
    private void Sacrifice(Observation o)
    {
        var me = o.Self.Unit;
        if (!o.Structures.Any(s => s.Team == me.Team && !s.Dead && !s.Guardian && s.Kind == UnitKind.Turret && Distance(s.Position, me.Position) < 1200.0)) return;
        var enemies = o.Enemies.Where(e => !e.Dead && Distance(e.Position, me.Position) < 1200.0).ToList();
        var allies = 1 + o.Allies.Count(a => !a.Dead && Distance(a.Position, me.Position) < 1200.0);
        if (enemies.Count < allies + 2) return;
        if (o.Allies.Any(a => !a.Dead && !a.Recalling && Distance(a.Position, me.Position) is >= 1200.0 and < 3500.0)) return;
        var theirPower = enemies.Sum(e => e.Health + 2.0 * e.AttackDamage);
        var ourPower = me.Health + 2.0 * me.AttackDamage + o.Allies.Where(a => !a.Dead && Distance(a.Position, me.Position) < 1200.0)
            .Sum(a => a.Health + 2.0 * a.AttackDamage);
        if (theirPower < 1.3 * ourPower) return;
        if (enemies.Any(e => Distance(e.Position, me.Position) <= me.AttackRange + me.Radius + e.Radius && PlanOn(o, e).Kills(e, 1.0))) return;
        _scores[(int)Option.Retreat] = Math.Max(_scores[(int)Option.Retreat], 0.95);
        Say(o, "give-up", "Trop nombreux, je lache la tour", "Too many, giving up the tower", 60.0);
    }

    /// <summary>Flash discipline: no Flash for a kill that is not sure (dealt under 1.2 times its health) on a hero who may still have his.</summary>
    private static bool FlashSure(Observation o, UnitView target) =>
        target.FlashDown > 0.0 || PlanOn(o, target, reached: true).Dealt >= 1.2 * target.Health;

    /// <summary>
    /// Bait: hurt and backing off from one hero alone (no other within 1500), with its jungler within 1500 standing in a brush (half health or
    /// more), it backs off toward its jungler and calls the chaser as the team's focus.
    /// </summary>
    private bool Bait(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        if (o.Jungler || me.HealthFraction > 0.6 || o.Brush.Count == 0) return false;
        var chasers = o.Enemies.Where(e => !e.Dead && Distance(e.Position, me.Position) < 1500.0).ToList();
        if (chasers.Count != 1) return false;
        var chaser = chasers[0];
        var jungler = o.Allies.FirstOrDefault(a => a.Jungler && !a.Dead && a.HealthFraction >= 0.5 && Distance(a.Position, me.Position) < 1500.0 &&
            Distance(a.Position, o.OwnFountain) < Distance(chaser.Position, o.OwnFountain) &&
            o.Brush.Any(patch => patch.Any(c => Distance(c, a.Position) < 250.0)));
        if (jungler is null || !Cooperates("bait", chaser.Id, o.Time)) return false;
        Move(o, jungler.Position, acts);
        _events.Add(new TeamEvent("focus", 0, chaser.Id, chaser.Position));
        Task = "bait";
        return true;
    }

    /// <summary>
    /// Last-hit punish: in the laning phase, the hero in reach (+100) striking a minion: a trade when it pays, it at 40% health or more,
    /// not under their turret.
    /// </summary>
    private bool PunishLastHit(Observation o, UnitView e) =>
        Laned(o) && InLaningPhase(o) && e.AttackTarget != 0 && o.Minions.Any(m => m.Id == e.AttackTarget && !m.Dead) &&
        o.Self.Unit.HealthFraction >= 0.4 && !UnderEnemyTurret(o, o.Self.Unit.Position, 0.0) &&
        Distance(e.Position, o.Self.Unit.Position) <= o.Self.Unit.AttackRange + o.Self.Unit.Radius + e.Radius + 100.0;

    // --- Lane ---

    /// <summary>
    /// A freeze: in the laning phase, its opponent in sight and it ahead of him (a level more, or he under half health while it is above
    /// 70%), the wave on its own half: no spell on the wave, so the wave stays by its turret.
    /// </summary>
    private bool Freezing(Observation o)
    {
        var me = o.Self.Unit;
        if (!Laned(o) || !InLaningPhase(o) || _crash || Enemy(o, _opponent) is not { Dead: false } foe) return false;
        var ahead = me.Level > foe.Level || (foe.HealthFraction < 0.5 && me.HealthFraction > 0.7);
        if (!ahead) return false;
        var wave = o.Minions.Where(m => !m.Dead && m.Team != me.Team && m.Lane == o.LaneId).ToList();
        if (wave.Count == 0 || wave.Average(m => Progress(o, m.Position)) >= 0.5) return false;
        // Held by last hits only, the wave stays where it is as long as theirs are a few more than ours; many more, or already at its turret,
        // it has to be thinned or the turret takes them.
        return (Tuning.LaneSight & 8) == 0 || (wave.Count - o.Minions.Count(m => !m.Dead && m.Team == me.Team && m.Lane == o.LaneId) <= 4 &&
            !o.Structures.Any(s => s.Team == me.Team && !s.Dead && s.Kind == UnitKind.Turret && wave.Any(m => Distance(m.Position, s.Position) < s.AttackRange)));
    }

    /// <summary>A laner's wave to handle before an objective trip: its lane's enemy wave within 1200 (it is pushed or taken first).</summary>
    private static bool WaveFirst(Observation o)
    {
        var me = o.Self.Unit;
        return !o.Jungler && o.Minions.Count(m => !m.Dead && m.Team != me.Team && m.Lane == o.LaneId && Distance(m.Position, me.Position) < 1200.0) >= 2;
    }

    // --- The map ---

    private uint _splitter;
    private int _splitLane;
    private double _splitUntil = -100;
    private double _splitOffUntil = -100;
    private int _swapLane = -1;
    private double _swapUntil = -100;
    private int _orderLane = -1;
    private double _orderUntil = -100;
    private string _orderKind = "";
    private Position2 _pingAt;
    private double _pingUntil = -100;

    /// <summary>Enemy heroes alive and out of sight (the enemy roster less the dead and those in sight).</summary>
    private static int Missing(Observation o) =>
        Math.Max(0, o.EnemyChampions.Count - o.DeadEnemies.Count - o.Enemies.Count(e => !e.Dead && e.Visible));

    /// <summary>
    /// The split pusher on a group plan (Summoner's Rift, 5 a side): the allied bot fighter at 70% health or more with the highest level (then
    /// the lowest id) takes the side lane where the enemy lost the most, the other side on a tie; three enemies out of sight sends it back to
    /// the group for 20 s.
    /// </summary>
    private int? SplitLane(Observation o)
    {
        var me = o.Self.Unit;
        if (o.Lanes.Count != 3 || _plan != Plan.Group || _planWhy is "defend" or "baron" or "asked" or "trade" || o.EnemyChampions.Count < 5) return null;
        if (o.Time < _splitOffUntil) return null;
        // Owner, 18 December 2026 ("Renekton calls split push top, cancels and goes mid, why?"): the pick was redone every decision and
        // needed 70% health, so the first turret shots handed the split to nobody and sent him back without a word. Now the split pusher
        // keeps it 60 s; it gives it up only dead, under 35% health or with three enemies out of sight, and says why.
        if (_splitUntil > o.Time && _splitter == me.Id)
        {
            var why = me.HealthFraction < 0.35 ? ("low", "Trop bas, je reviens", "Low, coming back")
                : Missing(o) >= 3 ? ("missing", "3 disparus, je reviens", "3 missing, coming back") : default;
            if (why != default)
            {
                _splitUntil = o.Time;
                _splitOffUntil = o.Time + 20.0;
                Say(o, "split-off", why.Item2, why.Item3, 45.0);
                return null;
            }
            return _splitLane;
        }
        var bots = o.Allies.Where(a => !a.Dead && a.Kit is not null && a.Class == ChampionClass.Fighter && a.HealthFraction >= 0.7).ToList();
        if (o.Self.Class == ChampionClass.Fighter && me.HealthFraction >= 0.7) bots.Add(me);
        var pick = bots.OrderByDescending(b => b.Level).ThenBy(b => b.Id).FirstOrDefault();
        if (_splitter != 0 && o.Allies.Any(a => a.Id == _splitter && !a.Dead)) return null;
        _splitter = pick?.Id ?? 0;
        if (pick is null || pick.Id != me.Id) return null;
        if (Missing(o) >= 3)
        {
            _splitOffUntil = o.Time + 20.0;
            return null;
        }
        var me2 = me.Team;
        double Lost(int lane) => o.Structures.Where(s => s.Team != me2 && s.Dead && s.RoleLane == lane).Sum(s => s.Kind == UnitKind.Inhibitor ? 4.0 : 1.0);
        var side = new[] { 0, 2 }.Where(l => l != _planLane).OrderByDescending(Lost).First();
        _splitLane = side;
        _splitUntil = o.Time + 60.0;
        return side;
    }

    /// <summary>A person's order in team chat: "group / push" + lane, "def" + lane, "drag", "baron".</summary>
    public void HearOrder(string kind, int lane, double now)
    {
        _orderKind = kind;
        _orderLane = lane;
        _orderUntil = now + 45.0;
        _orderSaid = false;
    }
    private bool _orderSaid;

    /// <summary>A person's map ping: the two bots of its team nearest to it (within 6000) come there for 20 s.</summary>
    public void HearPing(Position2 at, double now)
    {
        _pingAt = at;
        _pingUntil = now + 20.0;
    }

    /// <summary>Whether it answers the ping: one of the two bots of its team nearest to it, within 6000, at half health or more.</summary>
    private bool AnswersPing(Observation o)
    {
        var me = o.Self.Unit;
        if (o.Time >= _pingUntil || me.Dead || me.HealthFraction < 0.5) return false;
        var mine = Distance(me.Position, _pingAt);
        if (mine > 6000.0) return false;
        return o.Allies.Count(a => !a.Dead && a.Kit is not null && Distance(a.Position, _pingAt) < mine) < 2;
    }

    /// <summary>
    /// A person's orders and pings and the objective trade, before the lane play: a ping on Dragon or Baron joins the call; a ping elsewhere
    /// brings it there (it fights on the way as usual: only the group and farm walk changes).
    /// </summary>
    private bool Heed(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        if (o.Time < _orderUntil && _orderKind is "drag" or "baron" && !_orderSaid)
        {
            var camp = _orderKind == "drag" ? o.DragonCamp : o.BaronCamp;
            if (camp >= 0)
            {
                _joinUntil[camp] = o.Time + 40.0;
                _callHeld[camp] = o.Time + CallHold;
            }
            _orderSaid = true;
            Say(o, "order-" + _orderKind, "Ok, j'arrive", "ok, coming", 20.0);
        }
        if (!AnswersPing(o) || _option is not (Option.Group or Option.Farm)) return false;
        foreach (var site in o.Camps)
            if ((site.Index == o.DragonCamp || site.Index == o.BaronCamp) && Distance(site.Position, _pingAt) < 1500.0)
            {
                _joinUntil[site.Index] = o.Time + 40.0;
                _pingUntil = o.Time;
                return false;
            }
        if (Distance(me.Position, _pingAt) < 600.0 || o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 1000.0)) return false;
        Say(o, "ping", "J'arrive", "omw", 15.0);
        Move(o, _pingAt, acts);
        Task = "ping";
        return true;
    }

    /// <summary>
    /// The plan's lane as people and the objective trade set it: a person's "group / push" or "def" names the lane for 45 s; the enemy
    /// taking a Dragon or Baron the team cannot contest sends the team to push a turret on the other side for 30 s.
    /// </summary>
    private bool OrderedPlan(Observation o, out Plan plan, out int lane, out string why)
    {
        plan = Plan.None; lane = -1; why = "";
        if (o.Time < _orderUntil && _orderLane >= 0 && _orderKind is "group" or "def" &&
            (!Tt(o) || _orderLane != 1))
        {
            plan = _orderKind == "def" ? Plan.Defend : Plan.Group;
            lane = _orderLane;
            why = "asked";
            return true;
        }
        if (o.Time < _swapUntil && _swapLane >= 0 && Laned(o))
        {
            plan = Plan.Group;
            lane = _swapLane;
            why = "trade";
            return true;
        }
        return false;
    }

    /// <summary>Vision before an objective: on its way to Dragon or Baron with a Sight Ward, within 1200 of the pit, a ward 600 toward it
    /// (once every 170 s per pit).</summary>
    private bool WardPit(Observation o, int camp, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        if (camp != o.DragonCamp && camp != o.BaronCamp || o.Self.Casting) return false;
        if (o.Camps.FirstOrDefault(c => c.Index == camp) is not { } site || Distance(site.Position, me.Position) > 1200.0) return false;
        if (_wardedPit.TryGetValue(camp, out var at) && o.Time - at < 170.0) return false;
        // Owner (18 December 2026): no second ward where its team already has one.
        if (o.Wards.Any(w => Distance(w, site.Position) < 1200.0)) return false;
        if (o.Self.Actives.FirstOrDefault(i => i.Item == BrainSeats.SightWard) is not { } ward) return false;
        _wardedPit[camp] = o.Time;
        acts.Add(BrainAction.Cast(ward.Slot, Toward(me.Position, site.Position, Math.Min(600.0, Distance(me.Position, site.Position)))));
        Task = "ward";
        return true;
    }
    private readonly Dictionary<int, double> _wardedPit = new();

    /// <summary>Without its ward at a pit it walks to, a little more careful there (no block).</summary>
    private double PitSight(Observation o, int camp) => _wardedPit.TryGetValue(camp, out var at) && o.Time - at < 180.0 ? 1.0 : 1.1;

    /// <summary>
    /// Owner, 18 December 2026 (game 625: "Sona does not help me kill Anivia's egg"): Anivia's egg (the hero under her Rebirth buff, six
    /// seconds, healed to full, it neither moves nor strikes) is the team's target: every bot in reach (+600) at 30% health or more goes in,
    /// out of an enemy turret's cover and with no more enemy heroes by it than its side brings plus one. Its full health does not make the
    /// fight "lost".
    /// </summary>
    private void BreakEgg(Observation o, ref double bestAllin)
    {
        var me = o.Self.Unit;
        if (me.HealthFraction < 0.3) return;
        foreach (var e in o.Enemies)
        {
            if (e.Dead || !e.Targetable || !e.Buffs.Contains("Rebirth")) continue;
            if (Distance(e.Position, me.Position) > me.AttackRange + me.Radius + e.Radius + 600.0 || UnderEnemyTurret(o, e.Position, 0.0)) continue;
            var guards = o.Enemies.Count(x => !x.Dead && x.Id != e.Id && Distance(x.Position, e.Position) < 1000.0);
            var side = 1 + o.Allies.Count(a => !a.Dead && Distance(a.Position, e.Position) < 1000.0);
            if (guards > side) continue;
            if (bestAllin < 0.92) { bestAllin = 0.92; _allinTarget = e.Id; }
            Say(o, "egg", "L'oeuf d'Anivia !", "Kill the egg!", 30.0);
            return;
        }
    }
}
