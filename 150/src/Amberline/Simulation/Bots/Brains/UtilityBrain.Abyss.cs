using Amberline.Core;
using static Amberline.Simulation.Bots.Brains.MinimalBrain;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT RETAIL (owner, 22 December 2026: the bots' overhaul). How a bot plays ARAM's one lane under its team's stance
/// (<c>TeamMind.Abyss.cs</c>): where it stands in the line, when it strikes, whom it runs at, the health relics, and a death worth the shop.
/// </summary>
public sealed partial class UtilityBrain
{
    /// <summary>ARAM with the team's mind.</summary>
    private bool Brawls(Observation o) => o.Map == Aram && Minded(o);

    /// <summary>Its stance as it reads it: right or wrong by its difficulty (<see cref="BotTuning.FightRead"/>).</summary>
    private TeamMind.Stance AbyssStance(Observation o)
    {
        var stance = _call.Stance;
        if (stance is TeamMind.Stance.None or TeamMind.Stance.Gather) return stance;
        var off = ReadEdge(o) - _call.Edge;
        if (stance == TeamMind.Stance.Engage && _call.Edge + off < Tuning.AbyssKeep) return TeamMind.Stance.Even;
        if (stance == TeamMind.Stance.Leave && _call.Edge + off > Tuning.AbyssLeave + 0.4) return TeamMind.Stance.Even;
        return stance;
    }

    /// <summary>Front line: it can take the first blows. A melee mage or marksman (Akali, Katarina) waits behind for its moment.</summary>
    private static bool Bulky(Observation o) => o.Self.Class == ChampionClass.Tank || o.Self.Unit.Melee && o.Self.Class is not (ChampionClass.Mage or ChampionClass.Marksman);

    /// <summary>
    /// The gold it holds buys it something worth a death: <see cref="BotTuning.AbyssSpend"/> or more of its build, in one item or in several of
    /// its parts (1700 gold short of a 3000 item still buys two of them).
    /// </summary>
    private bool Buys(Observation o)
    {
        if (Tuning.AbyssSpend <= 0.0 || o.Self.Gold < Tuning.AbyssSpend || o.Shop is not { } shop) return false;
        var build = BuildNow(o, shop);
        var owned = o.Self.Items.ToList();
        var left = o.Self.Gold;
        for (var i = 0; i < 4 && o.Self.Gold - left < Tuning.AbyssSpend; i++)
        {
            var item = BrainBuilds.Next(build, owned, left, shop, makingRoom: true);
            if (item == 0 || shop.Cost(item) is not double cost || cost <= 0.0 || cost > left) return false;
            left -= cost;
            owned.Add(item);
        }
        return o.Self.Gold - left >= Tuning.AbyssSpend;
    }

    private bool _spending;

    /// <summary>
    /// Nearly dead with the gold of an item, and its team lets it: it fights to the end (<see cref="TeamMind.Spend"/>). Only for something: a
    /// spell ready to throw or a hero as hurt as itself, and not alone at a team it falls back from.
    /// </summary>
    private bool Spending(Observation o, TeamMind.Stance stance)
    {
        var me = o.Self.Unit;
        if (me.Dead || stance is TeamMind.Stance.Leave or TeamMind.Stance.Gather || me.HealthFraction > (_spending ? 0.45 : 0.25)) return _spending = false;
        if (!_spending && !o.Self.Spells.Any(s => s.Ready && s.Rank > 0 && (s.Flags & AffectEnemies) != 0 && me.Mana >= s.ManaCost) &&
            !o.Enemies.Any(e => !e.Dead && e.Health <= me.Health && Distance(e.Position, me.Position) < 900.0)) return false;
        if (!Buys(o)) return _spending = false;
        return _spending = o.Mind!.Spend(me.Id, o.Time, 1 + o.Allies.Count(a => !a.Dead));
    }

    /// <summary>
    /// Out of the fight alive: what those on it deal while it walks out of their reach leaves it some health. Otherwise its last blows are
    /// worth more than its back, there being no going home here.
    /// </summary>
    private static bool GetsAway(Observation o)
    {
        var me = o.Self.Unit;
        var taken = 0.0;
        foreach (var e in o.Enemies)
        {
            if (e.Dead || e.Immobile) continue;
            var reach = Math.Max(e.AttackRange, 400.0) + e.Radius + me.Radius;
            var gap = Distance(e.Position, me.Position);
            if (gap > reach + 100.0) continue;
            var lead = Math.Max(20.0, me.MoveSpeed - (e.AttackTarget == me.Id ? 0.7 * e.MoveSpeed : 0.0));
            var seconds = Math.Clamp((reach + 100.0 - gap) / lead, 0.3, 4.0);
            taken += seconds * e.AttackDamage / Math.Max(0.4, e.AttackPeriod) * 100.0 / (100.0 + Math.Max(0.0, me.Armor)) * (e.AttackTarget == me.Id ? 1.2 : 0.5);
        }
        return taken < me.Health;
    }

    private double _heroHit = -100.0, _hitHealth;

    /// <summary>
    /// Owner, 22 December 2026: after an ace, hurt and rich, it dies to a turret, which pays nobody and opens the shop. What it takes:
    /// <list type="bullet">
    /// <item>the turret shoots it: it keeps its first target while that one lives, so none of its team, minions first, may be in its reach
    /// before the end (owner: "it has to go under the turret without minions");</item>
    /// <item>no enemy hero's damage in the 15 s before the last shot (CombatService.AssistCreditSeconds), or that hero has the kill: it leaves
    /// early and waits outside the reach for those seconds to pass;</item>
    /// <item>dead before any enemy, unseen or back from death, can be there (<see cref="TeamMind.Alone"/>);</item>
    /// <item>a purchase worth it, and nothing better to do: with the wave at a turret, or no turret left before the nexus, it helps its team.</item>
    /// </list>
    /// </summary>
    private bool Executing(Observation o)
    {
        var me = o.Self.Unit;
        if (me.Health < _hitHealth - 1.0 && !TurretTargetsMe(o) && o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 1500.0)) _heroHit = o.Time;
        // The ticks of what a hero left on it count as that hero's, whoever is near.
        if (me.Health < _hitHealth - 1.0 && o.Time - _heroHit < 5.0 && !TurretTargetsMe(o)) _heroHit = o.Time;
        _hitHealth = me.Health;
        _executeAt = null;
        if (me.Dead || me.HealthFraction > 0.4 || o.EnemiesDead < o.EnemyChampions.Count - 1 || !Buys(o)) return false;
        if (o.Structures.Where(s => s.Team != me.Team && !s.Dead && !s.Shrine && !s.Guardian && s.Kind == UnitKind.Turret && s.AttackDamage > 0.0)
                .MinBy(s => Distance(s.Position, me.Position)) is not { } turret) return false;
        var reach = turret.AttackRange + turret.Radius + me.Radius;
        var period = Math.Max(0.4, turret.AttackPeriod);
        var shots = Math.Ceiling(me.Health * 1.1 / Math.Max(1.0, turret.AttackDamage * 100.0 / (100.0 + Math.Max(0.0, me.Armor))));
        var dying = 0.5 + shots * period;
        var speed = Math.Max(200.0, me.MoveSpeed);
        var walk = Math.Max(0.0, Distance(turret.Position, me.Position) - reach + 150.0) / speed;
        // Seconds to wait at the edge of its reach, for the last hit it took to be 15 s old at the last shot.
        var wait = Math.Max(0.0, 15.5 - (o.Time - _heroHit) - walk - (dying - period));
        var end = walk + wait + dying;
        if (dying > 10.0 || o.Mind!.Alone(o, turret.Position) < end + 2.0) return false;
        bool Shields(UnitView u) => u.Team == me.Team && !u.Dead && u.Id != me.Id && Distance(u.Position, turret.Position) - reach < 325.0 * end + 100.0 &&
            Progress(o, u.Position) < Progress(o, turret.Position) + 0.05;
        if (o.Minions.Any(Shields) || o.Allies.Any(a => !a.Dead && Distance(a.Position, turret.Position) < reach + 100.0)) return false;
        if (!o.Mind.Spend(me.Id, o.Time, 1 + o.Allies.Count(a => !a.Dead), execute: true)) return false;
        _executeAt = Toward(turret.Position, me.Position, wait > 0.3 ? reach + 150.0 : 400.0);
        return true;
    }

    private bool _executing;
    private Position2? _executeAt;

    /// <summary>The walk to the turret's edge, then into its reach.</summary>
    private bool AbyssExecute(Observation o, List<BrainAction> acts)
    {
        if (!Brawls(o) || !_executing || _executeAt is not { } at || o.Self.Casting || o.Self.Unit.Dead) return false;
        Task = "execute";
        if (Distance(o.Self.Unit.Position, at) > 60.0) Move(o, at, acts, avoidTurrets: false);
        return true;
    }

    private void AbyssFight(Observation o, ref double bestAllin, ref double bestTrade)
    {
        var me = o.Self.Unit;
        var hp = me.HealthFraction;
        var retreat = (int)Option.Retreat;
        var stance = AbyssStance(o);
        var spending = Spending(o, stance);
        // The numbers of the fight are the team's to count; the turret over its head stays its own.
        if (OwnGuess.Contains(RetreatWhy) || RetreatWhy == "low-hp") { _scores[retreat] = 0.0; RetreatWhy = ""; }
        var executing = Executing(o);
        if (executing && !_executing) _summonerNotes.Add("why execute: gold");
        _executing = executing;
        if (_executing)
        {
            _scores[retreat] = bestAllin = bestTrade = 0.0;
            RetreatWhy = "";
            return;
        }
        bestAllin = bestTrade = 0.0;
        double Strike(UnitView e) => me.AttackRange + me.Radius + e.Radius;
        double Away(UnitView e) => Math.Max(0.0, Distance(e.Position, me.Position) - Strike(e));
        bool Open(UnitView e) => !e.Dead && e.Targetable && e.Kind == UnitKind.Hero && Distance(e.Position, o.EnemyFountain) > 1500.0;
        var struck = TurretTargetsMe(o) || o.Enemies.Any(e => !e.Dead && e.AttackTarget == me.Id && Distance(e.Position, me.Position) < e.AttackRange + 250.0);

        if (stance == TeamMind.Stance.Engage || spending)
        {
            if (!spending && hp < (_call.Edge > 1.2 ? 0.12 : 0.25) && struck && !Finishing(o) && !o.Self.Buffs.Contains("UndyingRage") && GetsAway(o))
            {
                (_scores[retreat], RetreatWhy) = (0.85, "spent");
                return;
            }
            UnitView? pick = null;
            var best = double.MaxValue;
            foreach (var e in o.Enemies)
            {
                if (!Open(e)) continue;
                if (o.Mind!.Cover is { } cover && Distance(e.Position, cover.Position) > cover.AttackRange + cover.Radius && !(spending && Away(e) <= 0.0)) continue;
                var away = Away(e);
                if (away > (spending ? 1300.0 : 1000.0) || (!spending && UnderEnemyTurret(o, e.Position, 0.0) && !(_call.Edge > 0.6 && hp > 0.4) && !Dive(o, e))) continue;
                var gone = away > 150.0 && !e.Immobile && e.Path.Count > 0 && e.MoveSpeed >= me.MoveSpeed - 10.0 &&
                    Distance(e.Path[^1], me.Position) > Distance(e.Position, me.Position) + 50.0;
                if (gone && !(e.HealthFraction < 0.35 && away < 450.0) && away > 350.0) continue;
                var cost = e.Health * (1.0 + Math.Max(e.Armor, e.SpellBlock) / 100.0) * (1.0 + away / 400.0) * (e.Id == _call.Focus ? 0.55 : 1.0) *
                    (e.Class is ChampionClass.Tank ? 1.3 : 1.0) * (e.Id == _focus ? 0.85 : 1.0);
                if (cost < best) (best, pick) = (cost, e);
            }
            if (pick is not null)
            {
                bestAllin = 0.92;
                _allinTarget = pick.Id;
            }
            return;
        }
        if (stance == TeamMind.Stance.None) return;
        // A kill in hand is taken in any stance.
        if (Finishing(o) && o.Enemies.Where(e => Open(e) && Away(e) <= 200.0 && Burst(o, e) >= e.Health && !UnderEnemyTurret(o, e.Position, 0.0))
                .OrderBy(e => e.Health).FirstOrDefault() is { } dying)
        {
            bestAllin = 0.92;
            _allinTarget = dying.Id;
            return;
        }
        if (stance == TeamMind.Stance.Leave)
        {
            var close = o.Enemies.Where(e => !e.Dead).Select(e => Distance(e.Position, me.Position) - Math.Max(e.AttackRange, 450.0)).DefaultIfEmpty(9999.0).Min();
            if (close < 350.0) (_scores[retreat], RetreatWhy) = (0.88, "team-leave");
            return;
        }
        // Striking from reach: a hero already in it, or one step into it when few of them can answer.
        if (hp < 0.3 && struck) { (_scores[retreat], RetreatWhy) = (0.7, "hurt"); return; }
        var step = me.Melee ? stance == TeamMind.Stance.Even && hp > 0.5 ? 120.0 : 0.0 : hp > 0.4 ? 150.0 : 0.0;
        foreach (var e in o.Enemies.Where(e => Open(e) && Away(e) <= step && !UnderEnemyTurret(o, e.Position, 0.0)).OrderBy(e => e.Health))
        {
            var at = Away(e) > 0.0 ? Toward(e.Position, me.Position, Strike(e)) : me.Position;
            var answer = o.Enemies.Count(x => !x.Dead && Distance(x.Position, at) < x.AttackRange + x.Radius + me.Radius + 100.0);
            var with = o.Allies.Count(a => !a.Dead && Distance(a.Position, e.Position) < a.AttackRange + 250.0);
            if (answer > 1 + with) continue;
            bestTrade = 0.72;
            _tradeTarget = e.Id;
            return;
        }
    }

    /// <summary>
    /// Its place in the line between fights: the front line level with its wave, the others behind it at the reach of what they have ready
    /// (a spell first, then their attack), out of the enemies' when nothing is. Behind a losing stance, all of them at their turret.
    /// </summary>
    private Position2 AbyssStand(Observation o, double front)
    {
        var me = o.Self.Unit;
        var hp = me.HealthFraction;
        var stance = AbyssStance(o);
        double share(double units) => units / LaneLength(o);
        var turret = o.Mind!.Post;
        var line = front - share(Bulky(o) ? 60.0 : 300.0) - (hp < 0.3 && !_spending ? share(350.0) : 0.0);
        if (stance is TeamMind.Stance.Leave) line = Math.Min(line, turret + share(Bulky(o) ? 100.0 : -150.0));
        else if (stance is TeamMind.Stance.Gather) line = Math.Min(line, front - share(Bulky(o) ? 350.0 : 550.0));
        var limit = _errand.Kind is TeamMind.Errand.Lane or TeamMind.Errand.Press ? _errand.Depth : 1.0;
        line = Math.Min(line, limit);
        var stand = LanePoint(o, Math.Clamp(line, 0.03, 0.97));
        var nearest = o.Enemies.Where(e => !e.Dead).OrderBy(e => Distance(e.Position, stand)).FirstOrDefault();
        if (nearest is null || Distance(nearest.Position, stand) > 1700.0 || Bulky(o) && stance != TeamMind.Stance.Leave && Distance(nearest.Position, stand) > 500.0) return stand;
        var keep = 850.0;
        if (stance is TeamMind.Stance.Even or TeamMind.Stance.None or TeamMind.Stance.Engage && (hp >= 0.3 || _spending))
        {
            var reach = 0.0;
            foreach (var s in o.Self.Spells)
                if (s.Ready && s.Rank > 0 && s.Slot != Ultimate && (s.Flags & AffectEnemies) != 0 && s.Targeting is not (0 or SelfAoe) && !IsDash(s) && me.Mana > s.ManaCost)
                    reach = Math.Max(reach, Math.Min(EffectiveRange(s), 1050.0));
            if (reach >= 500.0) keep = reach - 40.0;
            else if (!me.Melee) keep = Math.Max(me.AttackRange + me.Radius + nearest.Radius + 40.0, nearest.AttackRange + 200.0);
        }
        else if (hp < 0.3) keep = 1100.0;
        var gap = Distance(nearest.Position, stand);
        // Too near it gives ground; with something ready to cast it steps up, never more than 250 past its wave.
        if (gap < keep || (gap > keep + 80.0 && stance != TeamMind.Stance.Gather && stance != TeamMind.Stance.Leave && hp >= 0.3))
        {
            var spot = Toward(nearest.Position, stand, keep);
            if (Progress(o, spot) <= Math.Min(limit, front + share(250.0))) stand = spot;
        }
        return stand;
    }

    /// <summary>
    /// The health relic worth its walk: nobody goes home here, and the four of them, back 40 s after each is taken, heal more than the team's
    /// own regeneration. Between fights from 85% of its health down, in one only when it is nearly out of it; a relic goes to whom it
    /// helps most among those as near, a person first.
    /// </summary>
    private UnitView? AbyssRelic(Observation o)
    {
        var me = o.Self.Unit;
        if (o.Relics.Count == 0 || me.Dead || _executing) return null;
        var fighting = _call.Stance is TeamMind.Stance.Engage;
        double Need(UnitView u, bool mana) => 1.0 - u.HealthFraction + (mana && u.MaxMana > 200.0 && u.Mana < 0.35 * u.MaxMana ? 0.25 : 0.0);
        var mine = Need(me, o.Self.UsesMana);
        if (mine < (fighting ? 0.65 : 0.15)) return null;
        UnitView? best = null;
        var reach = fighting ? 700.0 : 700.0 + 3000.0 * Math.Min(1.0, 2.0 * mine);
        foreach (var r in o.Relics)
        {
            var d = Distance(r.Position, me.Position);
            if (d >= reach || UnderEnemyTurret(o, r.Position, TurretMargin)) continue;
            // Not one past where its team stands.
            if (_errand.Depth < 1.0 && Progress(o, r.Position) > _errand.Depth + 0.03) continue;
            if (o.EnemiesDead < o.EnemyChampions.Count - 1 && !o.Allies.Append(me).Any(a => !a.Dead && (a.Id != me.Id || d < 500.0) &&
                    Distance(a.Position, o.EnemyFountain) < Distance(r.Position, o.EnemyFountain) + 200.0)) continue;
            if (o.Enemies.Any(e => !e.Dead && Distance(e.Position, r.Position) < Math.Max(e.AttackRange, 500.0) + 150.0 && Distance(e.Position, r.Position) < d + 400.0)) continue;
            if (o.Allies.Any(a => !a.Dead && Distance(a.Position, r.Position) < d + 500.0 && (a.Player ? a.HealthFraction < 0.8 : Need(a, true) > mine + 0.05 ||
                    Math.Abs(Need(a, true) - mine) <= 0.05 && Distance(a.Position, r.Position) < d))) continue;
            (reach, best) = (d, r);
        }
        return best;
    }
}
