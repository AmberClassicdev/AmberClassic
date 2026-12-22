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

    /// <summary>Front line: it can take the first blows.</summary>
    private static bool Bulky(Observation o) => o.Self.Unit.Melee || o.Self.Class == ChampionClass.Tank;

    private bool _spending;

    /// <summary>Nearly dead with the gold of an item, and its team lets it: it fights to the end (<see cref="TeamMind.Spend"/>).</summary>
    private bool Spending(Observation o)
    {
        var me = o.Self.Unit;
        if (Tuning.AbyssSpend <= 0.0 || me.Dead || me.HealthFraction > (_spending ? 0.45 : 0.25) || o.Self.Gold < Tuning.AbyssSpend) return _spending = false;
        return _spending = o.Mind!.Spend(me.Id, o.Time, 1 + o.Allies.Count(a => !a.Dead));
    }

    private double _heroHit = -100.0, _hitHealth;

    /// <summary>
    /// Owner, 22 December 2026: hurt and rich with two enemies alive at most, none of them near, it walks into the next turret's shots: the
    /// death opens the shop and pays nobody, no enemy hero having wounded it within the 15 s an assist lasts. One that comes back calls it off.
    /// </summary>
    private bool Executing(Observation o)
    {
        var me = o.Self.Unit;
        if (me.Health < _hitHealth - 1.0 && !TurretTargetsMe(o) && o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 1300.0)) _heroHit = o.Time;
        _hitHealth = me.Health;
        if (Tuning.AbyssSpend <= 0.0 || me.Dead || me.HealthFraction > 0.4 || o.Self.Gold < Tuning.AbyssSpend || o.Time - _heroHit < 15.0) return false;
        if (o.EnemiesDead < o.EnemyChampions.Count - 2 || o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 2000.0)) return false;
        if (o.Structures.Where(s => s.Team != me.Team && !s.Dead && s.Kind == UnitKind.Turret && s.AttackDamage > 0.0 && Distance(s.Position, me.Position) < 4000.0)
                .MinBy(s => Distance(s.Position, me.Position)) is not { } turret) return false;
        _executeAt = Toward(turret.Position, me.Position, 500.0);
        return o.Mind!.Spend(me.Id, o.Time, 1 + o.Allies.Count(a => !a.Dead), execute: true);
    }

    private bool _executing;
    private Position2 _executeAt;

    /// <summary>The walk into the turret's reach.</summary>
    private bool AbyssExecute(Observation o, List<BrainAction> acts)
    {
        if (!Brawls(o) || !_executing || o.Self.Casting || o.Self.Unit.Dead) return false;
        Task = "execute";
        if (Distance(o.Self.Unit.Position, _executeAt) > 60.0) Move(o, _executeAt, acts, avoidTurrets: false);
        return true;
    }

    private void AbyssFight(Observation o, ref double bestAllin, ref double bestTrade)
    {
        var me = o.Self.Unit;
        var hp = me.HealthFraction;
        var retreat = (int)Option.Retreat;
        var stance = AbyssStance(o);
        var spending = Spending(o);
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
            if (!spending && hp < (_call.Edge > 1.2 ? 0.12 : 0.25) && struck && !Finishing(o) && !o.Self.Buffs.Contains("UndyingRage"))
            {
                (_scores[retreat], RetreatWhy) = (0.85, "spent");
                return;
            }
            UnitView? pick = null;
            var best = double.MaxValue;
            foreach (var e in o.Enemies)
            {
                if (!Open(e)) continue;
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
        var turret = o.Structures.Where(s => s.Team == me.Team && !s.Dead && s.Kind == UnitKind.Turret).Select(s => Progress(o, s.Position)).DefaultIfEmpty(0.08).Max();
        var line = front - share(Bulky(o) ? 60.0 : 300.0) - (hp < 0.3 && !_spending ? share(350.0) : 0.0);
        if (stance is TeamMind.Stance.Leave) line = Math.Min(line, turret + share(Bulky(o) ? 100.0 : -150.0));
        else if (stance is TeamMind.Stance.Gather) line = Math.Min(line, front - share(Bulky(o) ? 350.0 : 550.0));
        var limit = _errand.Kind == TeamMind.Errand.Lane ? _errand.Depth : 1.0;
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
