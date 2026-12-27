using Amberline.Core;
using static Amberline.Simulation.Bots.Brains.MinimalBrain;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT RETAIL (owner, 22 December 2026, a Twisted Treeline game: Tryndamere dashed into a wall he cannot cross, Fiddlesticks drained anyhow and
/// was never seen to use his ultimate, Tryndamere should go in under his ultimate and leave before it ends, Heimerdinger's ultimate went off for
/// nothing). Where a dash ends, and when these spells are worth their cooldown. <see cref="BotTuning.CastSense"/> turns it all off.
/// </summary>
public sealed partial class UtilityBrain
{
    // ---- Dashes and leaps: the spot they end on ----

    /// <summary>The longest dash there is on these maps' champions (Rocket Jump, Kha'Zix's evolved Leap).</summary>
    private const double LongestDash = 900.0;

    /// <summary>
    /// Movers that carry their caster only when they hit a champion (Zenith Blade), when they catch something on the way (Dredge Line), or
    /// backwards (90 Caliber Net): thrown toward home they do nothing for it.
    /// </summary>
    private static readonly HashSet<string> NoWayOut = new(StringComparer.OrdinalIgnoreCase) { "LeonaZenithBlade", "NautilusAnchorDrag", "CaitlynEntrapment", "Gate" };

    /// <summary>
    /// Where a dash of <paramref name="reach"/> takes it away from the enemy: ground it can stand on, on whichever side the walk home gets
    /// shortest and the enemy heroes farthest. A dash whose end is inside a wall stops in front of it; one whose end is past the wall crosses it
    /// (MovementSystem.FurthestWalkableLanding). Null when no spot is worth the dash.
    /// </summary>
    private static Position2? WayOut(Observation o, double reach)
    {
        var me = o.Self.Unit;
        var foes = o.Enemies.Where(e => !e.Dead && e.Kind == UnitKind.Hero && Distance(e.Position, me.Position) < 1500.0).Select(e => e.Position).ToList();
        double Home(Position2 p) => o.Walks is { } grid ? grid.Walk(p, o.OwnFountain) : Distance(p, o.OwnFountain);
        double Clear(Position2 p) => foes.Count == 0 ? 1000.0 : Math.Min(1000.0, foes.Min(f => Distance(f, p)));
        var (home, clear) = (Home(me.Position), Clear(me.Position));
        var covered = UnderEnemyTurret(o, me.Position, 50.0);
        var ahead = Math.Atan2(o.OwnFountain.Z - me.Position.Z, o.OwnFountain.X - me.Position.X);
        Position2? way = null;
        var best = 150.0;
        foreach (var share in (ReadOnlySpan<double>)[1.0, 0.75, 0.5])
            for (var turn = 0; turn < 16; turn++)
            {
                var angle = ahead + turn * Math.PI / 8.0;
                var spot = new Position2(me.Position.X + share * reach * Math.Cos(angle), me.Position.Z + share * reach * Math.Sin(angle));
                if (o.Walkable is { } walkable && !walkable(spot)) continue;
                if (!covered && UnderEnemyTurret(o, spot, 50.0)) continue;
                var worth = home - Home(spot) + 0.6 * (Clear(spot) - clear);
                if (worth > best) (best, way) = (worth, spot);
            }
        return way;
    }

    /// <summary>A dash aimed at a point it cannot stand on: the nearest spot past it or short of it, on the same line, within 250; null without one.</summary>
    private static Position2? Landing(Observation o, Position2 aim, double reach)
    {
        if (o.Walkable is not { } walkable || walkable(aim)) return aim;
        var from = o.Self.Unit.Position;
        var length = Distance(from, aim);
        if (length < 1.0) return null;
        for (var step = 50.0; step <= 250.0; step += 50.0)
        {
            if (length + step <= reach && Toward(from, aim, length + step) is var past && walkable(past)) return past;
            if (length - step >= 100.0 && Toward(from, aim, length - step) is var before && walkable(before)) return before;
        }
        return null;
    }

    /// <summary>The way out its dash is cast at (<see cref="WayOut"/>); straight for its fountain with <see cref="BotTuning.CastSense"/> off.</summary>
    private BrainAction? DashAway(Observation o, SpellView s)
    {
        var me = o.Self.Unit;
        if (!Tuning.CastSense) return BrainAction.Cast(s.Slot, Toward(me.Position, o.OwnFountain, Math.Max(AimFloor, Math.Min(EffectiveRange(s), 600.0))));
        if (NoWayOut.Contains(s.Name)) return null;
        // Tryndamere keeps his slash while his rage is ready: he fights on, and it is what takes him out as the rage ends (RageExit).
        if (s.Name.Equals("slashCast", StringComparison.OrdinalIgnoreCase) && o.Self.Spells[Ultimate] is { Ready: true, Rank: > 0, Name: "UndyingRage" }) return null;
        return WayOut(o, Math.Clamp(EffectiveRange(s), AimFloor, LongestDash)) is { } way ? BrainAction.Cast(s.Slot, way) : null;
    }

    // ---- Master Yi's Meditate, Diana's Moonfall ----

    // Both are self-casts, which Aim takes for buffs sent with a target in reach: Yi meditated at full health (owner, 23 December 2026:
    // "Yi (bot) uses his Meditate for no good reason"; Riot's players, 155 casts of 1.0.0.145-154: median 40% health), and Diana cast
    // Moonfall where it caught no one ("Diana has to learn it is a crowd control"). Meditate is a heal, wanted under HealBelow, on a camp
    // as in a fight. Moonfall is a pull and a slow: cast only to catch an enemy champion (which also stops a channel, Interrupt).

    /// <summary>ReapTheWhirlwind.luaobj heals and pushes within 700 of Janna; the robot counts on 650 (an ally walks on while she winds up).</summary>
    private const double MonsoonReach = 650.0, MonsoonPress = 1000.0;

    /// <summary>
    /// Owner, 25 December 2026: "Janna ults for nothing". Monsoon pushes every enemy away and heals her side for four seconds, but its data
    /// also names enemies, so the general rule cast it as an attack: on any hurt enemy champion near her, on two standing together, or
    /// on her target in an all-in, with her whole team at full health. It is now cast only for a champion of her side in trouble: herself
    /// under half her health, or an ally in its reach under 40%, with an enemy champion within 1000 of that one (Protect's own numbers for
    /// an ultimate). Null: not this spell.
    /// </summary>
    private bool? Monsoon(Observation o, SpellView s, int slot, List<BrainAction> acts)
    {
        if (!Tuning.CastSense || !s.Name.Equals("ReapTheWhirlwind", StringComparison.OrdinalIgnoreCase)) return null;
        if (!s.Ready || s.Rank == 0 || o.Time - _slotTried[slot] < 0.5 || o.Time - _slotRefused[slot] < 2.0) return false;
        var me = o.Self.Unit;
        bool Troubled(UnitView u, double below) => !u.Dead && u.Kind == UnitKind.Hero && u.HealthFraction < below &&
            o.Enemies.Any(e => !e.Dead && e.Kind == UnitKind.Hero && Distance(e.Position, u.Position) < MonsoonPress);
        if (!Troubled(me, UltHealFight) &&
            !o.Allies.Any(a => Distance(a.Position, me.Position) <= MonsoonReach && Troubled(a, UltHealAlly))) return false;
        acts.Add(BrainAction.Cast(slot, me.Position, me.Id));
        _slotTried[slot] = o.Time;
        Task = $"cast-{slot}";
        return true;
    }

    /// <summary>DianaVortex.lua reaches 450 centre to centre (its area test adds only the square root of the target's radius). The robot asks for 400:
    /// it sees a champion a reaction late, and one walking covers some 50 in that time. A walking champion is also read this far ahead.</summary>
    /// <summary>
    /// Owner, 23 December 2026 (spell check of every robot): how far from the caster's centre these spells touch a unit's centre, read in
    /// the server's script (the area's Range), else the data's cast radius. The general rule added the target's radius on top, or, for a
    /// spell whose data names no enemy side, cast it at basic-attack range + 300.
    /// </summary>
    private static readonly Dictionary<string, double> SelfHitReach = new(StringComparer.OrdinalIgnoreCase)
    {
        ["AkaliShadowSwipe"] = 325, ["Pulverize"] = 375, ["Tantrum"] = 350, ["CurseoftheSadMummy"] = 600, ["StaticField"] = 600,
        ["GalioIdolOfDurand"] = 550, ["KatarinaW"] = 400, ["KatarinaR"] = 550, ["NautilusSplashZone"] = 400, ["VolibearE"] = 425,
        ["SkarnerVirulentSlash"] = 350, ["SoulShackles"] = 600, ["Landslide"] = 400, ["MockingShout"] = 800, ["Starcall"] = 610,
        ["VladimirTidesofBlood"] = 620, ["VladimirSanguinePool"] = 350, ["SonaHymnofValor"] = 650, ["RivenMartyr"] = 300,
        ["MonkeyKingSpinToWin"] = 315, ["GarenBladestorm"] = 325,
    };

    /// <summary>
    /// Whether such a spell cast now touches what it is meant for: for a champion target, any visible enemy champion, both where it stands
    /// and where its path has it a quarter second on; else the minion or monster itself.
    /// </summary>
    private static bool Reaches(Observation o, UnitView target, double reach)
    {
        var me = o.Self.Unit;
        if (target.Kind != UnitKind.Hero) return Distance(target.Position, me.Position) <= reach;
        return o.Enemies.Any(e => !e.Dead && e.Targetable && e.Kind == UnitKind.Hero && Distance(e.Position, me.Position) <= reach &&
            Distance(Predict(e, MoonfallLead), me.Position) <= reach);
    }

    private const double MoonfallReach = 400.0, MoonfallLead = 0.25;

    private static bool MoonfallCatches(Observation o)
    {
        var me = o.Self.Unit;
        return o.Enemies.Any(e => !e.Dead && e.Kind == UnitKind.Hero && e.Visible && e.Targetable &&
            Distance(e.Position, me.Position) <= MoonfallReach && Distance(Predict(e, MoonfallLead), me.Position) <= MoonfallReach);
    }

    // ---- Tryndamere under Undying Rage ----

    private uint _ragePrey;
    private const double RageHeal = 0.35;

    /// <summary>
    /// The seconds before Undying Rage ends at which he must turn away to be out of the enemies' reach as it does: the walk out of the reach of
    /// the one that covers him the deepest (its attack, or 500 for its spells), at half his pace since they follow, less what his Spinning Slash covers.
    /// </summary>
    private double RageExit(Observation o)
    {
        var me = o.Self.Unit;
        var deep = 0.0;
        foreach (var e in o.Enemies)
            if (!e.Dead && e.Kind == UnitKind.Hero && !e.Stasis)
                deep = Math.Max(deep, Math.Max(e.AttackRange, 500.0) + e.Radius + me.Radius - Distance(e.Position, me.Position));
        foreach (var t in o.Structures)
            if (!t.Dead && t.Team != me.Team && t.Kind == UnitKind.Turret)
                deep = Math.Max(deep, t.AttackRange + t.Radius + me.Radius - Distance(t.Position, me.Position));
        if (deep <= 0.0) return 0.5;
        var slash = o.Self.Spells.FirstOrDefault(s => s.Name.Equals("slashCast", StringComparison.OrdinalIgnoreCase) && s.Rank > 0 && s.Cooldown < 0.5);
        var walk = Math.Max(0.0, deep - (slash is null ? 0.0 : EffectiveRange(slash)));
        return Math.Clamp(Tuning.RageOut + (slash is null ? 0.0 : EffectiveRange(slash) / 900.0) + walk / (0.5 * Math.Max(200.0, me.MoveSpeed)), 0.8, 2.8);
    }

    /// <summary>He strikes this hero dead before his rage ends, with his attacks alone.</summary>
    private static bool RageKills(Observation o, UnitView e)
    {
        var me = o.Self.Unit;
        if (e.UndyingFor > 0.0 || e.InvulnerableFor > 0.0 || !e.Targetable) return false;
        if (Distance(e.Position, me.Position) > me.AttackRange + me.Radius + e.Radius + 50.0) return false;
        var period = me.AttackPeriod > 0.05 ? me.AttackPeriod : 1.4;
        // The first blow comes when his attack is back, and one of them is not counted: it may miss, or find a shield.
        var blows = Math.Floor((Math.Min(me.UndyingFor, 2.0) - o.Self.AttackWait) / period);
        return blows >= 1.0 && blows * Hit(me, e) >= e.Health;
    }

    /// <summary>
    /// While he cannot die he fights: the hero he can reach and bring down the soonest, his shout to slow it, his slash when it wins him a kill, whatever
    /// his health and whatever the numbers. Once it is time to go (<see cref="RageExit"/>) this gives way to the retreat (<see cref="RageScore"/>),
    /// unless the next blows kill.
    /// </summary>
    private bool Rage(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        if (!Tuning.CastSense || me.Dead || me.UndyingFor <= 0.0) { _ragePrey = 0; return false; }
        var sure = o.Enemies.Where(e => !e.Dead && e.Kind == UnitKind.Hero && RageKills(o, e)).OrderBy(e => e.Health).FirstOrDefault();
        var prey = sure;
        if (prey is null)
        {
            if (me.UndyingFor <= RageExit(o))
            {
                _ragePrey = 0;
                // What heals him counts from the moment he can die again: Bloodlust goes out as the rage ends, not under the blows before.
                if (me.UndyingFor > RageHeal || o.Self.Casting) return false;
                if (o.Self.Spells.FirstOrDefault(s => s.Name == "Bloodlust" && s.Ready && s.Rank > 0 && o.Time - _slotTried[s.Slot] >= 0.5) is not { } heal) return false;
                acts.Add(BrainAction.Cast(heal.Slot, me.Position, me.Id));
                _slotTried[heal.Slot] = o.Time;
                Task = $"cast-{heal.Slot}";
                return true;
            }
            var spare = me.UndyingFor - RageExit(o);
            var best = double.MaxValue;
            foreach (var e in o.Enemies)
            {
                if (e.Dead || !e.Targetable || e.Kind != UnitKind.Hero || e.InvulnerableFor > 0.5 || e.UndyingFor > 1.0 || Distance(e.Position, o.EnemyFountain) < 1500.0) continue;
                var away = Math.Max(0.0, Distance(e.Position, me.Position) - me.AttackRange - me.Radius - e.Radius);
                // One he catches in the time he has: his slash, then his legs against the hero's.
                var legs = me.MoveSpeed - (e.Immobile || e.Path.Count == 0 ? 0.0 : 0.8 * e.MoveSpeed);
                if (away > (SlashWins(o, e, spare) ? 600.0 : 0.0) + Math.Max(60.0, legs) * spare) continue;
                var cost = e.Health * (1.0 + Math.Max(0.0, e.Armor) / 100.0) * (1.0 + away / 400.0) * (e.Id == _ragePrey ? 0.7 : 1.0) *
                    (e.Class is ChampionClass.Tank ? 1.3 : 1.0) * (e.Id == _call.Focus ? 0.7 : 1.0);
                if (cost < best) (best, prey) = (cost, e);
            }
        }
        if (prey is null) { _ragePrey = 0; return false; }
        if (_option != Option.Allin) _optionSince = o.Time;
        (_option, _focus, _allinTarget, _ragePrey, RetreatWhy) = (Option.Allin, prey.Id, prey.Id, prey.Id, "");
        Task = "rage";
        if (o.Self.Casting) return true;
        if (CastSummoners(o, acts)) return true;
        var gap = Distance(prey.Position, me.Position) - me.AttackRange - me.Radius - prey.Radius;
        if (!o.Self.AttackWindup)
            foreach (var s in o.Self.Spells)
            {
                if (!s.Ready || s.Rank == 0 || o.Time - _slotTried[s.Slot] < 0.5 || o.Time - _slotRefused[s.Slot] < 2.0) continue;
                BrainAction? act = null;
                if (s.Name.Equals("slashCast", StringComparison.OrdinalIgnoreCase) && gap > 150.0 && SlashWins(o, prey, me.UndyingFor))
                {
                    var at = Predict(prey, Distance(prey.Position, me.Position) / 900.0);
                    if (Distance(at, me.Position) > EffectiveRange(s)) at = Toward(me.Position, at, EffectiveRange(s));
                    if (Landing(o, at, EffectiveRange(s)) is { } spot) act = BrainAction.Cast(s.Slot, spot);
                }
                // The shout slows the heroes that turn their back on him and takes attack damage from the others.
                else if (s.Name.Equals("MockingShout", StringComparison.OrdinalIgnoreCase) && Distance(prey.Position, me.Position) <= Math.Max(s.Radius, 400.0))
                    act = BrainAction.Cast(s.Slot, me.Position, me.Id);
                if (act is not BrainAction chosen) continue;
                acts.Add(chosen);
                _slotTried[s.Slot] = o.Time;
                return true;
            }
        if (!o.Self.AttackWindup) Orbwalk(o, prey, acts);
        return true;
    }

    /// <summary>His slash takes him to a hero he then brings down before his rage ends; for any less it is kept: it is his way out.</summary>
    private static bool SlashWins(Observation o, UnitView e, double seconds)
    {
        var me = o.Self.Unit;
        if (o.Self.Spells.FirstOrDefault(s => s.Ready && s.Rank > 0 && s.Name.Equals("slashCast", StringComparison.OrdinalIgnoreCase)) is not { } slash) return false;
        var blows = Math.Floor(Math.Max(0.0, seconds - 0.7) / (me.AttackPeriod > 0.05 ? me.AttackPeriod : 1.4));
        return blows * Hit(me, e) + Math.Max(0.0, slash.RankDamage) * 100.0 / (100.0 + Math.Max(0.0, e.Armor)) >= e.Health;
    }

    /// <summary>The end of his rage at hand, he leaves: no fight he could still be winning keeps him, since the next blow would kill him.</summary>
    private void RageScore(Observation o, ref double bestAllin, ref double bestTrade)
    {
        var me = o.Self.Unit;
        if (!Tuning.CastSense || me.UndyingFor <= 0.0 || me.HealthFraction >= 0.4 || _ragePrey != 0) return;
        if (!o.Enemies.Any(e => !e.Dead && e.Kind == UnitKind.Hero && Distance(e.Position, me.Position) < 1400.0)) return;
        bestAllin = bestTrade = 0.0;
        (_scores[(int)Option.Retreat], RetreatWhy) = (1.0, "rage-out");
    }

    /// <summary>Nothing hurts it for another second (Kayle's Intervention): no call to run for its life.</summary>
    private bool Untouchable(Observation o) => Tuning.CastSense && o.Self.Unit is { InvulnerableFor: > 1.0, Stasis: false };

    // ---- Heimerdinger's UPGRADE!!! ----

    /// <summary>His turrets' attack range (HeimerTYellow, HeimerTBlue and the others: 525 in the 1.0.0.150 client's character files).</summary>
    private const double TurretArm = 525.0;

    /// <summary>
    /// UPGRADE!!! (UpgradeSlow, UPGRADE!!! of the 1.0.0.150 client) mends his turrets whole and has their shots slow for ten seconds: it is worth
    /// its two minutes only with a turret that shoots at an enemy hero now, in a fight: a hero under 60%, or two of them, in reach of two turrets
    /// or in his own fight; a turret under fire and half gone; or himself chased past his turrets.
    /// </summary>
    private bool UpgradeNow(Observation o)
    {
        var me = o.Self.Unit;
        var pets = o.Self.Pets;
        if (!Tuning.CastSense) return TurretNest(o) is { } nest && o.Enemies.Any(e => !e.Dead && e.Targetable && Distance(e.Position, nest) < 900.0);
        // In a turret's reach, and still there in a moment: a hero on his way out of it is gone before the first slowing shot.
        int Arms(UnitView e) => pets.Count(p => Math.Max(Distance(p, e.Position), Distance(p, Predict(e, 1.0))) <= TurretArm + e.Radius);
        var shot = o.Enemies.Where(e => !e.Dead && e.Targetable && e.Kind == UnitKind.Hero && e.InvulnerableFor <= 0.5 &&
            Distance(e.Position, me.Position) < 1200.0 && Arms(e) > 0).ToList();
        if (shot.Count == 0) return false;
        bool Fights(UnitView e) => e.AttackTarget != 0 && (e.AttackTarget == me.Id || o.Allies.Any(a => a.Id == e.AttackTarget)) || me.AttackTarget == e.Id ||
            o.Allies.Any(a => !a.Dead && a.AttackTarget == e.Id) || _option is Option.Allin or Option.Trade && _focus == e.Id;
        if (me.HealthFraction < 0.5 && shot.Any(e => Distance(e.Position, me.Position) < 700.0 && (e.AttackTarget == me.Id || _option == Option.Retreat))) return true;
        var fought = shot.Where(Fights).ToList();
        if (fought.Count == 0) return false;
        if (o.Self.PetHealth.Count == pets.Count)
            for (var i = 0; i < pets.Count; i++)
                if (o.Self.PetHealth[i] < 0.5 && shot.Any(e => Distance(e.Position, pets[i]) <= TurretArm + e.Radius)) return true;
        return shot.Count >= 2 || fought.Any(e => e.HealthFraction < 0.6 || Arms(e) >= 2 && _option is Option.Allin or Option.Trade);
    }

    // ---- Fiddlesticks ----

    private const double DrainBreaks = 650.0, CrowReach = 800.0, CrowRadius = 600.0, CrowChannel = 1.5, CrowSeconds = 3.0;

    /// <summary>
    /// Drain holds him in place for five seconds and breaks when its target is 650 away: on a champion that stays in it for two seconds at least
    /// (held, coming, standing) or that it kills, not under a turret nor in front of more enemies than his side can answer; on a monster that
    /// lasts a second and a half; on a lane minion only to mend himself, nobody near.
    /// </summary>
    private bool DrainNow(Observation o, SpellView s, UnitView target)
    {
        var me = o.Self.Unit;
        // Amount and Coefficient are a second's, struck in two blows.
        var blow = Math.Max(1.0, 0.5 * (s.Amount + s.Coefficient * me.AbilityPower) * 100.0 / (100.0 + Math.Max(0.0, target.SpellBlock)));
        if (target.Kind != UnitKind.Hero)
        {
            if (target.Health < 3.0 * blow && me.HealthFraction > 0.6) return false;
            if (o.Enemies.Any(e => !e.Dead && e.Kind == UnitKind.Hero && Distance(e.Position, me.Position) < 900.0)) return false;
            return target.Kind != UnitKind.Minion || o.Monsters.Any(m => m.Id == target.Id) || me.HealthFraction < 0.7;
        }
        if (target.InvulnerableFor > 0.5) return false;
        if (UnderEnemyTurret(o, me.Position, 0.0) && target.Health > 4.0 * blow) return false;
        var gap = Distance(target.Position, me.Position);
        if (!target.Immobile && target.Path.Count > 0)
        {
            var then = Distance(Predict(target, 1.0), me.Position);
            var stays = then <= gap ? 5.0 : (DrainBreaks - gap) / (then - gap);
            if (stays < 2.0 && target.Health > blow * Math.Floor(stays / 0.5)) return false;
        }
        if (o.Self.Buffs.Contains("Crowstorm")) return true;
        // Those who strike him meanwhile, against what is left of him and what he drains.
        var mates = 1 + o.Allies.Count(a => !a.Dead && a.Kind == UnitKind.Hero && Distance(a.Position, me.Position) < 900.0);
        var foes = o.Enemies.Count(e => !e.Dead && e.Kind == UnitKind.Hero && !e.Stasis && Distance(e.Position, me.Position) < 900.0);
        return foes <= mates || target.Health <= 4.0 * blow;
    }

    /// <summary>
    /// Crowstorm: a second and a half of channel, a leap of 800 at most, then five seconds of crows 600 around him. On ground he can stand on
    /// amid two champions (where they will be), or on one that three seconds of crows all but kill; with 40% of his health, his side not outnumbered there, out of
    /// their turrets, and nobody on him to break it. Null: another spell.
    /// </summary>
    private bool? Crowstorm(Observation o, SpellView s, int slot, List<BrainAction> acts)
    {
        if (!Tuning.CastSense || !s.Name.Equals("Crowstorm", StringComparison.OrdinalIgnoreCase)) return null;
        var me = o.Self.Unit;
        if (!s.Ready || s.Rank == 0 || _option == Option.Retreat || me.HealthFraction < 0.4 || o.Time - _slotTried[slot] < 0.5 || o.Time - _slotRefused[slot] < 2.0) return false;
        if (Minded(o) && _call.Stance == TeamMind.Stance.Leave) return false;
        var foes = o.Enemies.Where(e => !e.Dead && e.Kind == UnitKind.Hero && e.Targetable && Distance(e.Position, me.Position) < CrowReach + CrowRadius + 600.0)
            .Select(e => (Hero: e, Then: Predict(e, CrowChannel))).ToList();
        if (foes.Any(f => Distance(f.Hero.Position, me.Position) < 300.0 && f.Hero.AttackTarget == me.Id) && me.HealthFraction < 0.6) return false;
        Position2? best = null;
        var most = 0.0;
        foreach (var (hero, then) in foes)
        {
            var at = Distance(then, me.Position) > CrowReach ? Toward(me.Position, then, CrowReach) : then;
            if (Distance(at, then) > CrowRadius - 200.0 || Landing(o, at, CrowReach) is not { } spot || UnderEnemyTurret(o, spot, 50.0)) continue;
            var caught = foes.Where(f => Distance(f.Then, spot) <= CrowRadius - 100.0 && f.Hero.InvulnerableFor <= CrowChannel).ToList();
            var side = 1 + o.Allies.Count(a => !a.Dead && a.Kind == UnitKind.Hero && a.HealthFraction > 0.25 && Distance(a.Position, spot) < 1200.0);
            var theirs = foes.Count(f => Distance(f.Then, spot) < 1000.0);
            if (caught.Count == 0 || theirs > side + 1) continue;
            double Crows(UnitView e) => CrowSeconds * (s.Amount + s.Coefficient * me.AbilityPower) * 100.0 / (100.0 + Math.Max(0.0, e.SpellBlock));
            var kills = caught.Count(f => f.Hero.UndyingFor <= 0.0 && f.Hero.Health <= Crows(f.Hero) + (side - 1) * 0.1 * f.Hero.MaxHealth);
            if (caught.Count < 2 && kills == 0 || theirs > side && kills == 0) continue;
            var worth = caught.Sum(f => Math.Min(1.0, Crows(f.Hero) / Math.Max(1.0, f.Hero.Health))) + kills;
            if (worth > most) (most, best) = (worth, spot);
        }
        if (best is not { } landing) return false;
        acts.Add(BrainAction.Cast(slot, landing));
        _slotTried[slot] = o.Time;
        Task = $"cast-{slot}";
        return true;
    }
}
