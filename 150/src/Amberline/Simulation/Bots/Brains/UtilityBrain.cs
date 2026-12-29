// Ported from the Sundial server (src/core/brain_utility.cpp and the sustain rule of src/core/brain_sr.cpp),
// https://git.riotzed.com/RiotZed/server-public. Copyright (c) 2026 the Sundial authors. MIT License: see Brains/LICENSE-Sundial.txt.
using Amberline.Core;
using static Amberline.Simulation.Bots.Brains.MinimalBrain;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT RETAIL. Step 2 of the Sundial port: Sundial's utility brain on Summoner's Rift. Every decision it scores its options (group,
/// farm, trade, all-in, retreat, push) from its health, the heroes its team sees near it, the enemy turrets' reach and aggro and the
/// minions under them, and plays the best one with hysteresis; it trades in bursts with pauses, orbwalks, takes last hits, hunts a
/// hurt hero that left its sight, uses its summoner spells and Health Potions, recalls to heal and shop (Sundial's RiftPolicy
/// sustain rule) and spends skill points.
/// <para>Not ported yet (see the port's handoff): Sundial's full cast rules (cast_spells with the spell-effects table, combos,
/// overrides beyond dashes and passives), charge spells, the item builds (step 3, with the 1.0.0.132 items), jungle and
/// objectives, wards, the support's tether. Lane rotations, splits and base defence follow RiftPolicy::route. Spells here follow a generic rule by targeting type.</para>
/// </summary>
public sealed partial class UtilityBrain : IBrain
{
    private enum Option { Group, Farm, Trade, Allin, Retreat, Push }

    private enum Rest { Lane, Returning, Healing }

    // Spell::Enums::TargetingType and SpellFlags.
    private const int Self = 0, Unit = 1, Area = 2, Cone = 3, SelfAoe = 4, UnitOrLocation = 5, Location = 6, Direction = 7, DragLine = 8,
        OffsetAoe = 9;
    private const int AffectEnemies = 0x400, AffectFriends = 0x800, AffectNeutral = 0x4000, AffectMinions = 0x8000, AffectHeroes = 0x10000;
    private const int Ultimate = 3;

    // Sundial's constants (brain_utility.cpp, brain_sr.hpp), Summoner's Rift fight policy.
    private const double CommitSeconds = 0.75;
    private const double RetreatOverride = 0.8;
    private double _retreatHeat, _heatAt = -100, _drySince = -100;
    // NOT SUNDIAL (this port's tuning, BotTuning): the fight policy's numbers come from the seat's profile (easy, normal, hard).
    private const double TradeApproach = 3.5;
    // Sundial server.bot.utility.combo and heals-shields (brain_utility.cpp, c16508a8).
    private const double OpenerHold = 0.5, OpenerSlow = 0.2, ComboWait = 0.15;
    private const double OwnEffect = 0.05, HealRoom = 0.7, HealBelow = 0.65, UltHealFight = 0.5, UltHealAlone = 0.4, UltHealAlly = 0.4;
    private const double MinionCall = 600.0, MinionHitsASecond = 0.8, TradeSeconds = 3.0, WaveCost = 0.12, MobCost = 0.08;
    private const double WaveNear = 900.0, WaveStandoff = 800.0, WaveHome = 0.2;
    private const double LastHitWalk = 400.0;
    private const double HealSelf = 0.35, HealAlly = 0.25, HealReach = 800.0;
    private const double AimFloor = 300.0, TemperLow = 0.7, TemperHigh = 1.4;
    private const double HuntHealth = 0.5, HuntNear = 1500.0, HuntSeconds = 5.0, HuntBeyond = 700.0;
    private const double PotionsUntil = 900.0, PotionsOpening = 100.0;
    private const int PotionsAVisit = 2;
    private const double RecallClear = 1900.0, RecallChase = 2000.0, RecallFaced = 1500.0, RecallSettle = 3.0;

    /// <summary>Sundial's short list of spells whose use their data cannot express (the ones this port acts on).</summary>
    private static readonly HashSet<string> Dashes = new(StringComparer.OrdinalIgnoreCase)
    {
        "RocketJump", "FizzJump", "RiftWalk", "LeblancSlide", "EzrealArcaneShift", "GravesMove", "VayneTumble", "Deceive",
        "RivenFeint", "RenektonSliceAndDice", "AhriTumble", "CarpetBomb", "ShenShadowDash", "ShyvanaTransformCast", "Gate", "Pantheon_LeapBash",
    };
    /// <summary>
    /// Amber Classic (1.0.0.132 spell knowledge): a spell aimed at the ground that moves its caster (a dash or a blink, read from its
    /// script) is used like Sundial's dashes: to close on a kill or to get away. Unit dashes (onto a target) stay ordinary spells.
    /// </summary>
    private static bool IsDash(SpellView s) => Dashes.Contains(s.Name) ||
        ((s.Facts.Move & (SpellMove.Dash | SpellMove.Blink)) != 0 && s.Targeting is Area or Location or Direction or UnitOrLocation && !Gap(s));

    /// <summary>Ground spells that move the caster as part of a hit it wants anyway (Gragas's Body Slam, Fizz's Playful): not saved as dashes.</summary>
    private static bool Gap(SpellView s) => s.Effect.Hold >= OpenerHold || NotDashes.Contains(s.Name);

    /// <summary>Ground movers that are a champion's main hit or its engage, not a way out: Riven's Broken Wings, Fiddlesticks's Crowstorm,
    /// Wukong's Decoy, Pantheon's Grand Skyfall (its own rule).</summary>
    private static readonly HashSet<string> NotDashes = new(StringComparer.OrdinalIgnoreCase)
    {
        "RivenTriCleave", "Crowstorm", "MonkeyKingDecoy", "Pantheon_GrandSkyfall_Jump",
        // 1.0.0.150: Hecarim's Onslaught of Shadows is his engage (the charge ends in the shockwave that makes enemies flee).
        "HecarimUlt",
    };

    private static readonly HashSet<string> Pierces = new(StringComparer.OrdinalIgnoreCase)
    {
        "EzrealTrueshotBarrage", "LuxMaliceCannon", "EnchantedCrystalArrow", "KogMawVoidOoze", "CaitlynPiltoverPeacemaker",
        "NocturneDuskbringer", "OlafAxeThrowCast", "EzrealEssenceFlux",
    };
    private static readonly HashSet<string> Passives = new(StringComparer.OrdinalIgnoreCase)
    {
        // VayneSilveredBolts: Silver Bolts' 1.0.0.132 name (the champions bench of 18 December 2026: 84 refused casts in 20 minutes).
        "ToxicShot", "SilverBolts", "VayneSilveredBolts", "CardmasterStack", "ViW", "VarusW",
    };

    private readonly uint _seed;

    // State.
    private Option _option = Option.Group;
    private double _optionSince = -100;
    private uint _focus;
    private Position2? _goal;
    private double _goalTime = -100;
    private uint _attacking;
    private double _attackTime = -100;
    private readonly double[] _slotTried = [-100, -100, -100, -100];
    private readonly double[] _slotRefused = [-100, -100, -100, -100];
    // Sundial server.bot.utility.combo: the hero its opener is on its way to, and until when the aimed spells wait for it to land.
    private uint _comboTarget;
    private double _comboUntil = -100;
    private readonly double[] _summonerTried = [-100, -100];
    private double _holdTime = -100, _holdSide = 1, _kiteSide = 1;
    private bool _stepped;
    private readonly Dictionary<int, double> _itemRefused = new();
    private double _lastUpgrade = -100;
    private Position2 _progressAnchor;
    private double _progressTime = -100;
    private double _recoverUntil = -100, _recallStart = -100;
    private bool _wasRecalling;
    // Sundial 93af415c (sr-policy): the enemy turret whose reach it stands in, held until it is clear of that reach.
    private uint _turretHeld;
    private double _tradeUntil = -100, _tradeRest = -100;
    private uint _trades;
    private uint _prey;
    private Position2 _preyAt;
    private double _preyTime = -100;
    private int _deadSeen;
    private double _huntUntil = -100;
    private Position2 _huntPoint;
    private bool _huntOn;
    private int _potions;
    private double _potionTried = -100;
    private double _teleportUntil = -100;
    // RiftPolicy.sustain.
    private Rest _rest = Rest.Lane;
    private double _restSince = -100, _lastTrip = -100, _recallTried = -100, _health, _damaged = -100, _faced = -100;

    // RiftPolicy.route: its lane now, since when, and its laning role (the lane it was given).
    private int _lane = -1, _role = -1;
    private double _laneSince = -100;
    private const double LaningFrom = 720.0, LaningSpread = 360.0, SplitUntil = 6.0;
    // Sundial 2026-12-16 (bd3b877d): separation, retreat release, Recall detour, the pit (brain_utility.cpp, brain_sr.hpp).
    private const double Separation = 300.0, RetreatClear = 1800.0, RecallChannel = 8.0, RecallDetour = 1.25;
    // Amber Classic (owner, 17 December 2026: "moins de wait-time sur les objectifs", then "même 8 sec c'est énorme"), later "ils oublient trop vite l'objectif, passe à 8 sec"): 8 s at the pit, and only for
    // teammates who arrive within them (2700 of the monster: its 1600 reach plus about 3 s of walking); a trip given up after 60 s, retried after 45.
    private const double PitWait = 8.0, PitGather = 2700.0, PitRetry = 45.0, TripLimit = 60.0, NotNowRetry = 30.0, DragonLevel = 7.0, DragonContest = 2000.0, DragonClockApart = 90.0;
    private int _camp;
    private double _campSince = -100, _pitWait = -100, _pitGathered = -100;
    private const double PitConverge = 20.0;
    private readonly Dictionary<int, double> _checkedUntil = new(), _retryUntil = new();
    // Amber Classic (owner, 17 December 2026: "if one bot checks an empty jungle spot, why do all three need to check it?"): what it learnt
    // this decision about a site (empty until a time, or 0: seen alive), for BrainSeats to share with its team.
    private readonly List<(int Camp, double Until)> _marks = new();
    public IReadOnlyList<(int Camp, double Until)> Marks => _marks;

    private void Mark(int camp, double until)
    {
        _checkedUntil[camp] = until;
        _marks.Add((camp, until));
    }

    // Amber Classic (owner, 17 December 2026: "make the bots think together, aware of each other's information, and act on it"): the
    // team events of this decision (an objective called or given up, an enemy gone missing, a recall), shared by BrainSeats, and what it
    // learnt from its teammates.
    public readonly record struct TeamEvent(string Kind, int Camp, uint Enemy, Position2 At, double Start = 0.0, double Until = 0.0);
    private readonly List<TeamEvent> _events = new();
    public IReadOnlyList<TeamEvent> Events => _events;
    private readonly Dictionary<int, double> _joinUntil = new();
    // Amber Classic (bilan des bots du 17 décembre 2026, game 584: Veigar called the Dragon and Karma answered "Skip Dragon, not now" four
    // seconds later, which sent the whole team, Veigar included, elsewhere; Pantheon, alone at the pit, then left it): a team call is held
    // for CallHold seconds. While it holds, only danger (fewer of them alive, or the pit contested by as many enemies as would come) calls
    // it off for the team; a bot busy elsewhere (its turret, a teammate's fight) stays out by itself, without a word.
    private const double CallHold = 20.0;
    private readonly Dictionary<int, double> _callHeld = new();
    private readonly Dictionary<uint, (Position2 At, double Until)> _danger = new();
    private readonly Dictionary<uint, (Position2 At, double Time)> _lastSeen = new();
    private double _partnerRecalledAt = -100;
    private uint _recallPartner;

    /// <summary>A teammate's event: join its objective call, give up the same objective, keep clear of a missing enemy, recall with it.</summary>
    public void Hear(TeamEvent e, uint from, double now)
    {
        switch (e.Kind)
        {
            case "go":
                _joinUntil[e.Camp] = now + 40.0;
                _callHeld[e.Camp] = now + CallHold;
                break;
            case "leave":
                _joinUntil.Remove(e.Camp);
                _callHeld.Remove(e.Camp);
                _retryUntil[e.Camp] = Math.Max(_retryUntil.TryGetValue(e.Camp, out var r) ? r : 0.0, now + NotNowRetry);
                if (_camp == e.Camp) _camp = 0;
                break;
            case "missing": _danger[e.Enemy] = (e.At, now + 15.0); break;
            case "seen": _danger.Remove(e.Enemy); break;
            case "recall": _partnerRecalledAt = now; _recallPartner = from; break;
            case "focus": _teamFocus = e.Enemy; _teamFocusUntil = now + FocusHold; break;
            case "cc": HearCc(e); break;
            case "setup": _setup = (e.Enemy, e.At, e.Start, e.Until); break;
            case "open": _leashCamp = e.Camp; _leashAt = e.At; break;
            case "jungler": HearJungler(e, now); break;
            case "trade": _swapLane = e.Camp; _swapUntil = now + 30.0; break;
            case "gank": _gankHelp = (e.Enemy, e.At, e.Until); break;
            case "altar": HearAltar(e, from); break;
        }
    }

    private readonly HashSet<uint> _announced = new();
    private readonly Dictionary<uint, double> _recalled = new();
    private double _retreatEnded = -100;

    // Amber Classic (owner, 17 December 2026, Proving Grounds: "Heimerdinger should set up his turrets ... he does anything"; he had cast his
    // 14 turrets in the middle of his all-ins and died three times in three minutes): his H-28G turret is placed ahead of time where he holds
    // (beside himself, toward the enemy, never under an enemy turret, not in his base without an enemy near), and he fights by them.
    private const string TurretSpell = "H28GEvolutionTurret", TurretStock = "HeimerdingerTurretReady";
    private double _turretPlaced = -100;

    /// <summary>
    /// Amber Classic (owner, 17 December 2026, game 584: "Pantheon never ulted to gank"; 0 casts of his R and W in 13 minutes): Grand Skyfall
    /// lands on an enemy hero 2500 to its range away (5500 if the data has none) that is under 70% and fighting an ally, or that its gank
    /// heads for, when its side there is at least as many and the spot is out of an enemy turret's reach; it needs 60% health.
    /// </summary>
    private bool Skyfall(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        var r = o.Self.Spells[Ultimate];
        if (me.Dead || o.Self.Casting || !r.Ready || r.Rank == 0 || !r.Name.StartsWith("Pantheon_GrandSkyfall", StringComparison.Ordinal) ||
            me.HealthFraction < 0.6 || _option == Option.Retreat) return false;
        var reach = r.Range > 1000.0 ? r.Range : 5500.0;
        foreach (var e in o.Enemies)
        {
            if (e.Dead || !e.Targetable) continue;
            var d = Distance(e.Position, me.Position);
            if (d < 2500.0 || d > reach || UnderEnemyTurret(o, e.Position, 0.0)) continue;
            var fought = o.Allies.Any(a => !a.Dead && Distance(a.Position, e.Position) < 900.0 && (a.AttackTarget == e.Id || e.AttackTarget == a.Id));
            var ganked = o.Time < _gankUntil && Distance(_gankPoint, e.Position) < 1500.0;
            if (!(fought && e.Health < 0.7 * e.MaxHealth) && !ganked) continue;
            var side = 1 + o.Allies.Count(a => !a.Dead && Distance(a.Position, e.Position) < 1200.0);
            var theirs = o.Enemies.Count(x => !x.Dead && Distance(x.Position, e.Position) < 1200.0);
            if (side < theirs) continue;
            acts.Add(BrainAction.Cast(Ultimate, e.Position));
            _slotTried[Ultimate] = o.Time;
            Say(o, "skyfall", $"J'arrive du ciel sur {Pretty(e.Champion)}", $"Ulting on {Pretty(e.Champion)}", 60.0);
            Task = "skyfall";
            return true;
        }
        return false;
    }

    private bool Heimer(Observation o) => o.Self.Spells.Any(s => s.Name == TurretSpell);

    /// <summary>The middle of its turrets, or null without one.</summary>
    private static Position2? TurretNest(Observation o) =>
        o.Self.Pets.Count == 0 ? null : new Position2(o.Self.Pets.Average(p => p.X), o.Self.Pets.Average(p => p.Z));

    private bool Turrets(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        var upgrade = o.Self.Spells[Ultimate];
        var upgrades = upgrade.Ready && upgrade.Rank > 0 && upgrade.Name.StartsWith("UPGRADE", StringComparison.Ordinal);
        if (me.Dead || o.Self.Casting || o.Self.AttackWindup || (_option == Option.Retreat && !(upgrades && Tuning.CastSense)) || o.Time - _turretPlaced < 1.5) return false;
        // 1.0.0.150 (owner, 22 December 2026: "Heimer's R goes off anyhow"): only where it is worth its cooldown (UpgradeNow), a chase included.
        // Pressed once: a second press 0.4 s later, while the first is still being cast, is refused (5 times in that game).
        if (upgrades && (!Tuning.CastSense || o.Time - _slotTried[upgrade.Slot] >= 1.0) && UpgradeNow(o))
        {
            acts.Add(BrainAction.Cast(upgrade.Slot, me.Position, me.Id));
            _slotTried[upgrade.Slot] = o.Time;
            Task = "cast-3";
            return true;
        }
        if (_option == Option.Retreat) return false;
        var q = o.Self.Spells.FirstOrDefault(s => s.Name == TurretSpell);
        // The H-28G casts only with a stocked turret (its CanCast: HeimerdingerTurretReady); without one the server refuses it (the champions
        // bench of 18 December 2026: 362 refused casts in 20 minutes).
        if (q is null || !q.Ready || q.Rank == 0 || !o.Self.Buffs.Contains(TurretStock)) return false;
        var enemyNear = o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 1600.0) ||
            o.Minions.Any(m => m.Team != me.Team && !m.Dead && Distance(m.Position, me.Position) < 1400.0);
        if (!enemyNear && Distance(me.Position, o.OwnFountain) < 3000.0) return false;
        // Toward the nearest enemy (hero, else minion), 200 from it, at most its cast range; never in an enemy turret's reach.
        Position2? toward = null;
        var best = double.MaxValue;
        foreach (var e in o.Enemies.Concat(o.Minions.Where(m => m.Team != me.Team)))
        {
            var d = Distance(e.Position, me.Position);
            if (!e.Dead && d < best) { best = d; toward = e.Position; }
        }
        var reach = Math.Min(Math.Max(q.Range, 150.0), 250.0) - 20.0;
        var spot = toward is { } t ? Toward(me.Position, t, Math.Min(200.0, reach)) : me.Position;
        if (UnderEnemyTurret(o, spot, 100.0)) return false;
        acts.Add(BrainAction.Cast(q.Slot, spot));
        _slotTried[q.Slot] = o.Time;
        _turretPlaced = o.Time;
        Task = "turret";
        return true;
    }

    /// <summary>
    /// Amber Classic (owner, game 582 at 23 min: "the three bots could have killed Katarina, Tryndamere was under his ult; they let her go.
    /// The bots fear turrets TOO much"): a hero under its turret is dived when its side there outnumbers its by two (or it cannot die,
    /// Tryndamere's ult), the hero is at 60% or less and their damage together (its burst, and three hits and a level's worth for each
    /// ally) is worth its health; the diver needs 45% health and enough to take two of the turret's shots.
    /// </summary>
    private bool Dive(Observation o, UnitView e)
    {
        var me = o.Self.Unit;
        if (e.Dead || !e.Targetable || e.Kind != UnitKind.Hero || Distance(e.Position, o.EnemyFountain) < 1500.0) return false;
        // Amber Classic (owner, 18 December 2026, Crystal Scar game at 10:10: "3 against 1, the bots don't dive me to take the point when they
        // could"): under a capture point (its guardian shoots far less than a lane turret, and the point is the objective), a side two up
        // dives a hero at any health; the diver still needs 45% health and two of the point's shots.
        // Amber Classic (owner, 18 December 2026, game 622 at 11:40: "Leona could dive me but does not"): a sure kill is worth a dive.
        if (SureDive(o, e, TurretCovering(o, e.Position, TurretMargin))) return true;
        if (o.Map == CrystalScar && TurretCovering(o, e.Position, TurretMargin) is { Guardian: true } guard)
        {
            if (me.HealthFraction < 0.45 || me.Health < 2.0 * guard.AttackDamage) return false;
            var raiders = 1 + o.Allies.Count(a => !a.Dead && a.Health >= 0.4 * a.MaxHealth && Distance(a.Position, e.Position) < 1500.0);
            var guards = o.Enemies.Count(x => !x.Dead && Distance(x.Position, e.Position) < 1200.0);
            return raiders >= guards + 2;
        }
        if (e.Health > 0.6 * e.MaxHealth) return false;
        var immortal = o.Self.Buffs.Contains("UndyingRage");
        var turret = TurretCovering(o, e.Position, TurretMargin);
        if (!immortal && (me.HealthFraction < 0.45 || (turret is not null && me.Health < 2.0 * turret.AttackDamage))) return false;
        var divers = o.Allies.Where(a => !a.Dead && a.Health >= 0.4 * a.MaxHealth && Distance(a.Position, e.Position) < 1500.0).ToList();
        var defenders = o.Enemies.Count(x => !x.Dead && Distance(x.Position, e.Position) < 1200.0);
        if (!immortal && 1 + divers.Count < defenders + 2) return false;
        var damage = PlanOn(o, e).Dealt + divers.Sum(a => 3.0 * a.AttackDamage + 40.0 * a.Level);
        return damage >= e.Health * (e.Human ? o.PersonBurst : 1.0);
    }
    private readonly Dictionary<uint, string> _names = new();

    /// <summary>
    /// In the laning phase an enemy hero last seen within 2500 of it and out of sight for three seconds is called missing (team chat and a
    /// team event: its teammates keep clear of where it was for 15 s); seen again, the call is lifted.
    /// </summary>
    private void WatchMissing(Observation o)
    {
        var me = o.Self.Unit;
        // Amber Classic (owner, 18 December 2026: summoner calls): an enemy seen flashing is called once, and its team knows it for the cooldown.
        foreach (var e in o.Enemies)
            if (!e.Dead && e.FlashDown > 0.0 && (!_noFlash.TryGetValue(e.Id, out var until) || o.Time >= until))
            {
                _noFlash[e.Id] = o.Time + e.FlashDown;
                Say(o, "flash-" + e.Id, $"{Pretty(e.Champion)} sans Flash", $"{Pretty(e.Champion)} no flash", 60.0);
            }
        // The enemy jungler (the hero seen with Smite), where it was last seen (Invade).
        if (o.Enemies.FirstOrDefault(e => e.Kind == UnitKind.Hero && e.Smite && !e.Dead && e.Visible) is { } seenJungler)
        {
            _enemyJungler = seenJungler.Id;
            _junglerSeen = (seenJungler.Position, o.Time);
        }
        foreach (var e in o.Enemies)
        {
            if (e.Dead) { _lastSeen.Remove(e.Id); _announced.Remove(e.Id); continue; }
            if (e.Recalling) _recalled[e.Id] = o.Time;
            if (_announced.Remove(e.Id)) _events.Add(new TeamEvent("seen", 0, e.Id, e.Position));
            _lastSeen[e.Id] = (e.Position, o.Time);
            if (e.Champion is { } name) _names[e.Id] = name;
        }
        if (me.Dead || o.Lanes.Count != 3 || !InLaningPhase(o)) return;
        foreach (var (id, seen) in _lastSeen)
        {
            if (_announced.Contains(id) || o.Time - seen.Time < 3.0 || o.Time - seen.Time > 6.0 || Distance(seen.At, me.Position) > 2500.0) continue;
            if (o.Enemies.Any(e => e.Id == id)) continue;
            // Owner, 17 December 2026: "bots calling missing on dead enemies": a dead hero, or one last seen recalling, is not missing.
            if (o.DeadEnemies.Contains(id) || (_recalled.TryGetValue(id, out var recall) && seen.Time - recall < 1.0)) continue;
            _announced.Add(id);
            _events.Add(new TeamEvent("missing", 0, id, seen.At));
            var name = _names.TryGetValue(id, out var n) ? Pretty(n) : "?";
            Say(o, "mia-" + id, $"{name} a disparu", $"{name} missing", 45.0);
        }
    }

    // ---- Team plan, focus and Flash calls (Amber Classic, owner, 18 December 2026: "the bots should talk to each other usefully, decide to
    // group up to end the game, and think less robotically, using what their allies know: map, positions, objectives"; "only the
    // essentials in chat"; "group by time, by lead, after an advantage, and defend together"; "different by map: Crystal Scar has nothing
    // to push, the Twisted Treeline has three a team"). Every bot of a team sees the same thing (the team's sight, its allies, the
    // structures), so each draws the same plan; one line says it (BrainSeats keeps one copy of a line per team every 20 s).
    private enum Plan { None, Group, Defend }
    private Plan _plan = Plan.None;
    private int _planLane = -1;
    private double _planUntil = -100, _planLaneAt = -100;
    private string _planWhy = "";
    private uint _teamFocus;
    private double _teamFocusUntil = -100;
    private readonly Dictionary<uint, double> _noFlash = new();
    private const double PlanHold = 30.0, FocusHold = 6.0, PlanLaneHold = 60.0;
    private const string BaronBuff = "ExaltedWithBaronNashor";

    /// <summary>Whether the map has lanes to group on and structures to take: the Rift and the Twisted Treeline (not the Crystal Scar, not ARAM).</summary>
    private static bool Plans(Observation o) => (o.Lanes.Count == 3 && o.Map is not (CrystalScar or Aram)) || Tt(o);

    /// <summary>How many make a group: three on the Rift, two of the Twisted Treeline's three.</summary>
    private static int GroupSize(Observation o) => Tt(o) ? 2 : 3;

    private static string LaneLabel(Observation o, int lane) => lane switch { 0 => "top", 1 => "mid", 2 => "bot", _ => "?" };

    /// <summary>
    /// The team's plan: defend together when three enemy heroes (two on the Twisted Treeline) are at one of its structures; group on one lane
    /// after the laning phase when its side holds Baron, has two enemies dead, has taken an inhibitor, leads clearly (kills or structures), or
    /// the game is late. A plan holds 30 s at least; its lane is the one where the enemy has lost the most, the middle on a tie.
    /// </summary>
    private void UpdatePlan(Observation o)
    {
        var me = o.Self.Unit;
        // 1.0.0.150 (owner, 22 December 2026): the team's mind draws the plan once for all its bots, what a person asks weighed in it
        // (TeamMind.Asks.cs). An order used to skip the mind: for 45 s its errand and its team's word on the fight stood still.
        if (Minded(o)) { MindPlan(o); return; }
        if (!Plans(o)) { _plan = Plan.None; return; }
        var tt = Tt(o);
        var lanes = tt ? new[] { 0, 2 } : new[] { 0, 1, 2 };
        var alive = (me.Dead ? 0 : 1) + o.Allies.Count(a => !a.Dead);
        var next = Plan.None;
        var lane = -1;
        var why = "";
        var count = 0;
        // Defence: enemy heroes gathered at one of its structures.
        if (o.Time >= (tt ? 480.0 : 600.0))
            foreach (var s in o.Structures)
            {
                if (s.Team != me.Team || s.Dead || s.Guardian) continue;
                var at = o.Enemies.Count(e => !e.Dead && Distance(e.Position, s.Position) < 2000.0);
                if (at < GroupSize(o) || at <= count) continue;
                count = at;
                next = Plan.Defend;
                lane = s.RoleLane >= 0 && lanes.Contains(s.RoleLane) ? s.RoleLane : lanes.OrderBy(l => LaneGap(o, l, s.Position)).First();
                why = "defend";
            }
        if (next == Plan.None && o.Time >= (tt ? 600.0 : 840.0) && alive >= GroupSize(o))
        {
            var ourKills = me.Kills + o.Allies.Sum(a => a.Kills);
            var theirKills = me.Deaths + o.Allies.Sum(a => a.Deaths);
            var taken = o.Structures.Count(s => s.Team != me.Team && s.Dead && !s.Guardian && s.Kind is UnitKind.Turret or UnitKind.Inhibitor);
            var lost = o.Structures.Count(s => s.Team == me.Team && s.Dead && !s.Guardian && s.Kind is UnitKind.Turret or UnitKind.Inhibitor);
            if (o.Self.Buffs.Contains(BaronBuff) || o.Allies.Any(a => !a.Dead && a.Buffs.Contains(BaronBuff))) why = "baron";
            else if (o.EnemiesDead >= 2) why = "numbers";
            else if (o.Structures.Any(s => s.Team != me.Team && s.Dead && s.Kind == UnitKind.Inhibitor)) why = "inhib";
            else if (ourKills - theirKills >= (tt ? 5 : 8) || taken - lost >= (tt ? 2 : 3)) why = "lead";
            else if (o.Time >= (tt ? 1200.0 : 1500.0)) why = "time";
            if (why.Length > 0) next = Plan.Group;
        }
        // Amber Classic (owner, 18 December 2026): a person's order, or the objective trade, sets the plan.
        if (next != Plan.Defend && OrderedPlan(o, out var ordered, out var orderedLane, out var orderedWhy))
        {
            next = ordered;
            lane = orderedLane;
            why = orderedWhy;
            if (next != _plan || lane != _planLane || why != _planWhy)
                Say(o, "plan-" + why + lane, $"On se regroupe {LaneLabel(o, lane)}", $"Grouping {LaneLabel(o, lane)}", 45.0);
            _plan = next; _planLane = lane; _planWhy = why; _planUntil = o.Time + PlanHold;
            ApplyPlan(o);
            return;
        }
        // A plan holds PlanHold seconds (a defence is never held back by a group plan).
        if (next == Plan.None && _plan != Plan.None && o.Time < _planUntil) { ApplyPlan(o); return; }
        if (next == Plan.None) { _plan = Plan.None; _planLane = -1; return; }
        if (next == Plan.Group)
        {
            // The lane where the enemy lost the most (an inhibitor counts four turrets), the middle (or the top on the Twisted Treeline) on a
            // tie; kept for a minute.
            if (_plan == Plan.Group && _planLane >= 0 && o.Time - _planLaneAt < PlanLaneHold) lane = _planLane;
            else
            {
                var best = -1.0;
                foreach (var l in lanes)
                {
                    var worth = o.Structures.Where(s => s.Team != me.Team && s.Dead && s.RoleLane == l)
                        .Sum(s => s.Kind == UnitKind.Inhibitor ? 4.0 : 1.0) + (l == (tt ? 0 : 1) ? 0.5 : 0.0);
                    if (worth > best) { best = worth; lane = l; }
                }
                _planLaneAt = o.Time;
            }
        }
        if (next != _plan || lane != _planLane || why != _planWhy) Announce(o, next, lane, why, count);
        _plan = next;
        _planLane = lane;
        _planWhy = why;
        _planUntil = o.Time + PlanHold;
        ApplyPlan(o);
    }

    private static double LaneGap(Observation o, int lane, Position2 at)
    {
        var route = lane < o.Lanes.Count ? o.Lanes[lane] : o.SideLanes.TryGetValue(lane, out var side) ? side : null;
        return route is null || route.Count == 0 ? double.MaxValue : route.Min(p => Distance(p, at));
    }

    /// <summary>The plan's lane becomes its lane (the route BrainSeats gave it on the Twisted Treeline is replaced by the plan's).</summary>
    private void ApplyPlan(Observation o)
    {
        if (_plan == Plan.None || _planLane < 0) return;
        // Amber Classic (owner, 18 December 2026: "split push"): the split pusher takes its side lane.
        var planLane = SplitLane(o) is int split ? split : _planLane;
        if (planLane != _planLane) Say(o, "split", $"Je split {LaneLabel(o, planLane)}", $"Split pushing {LaneLabel(o, planLane)}", 120.0);
        var route = planLane < o.Lanes.Count ? o.Lanes[planLane] : o.SideLanes.TryGetValue(planLane, out var side) ? side : null;
        if (route is null || route.Count < 2) return;
        if (o.Lanes.Count == 3) { _lane = planLane; _laneSince = o.Time; }
        o.LaneId = planLane;
        o.Lane.Clear();
        o.Lane.AddRange(route);
    }

    private void Announce(Observation o, Plan plan, int lane, string why, int count)
    {
        var at = LaneLabel(o, lane);
        switch (why)
        {
            case "defend": Say(o, "plan-defend-" + lane, $"Ils sont {count} {at}, on defend tous", $"{count} of them {at}, everyone defend", 45.0); break;
            case "baron": Say(o, "plan-baron", $"On a le Baron, on se regroupe {at} et on pousse", $"We have Baron, group {at} and push", 90.0); break;
            case "numbers": Say(o, "plan-numbers-" + lane, $"Ils sont {o.EnemiesDead} morts, on pousse {at}", $"{o.EnemiesDead} dead, push {at}", 45.0); break;
            case "inhib": Say(o, "plan-inhib-" + lane, $"Inhib tombe, on reste groupes {at}", $"Inhib down, stay grouped {at}", 120.0); break;
            case "lead": Say(o, "plan-lead-" + lane, $"On mene, on se regroupe {at}", $"We're ahead, group {at}", 180.0); break;
            case "time": Say(o, "plan-time-" + lane, $"On joue groupes {at} maintenant", $"Let's play grouped {at} now", 300.0); break;
        }
    }

    /// <summary>
    /// The hero its team focuses: the one called by a teammate (6 s), still in reach + 500 and out of a turret's cover (unless dived), or, in
    /// a fight of two or more on each side that it joins, the one it calls itself: the lowest health weighted by armour and magic resistance
    /// among those within its reach + 400, a marksman or a mage counting for less, one without Flash for less again.
    /// </summary>
    private UnitView? TeamFocus(Observation o, int alliesNear, int enemiesNear, double bestAllin)
    {
        var me = o.Self.Unit;
        if (me.HealthFraction < Tuning.AllinHealthFloor) return null;
        double Strike(UnitView e) => me.AttackRange + me.Radius + e.Radius;
        // Not a hero getting away (out of its reach, walking off at least as fast, not held): the all-in turns from those.
        bool Away(UnitView e) => !e.Immobile && Distance(e.Position, me.Position) > Strike(e) &&
            e.MoveSpeed >= me.MoveSpeed - 10.0 && e.Path.Count > 0 && Distance(e.Path[^1], me.Position) > Distance(e.Position, me.Position) + 50.0;
        bool InReach(UnitView e, double extra) => !e.Dead && e.Targetable && e.Kind == UnitKind.Hero && !Away(e) &&
            Distance(e.Position, me.Position) <= Strike(e) + extra &&
            (!UnderEnemyTurret(o, e.Position, 0.0) || (o.Lanes.Count == 3 && Dive(o, e)));
        double Cost(UnitView e)
        {
            var c = e.Health * (1.0 + Math.Max(e.Armor, e.SpellBlock) / 100.0);
            if (e.Class is ChampionClass.Marksman or ChampionClass.Mage) c /= 1.4;
            if (_noFlash.TryGetValue(e.Id, out var down) && o.Time < down) c /= 1.15;
            return c;
        }
        UnitView? pick = null;
        if (o.Time < _teamFocusUntil && Enemy(o, _teamFocus) is { } called && InReach(called, 500.0) && (bestAllin > 0.0 || alliesNear >= 2))
            pick = called;
        else if (alliesNear >= 2 && enemiesNear >= 2 && bestAllin >= 0.78)
            foreach (var e in o.Enemies)
                if (InReach(e, 400.0) && (pick is null || Cost(e) < Cost(pick))) pick = e;
        if (pick is null) { _focusOutSince = -100; return null; }
        // Amber Classic (owner, 18 December 2026: "focusing is good, but no endless chase: with a better chance on a closer enemy, they
        // adapt"): a focus out of its reach gives way to a hero in reach that its burst kills now, or that costs no more than a fifth over
        // it; one out of reach for 3 s is dropped for the best hero in reach. The change is called to the team.
        var outOfReach = Distance(pick.Position, me.Position) > Strike(pick) + 50.0;
        _focusOutSince = !outOfReach ? -100 : _focusOutSince < 0 || _focusOutId != pick.Id ? o.Time : _focusOutSince;
        _focusOutId = pick.Id;
        var stale = outOfReach && o.Time - _focusOutSince >= FocusChase;
        var killNow = PlanOn(o, pick).Dealt >= pick.Health;
        UnitView? better = null;
        foreach (var e in o.Enemies)
        {
            if (e.Id == pick.Id || !InReach(e, 50.0) || Distance(e.Position, me.Position) > Strike(e) + 50.0) continue;
            var kills = PlanOn(o, e).Dealt >= e.Health;
            var worth = (kills && !(killNow && !outOfReach)) || (outOfReach && Cost(e) <= 1.2 * Cost(pick)) || stale;
            if (worth && (better is null || Cost(e) < Cost(better))) better = e;
        }
        if (better is not null) { pick = better; _focusOutSince = -100; }
        else if (stale) return null;
        if (_teamFocus != pick.Id || o.Time >= _teamFocusUntil)
        {
            _events.Add(new TeamEvent("focus", 0, pick.Id, pick.Position));
            Say(o, "focus-" + pick.Id, $"Focus {Pretty(pick.Champion)}", $"Focus {Pretty(pick.Champion)}", 30.0);
        }
        _teamFocus = pick.Id;
        _teamFocusUntil = Math.Max(_teamFocusUntil, o.Time + FocusHold);
        return pick;
    }

    private double _focusOutSince = -100;
    private uint _focusOutId;
    private const double FocusChase = 3.0;

    /// <summary>
    /// Amber Classic (owner, 18 December 2026: "Tryndamere does not use his ult when he is about to die; his ult goes to survival first";
    /// "Kayle and Zilean too"): the ultimates that keep a hero alive are kept for that and nothing else. Undying Rage on itself, Kayle's
    /// Intervention and Zilean's Chronoshift on itself or the ally in reach most in need, when that hero is struck and dying: the damage
    /// around it (the threat estimate of its spot, a turret's shots) reaches its health under 30%, or anything strikes it under 12%.
    /// </summary>
    private static readonly HashSet<string> LastStands = new(StringComparer.OrdinalIgnoreCase) { "UndyingRage", "JudicatorIntervention", "ChronoShift" };
    private const double LastStandBelow = 0.3, LastStandStruck = 0.12;

    private bool LastStand(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        var s = o.Self.Spells[Ultimate];
        if (me.Dead || o.Self.Casting || !s.Ready || s.Rank == 0 || !LastStands.Contains(s.Name) || o.Time - _slotRefused[Ultimate] < 1.0 ||
            o.Time - _slotTried[Ultimate] < 0.5)
            return false;
        bool Struck(UnitView u) => o.Enemies.Any(e => !e.Dead && e.AttackTarget == u.Id) || o.Minions.Any(m => !m.Dead && m.Team != u.Team && m.AttackTarget == u.Id) ||
            o.Structures.Any(t => !t.Dead && t.Team != u.Team && t.AttackTarget == u.Id);
        double Danger(UnitView u)
        {
            double physical = 0, magic = 0;
            foreach (var e in o.Enemies)
            {
                if (e.Dead || Distance(e.Position, u.Position) > 1100.0) continue;
                physical += 3.0 * e.AttackDamage;
                magic += 50.0 + 25.0 * e.Level + 1.2 * e.AbilityPower;
            }
            foreach (var t in o.Structures)
                if (!t.Dead && t.Team != u.Team && t.AttackTarget == u.Id) physical += 2.0 * t.AttackDamage;
            return physical * 100.0 / (100.0 + Math.Max(0.0, u.Armor)) + magic * 100.0 / (100.0 + Math.Max(0.0, u.SpellBlock));
        }
        bool Dying(UnitView u) => !u.Dead && Struck(u) &&
            (u.HealthFraction < LastStandStruck || (u.HealthFraction < LastStandBelow && Danger(u) >= u.Health));
        UnitView? saved = null;
        if (!o.Self.Buffs.Contains("UndyingRage") && Dying(me)) saved = me;
        if (!s.Name.Equals("UndyingRage", StringComparison.OrdinalIgnoreCase))
        {
            var reach = EffectiveRange(s);
            foreach (var a in o.Allies)
                if (a.Kind == UnitKind.Hero && Distance(a.Position, me.Position) <= reach + a.Radius && Dying(a) &&
                    (saved is null || a.HealthFraction < saved.HealthFraction))
                    saved = a;
        }
        if (saved is null) return false;
        acts.Add(BrainAction.Cast(Ultimate, saved.Position, saved.Id));
        _slotTried[Ultimate] = o.Time;
        Task = "last-stand";
        _summonerNotes.Add($"last-stand {s.Name} on {(saved.Id == me.Id ? "self" : saved.Champion ?? saved.Id.ToString())} hp {saved.HealthFraction:0.00}");
        return true;
    }

    /// <summary>
    /// Amber Classic (owner, 18 December 2026: "supports should not take minions and build gold items first"): it plays the support when
    /// its class is Support, or a tank (Alistar, Leona) whose lane partner is a marksman.
    /// </summary>
    private bool PlaysSupport(Observation o) =>
        o.Self.Class == ChampionClass.Support ||
        (o.Self.Class == ChampionClass.Tank && LanePartner(o) is { Class: ChampionClass.Marksman });

    /// <summary>One gold item by champion (owner's choice): engage supports Heart of Gold, AP ones Kage's Lucky Pick, healers Philosopher's Stone.</summary>
    public const int PhilosophersStone = 3096, HeartOfGold = 3132, KagesLuckyPick = 3098;
    public static int GoldItemFor(string? champion) => champion switch
    {
        "Blitzcrank" or "Taric" or "Alistar" or "Leona" => HeartOfGold,
        "Janna" or "Karma" or "Lulu" or "Zilean" => KagesLuckyPick,
        _ => PhilosophersStone,
    };

    private IReadOnlyList<int> SupportBuild(Observation o, IReadOnlyList<int> build, IBrainShop shop)
    {
        if (o.Jungler || !PlaysSupport(o)) return build;
        var gold = o.Self.Class == ChampionClass.Tank ? HeartOfGold : GoldItemFor(o.Self.Champion);
        if (shop.Cost(gold) is null) return build;
        return BrainBuilds.Cap(build.Where(item => !DoransItems.Contains(item)).Prepend(gold), shop);
    }

    /// <summary>Its lane partner (an allied laner of its lane, not a jungler) in the laning phase, or null for a solo lane.</summary>
    private UnitView? LanePartner(Observation o)
    {
        if (o.Lanes.Count != 3 || o.Jungler || !InLaningPhase(o)) return null;
        return o.Allies.FirstOrDefault(a => !a.Jungler && (a.Player && _people.TryGetValue(a.Id, out var read) && read.Lane >= 0 ? read.Lane : a.RoleLane) == o.LaneId);
    }

    /// <summary>A teammate's knowledge of a site: empty until <paramref name="until"/>, or (0) seen alive.</summary>
    public void LearnSite(int camp, double until) => _checkedUntil[camp] = until;
    private readonly Dictionary<uint, (int Lane, int Candidate, double Since)> _people = new();
    private double _useTime = -100;
    // Sundial 2026-12-17 (1600a7dd): the capture stand (dominion-policy, separation), the lane share (sr-lane-share), the jungle.
    // Amber Classic (owner, 18 December 2026, game 588): the channel starts as soon as the point is in reach (the server's 600, centre to centre,
    // ProductionGameplayDispatcher.CaptureRange), 20 inside it; a point holds its fire on a hero channeling it, so the bot is in its fire only
    // while it walks the last bit before that.
    // Amber Classic (owner, 18 December 2026: "they stand in front of the point, wait several seconds, then capture"): the bots capture by
    // UseObject, whose range is the capture spell's CastRange, 500 (ProductionGameplayDispatcher.UseObject), not the attack order's 600: from
    // 500-580 the server walked the hero in while the hand clicked it back to its spot. 480 now.
    private const double CaptureStand = 380.0, CaptureReach = 480.0, CaptureSettle = 100.0, ShareWave = 2000.0;
    private const double GankTravelLimit = 40.0;
    private const double JungleUntil = 1200.0, GankStay = 6.0, GankFollow = 1500.0, GankChase = 0.25, GankHold = 3.0, JungleIdleWait = 15.0;
    private double _gankUntil = -100, _nextGank = -100, _escapeUntil = -100, _gankStarted = -100;
    private Position2 _gankPoint, _escapeFrom;
    // Amber Classic (owner, 17 December 2026: "ganks through the river, in the fog of war, not down the middle of the lane"; "ganks top and
    // bot too"; "an option to ask them for a gank"): the brush beside the lane it walks to first, its last ganked lane, a player's request.
    private Position2? _gankEntry;
    private bool _entryDone;
    private int _lastGankLane = -1;
    private (int Lane, uint From, string Label, double Until, bool Answered)? _request;
    private const double GankReach = 5500.0, RequestReach = 2500.0, RequestWait = 40.0, EntryNear = 450.0, EntryFar = 1600.0, EntryOffLane = 400.0;
    private IReadOnlyList<IReadOnlyList<Position2>>? _brushFor;
    private Position2[] _brushCenters = [];
    // 1.0.0.150: the Twisted Treeline is map 10 (GameMaps.TwistedTreeline2012); the old one, map 4, is played too (NOT RETAIL, owner's
    // request of 20 December 2026), with the 132 line's rules for its camps (BuffCamp, FirstSpawn).
    private const int TwistedTreeline = GameMaps.TwistedTreeline2012, OldTwistedTreeline = GameMaps.TwistedTreeline, CrystalScar = GameMaps.CrystalScar;
    /// <summary>Either Twisted Treeline (map 10, or the old map 4): two lanes, three a side.</summary>
    private static bool Tt(Observation o) => GameMaps.IsTreeline(o.Map);
    /// <summary>Map3 in the mode ARAM (GameMaps.IsAram), the Proving Grounds' ARAM: the brain plays the map only then.</summary>
    private const int Aram = GameMaps.Tutorial;
    // The 1.0.0.132 shop's jungle items: Cloth Armor, Madred's Razors (Cloth Armor + Long Sword), Wriggle's Lantern (Madred's + Vampiric Scepter).
    private const int ClothArmor = 1029, MadredsRazors = 3106, WrigglesLantern = 3154, JunglerPotions = 5;
    private static readonly int[] DoransItems = [1054, 1055, 1056];

    // Season 2's other jungle path (1.0.0.132 shop): Regrowth Pendant (1007, 435) to start, Philosopher's Stone (3096: Faerie Charm +
    // Regrowth Pendant), Heart of Gold (3132: Ruby Crystal).
    private const int RegrowthPendant = 1007;
    private static readonly HashSet<string> ApJunglers = new(StringComparer.OrdinalIgnoreCase)
        { "Evelynn", "Gragas", "Diana", "Mordekaiser", "Elise", "Akali", "Kennen", "Rumble", "Fizz", "Karthus", "FiddleSticks", "Fiddlesticks" };

    /// <summary>
    /// Amber Classic (owner, 18 December 2026: "Vladimir building a Vampiric Scepter is trolling"; "AP junglers have alternatives, armour
    /// and AD items make no sense for them"; Season 2 guides): an attack-damage jungler goes Wriggle's Lantern; a tank, a mage, a support
    /// or an ability-power fighter (ApJunglers) goes one gold item of the time, by class (owner, 18 December 2026: "one of the three, not
    /// the three"): a tank Heart of Gold (Cloth Armor to start), the others Philosopher's Stone (Regrowth Pendant to start, its component).
    /// </summary>
    private static int JungleGold(Observation o) => o.Self.Class == ChampionClass.Tank ? HeartOfGold : PhilosophersStone;

    private static bool ApJungle(Observation o) =>
        o.Self.Class is ChampionClass.Tank or ChampionClass.Mage or ChampionClass.Support || ApJunglers.Contains(o.Self.Champion);

    /// <summary>A jungler's build: its jungle items first (Wriggle's Lantern, or one gold item), then its build without the Doran's lane starter.</summary>
    private static IReadOnlyList<int> JunglerBuild(Observation o, IReadOnlyList<int> build, IBrainShop shop)
    {
        if (!o.Jungler) return build;
        int[] first = ApJungle(o)
            ? new[] { JungleGold(o) }.Where(item => shop.Cost(item) is not null).ToArray()
            : shop.Cost(WrigglesLantern) is not null ? [WrigglesLantern] : shop.Cost(MadredsRazors) is not null ? [MadredsRazors] : [];
        // Its own start is bought apart (Cloth Armor or Regrowth Pendant): no starting item of the list, nor a component of its jungle item
        // (Vladimir's list opens with the Regrowth Pendant his Philosopher's Stone is built from).
        var parts = first.SelectMany(item => AllParts(item, shop)).ToHashSet();
        var rest = build.Where(item => !first.Contains(item) && !BrainBuilds.IsStarter(item, shop) && !parts.Contains(item) && item != WrigglesLantern &&
            (!ApJungle(o) || item is not (PhilosophersStone or HeartOfGold)));
        return BrainBuilds.Cap(first.Concat(rest), shop);
    }

    private static IEnumerable<int> AllParts(int item, IBrainShop shop)
    {
        var stack = new Stack<int>(shop.Components(item));
        while (stack.Count > 0)
        {
            var part = stack.Pop();
            yield return part;
            foreach (var sub in shop.Components(part)) stack.Push(sub);
        }
    }

    // Per decision.
    private readonly double[] _scores = new double[6];
    private uint _tradeTarget, _allinTarget, _pushTarget;
    // Amber Classic (game 610): the hero under its own turret it turns on this decision (TurnOn), or 0.
    private uint _turnOn;
    // Amber Classic (owner, 17 December 2026, game 578 at 2:05: Karma and Sivir chased Caitlyn to her turret, stopping and starting again
    // every 0.1 s for 8 s, and Karma died on the way back): a hero whose chase was stopped is not chased again for a few seconds.
    private readonly Dictionary<uint, double> _chaseOff = new();
    private const double ChaseOff = 4.0;
    private readonly bool[] _upgradeRefused = new bool[4];

    /// <param name="seed">Its temper's seed (Sundial: one draw of the game's generator at the brain's making); any fixed value.</param>
    /// <param name="style">The match's draw for its <see cref="Style"/> (default: its seed), and the class of its champion.</param>
    public UtilityBrain(uint seed = 0, BotTuning? tuning = null, uint? style = null, ChampionClass? kind = null)
    {
        _seed = seed;
        Tuning = tuning ?? BotTuning.Normal;
        StyleSeed = style ?? seed;
        Style = BotStyle.For(Tuning, StyleSeed, kind);
        if (Style is not null) Tuning = Style.Lean(Tuning);
    }

    /// <summary>The fight policy's numbers (BotTuning's profile for this seat).</summary>
    public BotTuning Tuning { get; }

    public string Task { get; private set; } = "none";

    // NOT RETAIL (Amber Classic, owner 17 December 2026: "faire en sorte que les bots communiquent par écrit"): its team chat calls of
    // this decision (BrainSeats sends them as the seat's), each key at most once a minute and one line every 5 s.
    private readonly List<string> _said = new();
    private readonly List<string> _saidKeys = new();
    /// <summary>What each line of <see cref="Said"/> is about: its team's voice decides by it (<see cref="TeamVoice.RankOf"/>).</summary>
    public IReadOnlyList<string> SaidKeys => _saidKeys;
    private readonly Dictionary<string, double> _saidAt = new();
    private double _lastSaid = -100;
    public IReadOnlyList<string> Said => _said;
    private readonly List<bool> _saidUrgent = new();
    /// <summary>Per line of <see cref="Said"/>: an answer to a player, a focus or a defence call (never held back by the team's pace).</summary>
    public IReadOnlyList<bool> SaidUrgent => _saidUrgent;
    // Amber Classic (owner, 18 December 2026: "log each summoner spell"): this decision's summoner casts, for the report's Steps.
    private readonly List<string> _summonerNotes = new();
    public IReadOnlyList<string> SummonerNotes => _summonerNotes;
    /// <summary>The rule behind the retreat score of the last decision (bots-report Steps "why retreat: ..."), empty when none.</summary>
    public string RetreatWhy { get; private set; } = "";

    private void Say(Observation o, string key, string fr, string en, double again = 60.0)
    {
        var language = Tuning.Chat.Trim().ToLowerInvariant();
        // An answer to a player (a request, a call-off) is never held back by the gap between its own lines.
        var answer = key.StartsWith("request", StringComparison.Ordinal) || key == "cancel";
        if (language is not ("fr" or "en") || (!answer && o.Time - _lastSaid < 5.0)) return;
        if (_saidAt.TryGetValue(key, out var at) && o.Time - at < again) return;
        _saidAt[key] = o.Time;
        _lastSaid = o.Time;
        _said.Add(language == "en" ? en : fr);
        _saidKeys.Add(key);
        _saidUrgent.Add(answer || key.StartsWith("focus", StringComparison.Ordinal) || key.StartsWith("plan-defend", StringComparison.Ordinal));
    }

    /// <summary>Its character, fixed for the game by its seed: 0 calm, 1 teasing, 2 chatty (owner, 17 December 2026: "varied by bot").</summary>
    public int Character => (int)(_seed % 3);

    private static readonly Dictionary<string, string[][]> Lines = new()
    {
        // Per kind: calm, teasing, chatty (English); the French set after them.
        ["thanks"] = [["ty", "thx"], ["ty ;)", "I know", "thx"], ["thanks!", "ty :)", "thank you!"],
                      ["merci", "mci"], ["merci ;)", "je sais"], ["merci !", "merci :)"]],
        // Only the answer to a person's own "gg". What speaks of the whole game waits for its end ("gg-end").
        ["gg"] = [["gg"], ["gg", "gg ;)"], ["gg wp!", "ggwp"],
                  ["gg"], ["gg", "gg ;)"], ["gg wp !", "ggwp"]],
        ["gg-end"] = [["gg"], ["gg", "gg, next time"], ["gg wp!", "ggwp", "gg, fun game"],
                      ["gg"], ["gg", "gg ;)"], ["gg wp !", "gg, bien joue"]],
        // Owner, 22 December 2026 ("the Heimerdinger bot says gg for nothing"): a kill is no "gg", which ends a game.
        ["taunt"] = [["sorry", "unlucky"], ["too slow", "nice try", "thanks for the gold", "not today", "see you in a bit"],
                     ["got you!", "that was fun"],
                     ["dsl", "pas de chance"], ["trop lent", "bien tente", "merci pour l'or", "pas aujourd'hui"], ["eu !", "pas mal"]],
        // The same kill, by one that came out of it nearly dead: "close one" after a kill in full health meant nothing.
        ["taunt-close"] = [["close one", "sorry"], ["nice try", "not today"], ["close one", "almost had me"],
                           ["c'etait juste", "dsl"], ["bien tente", "pas aujourd'hui"], ["c'etait serre", "tu m'as presque eu"]],
    };

    /// <summary>
    /// Amber Classic (owner, 17 December 2026: "Singed never turns his poison on; check the toggles", then "he slowed the minions with his W"):
    /// the 1.0.0.132 toggles, by spell, with the buff that shows them on: the brain switches them itself (CastSpells leaves them alone).
    /// </summary>
    private static readonly Dictionary<string, string> ToggleSpells = new(StringComparer.Ordinal)
    {
        ["PoisonTrail"] = "PoisonTrail", ["AuraofDespair"] = "AuraofDespair", ["Defile"] = "Defile", ["BurningAgony"] = "BurningAgony",
        ["SwainMetamorphism"] = "SwainMetamorphism", ["FrostShot"] = "FrostShot", ["VorpalSpikes"] = "VorpalSpikes",
        // Amber Classic (bots-report review: Maokai never cast his ultimate in 27 minutes): Vengeful Maelstrom is a toggle (the slot shows
        // MaokaiDrain3Toggle while it is on). Reconstruction: the buff that marks it on is assumed to carry the spell's own name.
        ["MaokaiDrain3"] = "MaokaiDrain3", ["MaokaiDrain3Toggle"] = "MaokaiDrain3",
        // Amber Classic (bots-report review, 18 December 2026: Sion cast his E 654 times in 22 minutes, game 590): Enrage is a toggle
        // (SpellToggleSlot, its buff named after the script) that costs health on each attack.
        ["Enrage"] = "Enrage",
        // Owner, 23 December 2026 (spell check of every robot): Blood Scent is a toggle too (BloodScent.luaobj adds or removes
        // BloodScent_internal); cast as a self buff it went off about as often as on.
        ["BloodScent"] = "BloodScent_internal",
    };

    /// <summary>
    /// Amber Classic (bots-report review, 18 December 2026: Anivia's R about once a minute, on and off): spells whose second cast ends what
    /// the first started while their buff (named after the script) runs: Glacial Storm (recast ends the storm), Cataclysm (collapses
    /// the arena), Powerball (stops the roll). No recast while it runs; Glacial Storm is ended by Toggle when no champion is near.
    /// </summary>
    private static readonly HashSet<string> RunningSpells = new(StringComparer.Ordinal) { "GlacialStorm", "JarvanIVCataclysm", "PowerBall" };

    /// <summary>Ground spells that only hold or slow (no damage): never thrown at a wave.</summary>
    private static readonly HashSet<string> NoFarm = new(StringComparer.Ordinal)
    {
        "MegaAdhesive", "Crystallize", "KarthusWallOfPain", "TrundleCircle", "VeigarEventHorizon", "CaitlynYordleTrap", "Bushwhack", "BantamTrap",
    };

    private readonly Dictionary<string, double> _toggleWanted = new(), _toggledAt = new();

    /// <summary>
    /// Switches a toggle on near what it is for (an enemy hero in reach, or a wave or camp it is farming), and off two seconds after there is
    /// nothing for it or when its mana (Dr. Mundo's health) runs short; one switch a second at most.
    /// </summary>
    private void Toggle(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        if (me.Dead || o.Self.Casting) return;
        // Glacial Storm is turned on by CastSpells (a ground cast) and off here: no enemy champion within 1100 for 2 s, or under 10% mana.
        foreach (var storm in o.Self.Spells)
        {
            if (storm.Name != "GlacialStorm" || !o.Self.Buffs.Contains("GlacialStorm")) continue;
            if (o.Enemies.Any(e => !e.Dead && e.Kind == UnitKind.Hero && Distance(e.Position, me.Position) < 1100.0)) _toggleWanted["GlacialStorm"] = o.Time;
            var idle = o.Time - (_toggleWanted.TryGetValue("GlacialStorm", out var seen) ? seen : -100.0);
            var stormMana = me.MaxMana > 0.0 ? me.Mana / me.MaxMana : 1.0;
            if ((idle > 2.0 || stormMana < 0.1) && o.Time - (_toggledAt.TryGetValue("GlacialStorm", out var off) ? off : -100.0) >= 1.0)
            {
                _toggledAt["GlacialStorm"] = o.Time;
                acts.Add(BrainAction.Cast(storm.Slot, me.Position, me.Id));
                return;
            }
        }
        // Locus of Power roots Xerath until it ends or he presses it again: pressed again once no enemy champion is within 1600 for 1 s.
        if (Tuning.CastSense && !Tuning.Gen1)
            foreach (var locus in o.Self.Spells)
            {
                if (locus.Name != LocusLeave || !locus.Ready) continue;
                if (o.Enemies.Any(e => !e.Dead && e.Kind == UnitKind.Hero && Distance(e.Position, me.Position) < 1600.0)) _toggleWanted[LocusLeave] = o.Time;
                if (o.Time - (_toggleWanted.TryGetValue(LocusLeave, out var seen) ? seen : -100.0) >= 1.0 &&
                    o.Time - (_toggledAt.TryGetValue(LocusLeave, out var off) ? off : -100.0) >= 1.0)
                {
                    _toggledAt[LocusLeave] = o.Time;
                    acts.Add(BrainAction.Cast(locus.Slot, me.Position, me.Id));
                    return;
                }
            }
        var mana = me.MaxMana > 0.0 ? me.Mana / me.MaxMana : 1.0;
        var hp = me.HealthFraction;
        int Units(double radius) => o.Minions.Count(m => !m.Dead && m.Team != me.Team && Distance(m.Position, me.Position) < radius) +
            o.Monsters.Count(m => !m.Dead && m.Targetable && Distance(m.Position, me.Position) < radius);
        bool Hero(double radius) => o.Enemies.Any(e => !e.Dead && e.Targetable && Distance(e.Position, me.Position) < radius);
        foreach (var s in o.Self.Spells)
        {
            if (s.Rank == 0 || !Toggles(s.Name, out var buff)) continue;
            var on = o.Self.Buffs.Contains(buff) || s.Name.EndsWith("Toggle", StringComparison.Ordinal);
            var want = s.Name switch
            {
                "PoisonTrail" => mana >= 0.15 && (Hero(650.0) || (mana >= 0.4 && Units(450.0) >= 2) ||
                    (_option == Option.Retreat && Hero(900.0))),
                "AuraofDespair" => mana >= 0.2 && (Hero(450.0) || Units(350.0) >= 3),
                "Defile" => mana >= 0.25 && (Hero(500.0) || Units(425.0) >= 3),
                "BurningAgony" => hp >= 0.4 && (Hero(450.0) || Units(350.0) >= 3),
                "SwainMetamorphism" => on ? SwainKeeps(o, s, me) && Hero(950.0) : mana >= 0.4 && Hero(700.0),
                "FrostShot" => mana >= 0.3 && Enemy(o, _focus) is { Kind: UnitKind.Hero } f &&
                    Distance(f.Position, me.Position) <= me.AttackRange + me.Radius + f.Radius + 200.0,
                "VorpalSpikes" => Hero(900.0) || Units(me.AttackRange + 200.0) >= 1,
                "MaokaiDrain3" or "MaokaiDrain3Toggle" => mana >= 0.15 && Hero(475.0) && (_option is Option.Allin or Option.Trade || hp < 0.6),
                // No cost: on once learned, and left on.
                "BloodScent" => true,
                "Enrage" => hp >= 0.35 && (Hero(me.AttackRange + 300.0) || Units(me.AttackRange + 150.0) >= 1),
                _ => false,
            };
            if (want) _toggleWanted[s.Name] = o.Time;
            var since = _toggleWanted.TryGetValue(s.Name, out var t) ? o.Time - t : double.MaxValue;
            var swainShort = s.Name == "SwainMetamorphism" && on && !SwainKeeps(o, s, me);
            var flip = on ? !want && (since > 2.0 || mana < 0.1 || swainShort || (s.Name == "BurningAgony" && hp < 0.4)) : want && s.Ready;
            if (!flip || o.Time - (_toggledAt.TryGetValue(s.Name, out var last) ? last : -100.0) < 1.0) continue;
            _toggledAt[s.Name] = o.Time;
            acts.Add(BrainAction.Cast(s.Slot, me.Position, me.Id));
            return;
        }
    }

    /// <summary>A turret's shot as it reads it (BotTuning.Gen1: no armor pierced).</summary>
    private double TurretShot(UnitView turret, double armor) => MinimalBrain.TurretShot(turret, armor, !Tuning.Gen1);

    /// <summary>The spell is a toggle to it (BotTuning.Gen1: Blood Scent is not).</summary>
    private bool Toggles(string spell, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? buff)
    {
        if (ToggleSpells.TryGetValue(spell, out buff) && !(Tuning.Gen1 && spell.Equals("BloodScent", StringComparison.OrdinalIgnoreCase))) return true;
        buff = null;
        return false;
    }

    private const string LocusLeave = "XerathLocusOfPowerToggle";

    private double _swainOnSince = -1.0;

    /// <summary>
    /// Amber Classic (owner, 18 December 2026: "growing mana costs, Swain R"): Ravenous Flock drains ManaCost a second, and the drain grows by
    /// ManaCostInc each second (1.0.0.132 SwainMetamorphism.luaobj: 30/32/34, +5/7/9). It stays on while the mana holds the next three
    /// seconds of drain (the script ends it when the mana runs short, and its cooldown starts then).
    /// </summary>
    private bool SwainKeeps(Observation o, SpellView s, UnitView me)
    {
        if (!o.Self.Buffs.Contains("SwainMetamorphism")) { _swainOnSince = -1.0; return false; }
        if (_swainOnSince < 0.0) _swainOnSince = o.Time;
        var rank = Math.Clamp(s.Rank, 1, 3);
        var drain = new[] { 30.0, 32.0, 34.0 }[rank - 1] + new[] { 5.0, 7.0, 9.0 }[rank - 1] * Math.Floor(o.Time - _swainOnSince);
        var growth = new[] { 5.0, 7.0, 9.0 }[rank - 1];
        return me.Mana >= 3.0 * drain + 3.0 * growth;
    }

    // Side steps: each shot judged once (dodge or not, by its profile's chance), the step under way.
    private readonly Dictionary<uint, bool> _shotJudged = new();
    private Position2 _dodgeTo;
    private double _dodgeUntil = -100;

    /// <summary>
    /// Amber Classic (owner, 17 December 2026: "side-step skillshots instead of taking them"): a line missile whose path passes within its
    /// half width (plus its body) of the bot, arriving after its reaction time and in time to step out, is side-stepped (perpendicular to
    /// the shot, on the side it already stands) with its profile's chance, once per shot.
    /// </summary>
    // Amber Classic (owner's choice 3): per bot, the shots that would have hit it, the side steps sent, and the shots it took (an estimate:
    // a shot that left the view while its head could have reached the bot inside the contact width, or passed it with the bot inside).
    public int ShotsThreatening { get; private set; }
    public int DodgesSent { get; private set; }
    public int ShotsTaken { get; private set; }
    private readonly Dictionary<uint, (double Side, double Along, double Contact, double Speed, double Time)> _threats = new();

    private void TrackShots(Observation o)
    {
        var me = o.Self.Unit;
        var seen = new HashSet<uint>();
        foreach (var shot in o.Shots)
        {
            seen.Add(shot.Id);
            var (dx, dz) = (shot.Direction.X, shot.Direction.Z);
            var norm = Math.Sqrt(dx * dx + dz * dz);
            if (norm < 1e-6 || me.Dead) continue;
            (dx, dz) = (dx / norm, dz / norm);
            var (rx, rz) = (me.Position.X - shot.Position.X, me.Position.Z - shot.Position.Z);
            var along = rx * dx + rz * dz;
            var side = rx * -dz + rz * dx;
            var contact = shot.Width + me.Radius;
            if (_threats.TryGetValue(shot.Id, out var was))
            {
                if (along <= 0.0)
                {
                    if (Math.Abs(side) < contact || Math.Abs(was.Side) < was.Contact && was.Along <= was.Speed * (o.Time - was.Time) + me.Radius)
                        ShotsTaken++;
                    _threats.Remove(shot.Id);
                }
                else _threats[shot.Id] = (side, along, contact, shot.Speed, o.Time);
                continue;
            }
            if (along > 0.0 && along <= shot.RangeLeft + me.Radius && Math.Abs(side) < contact)
            {
                ShotsThreatening++;
                _threats[shot.Id] = (side, along, contact, shot.Speed, o.Time);
            }
        }
        foreach (var id in _threats.Keys.Where(id => !seen.Contains(id)).ToList())
        {
            var was = _threats[id];
            if (!me.Dead && Math.Abs(was.Side) < was.Contact && was.Along <= was.Speed * (o.Time - was.Time) + me.Radius + 50.0) ShotsTaken++;
            _threats.Remove(id);
        }
    }

    private bool Dodge(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        TrackShots(o);
        if (me.Dead || o.Self.Casting || me.MoveSpeed <= 0.0) return false;
        if (o.Time < _dodgeUntil)
        {
            Move(o, _dodgeTo, acts, avoidTurrets: false);
            Task = "dodge";
            return true;
        }
        foreach (var shot in o.Shots)
        {
            var (dx, dz) = (shot.Direction.X, shot.Direction.Z);
            var norm = Math.Sqrt(dx * dx + dz * dz);
            if (norm < 1e-6) continue;
            (dx, dz) = (dx / norm, dz / norm);
            var (rx, rz) = (me.Position.X - shot.Position.X, me.Position.Z - shot.Position.Z);
            var along = rx * dx + rz * dz;
            if (along <= 0.0 || along > shot.RangeLeft + me.Radius) continue;
            var side = rx * -dz + rz * dx;   // signed distance off the path
            // Amber Classic (owner's choice 1): the engine's contact is LineWidth + the unit's radius (BbLineMissile), not half the width.
            var clear = shot.Width + me.Radius + 25.0;
            if (Math.Abs(side) >= clear) continue;
            var arrives = shot.Delay + along / shot.Speed;
            var step = clear - Math.Abs(side) + 40.0;
            // Amber Classic (owner: "dodge for real"): it tries whenever it can react before the hit, even when it cannot clear the whole width.
            if (arrives < Tuning.DodgeReaction + 0.05) continue;
            if (!_shotJudged.TryGetValue(shot.Id, out var tries))
            {
                var mixed = unchecked((shot.Id ^ (_seed * 0x9E3779B9u)) * 2654435761u);
                var roll = ((mixed >> 16) ^ (mixed & 0xFFFF)) % 1000u / 1000.0;
                _shotJudged[shot.Id] = tries = roll < Tuning.DodgeChance;
                if (_shotJudged.Count > 256) _shotJudged.Clear();
            }
            if (!tries) continue;
            var sign = side >= 0.0 ? 1.0 : -1.0;
            if (Math.Abs(side) < 1.0) sign = ((-dz) * (o.OwnFountain.X - me.Position.X) + dx * (o.OwnFountain.Z - me.Position.Z)) >= 0.0 ? 1.0 : -1.0;
            _dodgeTo = new Position2(me.Position.X - dz * sign * step, me.Position.Z + dx * sign * step);
            _dodgeUntil = o.Time + step / me.MoveSpeed + 0.05;
            var sent = acts.Count;
            Go(o, _dodgeTo, acts, avoidTurrets: false, force: true);
            if (acts.Count > sent) DodgesSent++;
            Task = "dodge";
            return true;
        }
        return false;
    }

    /// <summary>A line of <paramref name="kind"/> (thanks, gg, taunt) in its character and chat language; null when its chat is off.</summary>
    public string? Line(string kind, int turn)
    {
        var language = Tuning.Chat.Trim().ToLowerInvariant();
        if (language is not ("fr" or "en") || !Lines.TryGetValue(kind, out var sets)) return null;
        var set = sets[Character + (language == "fr" ? 3 : 0)];
        return set[(int)((turn + _seed) % (uint)set.Length)];
    }

    private static string Pretty(string? champion) => champion switch
    {
        null or "" => "",
        "LeeSin" => "Lee Sin", "MasterYi" => "Master Yi", "XinZhao" => "Xin Zhao", "TwistedFate" => "Twisted Fate", "MissFortune" => "Miss Fortune",
        "DrMundo" => "Dr. Mundo", "JarvanIV" => "Jarvan IV", "MonkeyKing" => "Wukong", "Chogath" => "Cho'Gath", "Kogmaw" => "Kog'Maw",
        "KogMaw" => "Kog'Maw", "FiddleSticks" => "Fiddlesticks", "Khazix" => "Kha'Zix",
        _ => champion,
    };

    private bool SetTask(string task)
    {
        Task = task;
        return true;
    }

    /// <summary>The utility brain's own decision (Sundial's UtilityBrain::decide); <see cref="Decide"/> plays it through the hand.</summary>
    private void Think(Observation o, List<BrainAction> acts)
    {
        o.PersonThreat = Tuning.PersonThreat;
        o.PersonBurst = Tuning.PersonBurst;
        if (!Tuning.CastSense)
            foreach (var u in o.Enemies.Concat(o.Allies).Append(o.Self.Unit)) (u.UndyingFor, u.InvulnerableFor, u.RevivesFor, u.Stasis) = (0.0, 0.0, 0.0, false);
        Mistakes(o);
        if (Minded(o)) o.Mind!.See(o);
        _crash = CrashWanted(o) || (Shoving(o) && (!o.Self.UsesMana || o.Self.Unit.Mana >= 0.3 * o.Self.Unit.MaxMana));
        CloseEngagement(o);
        _tether = null;
        _said.Clear();
        _saidKeys.Clear();
        _saidUrgent.Clear();
        _summonerNotes.Clear();
        _marks.Clear();
        _events.Clear();
        Playbook(o);
        DriveClone(o, acts);
        if (_cancelled)
        {
            _cancelled = false;
            Say(o, "cancel", "Ok, je retourne jungle", "ok, back to jungle", 10.0);
        }
        Array.Clear(_upgradeRefused);
        foreach (var r in o.Results)
        {
            if (r.Accepted) continue;
            switch (r.Action.Kind)
            {
                case BrainActionKind.Buy: _itemRefused[r.Action.Item] = o.Time; break;
                case BrainActionKind.Cast when r.Action.Slot < 4: _slotRefused[r.Action.Slot] = o.Time; break;
                case BrainActionKind.Upgrade: _upgradeRefused[r.Action.Slot & 3] = true; break;
                case BrainActionKind.Evolve: _evolveRefused = o.Time; break;
                case BrainActionKind.Move or BrainActionKind.Attack: _goal = null; _attacking = 0; break;
            }
        }
        var me = o.Self.Unit;
        HoldTurret(o);
        Learn(o, acts);
        EvolveSpell(o, acts);
        Shop(o, acts);
        if (o.Lane.Count < 2) { Task = "no-lane"; return; }
        Route(o);
        CoverTwoLanes(o);
        UpdatePlan(o);
        RememberBrush(o);
        if (o.Self.Zombie && !me.Dead) { Zombie(o, acts); return; }
        // A channel runs to its end: no order (each would stop it), unless it is about to die.
        if (o.Self.Channeling && !me.Dead && me.HealthFraction >= 0.15)
        {
            Task = "channel";
            return;
        }
        if (LastStand(o, acts)) return;
        if (Rage(o, acts)) return;
        if (!Untouchable(o) && EscapeCast(o, acts)) return;
        if (SpellShieldUp(o, acts)) return;
        if (GlobalUltimate(o, acts)) return;
        if (Interrupt(o, acts)) return;
        if (Mantra(o, acts)) return;
        if (GiveMana(o, acts)) return;
        if (Dodge(o, acts)) return;
        Toggle(o, acts);
        if (PlaceWard(o, acts)) return;
        WatchMissing(o);
        if (LeaveBoss(o, acts)) return;
        if (Turrets(o, acts)) return;
        if (Skyfall(o, acts)) return;
        if (Paranoia(o, acts)) return;
        var rift = o.Lanes.Count == 3;
        // Sundial server.bot.utility.sr-chase: a chase of a hero out of reach into its fountain or turret cover is stopped.
        if (rift && !me.Dead && !o.Self.Casting && Enemy(o, me.AttackTarget) is { } chased && !Dive(o, chased) &&
            Distance(me.Position, chased.Position) > me.AttackRange + me.Radius + chased.Radius &&
            (Distance(chased.Position, o.EnemyFountain) < 1500.0 || UnderEnemyTurret(o, chased.Position, TurretMargin) ||
             UnderEnemyTurret(o, me.Position, TurretMargin)))
        {
            acts.Add(BrainAction.Stop(me.Position));
            _attacking = 0;
            _goal = null;
            _chaseOff[chased.Id] = o.Time + ChaseOff;
            if (_allinTarget == chased.Id) _allinTarget = 0;
            if (_tradeTarget == chased.Id) _tradeTarget = 0;
            if (_option is Option.Allin or Option.Trade) _option = Option.Group;
            Task = "chase-stop";
            return;
        }
        // Sundial server.bot.utility.sr-defense: its lane turret under a hero's attack is held from behind, or given up for home.
        Position2? post = null;
        var withdraw = false;
        if (rift && !me.Dead)
            foreach (var t in o.Structures)
            {
                if (t.Kind != UnitKind.Turret || t.Team != me.Team || t.Dead || t.RoleLane != o.LaneId || Distance(t.Position, me.Position) > 1600.0)
                    continue;
                bool Nearby(UnitView u) => !u.Dead && Distance(u.Position, t.Position) < 1400.0;
                if (!o.Enemies.Any(e => Nearby(e) && e.AttackTarget == t.Id)) continue;
                var spot = Toward(t.Position, o.OwnFountain, t.Radius + me.Radius + 40.0);
                post = spot;
                // Amber Classic (owner, 18 December 2026, game 608 at 22 min: Galio, Talon and Yorick walked to their mid T3 under four
                // enemies, recalled at full health, came back and recalled again for a minute): the allies on their way (within 3500,
                // not recalling) count too.
                bool Coming(UnitView u) => !u.Dead && !u.Recalling && Distance(u.Position, t.Position) < 3500.0;
                withdraw = me.HealthFraction < 0.4 || o.Enemies.Count(Nearby) > 2 + o.Allies.Count(Coming) ||
                    (me.HealthFraction < 0.6 && Threat(o, spot, 0) >= 1.3 * me.Health);
                break;
            }
        if (me.Dead)
        {
            // Amber Classic (owner, 18 December 2026): Revive (SummonerRevive) when the wait is long enough to be worth its cooldown.
            if (o.Self.RespawnIn > ReviveAfter && o.Self.Summoners.FirstOrDefault(s => s.Ready && s.Name == "SummonerRevive") is { } revive &&
                o.Time - _summonerTried[revive.Slot] >= 1.0)
            {
                acts.Add(new BrainAction(BrainActionKind.Summoner, revive.Slot, me.Id, me.Position, me.Position));
                _summonerTried[revive.Slot] = o.Time;
                _summonerNotes.Add($"SummonerRevive respawn-in {o.Self.RespawnIn:0}");
                Task = "SummonerRevive";
                return;
            }
        }
        // Amber Classic (game 610): the walk home of a hurt bot (Sustain) gives way to a hero it kills now under its own turret (TurnOn).
        if ((me.Dead || (TurnOn(o) is null && !Untouchable(o))) && Sustain(o, acts, withdraw)) return;
        if (me.Dead)
        {
            Task = "dead";
            _progressTime = o.Time;
            _progressAnchor = me.Position;
            _option = Option.Group;
            _goal = null;
            _attacking = 0;
            return;
        }
        if (o.Self.CanShop && acts.Any(a => a.Kind == BrainActionKind.Buy)) { Task = "shop"; return; }
        if (ImpaleDrag(o, acts)) return;
        if (CatchAxe(o, acts)) return;
        if (AnswerIntruder(o, acts)) return;
        // A stationary, idle bot recovers with a short step back along its lane (casts, wind-ups and crowd control excepted).
        // Sundial server.bot.utility.sr-footwork and roster-hints (RiotZed 1c064842..4ad76616): on the Rift, small shifts at a deep hold (past
        // 55% of the route, no enemy within 1100, no turret on it) are no progress (100 units, recovery after 4 s); at a held turret edge
        // the radius is 60 to catch small corrections; a Rift laner's recovery step is 600 toward its fountain, not 3% of the lane.
        var riftLaner = o.Lanes.Count == 3 && !Tt(o) && !(o.Jungler && o.Time < JungleUntil);
        var deepHold = riftLaner && _option is Option.Group or Option.Farm && me.AttackTarget == 0 && Progress(o, me.Position) > 0.55 &&
            !MinimalBrain.TurretTargetsMe(o) && !o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 1100.0);
        if (_recoverUntil > 0)
        {
            if (deepHold && o.Time < _recoverUntil && me.Path.Count > 0 && !me.Dead && !me.Immobile && !me.Recalling && !o.Self.Casting &&
                !o.Self.AttackWindup) return;
            _recoverUntil = -100;
        }
        var shift = deepHold ? 100.0 : _turretHeld != 0 && riftLaner ? 60.0 : 20.0;
        if (_progressTime < 0 || Distance(me.Position, _progressAnchor) > shift || o.Self.Casting || o.Self.AttackWindup ||
            me.Immobile || o.Self.CanShop)
        {
            _progressAnchor = me.Position;
            _progressTime = o.Time;
        }
        if (riftLaner && SidestepBlocker(o, acts)) return;
        // Amber Classic (owner, 21 December 2026, Twisted Treeline game c3061fb9 at 2:30: the Chaos Darius stood 40 s in a dead end at
        // (3532, 10313), "mobbed" and retreating, and died there): the planner plans around units, so with the way out filled by enemy
        // minions every retreat order came back as a one-point stop. A retreating bot that has not moved for 2.5 s with an enemy in reach
        // fights its way out instead of repeating the order.
        if (_option == Option.Retreat && o.Time > 30.0 && o.Time - _progressTime > 2.5 && !o.Self.Casting && !me.Immobile &&
            o.Enemies.Concat(o.Minions.Where(m => m.Team != me.Team)).Where(e => !e.Dead && e.Targetable && Distance(e.Position, me.Position) < 700.0)
                .OrderBy(e => Distance(e.Position, me.Position)).FirstOrDefault() is { } cornering)
        {
            Orbwalk(o, cornering, acts);
            Task = "cornered";
            return;
        }
        // Waiting at a camp or a pit (a jungle trip, an objective) is no stall.
        else if (o.Time > 60.0 && o.Time - _progressTime > (deepHold ? 4.0 : 8.0) && _camp == 0 && !(o.Jungler && o.Time < JungleUntil) && _altar < 0)
        {
            if (deepHold) _recoverUntil = o.Time + 1.5;
            Task = "unstick";
            _goal = null;
            _attacking = 0;
            // Amber Classic (owner, 18 December 2026, game 608 at 26-28 min: Galio stood a minute in the middle of the enemy base, alone,
            // waiting; the step back along the lane did not move him): stuck on the enemy's half with no teammate within 2000 and none of its
            // minions within 1500, it walks back toward its fountain (2500, by the path) and the group spot stays there for 10 s.
            if (o.Lanes.Count == 3 && Distance(me.Position, o.EnemyFountain) < Distance(me.Position, o.OwnFountain) &&
                !o.Allies.Any(a => !a.Dead && Distance(a.Position, me.Position) < 2000.0) &&
                !o.Minions.Any(m => m.Team == me.Team && !m.Dead && Distance(m.Position, me.Position) < 1500.0))
            {
                _backOffPoint = Toward(me.Position, o.OwnFountain, 2500.0);
                _backOffUntil = o.Time + 10.0;
                Move(o, _backOffPoint, acts, avoidTurrets: false);
                Task = "back-off";
            }
            else if (riftLaner) Move(o, Toward(me.Position, o.OwnFountain, 600.0), acts);
            else MoveOnLane(o, LanePoint(o, Math.Max(0.0, Progress(o, me.Position) - 0.03)), acts);
            _progressTime = o.Time;
            return;
        }

        // Sundial server.bot.utility.dominion-policy: with no enemy hero within 900 it walks to its capture point and channels it
        // (a use every second at most, from 450); otherwise it fights as on a lane.
        var threatened = o.Enemies.Any(e => !e.Dead && Distance(me.Position, e.Position) < 900.0);
        // Amber Classic (owner, 18 December 2026: pings, on the Crystal Scar too): a person's ping takes the two nearest bots there.
        if (o.Map == CrystalScar && !o.Self.Casting && Heed(o, acts)) return;
        // NOT SUNDIAL (this port's rule): on the Crystal Scar a hurt bot with no enemy hero near takes a health relic within 1500.
        if (o.Map is CrystalScar or Aram && !o.Self.Casting && (Brawls(o) ? AbyssRelic(o) : WantsRelic(o, threatened)) is { } relic)
        {
            Task = "relic";
            Move(o, relic.Position, acts);
            return;
        }
        if (ShootsBrush(o, acts)) return;
        if (o.Map == CrystalScar && Minded(o))
        {
            if (!GoesIntoBrush && PlayPoint(o, acts)) return;
        }
        else if (o.Map == CrystalScar && o.Capture != 0)
        {
            if (o.Self.Casting)
            {
                // Sundial (1600a7dd): an enemy hero coming within 900 breaks off its capture channel, and it fights. Amber Classic (owner,
                // 18 December 2026: "with several of them, one can keep capturing while the other defends"): not while teammates covering it
                // match the enemies there and none of those strikes it.
                if (threatened && o.Time - _useTime < 12.0 && !Covered(o))
                {
                    acts.Add(BrainAction.Stop(me.Position));
                    _useTime = -100;
                }
                Task = "capture";
                return;
            }
            if (!threatened || CapturesUnderCover(o))
            {
                Task = "capture";
                // It channels from its own spot on the point's edge, on its side, 300 from every living ally, within 450.
                var stand = Apart(o, Toward(o.CaptureAt, me.Position, CaptureStand));
                if (Distance(stand, o.CaptureAt) > CaptureReach) stand = Toward(o.CaptureAt, stand, CaptureReach);
                if (Distance(me.Position, o.CaptureAt) > 1000.0)
                {
                    var off = Apart(o, me.Position);
                    stand = new Position2(stand.X + off.X - me.Position.X, stand.Z + off.Z - me.Position.Z);
                }
                // Amber Classic (owner, 17 December 2026: "the bots walk too close to the point's turret and take a shot before they even
                // try"): it channels as soon as it is in reach of the point, not once settled on its spot (the spot moves with its allies).
                if (Distance(me.Position, o.CaptureAt) <= CaptureReach - 10.0)
                {
                    if (o.Time - _useTime >= 1.0)
                    {
                        acts.Add(BrainAction.Use(o.Capture, o.CaptureAt));
                        _useTime = o.Time;
                    }
                }
                // The point it takes is the turret it walks under.
                else Move(o, stand, acts, avoidTurrets: false);
                return;
            }
        }
        // Sundial server.bot.utility.sr-pit / sr-contest / tt-policy: Dragon and Baron trips (not off an all-in on a hero still in reach).
        uint contest = 0;
        var chasing = _option == Option.Allin && Enemy(o, _focus) is { } prey && Distance(me.Position, prey.Position) < 1200.0 || GoesIntoBrush;
        if (SetupBoxes(o, acts)) return;
        // Amber Classic: the Twisted Treeline's Shadow Altars (UtilityBrain.Altars.cs), before a Dragon or Vilemaw trip of its own.
        if (Tt(o) && !chasing && (_camp == 0 || o.Jungler && _camp != o.DragonCamp && _camp != o.BaronCamp))
        {
            if (Altars(o, acts)) return;
        }
        else _altar = -1;
        if (post is null && (rift || Tt(o)) && !chasing && SetTask("objective") && Neutral(o, out var trip))
        {
            if (trip.Contest != 0) contest = trip.Contest;
            else
            {
                if (trip.Monster is { Kind: UnitKind.Minion } shove)
                {
                    // Sundial 00b6e318: a shove after a gank uses basic attacks, without breaking a cast or a windup.
                    _option = Option.Farm;
                    _focus = 0;
                    Task = "gank-wave";
                    if (!o.Self.Casting && !o.Self.AttackWindup) Attack(o, shove.Id, shove.Position, acts);
                    return;
                }
                if (trip.Monster is { } boss)
                {
                    if (o.Self.Casting || o.Self.AttackWindup) return;
                    // Sundial server.bot.utility.potions: a camp trip drinks before its ordinary drink decision.
                    if (o.Jungler && Drink(o, acts)) return;
                    _option = Option.Farm;
                    _focus = 0;
                    // Sundial server.bot.utility.sr-roles: Smite secures a large monster (420 + 25 a level, kit.summoners.smite-131); an
                    // ordinary camp's is taken too when the jungler is in trouble (Amber Classic: below 35% of its health, not Sundial's 60%,
                    // which spent it at the start of a 1.0.0.132 buff fight that the Smite was then missing to finish); both above 500
                    // maximum health.
                    foreach (var smite in o.Self.Summoners)
                        if (smite.Name == "SummonerSmite" && smite.Ready && boss.MaxHealth > 500.0 &&
                            Distance(me.Position, boss.Position) <= smite.Range + boss.Radius &&
                            (boss.Health <= 420.0 + 25.0 * me.Level ||
                             (boss.Lane != o.DragonCamp && boss.Lane != o.BaronCamp &&
                              me.HealthFraction < (BuffCamp(o, boss.Lane) ? 0.5 : 0.35))))
                        {
                            acts.Add(new BrainAction(BrainActionKind.Summoner, smite.Slot, boss.Id, boss.Position, boss.Position));
                            return;
                        }
                    // Amber Classic (bots-report review, 17 December 2026: game 576, Sona, Veigar, Urgot and Kayle died at the Twisted
                    // Treeline's Dragon, from full health down to 27% and then on the way out): at a Dragon or Baron that is hitting it, a
                    // bot under 35% steps out of its reach until the boss turns to someone else, and under 20% gives the trip up.
                    if ((boss.Lane == o.DragonCamp || boss.Lane == o.BaronCamp) && boss.AttackTarget == me.Id && me.HealthFraction < 0.35)
                    {
                        if (me.HealthFraction < 0.2)
                        {
                            _retryUntil[_camp] = o.Time + PitRetry;
                            _camp = 0;
                            Task = "pit-leave";
                        }
                        else Task = "pit-out";
                        Move(o, Toward(boss.Position, o.OwnFountain, boss.AttackRange + boss.Radius + me.Radius + 300.0), acts);
                        return;
                    }
                    // 1.0.0.150 (owner, 21 December 2026: the Twisted Treeline junglers): the Treeline has no buff to keep Smite for: it
                    // finishes the biggest monster of a small camp whenever it kills it, not only the one under attack.
                    if (Tt(o) && boss.Lane != o.DragonCamp && boss.Lane != o.BaronCamp &&
                        o.Self.Summoners.FirstOrDefault(s => s.Name == "SummonerSmite" && s.Ready) is { } ready &&
                        o.Monsters.Where(m => m.Lane == boss.Lane && !m.Dead && m.Targetable).OrderByDescending(m => m.Health).FirstOrDefault() is { } big &&
                        big.Health is var left && left >= 250.0 && left <= 420.0 + 25.0 * me.Level &&
                        Distance(me.Position, big.Position) <= ready.Range + big.Radius)
                    {
                        acts.Add(new BrainAction(BrainActionKind.Summoner, ready.Slot, big.Id, big.Position, big.Position));
                        return;
                    }
                    if (CastSummoners(o, acts) || CastSpells(o, acts, boss)) return;
                    Attack(o, boss.Id, boss.Position, acts);
                }
                else if (WardPit(o, _camp, acts)) { }
                else if (!o.Self.Casting && !o.Self.AttackWindup) Move(o, Sneak(o, Apart(o, trip.Point)), acts);
                return;
            }
        }

        Score(o);
        var best = (int)_option;
        var bestScore = _scores[best] + Tuning.OptionKeep;
        var committed = o.Time - _optionSince < CommitSeconds;
        for (var i = 0; i < _scores.Length; i++)
        {
            if (_scores[i] > bestScore && (!committed || (Option)i == Option.Retreat || _scores[best] <= 0.0))
            {
                best = i;
                bestScore = _scores[i];
            }
        }
        // Sundial server.bot.utility.hysteresis (RiotZed 4ad76616): on the Rift an all-in already scored against a hero at or below 35% health
        // interrupts a commitment (and the current option's keep bonus) when a ready basic spell reaches or its attack range is 0.6 s away.
        // Burst, survival and turret checks already ran in Score; defence and an emergency retreat below still win.
        if (o.Lanes.Count == 3 && !Tt(o) && _allinTarget != 0 && _scores[(int)Option.Allin] > 0.5 && Enemy(o, _allinTarget) is { } finish && !finish.Dead &&
            finish.Health <= 0.35 * finish.MaxHealth)
        {
            var self = o.Self.Unit;
            var gap = Distance(self.Position, finish.Position);
            if (gap <= self.AttackRange + self.Radius + finish.Radius + 0.6 * self.MoveSpeed ||
                o.Self.Spells.Any(sp => sp.Slot < 3 && sp.Rank > 0 && sp.Ready && sp.ManaCost <= self.Mana && EffectiveRange(sp) > 0.0 &&
                    sp.Targeting != 0 && gap <= EffectiveRange(sp) + finish.Radius))
                best = (int)Option.Allin;
        }
        // The turret covers one extra opponent: a defender groups at its post (an emergency retreat still wins below).
        if (post is not null) best = (int)Option.Group;
        if (contest != 0)
        {
            // Amber Classic (owner, 18 December 2026: "a bit more all-in"): a contest the score already all-ins, or a jungler's fight
            // (Sundial 00b6e318) whose plan takes the hero, stays an all-in; a jungler's fight is not held back by a trade pause.
            var rival = Enemy(o, contest);
            if (best == (int)Option.Allin && _allinTarget == contest) { }
            else if (contest == _jungleFight && rival is not null &&
                     PlanOn(o, rival).Kills(rival, Tuning.BurstShare * (rival.Human ? o.PersonBurst : 1.0) / Learned(o, rival, "allin")))
            {
                _allinTarget = contest;
                best = (int)Option.Allin;
            }
            else
            {
                _tradeTarget = contest;
                best = (int)Option.Trade;
                if (contest == _jungleFight && Resting(o)) _tradeRest = o.Time;
            }
        }
        if (_scores[(int)Option.Retreat] >= RetreatOverride) best = (int)Option.Retreat;
        // A hero it can kill under its own turret is turned on at once (no commitment wait: a second of fleeing loses the kill).
        if (_turnOn != 0) best = (int)Option.Allin;
        // Seconds spent in retreat lately (a 20 s memory), for the stalemate recall (Sustain).
        if (_heatAt > -50.0 && o.Time > _heatAt)
            _retreatHeat = _retreatHeat * Math.Exp(-(o.Time - _heatAt) / 20.0) + (_option == Option.Retreat ? o.Time - _heatAt : 0.0);
        _heatAt = o.Time;
        if ((Option)best != _option)
        {
            if ((Option)best == Option.Retreat && RetreatWhy.Length > 0) _summonerNotes.Add("why retreat: " + RetreatWhy);
            if (_option == Option.Retreat) _retreatEnded = o.Time;
            _option = (Option)best;
            _optionSince = o.Time;
        }
        _focus = _option == Option.Allin ? _allinTarget : _option == Option.Trade ? _tradeTarget : 0;
        if (_option is Option.Allin or Option.Trade && _focus == 0) _option = Option.Group;
        OpenEngagement(o);
        // A trade's clock starts when it reaches its hero; one that does not get there is given up.
        if (_option == Option.Trade && o.Time >= _tradeRest)
        {
            var e = Enemy(o, _focus);
            if (e is not null && Distance(e.Position, me.Position) <= me.AttackRange + me.Radius + e.Radius + 100.0) BeginTrade(o);
            else if (o.Time - _optionSince > TradeApproach && (e is null || !e.Recalling))
            {
                BeginTrade(o);
                _tradeRest = o.Time + 0.5 * (_tradeRest - _tradeUntil);
                _tradeUntil = o.Time;
            }
        }
        Task = _option.ToString().ToLowerInvariant();
        if (o.Time < _teleportUntil) return;
        if (CastSummoners(o, acts)) return;
        if (AbyssExecute(o, acts)) return;
        // Amber Classic (bilan des bots du 17 décembre 2026: 25 deaths followed a potion drunk in place, 14 of the 36 deaths outnumbered):
        // outnumbered (more enemy heroes than its side within 1200) or under a threat that outweighs its health, it drinks on its way home:
        // the potion goes out with the retreat's move in the same decision (unless the hero it is killing is nearly dead).
        if (Pressed(o) && Drink(o, acts, walking: true))
        {
            if (_option != Option.Retreat && !(_option == Option.Allin && Enemy(o, _focus) is { } nearlyDead && nearlyDead.HealthFraction < 0.2))
            {
                _option = Option.Retreat;
                _optionSince = o.Time;
                _focus = 0;
            }
            Task = _option.ToString().ToLowerInvariant();
        }
        else if (Drink(o, acts)) return;
        if (HuntBrush(o, acts)) return;
        if (MindJoin(o, acts)) return;
        if (Hunt(o, acts)) { Task = "hunt"; return; }
        if (o.Self.AttackWindup && _option != Option.Retreat) return;
        // A defender coming back to its post from behind takes a ready last hit on the way.
        var covered = post is Position2 at && _option == Option.Group && me.HealthFraction >= 0.6 &&
            Distance(me.Position, o.OwnFountain) <= Distance(at, o.OwnFountain) && Threat(o, me.Position, 0) == 0.0;
        if ((post is null || covered) && contest == 0 && TryLastHit(o, acts)) return;
        if (CastSpells(o, acts)) return;
        if (o.Self.Casting) return;
        // At the post: spells and attacks from cover, never an approach through the wave.
        if (post is Position2 hold && _option == Option.Group)
        {
            Task = "defend";
            if (Distance(me.Position, hold) < 350.0)
                foreach (var units in new[] { o.Enemies, o.Minions })
                    foreach (var u in units)
                    {
                        if (u.Team == me.Team || u.Dead || !u.Targetable || Distance(me.Position, u.Position) > me.AttackRange + me.Radius + u.Radius)
                            continue;
                        Attack(o, u.Id, u.Position, acts);
                        return;
                    }
            Move(o, hold, acts);
            return;
        }
        // Sundial (server.bot.utility.sr-roles): a support walks back to its carry beyond the tether; within it, its other moves stay near.
        if (o.Lanes.Count == 3 && _option != Option.Retreat && Follow(o) is Position2 follow)
        {
            Task = "follow";
            Move(o, follow, acts);
            return;
        }
        Play(o, acts);
        _tether = null;
    }

    // --- Shaco's box setup ---

    private const string BoxSpell = "JackInTheBox";
    private int _boxesSet;

    /// <summary>
    /// Owner, 18 December 2026 (after game 606, where Shaco lost his level-one blue nine times): "at level one Shaco can set boxes up to help
    /// him at blue". A jungle Shaco at his opening camp before the spawn sets up to three Jack in the Box around the camp, from 45 s before
    /// it: a box lives 60 s (JackInTheBoxInternal, 1.0.0.132), so they are still there for the fight.
    /// </summary>
    private bool SetupBoxes(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        if (!o.Jungler || me.Dead || o.Self.Casting || _boxesSet >= 3 || o.Time >= FirstSpawn(o) || o.Time < FirstSpawn(o) - 45.0) return false;
        var box = o.Self.Spells.FirstOrDefault(s => s.Name == BoxSpell);
        if (box is null || !box.Ready || box.Rank == 0 || o.Time - _slotTried[box.Slot] < 0.5 ||
            (o.Self.UsesMana && me.Mana < box.ManaCost)) return false;
        if (o.Camps.FirstOrDefault(c => c.Own && c.Index == _camp) is not { } camp) return false;
        if (o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 1400.0)) return false;
        var reach = box.Range > 0.0 ? box.Range : 425.0;
        // Around the camp's spot, on its side toward Shaco: one at the middle, then one either side.
        var dx = me.Position.X - camp.Position.X;
        var dz = me.Position.Z - camp.Position.Z;
        var len = Math.Max(1.0, Math.Sqrt(dx * dx + dz * dz));
        var (ux, uz) = (dx / len, dz / len);
        var side = _boxesSet == 0 ? 0.0 : _boxesSet == 1 ? 1.0 : -1.0;
        var spot = new Position2(camp.Position.X + 200.0 * ux - 180.0 * side * uz, camp.Position.Z + 200.0 * uz + 180.0 * side * ux);
        if (Distance(me.Position, spot) > reach) return false;
        acts.Add(BrainAction.Cast(box.Slot, spot));
        _slotTried[box.Slot] = o.Time;
        _boxesSet++;
        Task = "setup";
        return true;
    }

    // --- skill points (Sundial's learn()) ---

    private void Learn(Observation o, List<BrainAction> acts)
    {
        if (o.Self.SkillPoints <= 0 || o.Time - _lastUpgrade < 0.2) return;
        var sp = o.Self.Spells;
        int? slot = null;
        if (sp[Ultimate].Upgradeable && !_upgradeRefused[Ultimate]) slot = Ultimate;
        else
        {
            // Spells that reach enemies before others, shorter first-rank cooldown first.
            var order = new[] { 0, 1, 2 }.OrderBy(s => (sp[s].Flags & AffectEnemies) != 0 ? 0 : 1).ThenBy(s => sp[s].Rank1Cooldown).ToArray();
            // Owner, 18 December 2026: a jungle Shaco takes Jack in the Box first, for the boxes he sets up at his first camp.
            if (o.Jungler && sp[1].Name == BoxSpell && sp[1].Rank == 0) order = [1, .. order.Where(s => s != 1)];
            // 1.0.0.150: the order the jungle's players learnt them in, and the one they raised them in.
            var habit = Habit(o);
            foreach (var s in habit?.First ?? order)
                if (slot is null && sp[s].Rank == 0 && sp[s].Upgradeable && !_upgradeRefused[s]) slot = s;
            order = habit?.Raised ?? order;
            foreach (var s in order)
                if (slot is null && sp[s].Upgradeable && !_upgradeRefused[s]) slot = s;
        }
        if (slot is int chosen)
        {
            acts.Add(BrainAction.Upgrade(chosen));
            _lastUpgrade = o.Time;
        }
    }

    // --- the shop: Health Potions early, then its class's build (Sundial's shop(); builds of BrainBuilds) ---

    private IReadOnlyList<int>? _build;
    private readonly Dictionary<int, double> _soldTried = new();
    private readonly HashSet<int> _sold = new();
    private const int ManaPotion = 2004;

    /// <summary>Its build as the game stands (boots after the first core item, resistances by the enemy team and its deaths).</summary>
    private IReadOnlyList<int> BuildNow(Observation o, IBrainShop shop) =>
        _build is null ? [] : BrainBuilds.Adapt(_build.Where(item => !_sold.Contains(item) && !(o.Time >= 1500.0 && BrainBuilds.IsStarter(item, shop))).ToList(),
            o.Self.Class, o.EnemyChampions, o.Self.Deaths, shop, o.Self.Items, o.Self.Champion);

    private void Shop(Observation o, List<BrainAction> acts)
    {
        if (!o.Self.CanShop) { _potions = 0; _wardsBought = 0; return; }
        var owned = o.Self.Items;
        var slotsFree = owned.Take(6).Count(item => item == 0);
        // A jungler's start, as players of the time opened the jungle: Cloth Armor and five potions; a tank or ability-power jungler,
        // Regrowth Pendant and a potion (Season 2's Philosopher's Stone path).
        var starter = o.Jungler && ApJungle(o) && JungleGold(o) == PhilosophersStone ? RegrowthPendant : ClothArmor;
        // 1.0.0.150: Elise's players opened with boots and three potions.
        if (Habit(o) is { Starter: not 0 } own) starter = own.Starter;
        if (o.Jungler && o.Time < 90.0 && o.Shop is { } opening && !owned.Contains(starter) && opening.Cost(starter) is double startCost &&
            o.Self.Gold >= startCost && !(_itemRefused.TryGetValue(starter, out var startRefused) && o.Time - startRefused < 30.0))
        {
            acts.Add(BrainAction.Buy(starter));
            return;
        }
        // Amber Classic (game 569: Doran's items in six bots' bags at level 18, a Health Potion in Malphite's at 40 minutes): with its
        // six slots full and something to buy, or from 25 minutes, it sells a potion, then a Doran's item.
        if (o.Shop is { } seller && (slotsFree == 0 || o.Time >= 1500.0))
        {
            var full = slotsFree == 0 && _build is not null && BrainBuilds.Next(BuildNow(o, seller), owned, o.Self.Gold + 400.0, seller, makingRoom: true) != 0;
            for (var slot = 0; slot < 6; slot++)
            {
                var item = owned[slot];
                var spare = item is BrainSeats.HealthPotion or ManaPotion ? (full || o.Time >= 1500.0)
                    : (DoransItems.Contains(item) || (_build?.Contains(item) == true && BrainBuilds.IsStarter(item, seller))) && (full || o.Time >= 1500.0);
                if (!spare || (_soldTried.TryGetValue(slot, out var tried) && o.Time - tried < 30.0)) continue;
                _soldTried[slot] = o.Time;
                _sold.Add(item);
                acts.Add(BrainAction.Sell(slot));
                return;
            }
        }
        // The build first; then the visit's potions while the game is young and a slot is free.
        if (o.Shop is { } shop)
        {
            _build ??= SupportBuild(o, JunglerBuild(o, BrainBuilds.Build(o.Self.Class, shop, o.Self.Champion), shop), shop);
            var next = BrainBuilds.Next(BuildNow(o, shop), owned, o.Self.Gold, shop);
            if (next != 0 && !(_itemRefused.TryGetValue(next, out var when) && o.Time - when < 30.0))
            {
                acts.Add(BrainAction.Buy(next));
                return;
            }
        }
        // Amber Classic (owner, 18 December 2026: "wards"): a Sight Ward (2044, 75 gold) a visit on Summoner's Rift once its build item of the
        // visit is bought or out of reach (two for a support), while a slot is free.
        if (o.Lanes.Count == 3 && o.Brush.Count > 0 && o.Time > 60.0 && o.Shop is { } wardShop && wardShop.Cost(BrainSeats.SightWard) is double wardCost &&
            o.Self.Gold >= wardCost && owned.Take(6).Count(i => i == BrainSeats.SightWard) < (PlaysSupport(o) ? 2 : 1) &&
            (slotsFree >= 1 || owned.Take(6).Contains(BrainSeats.SightWard)) && _wardsBought < (PlaysSupport(o) ? 2 : 1) &&
            !(_itemRefused.TryGetValue(BrainSeats.SightWard, out var wardRefused) && o.Time - wardRefused < 30.0))
        {
            acts.Add(BrainAction.Buy(BrainSeats.SightWard));
            _wardsBought++;
            return;
        }
        if (_potions >= (o.Jungler && o.Time < 90.0 ? Habit(o)?.Potions ?? JunglerPotions : PotionsAVisit) || o.Time >= PotionsUntil || o.Self.Gold < 35.0) return;
        if (_itemRefused.TryGetValue(BrainSeats.HealthPotion, out var refused) && o.Time - refused < 30.0) return;
        if (!owned.Take(6).Any(i => i == BrainSeats.HealthPotion) && slotsFree <= 1) return;
        acts.Add(BrainAction.Buy(BrainSeats.HealthPotion));
        _potions++;
    }

    /// <summary>More enemy heroes than its side within 1200, or a threat on its spot that outweighs its health.</summary>
    private static bool Pressed(Observation o)
    {
        var me = o.Self.Unit;
        var enemies = o.Enemies.Count(e => !e.Dead && Distance(e.Position, me.Position) < 1200.0);
        if (enemies == 0) return false;
        var side = 1 + o.Allies.Count(a => !a.Dead && Distance(a.Position, me.Position) < 1200.0);
        return enemies > side || Threat(o, me.Position, 0) >= me.Health;
    }

    /// <summary>
    /// Hurt and away from its fountain, it drinks one, and no second while that one works. Walking: the potion is queued and the decision
    /// goes on (its move follows in the same decision), so the task is left to the caller.
    /// </summary>
    private bool Drink(Observation o, List<BrainAction> acts, bool walking = false)
    {
        var me = o.Self.Unit;
        if (me.Dead || o.Self.Casting || me.Health >= Tuning.PotionBelow * me.MaxHealth || o.Time - _potionTried < 1.0 ||
            Distance(me.Position, o.OwnFountain) < 1500.0 ||
            o.Self.Buffs.Any(b => string.Equals(b, "RegenerationPotion", StringComparison.OrdinalIgnoreCase)))
            return false;
        foreach (var item in o.Self.Actives)
        {
            if (item.Item != BrainSeats.HealthPotion) continue;
            acts.Add(BrainAction.Cast(item.Slot, me.Position, me.Id));
            _potionTried = o.Time;
            if (!walking) Task = "potion";
            return true;
        }
        return false;
    }

    // --- recall, heal and shop (Sundial's RiftPolicy::sustain) ---

    private bool Sustain(Observation o, List<BrainAction> acts, bool withdraw = false)
    {
        // ARAM: nobody goes home. The fountain heals only until a champion leaves it and the shop opens only at death, so a bot fights on
        // its lane, falls back by the retreat option when the fight turns, and shops when it dies.
        if (o.Map == Aram) return false;
        var me = o.Self.Unit;
        if (me.Health < _health) _damaged = o.Time;
        _health = me.Health;
        foreach (var e in o.Enemies)
            if (!e.Dead && Distance(e.Position, me.Position) < RecallFaced) _faced = o.Time;
        if (me.Dead)
        {
            _rest = Rest.Healing;
            _restSince = o.Time;
            return false;
        }
        var hp = me.HealthFraction;
        var mana = o.Self.UsesMana && me.MaxMana > 0 ? me.Mana / me.MaxMana : 1.0;
        var home = Distance(me.Position, o.OwnFountain) < 900.0;
        if (home && _rest != Rest.Healing)
        {
            _rest = Rest.Healing;
            _restSince = o.Time;
        }
        if (_rest == Rest.Healing)
        {
            if (!home) _rest = Rest.Lane;
            else if ((hp >= 0.92 && mana >= 0.8) || o.Time - _restSince > 20.0 ||
                     (hp >= 0.6 && Minded(o) && (o.Mind!.AllHome || Guards(o)) && o.Mind.OrdersOf(me.Id).Kind == TeamMind.Errand.Defend))
            {
                _rest = Rest.Lane;
                _lastTrip = o.Time;
            }
            else
            {
                Task = "heal";
                return true;
            }
        }
        var healAt = 0.3;
        // Amber Classic: a jungler whose camp is nearly down finishes it (a walk home loses the camp and the trip) unless a hero is near.
        if (o.Jungler && _camp != 0 && o.Monsters.Any(m => m.Lane == _camp && !m.Dead && m.Health < 0.4 * m.MaxHealth) &&
            !o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 1400.0))
            healAt = 0.12;
        // Amber Classic (17 December 2026, game 553: Trundle took blue at 433 health and left it at 147): between camps a jungler below
        // 45% goes home rather than start a camp it cannot finish.
        else if (o.Jungler && o.Time < JungleUntil &&
                 !o.Monsters.Any(m => !m.Dead && ((m.Lane == _camp && Distance(m.Position, me.Position) < 700.0) || StartedBuff(o, m))))
            healAt = Tuning.HomeJungle;
        // Amber Classic (owner, 18 December 2026, game 608: Sivir and Fizz lost a 2 v 2 at 2:07, flashed out at a third of their health and
        // then stayed two minutes in lane between 35% and 60%, a step in to farm, a step back, 3 minions between them by 7 minutes): a
        // laner that spends most of its recent time backing off (8 s of the last 20) below 55% goes home to heal and shop.
        else if (!o.Jungler && o.Lanes.Count == 3 && InLaningPhase(o) && _retreatHeat >= 8.0)
            healAt = Tuning.HomeHeat;
        // The lane phase over, a bot too hurt for the team's sieges and fights (0.4, as the team's mind counts it) goes home at once rather than
        // hang about its lane until it is under 30%.
        else if (Minded(o) && !o.Mind!.Laning && o.Map != CrystalScar) healAt = Tuning.HomeHealth;
        // An objective trip waits for no mana trip; a lost turret defence commits to the ordinary trip home.
        // Sundial RiftPolicy::sustain: a shopping trip with 1300 gold and a purchase to make, 35 s after the last trip (not on an
        // objective trip, nor holding Baron's buff).
        var purchase = false;
        if (o.Shop is { } shop && o.Self.Gold >= Tuning.HomeGold && !o.Self.Buffs.Contains("ExaltedWithBaronNashor"))
        {
            _build ??= BrainBuilds.Build(o.Self.Class, shop, o.Self.Champion);
            purchase = BrainBuilds.Next(BuildNow(o, shop), o.Self.Items, o.Self.Gold, shop) != 0;
        }
        // Amber Classic (owner, 18 December 2026: "a bot out of mana should go back sometimes; without mana some champions are useless"):
        // a mana user that cannot pay for any of its learnt basic spells (or is under 12% of its mana) for 15 s goes home, whatever its
        // health, with no enemy hero within 1400 (before: only under half its health).
        var dry = o.Self.UsesMana && me.MaxMana > 0.0 && (mana < 0.12 ||
            (o.Self.Spells.Any(s => s.Slot != Ultimate && s.Rank > 0 && s.ManaCost > 0.0) &&
             o.Self.Spells.Where(s => s.Slot != Ultimate && s.Rank > 0 && s.ManaCost > 0.0).All(s => me.Mana < s.ManaCost)));
        if (ClearsWithoutMana(o)) dry = false;
        if (!dry) _drySince = -100;
        else if (_drySince < 0) _drySince = o.Time;
        var outOfMana = dry && ((hp < 0.5) || (o.Time - _drySince >= 15.0 && !o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 1400.0)));
        var shopping = o.Time - _lastTrip >= 35.0 && _camp == 0 && (outOfMana || purchase);
        // Amber Classic (owner, 18 December 2026: "crash the wave with their spells when nobody is around, then back"): the wave it
        // crashed is gone (no enemy minion of its lane within 1200): home now.
        if (Crashed(o)) shopping = true;
        if (o.Time - _campHeal < 0.5 && !o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 1400.0)) shopping = true;
        // Amber Classic (owner, 18 December 2026: "smart reset"): a fight won in the last 15 s with nobody within 1600, a bot under 40% goes
        // home now (the healthy ones press, the push rules).
        if (o.Time - _wonAt < 15.0 && hp < 0.4 && !o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 1600.0)) shopping = true;
        // A duo lane goes back together: its partner's recall takes it home too when it is hurt or has 800 gold, with nobody near.
        if (o.Time - _partnerRecalledAt < 5.0 && LanePartner(o) is { } partner && partner.Id == _recallPartner && (hp < 0.8 || o.Self.Gold >= 800.0) &&
            !o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 1400.0))
            shopping = true;
        // Amber Classic (owner, 18 December 2026, game 625 at 5:06: Urgot went home at 61% while Anivia, his lane partner, fought two
        // heroes; she died alone at 5:10): no trip home that is not urgent (35% health or more) while its lane partner within 2000 is
        // under 70% with an enemy hero within 1000 of it.
        var partnerFighting = LanePartner(o) is { Dead: false } mate && Distance(mate.Position, me.Position) < 2000.0 && mate.HealthFraction < 0.7 &&
            o.Enemies.Any(e => !e.Dead && Distance(e.Position, mate.Position) < 1000.0);
        // Game 625 at 24:30: no shopping trip in a siege (Sieging: an enemy turret with its side's wave at it, over half health).
        if (shopping && !outOfMana && Sieging(o)) shopping = false;
        // Nor on the way to a structure or a boss the team goes for: the gold is as good after it.
        if (shopping && !outOfMana && hp >= 0.4 && Minded(o) && _errand.Kind is TeamMind.Errand.Press or TeamMind.Errand.Boss &&
            Distance(_errand.At, me.Position) < 4000.0) shopping = false;
        // Nor in the seconds a won fight has bought, nor as the team turns from one siege to the next: two dead, a turret at hand, and two of
        // four went home in full health to spend their gold.
        if (Minded(o) && _errand.Kind is TeamMind.Errand.Press or TeamMind.Errand.Boss) _siegedAt = o.Time;
        if (shopping && !outOfMana && hp >= 0.4 && Minded(o) && (o.Lanes.Count == 3 || o.Mind!.Closes) && !o.Mind!.Laning &&
            (o.Mind.Lead > 0 && o.Mind.Window > 8.0 || o.Mind.Rout || o.Time - _siegedAt < 6.0)) shopping = false;
        // 1.0.0.150 (22 December 2026): the whole Treeline team called to its open base: a Recall is sooner there than the walk from the far side
        // (Ryze stood two minutes at their base while the three of them took his).
        var called = Minded(o) && _errand.Kind == TeamMind.Errand.Defend && (o.Mind!.AllHome || Guards(o) && Distance(_errand.At, o.OwnFountain) < 4500.0) ||
            Waved(o) && o.Lanes.Count == 3 && _errand.Why == "side" && Distance(_errand.At, o.OwnFountain) < 4500.0;
        if (called && Distance(me.Position, _errand.At) > 5500.0 && !o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 1500.0)) shopping = true;
        // Nor home at all from a nexus about to fall.
        if (Minded(o) && _errand is { Kind: TeamMind.Errand.Press, Why: "end" } && Distance(_errand.At, me.Position) < 1800.0) (healAt, shopping) = (0.0, false);
        if (_rest == Rest.Lane && !home && (withdraw || hp < healAt || shopping) && !(partnerFighting && hp >= 0.35))
        {
            _events.Add(new TeamEvent("recall", 0, 0, me.Position));
            // Amber Classic (owner, 18 December 2026: recall calls, essentials only): a laner leaving its lane empty in the laning phase, or a
            // bot leaving the team's group, says so.
            if (_plan != Plan.None)
                Say(o, "recall", "Je base, je reviens au groupe", "b, back to the group soon", 120.0);
            else if ((o.Lanes.Count == 3 || Tt(o)) && !o.Jungler && InLaningPhase(o) &&
                     !o.Allies.Any(a => !a.Dead && !a.Recalling && Distance(a.Position, me.Position) < 2500.0))
                Say(o, "recall", $"Je base, {LaneLabel(o, LaneAt(o, me.Position))} est vide", $"b, {LaneLabel(o, LaneAt(o, me.Position))} is empty", 120.0);
            _rest = Rest.Returning;
            _restSince = o.Time;
            // Amber Classic (18 December 2026, game 606: Shaco opened at his blue for the full clear, went home low with the golem alive,
            // came back to a reset blue, and did so for ten minutes, 19 monsters in the game): a camp left alive on a trip home is given up
            // for a minute, so the route goes on to its next camp.
            if (o.Jungler && _camp != 0 && o.Monsters.Any(m => m.Lane == _camp && !m.Dead))
                _retryUntil[_camp] = Math.Max(_retryUntil.TryGetValue(_camp, out var retry) ? retry : 0.0, o.Time + 60.0);
            _camp = 0;
        }
        if (_rest != Rest.Returning) return false;
        Task = "recall";
        // Sundial server.bot.utility.recall (RiotZed 4ad76616): channelling Recall on the Rift, a visible mobile enemy hero that can reach
        // basic attack range before the channel ends (its walk time plus a quarter second under the time left) breaks it with a move away.
        if (o.Lanes.Count == 3 && !Tt(o) && me.Recalling)
        {
            if (!_wasRecalling) _recallStart = o.Time;
            _wasRecalling = true;
            var remaining = RecallChannel - (o.Time - _recallStart);
            foreach (var e in o.Enemies)
            {
                if (e.Dead || !e.Visible || e.Immobile) continue;
                var gap = Distance(e.Position, me.Position);
                var reach = e.AttackRange + e.Radius + me.Radius;
                var walkTo = 0.0;
                if (gap > reach)
                {
                    if (e.Path.Count == 0 || e.MoveSpeed <= 0.0) continue;
                    var route = new List<Position2>(e.Path.Count + 1) { e.Position };
                    route.AddRange(e.Path);
                    var (along, off) = AlongRoute(route, me.Position);
                    if (off > reach) continue;
                    walkTo = Math.Max(gap - reach, along - Math.Sqrt(reach * reach - off * off));
                }
                if (walkTo / Math.Max(1.0, e.MoveSpeed) + 0.25 >= remaining) continue;
                var scale = 700.0 / Math.Max(1.0, gap);
                var away = gap < 1.0 ? o.OwnFountain
                    : new Position2(me.Position.X + (me.Position.X - e.Position.X) * scale, me.Position.Z + (me.Position.Z - e.Position.Z) * scale);
                acts.Add(BrainAction.Move(away));
                _goal = null;
                _attacking = 0;
                break;
            }
            return true;
        }
        _wasRecalling = false;
        if (o.Self.Casting) return true;
        var safe = o.Time - _damaged >= 2.0 && o.Time - _faced >= RecallSettle;
        foreach (var e in o.Enemies)
            if (!e.Dead && Distance(e.Position, me.Position) < RecallClear) safe = false;
        foreach (var m in o.Minions)
            if (m.Team != me.Team && !m.Dead && Distance(m.Position, me.Position) < 750.0) safe = false;
        foreach (var s in o.Structures)
            if (s.Team != me.Team && !s.Dead && s.Kind == UnitKind.Turret &&
                Distance(s.Position, me.Position) < s.AttackRange + s.Radius + me.Radius + 250.0)
                safe = false;
        // Sundial server.bot.utility.recall: near home the walk is shorter than the channel.
        var walk = Math.Max(0.0, Distance(me.Position, o.OwnFountain) - 900.0) * RecallDetour;
        var onFoot = walk < me.MoveSpeed * RecallChannel;
        foreach (var m in o.Monsters)
            if (m.AttackTarget == me.Id && Distance(m.Position, me.Position) < 1100.0) safe = false;
        if (safe && !onFoot && o.Self.RecallReady && o.Time - _recallTried >= 4.0)
        {
            acts.Add(BrainAction.Cast(BrainPackets.RecallSlot, me.Position));
            _recallTried = o.Time;
        }
        else if (!safe || onFoot || !o.Self.RecallReady)
        {
            // Walk back along the lane; this also recovers from a refused or broken Recall.
            Task = "retreat";
            var t = Progress(o, me.Position) - 0.08;
            // Sundial server.bot.utility.retreat-home: far off its lane with a hero just seen, the fountain stays the goal.
            // Amber Classic: on the Twisted Treeline too (its lane is one of the two side lanes, see Retreat's OffLane).
            var offLane = (o.Lanes.Count == 3 || Tt(o)) && OffLane(o, me.Position) && o.Time - _faced < RecallSettle;
            if (onFoot || offLane || t <= 0.0 || Distance(LanePoint(o, t), o.OwnFountain) >= Distance(me.Position, o.OwnFountain))
                Move(o, o.OwnFountain, acts);
            else
                MoveOnLane(o, KeepOutOfTurrets(o, LanePoint(o, t)), acts);
            return true;
        }
        return true;
    }

    // --- the lane it plays (Sundial's RiftPolicy::route, without the jungler's ganks and the support's tether) ---

    /// <summary>
    /// Until its own moment between the 12th and the 18th minute a bot keeps its lane and answers an attack on that lane's
    /// structures only. Then (from the 10th minute, or once an enemy structure fell) it goes where its team has broken the most
    /// enemy structures (2 a turret, 8 an inhibitor; mid by a hair), the top and mid laners holding the other two lanes until
    /// that push stands before the enemy base; and any structure of its own under attack (3 an enemy hero on it, 0.4 a minion,
    /// less 2 an ally already there, doubled for an inhibitor or the base) calls it. It changes lanes at most every 12 seconds.
    /// </summary>
    private void Route(Observation o)
    {
        if (o.Lanes.Count != 3 || o.Lanes.Any(lane => lane.Count < 2)) return;
        if (_lane < 0)
        {
            _lane = o.LaneId;
            _role = o.LaneId;
        }
        // Past the lane phase the team's mind shares out the lanes (MindPlan).
        if (Minded(o) && !o.Mind!.Laning)
        {
            o.LaneId = _lane;
            o.Lane.Clear();
            o.Lane.AddRange(o.Lanes[_lane]);
            return;
        }
        var me = o.Self.Unit;
        var push = new[] { 0.0, 0.1, 0.0 };
        var defend = new double[3];
        var breached = false;
        foreach (var s in o.Structures)
        {
            if (s.Team != me.Team)
            {
                if (s.Dead && s.RoleLane is >= 0 and < 3)
                {
                    push[s.RoleLane] += s.Kind == UnitKind.Inhibitor ? 8.0 : 2.0;
                    breached = true;
                }
                continue;
            }
            if (s.Dead) continue;
            for (var candidate = 0; candidate < 3; candidate++)
            {
                if (s.RoleLane >= 0 && s.RoleLane != candidate) continue;
                var danger = 0.0;
                foreach (var e in o.Enemies)
                    if (!e.Dead && (s.RoleLane >= 0 || NearestLane(o, e.Position) == candidate) && e.AttackTarget == s.Id &&
                        Distance(e.Position, s.Position) < 1400.0)
                        danger += 3.0;
                foreach (var m in o.Minions)
                    if (m.Team != me.Team && !m.Dead && (s.RoleLane >= 0 || m.Lane == candidate) && m.AttackTarget == s.Id &&
                        Distance(m.Position, s.Position) < 1000.0)
                        danger += 0.4;
                foreach (var a in o.Allies)
                    if (!a.Dead && Distance(a.Position, s.Position) < 1700.0) danger -= 2.0;
                if (s.Kind == UnitKind.Inhibitor || s.RoleLane < 0) danger *= 2.0;
                defend[candidate] = Math.Max(defend[candidate], danger);
            }
        }
        var next = _lane;
        var urgent = Array.IndexOf(defend, defend.Max());
        var h = unchecked(me.Id * 2654435761u);
        h ^= h >> 15;
        h = unchecked(h * 2246822519u);
        h ^= h >> 13;
        var laning = o.Time < LaningFrom + LaningSpread * (h & 0xFF) / 255.0;
        // Sundial server.bot.utility.sr-coverage: in the laning phase the bots fill the lanes their people leave.
        if (laning && !o.Jungler) next = Cover(o);
        if (defend[urgent] >= 3.0 && !laning) next = urgent;
        else if (!laning && (o.Time >= 600.0 || breached) && o.Time - _laneSince >= 35.0)
        {
            next = Array.IndexOf(push, push.Max());
            if (push[next] < SplitUntil && _role is 0 or 1)
            {
                var low = next == 0 ? 1 : 0;
                var high = next == 2 ? 1 : 2;
                next = _role == 0 ? high : low;
            }
        }
        if (next != _lane && o.Time - _laneSince >= 12.0)
        {
            _lane = next;
            _laneSince = o.Time;
        }
        o.LaneId = _lane;
        o.Lane.Clear();
        o.Lane.AddRange(o.Lanes[_lane]);
    }

    /// <summary>
    /// Sundial's RiftPolicy::cover: each person's lane is read outside both bases (the nearest within 900), settled after 10 s
    /// beside it (25 s to change); the people's lanes, else their role lanes, are taken; then each bot (by role lane, then id)
    /// keeps its own if no one is there, and the others go where fewest are, a tie to the bottom.
    /// </summary>
    private int Cover(Observation o)
    {
        var me = o.Self.Unit;
        if (!o.Allies.Any(a => a.Player)) return _lane;
        var occupied = new int[3];
        var bots = new List<(int Role, uint Id)> { (_role, me.Id) };
        foreach (var a in o.Allies)
        {
            if (!a.Player)
            {
                if (a.RoleLane is >= 0 and < 3) bots.Add((a.RoleLane, a.Id));
                continue;
            }
            if (a.Jungler) continue;   // Amber Classic (owner, game 587): a person with Smite holds no lane.
            var read = _people.TryGetValue(a.Id, out var known) ? known : (Lane: -1, Candidate: -1, Since: o.Time);
            var candidate = a.Dead ? -1 : LaneBeside(o, a.Position);
            if (candidate != read.Candidate) read = (read.Lane, candidate, o.Time);
            if (candidate >= 0 && o.Time - read.Since >= (read.Lane < 0 ? 10.0 : 25.0)) read = (candidate, read.Candidate, read.Since);
            _people[a.Id] = read;
            var lane = read.Lane >= 0 ? read.Lane : a.RoleLane;
            if (lane is >= 0 and < 3) occupied[lane]++;
        }
        bots.Sort((x, y) => x.Role != y.Role ? x.Role.CompareTo(y.Role) : x.Id.CompareTo(y.Id));
        var left = new List<(int Role, uint Id)>();
        foreach (var bot in bots)
        {
            if (bot.Role is >= 0 and < 3 && occupied[bot.Role] == 0)
            {
                if (bot.Id == me.Id) return bot.Role;
                occupied[bot.Role]++;
            }
            else left.Add(bot);
        }
        foreach (var bot in left)
        {
            var fewest = 2;
            foreach (var lane in new[] { 1, 0 })
                if (occupied[lane] < occupied[fewest]) fewest = lane;
            if (bot.Id == me.Id) return fewest;
            occupied[fewest]++;
        }
        return _lane;
    }

    /// <summary>The lane a point stands on (the Twisted Treeline's two, the Rift's three, 900 from the route), else the bot's own lane.</summary>
    private static int LaneAt(Observation o, Position2 p)
    {
        if (o.SideLanes.Count > 0 && SideLaneBeside(o, p) is var side and >= 0) return side;
        if (o.Lanes.Count == 3 && LaneBeside(o, p) is var lane and >= 0) return lane;
        return o.LaneId;
    }

    private int _ttLane = -1;
    private double _ttSince = -100;

    /// <summary>
    /// Amber Classic (owner, 18 December 2026: "on the Twisted Treeline the bots must understand it is 1 top, 1 bottom, 1 jungler"): in
    /// the laning phase a laner whose lane already has a teammate laner (a person read on that lane for 10 s, else by role lane; or a bot
    /// of a lower id) while the other lane has none goes to the other lane; a person keeps his lane, so the bot moves. Kept 10 s before
    /// another change. The jungler is not a laner.
    /// </summary>
    private void CoverTwoLanes(Observation o)
    {
        if (Minded(o) && !o.Mind!.Laning) return;
        if (!Tt(o) || o.Jungler || !o.SideLanes.ContainsKey(0) || !o.SideLanes.ContainsKey(2) || !InLaningPhase(o))
        {
            _ttLane = -1;
            return;
        }
        var me = o.Self.Unit;
        var mine = _ttLane >= 0 ? _ttLane : o.LaneId;
        if (mine is not (0 or 2)) return;
        var other = 2 - mine;
        var here = 0;
        var there = 0;
        var yield = false;
        foreach (var a in o.Allies)
        {
            if (a.Jungler) continue;
            int lane;
            if (a.Player)
            {
                var read = _people.TryGetValue(a.Id, out var known) ? known : (Lane: -1, Candidate: -1, Since: o.Time);
                var candidate = a.Dead ? -1 : SideLaneBeside(o, a.Position);
                if (candidate != read.Candidate) read = (read.Lane, candidate, o.Time);
                if (candidate >= 0 && o.Time - read.Since >= 10.0) read = (candidate, read.Candidate, read.Since);
                _people[a.Id] = read;
                lane = read.Lane >= 0 ? read.Lane : a.RoleLane;
            }
            else lane = a.RoleLane;
            if (lane == mine)
            {
                here++;
                if (a.Player || a.Id < me.Id) yield = true;
            }
            else if (lane == other) there++;
        }
        if (here > 0 && there == 0 && yield && o.Time - _ttSince >= 10.0)
        {
            mine = other;
            _ttSince = o.Time;
        }
        _ttLane = mine;
        if (o.LaneId == mine) return;
        o.LaneId = mine;
        o.Lane.Clear();
        o.Lane.AddRange(o.SideLanes[mine]);
    }

    /// <summary>A hero's Twisted Treeline lane (0 top, 2 bottom) read outside both bases: the nearest route within 900, else -1.</summary>
    private static int SideLaneBeside(Observation o, Position2 p)
    {
        if (Distance(p, o.OwnFountain) <= 3000.0 || Distance(p, o.EnemyFountain) <= 3000.0) return -1;
        var nearest = -1;
        var away = 900.0;
        foreach (var (lane, points) in o.SideLanes)
            for (var i = 0; i + 1 < points.Count; i++)
            {
                var a = points[i];
                var b = points[i + 1];
                var dx = b.X - a.X;
                var dz = b.Z - a.Z;
                var squared = dx * dx + dz * dz;
                var t = squared > 0.0 ? Math.Clamp(((p.X - a.X) * dx + (p.Z - a.Z) * dz) / squared, 0.0, 1.0) : 0.0;
                var d = Distance(p, new Position2(a.X + t * dx, a.Z + t * dz));
                if (d < away) { away = d; nearest = lane; }
            }
        return nearest;
    }

    /// <summary>A hero's lane read outside both bases: the nearest within 900, else -1.</summary>
    private static int LaneBeside(Observation o, Position2 p)
    {
        if (Distance(p, o.OwnFountain) <= 3500.0 || Distance(p, o.EnemyFountain) <= 3500.0) return -1;
        var nearest = -1;
        var away = 900.0;
        for (var lane = 0; lane < 3; lane++)
        {
            var points = o.Lanes[lane];
            for (var i = 0; i + 1 < points.Count; i++)
            {
                var a = points[i];
                var b = points[i + 1];
                var dx = b.X - a.X;
                var dz = b.Z - a.Z;
                var squared = dx * dx + dz * dz;
                var t = squared > 0.0 ? Math.Clamp(((p.X - a.X) * dx + (p.Z - a.Z) * dz) / squared, 0.0, 1.0) : 0.0;
                var d = Distance(p, new Position2(a.X + t * dx, a.Z + t * dz));
                if (d < away) { away = d; nearest = lane; }
            }
        }
        return nearest;
    }

    private static int NearestLane(Observation o, Position2 p)
    {
        var nearest = 1;
        var away = double.MaxValue;
        for (var lane = 0; lane < 3; lane++)
        {
            var route = o.Lanes[lane];
            for (var i = 1; i < route.Count; i++)
            {
                var a = route[i - 1];
                var b = route[i];
                var dx = b.X - a.X;
                var dz = b.Z - a.Z;
                var squared = dx * dx + dz * dz;
                var t = squared > 0.0 ? Math.Clamp(((p.X - a.X) * dx + (p.Z - a.Z) * dz) / squared, 0.0, 1.0) : 0.0;
                var d = Distance(p, new Position2(a.X + t * dx, a.Z + t * dz));
                if (d < away) { away = d; nearest = lane; }
            }
        }
        return nearest;
    }

    // --- orders (Sundial's move(), move_on_lane(), attack(), hold(), orbwalk()) ---

    // Amber Classic (17 December 2026, game 569: Anivia, alone in the enemy jungle at 17:50, sent her moves to (4197, 5665) and (3947, 5015)
    // in turn, about once a second for eleven seconds, and stayed where she was until she died): two goals that take turns while it does
    // not get anywhere are a flip-flop. It then keeps the one nearer its fountain for three seconds.
    private readonly Queue<(double Time, Position2 Goal, Position2 At)> _moves = new();
    private Position2? _lockGoal;
    private double _lockUntil;
    private const double FlipWindow = 5.0, FlipApart = 300.0, FlipLock = 3.0;

    private Position2 Unflip(Observation o, Position2 point)
    {
        var me = o.Self.Unit;
        if (_lockGoal is Position2 locked && o.Time < _lockUntil && Distance(me.Position, locked) > 150.0)
            return Distance(locked, point) < FlipApart ? point : locked;
        _lockGoal = null;
        while (_moves.Count > 0 && o.Time - _moves.Peek().Time > FlipWindow) _moves.Dequeue();
        var recent = _moves.ToArray();
        // Four goals in a row that alternate between two places 300 apart, while it moved less than 300.
        if (recent.Length >= 3)
        {
            var a = recent[^3].Goal; var b = recent[^2].Goal; var c = recent[^1].Goal;
            if (Distance(a, b) > FlipApart && Distance(b, c) > FlipApart && Distance(a, c) < FlipApart && Distance(point, b) < FlipApart &&
                Distance(recent[^3].At, me.Position) < FlipApart)
            {
                var home = Distance(c, o.OwnFountain) < Distance(point, o.OwnFountain) ? c : point;
                _lockGoal = home;
                _lockUntil = o.Time + FlipLock;
                _moves.Clear();
                return home;
            }
        }
        return point;
    }

    private void Move(Observation o, Position2 point, List<BrainAction> acts, bool avoidTurrets = true) => Go(o, point, acts, avoidTurrets, force: false);

    private void Go(Observation o, Position2 point, List<BrainAction> acts, bool avoidTurrets, bool force)
    {
        // Sundial (server.bot.utility.sr-roles, RiftPolicy::follow): a tethered support's ordinary goal stops SupportStay from its carry.
        if (!force && _tether is Position2 carry && Distance(point, carry) > SupportStay) point = Toward(carry, point, SupportStay);
        point = force ? point : Unflip(o, avoidTurrets ? AvoidTurrets(o, MoveSlop(o, point)) : MoveSlop(o, point));
        // A forced step (a dodge) goes out as it is, past the hand (Decide).
        if (force) _forced.Add(point);
        var me = o.Self.Unit;
        var walking = me.Path.Count != 0;
        var reclick = walking && Distance(me.Position, point) > 600.0 && o.Time - _goalTime >= 0.7;
        // Sundial server.bot.utility.click-rate (RiotZed 4ad76616): two nearby holds can route around opposite sides of a wall. A detour that
        // leads away from its goal keeps its first 0.6 s before a click within 600 of that goal replaces it (a hit or turret fire overrides).
        if (!force && o.Lanes.Count == 3 && !Tt(o) && _option == Option.Group && _goal is Position2 detourGoal && _attacking == 0 &&
            o.Time - _damaged >= 3.0 && !MinimalBrain.TurretTargetsMe(o) && me.Path.Count > 2 && o.Time - _goalTime < 0.6 &&
            Distance(detourGoal, point) < 600.0 && Distance(me.Path[1], detourGoal) > Distance(me.Position, detourGoal))
            return;
        // Amber Classic (owner's choice 2, 17 December 2026): a side step is always sent; the repeat guards below held 60 of 60 at the bench.
        if (!force && _goal is Position2 goal && Distance(goal, point) < 150.0 && (walking || Distance(me.Position, point) < 100.0) &&
            _attacking == 0 && !reclick)
            return;
        if (!force && o.Time - _goalTime < 0.25 && _goal is Position2 recent && Distance(recent, point) < 400.0 && _attacking == 0) return;
        acts.Add(BrainAction.Move(point));
        _goal = point;
        _goalTime = o.Time;
        _attacking = 0;
        _moves.Enqueue((o.Time, point, me.Position));
    }

    private void MoveOnLane(Observation o, Position2 point, List<BrainAction> acts)
    {
        var here = Progress(o, o.Self.Unit.Position);
        var step = 1000.0 / LaneLength(o);
        Move(o, LanePoint(o, Math.Clamp(Progress(o, point), here - step, here + step)), acts);
    }

    private void Attack(Observation o, uint target, Position2 at, List<BrainAction> acts)
    {
        if (_attacking == target && (o.Self.Unit.AttackTarget == target || o.Time - _attackTime < 1.0)) return;
        acts.Add(BrainAction.Attack(target, at));
        _stepped = false;
        _attacking = target;
        _attackTime = o.Time;
        _goal = null;
    }

    private void Hold(Observation o, Position2 point, List<BrainAction> acts)
    {
        if (Distance(o.Self.Unit.Position, point) > 1000.0)
        {
            // No lane leads there: the grid's own way.
            if (_breach is not null && Progress(o, o.Self.Unit.Position) > 0.9) Move(o, point, acts);
            else MoveOnLane(o, point, acts);
            return;
        }
        // Amber Classic (owner, 21 December 2026, Twisted Treeline game 6fffb36b: "stuck on the minion, going back and forth on the spot"): the
        // 120-unit side step is a dodge, so it is only made with an enemy hero within 1600; otherwise a hold at the spot it stands on is no order.
        var heroNear = o.Enemies.Any(e => !e.Dead && Distance(e.Position, o.Self.Unit.Position) < 1600.0);
        if (!heroNear)
        {
            if (Distance(o.Self.Unit.Position, point) < 150.0 && o.Self.Unit.Path.Count == 0) return;
            Move(o, point, acts);
            return;
        }
        if (o.Time - _holdTime >= 0.6)
        {
            _holdSide = -_holdSide;
            _holdTime = o.Time;
        }
        var vx = o.EnemyFountain.X - o.OwnFountain.X;
        var vz = o.EnemyFountain.Z - o.OwnFountain.Z;
        var length = Math.Sqrt(vx * vx + vz * vz);
        if (length > 0.0) point = new Position2(point.X - vz / length * 120.0 * _holdSide, point.Z + vx / length * 120.0 * _holdSide);
        // Sundial server.bot.utility.sr-footwork (RiotZed 4ad76616): a short holding step can land inside a stationary minion; the opposite
        // side first, then a 120-unit step back.
        var here = o.Self.Unit.Position;
        if (o.Lanes.Count == 3 && !Tt(o) && Distance(here, point) <= 150.0)
        {
            bool Blocked(Position2 at) => o.Minions.Any(m => !m.Dead && Distance(at, m.Position) < o.Self.Unit.Radius + m.Radius);
            if (Blocked(point))
            {
                var other = new Position2(2 * here.X - point.X, 2 * here.Z - point.Z);
                if (!Blocked(other)) point = other;
                else if (Toward(here, point, -120.0) is var clear && !Blocked(clear)) point = clear;
            }
        }
        Move(o, point, acts);
    }

    /// <summary>A ranged hero steps between attacks: away from a melee hero closing in, else aside (Sundial's kiting).</summary>
    private void Orbwalk(Observation o, UnitView target, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        var reach = me.AttackRange + me.Radius + target.Radius;
        var d = Distance(me.Position, target.Position);
        // Amber Classic (owner, 18 December 2026, game 590: Teemo flashed onto a Garen at 13%, then stepped about and the Garen got away): no
        // side step on a hero it is finishing (under 35%) or that walks away from it; the step's move order also let the champion's own
        // auto-attack pick a minion.
        var finishing = target.Kind == UnitKind.Hero && (target.HealthFraction < 0.35 ||
            (target.Path.Count > 0 && Distance(target.Path[^1], me.Position) > d + 50.0));
        // Amber Classic (owner, 18 December 2026: "really improve the farming"): no side step between hits on a minion either; the step and the
        // walk back left it out of place when the next minion came down to its last hit.
        if (!me.Melee && !finishing && target.Kind == UnitKind.Hero && !_stepped && _attacking == target.Id && me.AttackTarget == target.Id && !o.Self.AttackWindup &&
            o.Self.AttackWait > 0.3 && d < reach)
        {
            Position2 step;
            if (target.Kind == UnitKind.Hero && target.Melee && d < 0.85 * reach) step = Toward(me.Position, target.Position, -250.0);
            else
            {
                _kiteSide = -_kiteSide;
                var dx = (target.Position.X - me.Position.X) / Math.Max(d, 1.0);
                var dz = (target.Position.Z - me.Position.Z) / Math.Max(d, 1.0);
                step = new Position2(me.Position.X - dz * 150.0 * _kiteSide, me.Position.Z + dx * 150.0 * _kiteSide);
            }
            acts.Add(BrainAction.Move(step));
            _goal = step;
            _goalTime = o.Time;
            _stepped = true;
            return;
        }
        if (_stepped && _attacking == target.Id)
        {
            if (o.Self.AttackWait > 0.15) return;
            _attacking = 0;
        }
        Attack(o, target.Id, target.Position, acts);
    }

    /// <summary>
    /// A minion it may hit: out of enemy turret cover, or (Amber Classic, owner 17 December 2026: last hits missed) under it for a ranged
    /// bot that can hit it from outside the turret's reach, healthy, untargeted by the turret and with no enemy hero within 900.
    /// </summary>
    private static bool Hittable(Observation o, UnitView m)
    {
        if (!UnderEnemyTurret(o, m.Position, 0.0)) return true;
        var me = o.Self.Unit;
        if (me.AttackRange <= 300.0 || me.HealthFraction < 0.5 || TurretTargetsMe(o) ||
            o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 900.0)) return false;
        var spot = Toward(m.Position, me.Position, me.AttackRange + me.Radius + m.Radius - 30.0);
        return !UnderEnemyTurret(o, spot, 60.0);
    }

    /// <summary>
    /// Amber Classic (owner, 18 December 2026: "really improve the farming"): the two last-hit spells that grow a champion when they kill
    /// (1.0.0.132 data): Veigar's Baleful Strike (Effect1 80-260 + 0.6 AP, magic) on a minion it kills, with 30% mana kept, no enemy champion
    /// in its range to spend it on; Nasus's Siphoning Strike (its next attack +30-110) on a minion in reach that the empowered attack kills
    /// and a plain one does not.
    /// </summary>
    private int _wardsBought;
    private readonly Dictionary<int, double> _wardedPatch = new();

    /// <summary>
    /// Amber Classic (owner, 18 December 2026: "wards"; 2044 SightWard, placed at 600 by ItemService, lasting 180 s in 1.0.0.132): a Sight
    /// Ward in the bag goes into a brush patch within 600 of it, while it farms, waits or pushes with no enemy champion within 900.
    /// Owner (18 December 2026: "the bots ward a spot already warded; wards would be better at strategic spots: jungle, river, mid brush,
    /// objectives"): a patch with a ward of its team within 900 (a person's too) is skipped, and only a strategic patch is warded: on the
    /// river (within 1200 of the line between the Dragon and Baron pits, the mid lane's river brush included) or within 1800 of a pit.
    /// Without both pits known, a river patch by the middle of its lane as before.
    /// </summary>
    private bool PlaceWard(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        if (me.Dead || o.Self.Casting || o.Brush.Count == 0 || o.Lanes.Count != 3 || o.Jungler && o.Time < JungleUntil ||
            _option is not (Option.Farm or Option.Group or Option.Push) ||
            o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 900.0)) return false;
        var ward = o.Self.Actives.FirstOrDefault(i => i.Item == BrainSeats.SightWard);
        if (ward is null) return false;
        var middle = LanePoint(o, 0.5);
        for (var index = 0; index < o.Brush.Count; index++)
        {
            var cells = o.Brush[index];
            if (cells.Count == 0) continue;
            var center = new Position2(cells.Average(c => c.X), cells.Average(c => c.Z));
            if (Distance(center, me.Position) > 600.0 || !WardWorth(o, center, middle)) continue;
            if (o.Wards.Any(w => Distance(w, center) < 900.0)) continue;
            if (_wardedPatch.TryGetValue(index, out var at) && o.Time - at < 170.0) continue;
            _wardedPatch[index] = o.Time;
            acts.Add(BrainAction.Cast(ward.Slot, center));
            Task = "ward";
            return true;
        }
        return false;
    }

    /// <summary>A strategic patch: on the river between the two pits, or by a pit; without the pits, within 2500 of its lane's middle.</summary>
    private static bool WardWorth(Observation o, Position2 center, Position2 middle)
    {
        var dragon = o.Camps.FirstOrDefault(c => c.Index == o.DragonCamp && o.DragonCamp != 0);
        var baron = o.Camps.FirstOrDefault(c => c.Index == o.BaronCamp && o.BaronCamp != 0);
        if (dragon is null || baron is null) return Distance(center, middle) <= 2500.0;
        if (Distance(center, dragon.Position) < 1800.0 || Distance(center, baron.Position) < 1800.0) return true;
        var a = dragon.Position;
        var b = baron.Position;
        var dx = b.X - a.X;
        var dz = b.Z - a.Z;
        var squared = dx * dx + dz * dz;
        var t = squared > 0.0 ? Math.Clamp(((center.X - a.X) * dx + (center.Z - a.Z) * dz) / squared, 0.0, 1.0) : 0.0;
        return Distance(center, new Position2(a.X + t * dx, a.Z + t * dz)) < 1200.0;
    }

    private static readonly HashSet<string> LastHitNukes = new(StringComparer.Ordinal)
    {
        "Disintegrate", "NullLance", "Overload", "CassiopeiaTwinFang", "JudicatorReckoning", "SeismicShard",
    };

    private bool StackLastHit(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        if (o.Self.Casting || o.Self.AttackWindup || UnderEnemyTurret(o, me.Position, 0.0)) return false;
        var mana = o.Self.UsesMana && me.MaxMana > 0.0 ? me.Mana / me.MaxMana : 1.0;
        foreach (var s in o.Self.Spells)
        {
            if (!s.Ready || s.Rank == 0 || s.Amount <= 0.0 || o.Time - _slotTried[s.Slot] < 0.5 || o.Time - _slotRefused[s.Slot] < 2.0) continue;
            // Amber Classic (owner, 18 December 2026: "farm with spells"): a unit nuke takes a minion the basic attack cannot (still cooling
            // down past its death, or out of reach): Annie's Q (mana back on a kill), Kassadin's Q, Ryze's Q, Cassiopeia's E, Kayle's Q,
            // Malphite's Q; damage from the data (Effect1 + its AP coefficient), 40% mana kept, no champion in its range.
            if (LastHitNukes.Contains(s.Name))
            {
                var range = EffectiveRange(s);
                var annie = s.Name == "Disintegrate";
                if ((mana < 0.4 && !annie) || o.Self.Buffs.Contains("Pyromania_particle") ||
                    o.Enemies.Any(e => !e.Dead && e.Kind == UnitKind.Hero && e.Targetable && Distance(e.Position, me.Position) <= range + e.Radius))
                    continue;
                var damage = s.Amount + s.Coefficient * me.AbilityPower;
                var reach = me.AttackRange + me.Radius;
                var m = o.Minions.Where(x => x.Team != me.Team && !x.Dead && x.Targetable && x.Lane == o.LaneId && Hittable(o, x) && !LeavesWave(o, x) &&
                        Distance(x.Position, me.Position) <= range + x.Radius && x.HealthAtAttack > 0.0 &&
                        x.HealthAtAttack <= 0.95 * damage * 100.0 / (100.0 + Math.Max(0.0, x.SpellBlock)) &&
                        (o.Self.AttackWait > 0.3 || Distance(x.Position, me.Position) > reach + x.Radius + 50.0 || x.HealthAtAttack > Hit(me, x)))
                    .OrderByDescending(x => x.MaxHealth).FirstOrDefault();
                if (m is null || m.HealthAtAttack <= Hit(me, m) && o.Self.AttackWait <= 0.3 && Distance(m.Position, me.Position) <= reach + m.Radius + 50.0) continue;
                acts.Add(BrainAction.Cast(s.Slot, m.Position, m.Id));
                _slotTried[s.Slot] = o.Time;
                Task = "last-hit-spell";
                return true;
            }
            if (s.Name.Equals("VeigarBalefulStrike", StringComparison.OrdinalIgnoreCase))
            {
                var range = EffectiveRange(s);
                if (mana < 0.3 || o.Enemies.Any(e => !e.Dead && e.Kind == UnitKind.Hero && e.Targetable && Distance(e.Position, me.Position) <= range + e.Radius))
                    continue;
                var damage = s.Amount + s.Coefficient * me.AbilityPower;
                var m = o.Minions.Where(x => x.Team != me.Team && !x.Dead && x.Targetable && x.Lane == o.LaneId && Hittable(o, x) && !LeavesWave(o, x) &&
                        Distance(x.Position, me.Position) <= range + x.Radius && x.HealthAtAttack > 0.0 &&
                        x.HealthAtAttack <= 0.95 * damage * 100.0 / (100.0 + Math.Max(0.0, x.SpellBlock)))
                    .OrderByDescending(x => x.MaxHealth).FirstOrDefault();
                if (m is null) continue;
                acts.Add(BrainAction.Cast(s.Slot, m.Position, m.Id));
                _slotTried[s.Slot] = o.Time;
                Task = "last-hit-spell";
                return true;
            }
            if (s.Name.Equals("SiphoningStrikeNew", StringComparison.OrdinalIgnoreCase) && o.Self.AttackWait <= 0.15)
            {
                var m = o.Minions.Where(x => x.Team != me.Team && !x.Dead && x.Targetable && x.Lane == o.LaneId && Hittable(o, x) && !LeavesWave(o, x) &&
                        Distance(x.Position, me.Position) <= me.AttackRange + me.Radius + x.Radius && x.HealthAtAttack > Hit(me, x) &&
                        x.HealthAtAttack <= (me.AttackDamage + s.Amount) * 100.0 / (100.0 + Math.Max(0.0, x.Armor)))
                    .OrderBy(x => x.HealthAtAttack).FirstOrDefault();
                if (m is null) continue;
                acts.Add(s.Targeting == Unit ? BrainAction.Cast(s.Slot, m.Position, m.Id) : BrainAction.Cast(s.Slot, me.Position, me.Id));
                _slotTried[s.Slot] = o.Time;
                Attack(o, m.Id, m.Position, acts);
                Task = "last-hit-spell";
                return true;
            }
        }
        return false;
    }

    private bool TryLastHit(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        if (_option is Option.Farm or Option.Group or Option.Trade && StackLastHit(o, acts)) return true;
        if (_option is not (Option.Farm or Option.Group or Option.Trade) || o.Self.Casting || o.Self.AttackWindup ||
            o.Self.AttackWait > 0.15 || UnderEnemyTurret(o, me.Position, 0.0))
            return false;
        UnitView? kill = null;
        foreach (var m in o.Minions)
        {
            if (m.Team == me.Team || m.Dead || !m.Targetable || m.Lane != o.LaneId || !Hittable(o, m) ||
                Distance(m.Position, me.Position) > me.AttackRange + me.Radius + m.Radius || LeavesWave(o, m))
                continue;
            if (LastHitNow(me, m) && !Slips(m.Id) && (kill is null || LostSooner(m, kill))) kill = m;
        }
        if (kill is null)
        {
            // A minion about to die a short walk away (out to 400 past its reach) is walked to, when no enemy hero covers the spot.
            UnitView? soon = null;
            foreach (var m in o.Minions)
            {
                if (m.Team == me.Team || m.Dead || !m.Targetable || m.Lane != o.LaneId || !Hittable(o, m) || LeavesWave(o, m)) continue;
                var d = Distance(m.Position, me.Position);
                if (d > me.AttackRange + me.Radius + m.Radius + LastHitWalk || !LastHitNow(me, m) || Slips(m.Id)) continue;
                var spot = Toward(m.Position, me.Position, me.AttackRange + me.Radius + m.Radius - 30.0);
                if (o.Enemies.Any(e => !e.Dead && Distance(e.Position, spot) < e.AttackRange + e.Radius + me.Radius + 100.0)) continue;
                if (soon is null || m.Health < soon.Health) soon = m;
            }
            if (soon is null) return false;
            Task = "last-hit";
            Move(o, Toward(soon.Position, me.Position, me.AttackRange + me.Radius + soon.Radius - 30.0), acts);
            return true;
        }
        Task = "last-hit";
        Orbwalk(o, kill, acts);
        return true;
    }

    // --- the options (Sundial's score()) ---

    private bool _crushWave;

    private void Score(Observation o)
    {
        Array.Clear(_scores);
        _tradeTarget = _allinTarget = _pushTarget = 0;
        var me = o.Self.Unit;
        var hp = me.HealthFraction;
        // Amber Classic (owner, 17 December 2026: "the bots don't understand level gaps or a fed player"): a hero's gold earned weighs in.
        var allyPower = (hp + 0.2) * (me.Level + 3.0) * Edge(me);
        var enemyPower = 0.0;
        var enemiesNear = 0;
        foreach (var a in o.Allies)
            if (!a.Dead && Distance(a.Position, me.Position) < 1200.0) allyPower += (a.Health / Math.Max(1.0, a.MaxHealth) + 0.2) * (a.Level + 3.0) * Edge(a);
        // Sundial server.bot.utility.sr-defense: a retreat keeps counting opponents out to 1800, so one step does not release it.
        var reach = _option == Option.Retreat && o.Lanes.Count == 3 ? RetreatClear : 1400.0;
        foreach (var e in o.Enemies)
        {
            if (e.Dead || Distance(e.Position, me.Position) >= reach) continue;
            enemyPower += (e.Health / Math.Max(1.0, e.MaxHealth) + 0.2) * (e.Level + 3.0) * Edge(e);
            enemiesNear++;
        }
        var aggro = TurretTargetsMe(o);
        var covering = TurretCovering(o, me.Position, 0.0);
        var tanks = 0;
        if (covering is not null)
            foreach (var m in o.Minions)
                if (m.Team == me.Team && !m.Dead && Distance(m.Position, covering.Position) < covering.AttackRange + 50.0) tanks++;

        // Pressing a won fight (this port's rule, see the push score): a bot the turret is not shooting may stand in its reach.
        var pressing2 = covering is not null && o.EnemiesDead >= 2 && hp >= 0.5 &&
            !o.Enemies.Any(e => !e.Dead && Distance(e.Position, covering.Position) < 1500.0) &&
            o.Allies.Any(a => !a.Dead && Distance(a.Position, covering.Position) < 1500.0);
        // Sundial (1600a7dd): a tanked turret is safe only while its health outlasts the turret's hits for twice the turret's reach.
        var outlasts = covering is null || me.Health > covering.AttackDamage * 2.0 *
            (covering.AttackRange + covering.Radius + me.Radius + TurretMargin) / Math.Max(me.MoveSpeed, 1.0);
        var losing = false;
        // Amber Classic (bots-report review, 17 December 2026: 42 of 98 deaths came after an all-in held down to 25-30% health): an all-in it
        // is losing (under half health and the target at least 10 points healthier, not nearly dead) is left at once.
        if (_option == Option.Allin && Enemy(o, _focus) is { } fought && !fought.Dead && hp < Tuning.LosingBelow &&
            fought.Health / Math.Max(1.0, fought.MaxHealth) > hp + 0.1 && fought.Health > 0.25 * fought.MaxHealth &&
            !o.Self.Buffs.Contains("UndyingRage") && !fought.Buffs.Contains("Rebirth"))
            losing = true;
        // A dive in progress stays under the turret until it is hurt (an immortal Tryndamere stays).
        var diving = (o.Lanes.Count == 3 && _option == Option.Allin && Enemy(o, _focus) is { } dived && Dive(o, dived)) ||
            // Amber Classic (Crystal Scar, owner 18 December 2026): a point dive two up holds under the point from its start.
            (o.Map == CrystalScar && o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 1500.0 && Dive(o, e)));
        // Amber Classic (owner, 18 December 2026, game 608 at 22 min: four bots in front of Order's mid turret went push / retreat every
        // second and never took it): the group that the push score lets take a turret without a wave (from 20 minutes or on the team's
        // group plan, as many as the group size, one more than its defenders, 60% health) is not sent back by the turret's cover; the one
        // the turret shoots still leaves (aggro).
        var sieging = covering is not null && (o.Time >= 1200.0 || _plan == Plan.Group) && hp >= 0.6 &&
            1 + o.Allies.Count(a => !a.Dead && Distance(a.Position, me.Position) < 1500.0) is var siegers && siegers >= GroupSize(o) &&
            siegers >= 1 + o.Enemies.Count(e => !e.Dead && Distance(e.Position, covering.Position) < 1500.0);
        var retreat = losing ? 0.85 : diving ? 0.0 : aggro ? 0.95 : covering is not null && (tanks < 2 || !outlasts) && !pressing2 && !sieging ? 0.8 : 0.0;
        var why = losing ? "losing" : diving ? "" : aggro ? "turret-aggro" : retreat > 0.0 ? "turret-cover" : "";
        void Up(double value, string reason)
        {
            if (value <= retreat) return;
            retreat = value;
            why = reason;
        }
        if (hp < Tuning.LowHealth && enemiesNear > 0) Up(0.9, "low-hp");
        else if (hp < Tuning.RetreatLow && enemiesNear > 0) Up(0.7, "retreat-low");
        // Sundial f252daa6 (server.bot.utility.options): an idle Rift hold can be overrun before the first hit; kept while it leaves.
        var surrounded = o.Lanes.Count == 3 && !Tt(o) && enemiesNear >= 2 && (_option == Option.Retreat || IdleHold(o));
        if (enemyPower > Tuning.Outpowered * allyPower && (hp < Tuning.OutnumberedHealth || surrounded) && !Finishing(o)) Up(0.75, "outpowered");
        // Amber Classic (game 569: all 46 bot deaths came during a retreat, most of them outnumbered): two more enemies than its side at
        // 1200 send it back at once, unless the hero it is killing is nearly dead; outmatched by a third, it leaves 15% earlier.
        var alliesClose = 1 + o.Allies.Count(a => !a.Dead && Distance(a.Position, me.Position) < 1200.0);
        var enemiesClose = o.Enemies.Count(e => !e.Dead && Distance(e.Position, me.Position) < 1200.0);
        var finishing = _option == Option.Allin && Enemy(o, _focus) is { } prey && prey.Health < 0.2 * prey.MaxHealth;
        // Amber Classic (owner, 18 December 2026, game 625: "they could have turned on me, I had 15%"): a hero in reach (+200) that its
        // burst kills now, while the danger around does not reach 1.3 times its health, is a kill to finish, not a fight to leave.
        // (The danger leaves out the dying hero itself: it is dead in the first second.)
        if (!finishing) finishing = Finishing(o);
        if (enemiesClose >= alliesClose + 2 && !finishing)
        {
            Up(0.9, "outnumbered");
            if (enemiesClose >= 3) Say(o, "outnumbered", $"Ils sont {enemiesClose}, on recule", $"{enemiesClose} of them, back off", 45.0);
        }
        else if (enemyPower > Tuning.OutpoweredHurt * allyPower && hp < Tuning.OutnumberedHealth + 0.15 && !finishing) Up(0.75, "outpowered-hurt");
        // Amber Classic (owner, 18 December 2026, game 608: Ahri switched retreat / farm every 0.1 s for seconds at a time at the edge of
        // Cassiopeia's reach, one step back, one step in, and missed her last hits): the rules below that start a retreat at a distance
        // keep it 300 further, so one step does not end it (as Sundial's 1400 / 1800).
        var soft = _option == Option.Retreat ? 300.0 : 0.0;
        var danger = Threat(o, me.Position, 0, 1100.0 + soft);
        if (danger >= Tuning.DangerAt * me.Health && hp < Tuning.ThreatHealth) Up(0.8, "danger");
        // Amber Classic (owner, 18 December 2026, review of 175 deaths: the retreat began at 37% health in median and death came 3.3 s later,
        // 47 of them after an all-in): the race. The enemies' burst on it against its health, its own (with the allies near) on the hero it
        // fights: when they take it down sooner by a sixth, and their burst nearly covers its health, it leaves now rather than at a threshold.
        if (!finishing && enemiesNear > 0 && hp < 0.75 && !o.Self.Buffs.Contains("UndyingRage"))
        {
            // Amber Classic (owner, 18 December 2026, game 625: "Urgot and Anivia could have turned on me but ran, I had 15%"): the race
            // is run against the hero it kills soonest in reach (+400), not the nearest or the old focus (a full tank beside a dying
            // carry made it run from the kill); and when its burst kills that hero and theirs does not nearly kill it first (under 1.3
            // times its health), it turns instead.
            var foe = o.Enemies.Where(e => !e.Dead && e.Targetable && e.Kind == UnitKind.Hero &&
                    Distance(e.Position, me.Position) < me.AttackRange + me.Radius + e.Radius + 400.0)
                .OrderByDescending(e => Burst(o, e) / Math.Max(1.0, e.Health)).FirstOrDefault()
                ?? Enemy(o, _focus) ?? o.Enemies.Where(e => !e.Dead && e.Kind == UnitKind.Hero)
                .OrderBy(e => Distance(e.Position, me.Position)).FirstOrDefault();
            if (foe is not null && Distance(foe.Position, me.Position) < 1100.0 + soft)
            {
                var theirs = danger / Math.Max(1.0, me.Health);
                // Like for like with the threat (a few seconds, three attacks): Burst, its combo and critical strikes counted.
                var mine = Burst(o, foe) / Math.Max(1.0, foe.Health);
                var turns = mine >= 1.0 && Threat(o, me.Position, foe.Id, 1100.0 + soft) < 1.3 * me.Health;
                if (theirs >= 0.8 && theirs > Tuning.RaceMargin * mine && !turns) Up(0.82, "race");
            }
        }
        // Amber Classic (owner, 18 December 2026: "the bots run away oddly (Kennen)": game 625, 10 of Kennen's 15 retreats were "mobbed"):
        // minion fire alone is a reason to leave when it would take 15% of its health in the trade (8% before), not a couple of minions.
        var mobbed = MinionsOn(o, null) * TradeSeconds > Tuning.MobShare * me.Health;
        if (mobbed && (enemiesNear > 0 || Progress(o, me.Position) >= WaveHome)) Up(0.66, "mobbed");
        var pressing = Presser(o);
        if (pressing is not null && hp < 0.55 && hp < pressing.Health / Math.Max(1.0, pressing.MaxHealth) - 0.15)
            Up(0.66, "pressed");
        // Amber Classic (owner, 17 December 2026: the bots retreat too late, at 19-38% health, and die on the way): with a person in reach
        // and not the numbers, it leaves at its retreat threshold + 15%.
        if (!finishing && hp < Tuning.RetreatLow + 0.15 && alliesClose <= enemiesClose &&
            o.Enemies.Any(e => !e.Dead && e.Human && Distance(e.Position, me.Position) < 900.0 + soft))
            Up(0.75, "person");
        // Near a hero clearly ahead of it, without the numbers, it leaves before the fight rather than during it.
        if (!finishing && hp < Tuning.AheadHealth && alliesClose <= enemiesClose &&
            o.Enemies.FirstOrDefault(e => !e.Dead && Ahead(me, e) && Distance(e.Position, me.Position) < 1000.0 + soft) is { } bully)
        {
            // Owner, 17 December 2026: the "X is fed, careful" line is gone.
            Up(0.72, "ahead");
        }
        if (Untouchable(o)) retreat = 0.0;
        _scores[(int)Option.Retreat] = retreat;
        RetreatWhy = retreat > 0.0 ? why : "";

        double bestAllin = 0, bestTrade = 0;
        foreach (var e in o.Enemies)
        {
            if (e.Dead || !e.Targetable) continue;
            var d = Distance(e.Position, me.Position);
            var dive = ((o.Lanes.Count == 3 || o.Map == CrystalScar) && Dive(o, e)) || GarrisonDive(o, e) is not null;
            var guarded = UnderEnemyTurret(o, e.Position, 0.0) && !dive;
            var ehp = e.MaxHealth > 0.0 ? e.Health / e.MaxHealth : 1.0;
            var strike = me.AttackRange + me.Radius + e.Radius;
            if (d > strike && _chaseOff.TryGetValue(e.Id, out var off) && o.Time < off) continue;
            // A hero clearly ahead of it (two levels, 1500 gold, or fed) is fought only nearly dead, or with more allies than enemies.
            if (Ahead(me, e) && ehpOf(e) > 0.3 && 1 + o.Allies.Count(a => !a.Dead && Distance(a.Position, me.Position) < 1200.0) <= enemiesNear) continue;
            // Sundial server.bot.utility.sr-chase: no new chase into its fountain or turret cover.
            if (o.Lanes.Count == 3 && d > strike && !dive &&
                (Distance(e.Position, o.EnemyFountain) < 1500.0 || UnderEnemyTurret(o, e.Position, TurretMargin))) continue;
            // A dive (see Dive) beats taking the turret: the hero first.
            if (dive && d < 1500.0 && 0.9 > bestAllin) { bestAllin = 0.9; _allinTarget = e.Id; }
            var standAt = d > strike ? Toward(e.Position, me.Position, strike) : me.Position;
            var wave = MinionsOn(o, standAt) * TradeSeconds;
            var costly = wave > Tuning.TradeWaveCost * me.Health;
            var survives = hp >= Tuning.AllinHealthFloor && Threat(o, e.Position, 0) + wave < me.Health;
            // Amber Classic (game 582: Caitlyn went all in from up to 1300 on a hurt Vayne, five times in five minutes, walking into Sona and
            // dying three times): the burst all-in starts within 400 of its reach, not from across the lane.
            var plan = PlanOn(o, e);
            // Amber Classic (owner, 18 December 2026: a memory of good and bad decisions, bounded): what past all-ins like this one gave.
            var learnedAllin = Learned(o, e, "allin");
            var learnedTrade = Learned(o, e, "trade");
            if (d < Math.Min(1300.0, strike + Tuning.AllinReach) && plan.Kills(e, Tuning.BurstShare * (e.Human ? o.PersonBurst : 1.0) / learnedAllin) && survives &&
                plan.Taken < Tuning.AllinTaken * me.Health && !(plan.Bait && !plan.Kills(e, 1.25)) && !guarded)
            {
                var s = 0.85 + 0.1 * (1.0 - ehp) - (d > 900.0 ? 0.1 : 0.0);
                if (s > bestAllin) { bestAllin = s; _allinTarget = e.Id; }
            }
            var spent = o.Time >= _tradeRest &&
                o.Self.Spells.Count(s => s.Slot < Ultimate && s.Rank > 0 && !s.Ready && s.Cooldown > 1.0) >= 2 &&
                !o.Self.Spells.Any(s => s.Slot < Ultimate && s.Rank > 0 && s.Ready);
            var winning = ehp < Tuning.FinishBelow && hp - ehp >= Tuning.FinishLead;
            var heldBack = ((Resting(o) || spent) && pressing is null && !winning) || mobbed || costly;
            var poke = hp >= Tuning.PokeHealth && enemyPower <= 1.2 * allyPower ? 900.0 : 350.0;
            // Amber Classic (owner, 18 December 2026): no trade into the hero's wave, or after a hero walking back to its wave or turret,
            // unless it pays (the minions that turn on it counted); the trade under way is kept.
            // Trades that went badly in this situation (learned under 0.85) are opened only when they pay.
            var unpaid = (plan.InWave || plan.Bait || learnedTrade < 0.85) && !plan.Pays(me, e, learnedTrade) &&
                !(_option == Option.Trade && _focus == e.Id);
            // Amber Classic (owner, 18 December 2026: "a plan over several seconds, as a human would"): with the kill there once its spells
            // are back (1.5 s), it opens no trade that would spend them now; the all-in comes when they are ready.
            if (plan.KillsSoon(e, Tuning.BurstShare * (e.Human ? o.PersonBurst : 1.0)) && d < strike + 400.0 && !guarded && _option != Option.Trade)
            {
                unpaid = true;
                if (o.Time - _waitSaid > 10.0) { _summonerNotes.Add($"why wait: spells for {e.Champion}"); _waitSaid = o.Time; }
            }
            if (d < me.AttackRange + me.Radius + e.Radius + poke && hp >= 0.3 && !guarded && !heldBack && !unpaid &&
                !UnderEnemyTurret(o, me.Position, 0.0) && danger < 1.5 * me.Health)
            {
                var s = 0.62 + 0.2 * (hp - ehp);
                if (s > bestTrade) { bestTrade = s; _tradeTarget = e.Id; }
            }
            // Amber Classic (owner, 18 December 2026: "last-hit punish"): the hero stepping up to take a minion, when the trade pays.
            if (!guarded && !mobbed && danger < 1.2 * me.Health && bestTrade < 0.72 && PunishLastHit(o, e) && plan.Pays(me, e, learnedTrade) &&
                Cooperates("punish", e.Id, o.Time))
            {
                bestTrade = 0.72;
                _tradeTarget = e.Id;
            }
            if (e.Recalling && d < RecallChase && hp >= 0.3 && !guarded && !UnderEnemyTurret(o, me.Position, 0.0) &&
                danger < 1.5 * me.Health && enemyPower <= 1.2 * allyPower && bestTrade < 0.8)
            {
                bestTrade = 0.8;
                _tradeTarget = e.Id;
            }
        }
        // NOT SUNDIAL (aggressive tuning): with its side at least as many and as strong as theirs, it fights the weakest hero in reach.
        var alliesNear = 1 + o.Allies.Count(a => !a.Dead && Distance(a.Position, me.Position) < 1200.0);
        if (enemiesNear > 0 && alliesNear >= enemiesNear && enemyPower <= Tuning.FightOdds * allyPower && hp >= Tuning.FightHealth &&
            !aggro && !UnderEnemyTurret(o, me.Position, 0.0))
        {
            UnitView? weakest = null;
            foreach (var e in o.Enemies)
            {
                if (e.Dead || !e.Targetable || UnderEnemyTurret(o, e.Position, 0.0)) continue;
                if (Distance(e.Position, me.Position) > me.AttackRange + me.Radius + e.Radius + Tuning.FightReach) continue;
                if (o.Lanes.Count == 3 && Distance(e.Position, o.EnemyFountain) < 1500.0) continue;
                if (weakest is null || e.Health < weakest.Health) weakest = e;
            }
            // Amber Classic (game 569: about 30 all-ins a bot that ended with no kill and no death): a team fight is opened on a
            // hero below 60% of its health, or with one more ally than enemies.
            if (weakest is not null && weakest.Health >= 0.6 * weakest.MaxHealth && alliesNear < enemiesNear + 1) weakest = null;
            // Its spells back within 1.5 s make the kill: it waits for them (a new all-in only; one under way goes on).
            if (weakest is not null && _option != Option.Allin && PlanOn(o, weakest).KillsSoon(weakest, Tuning.BurstShare * (weakest.Human ? o.PersonBurst : 1.0)))
                weakest = null;
            if (weakest is not null)
            {
                var s = 0.78 + 0.1 * (1.0 - weakest.Health / Math.Max(1.0, weakest.MaxHealth)) + 0.04 * (alliesNear - enemiesNear);
                if (s > bestAllin) { bestAllin = Math.Min(s, 0.95); _allinTarget = weakest.Id; }
            }
        }
        // An all-in under way is kept while its hero stays in reach and it is not outnumbered (one dropped halfway kills nobody).
        // Team play (owner, 17 December 2026): an ally fighting an enemy hero within 2000 is joined when its side would match theirs.
        if (hp >= 0.5 && !aggro && !Heimer(o) && !UnderEnemyTurret(o, me.Position, 0.0) && !Minded(o))
            foreach (var ally in o.Allies)
            {
                if (ally.Dead || Distance(ally.Position, me.Position) > 2000.0) continue;
                var foe = o.Enemies.FirstOrDefault(e => !e.Dead && e.Targetable && Distance(e.Position, ally.Position) < 700.0 &&
                    (ally.AttackTarget == e.Id || e.AttackTarget == ally.Id) && !UnderEnemyTurret(o, e.Position, 0.0));
                if (foe is null) continue;
                var side = 1 + o.Allies.Count(a => !a.Dead && Distance(a.Position, foe.Position) < 1200.0);
                var theirs = o.Enemies.Count(e => !e.Dead && Distance(e.Position, foe.Position) < 1200.0);
                if (side < theirs || bestAllin >= 0.82) continue;
                bestAllin = 0.82;
                _allinTarget = foe.Id;
                if (Distance(foe.Position, me.Position) > 1200.0)
                    Say(o, "help", $"J'arrive aider {Pretty(ally.Champion)}", $"Coming to help {Pretty(ally.Champion)}", 45.0);
                break;
            }
        // Not into the cover the chase rule stops at (game 578: the kept all-in and the chase stop took turns for 8 s).
        if (_option == Option.Allin && Enemy(o, _focus) is { } focused && !focused.Dead && focused.Targetable && hp >= Tuning.AllinHealthFloor &&
            Distance(focused.Position, me.Position) < me.AttackRange + me.Radius + focused.Radius + 500.0 &&
            !(o.Time < (_chaseOff.TryGetValue(focused.Id, out var stopped) ? stopped : 0.0)) &&
            !(o.Lanes.Count == 3 && !Dive(o, focused) && Distance(focused.Position, me.Position) > me.AttackRange + me.Radius + focused.Radius &&
              (UnderEnemyTurret(o, focused.Position, TurretMargin) || UnderEnemyTurret(o, me.Position, TurretMargin) ||
               Distance(focused.Position, o.EnemyFountain) < 1500.0)) &&
            enemiesNear <= 1 + o.Allies.Count(a => !a.Dead && Distance(a.Position, me.Position) < 1200.0) && bestAllin < 0.8)
        {
            bestAllin = 0.8;
            _allinTarget = focused.Id;
        }
        // Amber Classic (owner, 18 December 2026, game 590 at 8:00: Malphite's gank on the bot lane, Ashe flashed out and they kept chasing her,
        // kited, instead of turning on Sona): a hero of the all-in that gets away (out of reach, walking off at least as fast, not held) gives
        // way to another hero within reach + 300.
        if (_option == Option.Allin && Enemy(o, _focus) is { } fleeing && !fleeing.Dead && !fleeing.Immobile &&
            Distance(fleeing.Position, me.Position) > me.AttackRange + me.Radius + fleeing.Radius &&
            fleeing.MoveSpeed >= me.MoveSpeed - 10.0 && fleeing.Path.Count > 0 &&
            Distance(fleeing.Path[^1], me.Position) > Distance(fleeing.Position, me.Position) + 50.0 &&
            o.Enemies.Where(e => e.Id != fleeing.Id && !e.Dead && e.Targetable && e.Kind == UnitKind.Hero &&
                    Distance(e.Position, me.Position) <= me.AttackRange + me.Radius + e.Radius + 300.0 &&
                    (!UnderEnemyTurret(o, e.Position, 0.0) || (o.Lanes.Count == 3 && Dive(o, e))))
                .OrderBy(e => Distance(e.Position, me.Position)).FirstOrDefault() is { } nearer && bestAllin <= 0.85)
        {
            bestAllin = 0.85;
            _allinTarget = nearer.Id;
        }
        // Amber Classic (owner, 18 December 2026: "focus" calls): in a fight of two or more on each side, the team's focus is the hero it all-ins.
        if (TeamFocus(o, alliesNear, enemiesNear, bestAllin) is { } called)
        {
            _allinTarget = called.Id;
            bestAllin = Math.Max(bestAllin, 0.86);
        }
        // Amber Classic (owner, 18 December 2026: teamwork): a hero a teammate holds, the jungler's gank on its lane.
        TeamPlay(o, ref bestAllin);
        LatePeel(o, ref bestAllin);
        BreakEgg(o, ref bestAllin);
        // Amber Classic (owner, 17 December 2026, game 578: "duo lane never regroup on death; we can kill them one by one"): in the laning
        // phase, a bot whose lane partner is dead, recalling or gone fights no two of them; it keeps out of their reach (finishing a hero
        // under a quarter of its health in reach aside) until its partner is back.
        if (PartnerGone(o) && o.Enemies.Count(e => !e.Dead && Distance(e.Position, me.Position) < 1500.0) >= 2)
        {
            var kill = Enemy(o, _allinTarget) is { } low && low.Health < 0.25 * low.MaxHealth &&
                Distance(low.Position, me.Position) <= me.AttackRange + me.Radius + low.Radius + 100.0;
            if (!kill) bestAllin = 0.0;
            bestTrade = 0.0;
            if (!kill && o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 1100.0))
            {
                _scores[(int)Option.Retreat] = Math.Max(_scores[(int)Option.Retreat], 0.7);
                Say(o, "alone", "Seul contre deux, je joue safe", "Alone vs two, playing safe", 60.0);
            }
        }
        // Heimerdinger fights by his turrets: an all-in on a hero more than 900 from them only when it is nearly dead.
        if (Heimer(o) && Enemy(o, _allinTarget) is { } heimerPrey && heimerPrey.Health > 0.3 * heimerPrey.MaxHealth &&
            (TurretNest(o) is not { } nest || Distance(heimerPrey.Position, nest) > 900.0))
            bestAllin = 0.0;
        // A missing enemy last seen within 3500: no trade, and an all-in only on a hero nearly dead, for 15 s.
        if (_danger.Any(d => o.Time < d.Value.Until && Distance(d.Value.At, me.Position) < 3500.0))
        {
            bestTrade *= 0.6;
            if (Enemy(o, _allinTarget) is not { } prey2 || prey2.Health > 0.3 * prey2.MaxHealth) bestAllin = 0.0;
        }
        // A duo lane engages together: no all-in on a healthy hero with its partner more than 1000 away and two enemies in the lane.
        if (LanePartner(o) is { } mate && !mate.Dead && Distance(mate.Position, me.Position) > 1000.0 && enemiesNear >= 2 &&
            Enemy(o, _allinTarget) is { } duoPrey && duoPrey.Health > 0.3 * duoPrey.MaxHealth)
            bestAllin = 0.0;
        // Amber Classic (bots-report review: 72% of 1373 all-ins ended with no kill and no death, the hero walking away): a new all-in on a hero
        // beyond its reach + 200 needs to be faster than it, or the hero held, or nearly dead.
        if (_option != Option.Allin && Enemy(o, _allinTarget) is { } runner && !runner.Immobile && runner.Health > 0.3 * runner.MaxHealth &&
            Distance(runner.Position, me.Position) > me.AttackRange + me.Radius + runner.Radius + 200.0 && me.MoveSpeed <= runner.MoveSpeed + 15.0 &&
            !Heimer(o) && !o.Allies.Any(a => !a.Dead && (a.AttackTarget == runner.Id || runner.AttackTarget == a.Id)))
            bestAllin = Math.Min(bestAllin, 0.0);
        // Amber Classic (owner, 18 December 2026, game 610 at 5:40: Ryze fled at 4% from a hurt person who chased him under Ryze's own
        // turret, and the turret took the kill, so no gold): a hero standing under its own turret that it can kill now is turned on, at
        // any health of its own; its retreat gives way (see TurnOn).
        _turnOn = TurnOn(o) is { } chaser ? chaser.Id : 0;
        if (_turnOn != 0)
        {
            bestAllin = Math.Max(bestAllin, 0.97);
            _allinTarget = _turnOn;
            _scores[(int)Option.Retreat] = Math.Min(_scores[(int)Option.Retreat], 0.5);
        }
        if (_turnOn == 0) MindFight(o, ref bestAllin, ref bestTrade);
        LureScore(o, ref bestAllin, ref bestTrade);
        RageScore(o, ref bestAllin, ref bestTrade);
        _scores[(int)Option.Allin] = bestAllin;
        _scores[(int)Option.Trade] = bestTrade;
        Taste(o);

        var bestPush = 0.0;
        var pushDistance = double.MaxValue;
        _crushWave = false;
        // Amber Classic (owner, 17 December 2026, game 569 at 41:42: four bots stacked at the enemy base's entrance, its outer structures
        // down): from 20 minutes (owner) a team of three or more reaches for the base's structures from farther, unseen ones too (walking to them).
        var lateReach = (o.Time >= 1200.0 || _plan == Plan.Group) && hp >= 0.6 &&
            1 + o.Allies.Count(a => !a.Dead && Distance(a.Position, me.Position) < 1500.0) >= GroupSize(o);
        _breach = Breach(o);
        foreach (var s in o.Structures)
        {
            if (s.Team == me.Team || s.Dead || s.Guardian || (!s.Targetable && !lateReach) || (s.RoleLane >= 0 && s.RoleLane != o.LaneId && !lateReach)) continue;
            if (Distance(s.Position, me.Position) > (lateReach || s.Id == _breach?.Id ? 4500.0 : 2000.0)) continue;
            // 1.0.0.150 (owner, 22 December 2026): the team goes for one structure. Each bot took the nearest one, and three of them stood 80 s
            // in the jungle at the same distance from two turrets, a step to one, a step to the other.
            if (Minded(o) && !o.Mind!.Laning && (_errand.Kind == TeamMind.Errand.Press ? s.Id != _errand.Target
                    : s.RoleLane >= 0 ? s.RoleLane != o.LaneId || Distance(s.Position, me.Position) > 2000.0 : Distance(s.Position, me.Position) > 2000.0)) continue;
            // It is ahead of its team: it waits for them short of the structure.
            if (Minded(o) && _errand.Kind == TeamMind.Errand.Press && s.Id == _errand.Target && Progress(o, s.Position) > _errand.Depth) continue;
            var under = o.Minions.Count(m => m.Team == me.Team && !m.Dead && Distance(m.Position, s.Position) < s.AttackRange + 150.0);
            var defenders = o.Enemies.Count(e => !e.Dead && Distance(e.Position, s.Position) < 1500.0);
            var breach = s.Id == _breach?.Id;
            var attackers = breach ? Company(o, s) : 1 + o.Allies.Count(a => !a.Dead && Distance(a.Position, s.Position) < 1500.0);
            var late = o.Time >= 600.0;
            var siege = late && hp >= 0.55 && attackers >= defenders && under >= 3 && !aggro;
            var held = defenders == 0 || (attackers >= defenders + 1 && hp >= 0.4) || siege ||
                // The team has weighed the fight there (TeamMind.Press); the nexus and an inhibitor do not strike back.
                (breach && s.Kind != UnitKind.Turret);
            // NOT SUNDIAL (this port's own rule): two enemy heroes dead and none at the structure, a healthy team takes it without
            // waiting for a wave, as players press a won fight; Sundial's turret push wants two of its minions under the turret.
            var opening = o.EnemiesDead >= 2 && defenders == 0 && hp >= 0.5 && attackers >= 2;
            // Amber Classic (owner, 17 December 2026: "the bots don't finish the game", game 569 at 40 minutes, about 1000 s of each
            // bot's game spent grouping outside turret range): from 20 minutes three healthy bots that outnumber the defenders take a
            // turret without a wave, the turret's shots shared between them.
            // The group it walks with counts (the structure may be far yet).
            var group = Math.Max(attackers, lateReach ? 1 + o.Allies.Count(a => !a.Dead && Distance(a.Position, me.Position) < 1500.0) : 0);
            var dive = (o.Time >= 1200.0 || _plan == Plan.Group) && group >= GroupSize(o) && group >= defenders + 1 && hp >= 0.6 && !aggro;
            // Amber Classic (owner, 18 December 2026: "they wait in front of the towers, regroup, and don't know what to do; they dare not
            // dive or hit the tower"; "pressure after a kill: chain straight into another objective"): a turret its side kills before the
            // turret's shots (shared between the attackers) take 60% of its health is taken; one of the enemy dead and nobody defending,
            // a turret with a minion under it or under half its health is taken; a group stalled 15 s by an enemy structure dives with
            // as many as the defenders.
            if (s.Kind == UnitKind.Turret && !dive && s.Targetable && hp >= 0.45 && defenders <= attackers - 1 && TurretFalls(o, s, attackers))
                dive = true;
            if (s.Kind == UnitKind.Turret && !dive && s.Targetable && o.EnemiesDead >= 1 && defenders == 0 && hp >= 0.5 &&
                (under >= 1 || TurretFalls(o, s, attackers)))
                dive = true;
            if (!dive && s.Targetable && MindPresses(o, s, attackers, defenders, under)) dive = true;
            if (!dive && Stalled(o) && group >= GroupSize(o) && group >= defenders && hp >= 0.5) dive = true;
            // 1.0.0.150 (22 December 2026): two enemies dead, a stalled group or three of them at twenty minutes are no shield: with none of its
            // minions there the turret shoots the heroes, so it is struck only if it falls first.
            // (Its own share of the shots, though, is the team's to weigh when the team goes for the base without a wave: Orders.Bare.)
            var bare = breach && _errand.Bare && s.Targetable && hp >= 0.4 && attackers >= Math.Max(2, defenders);
            if (bare) dive = true;
            if (Minded(o) && s.Kind == UnitKind.Turret && under == 0 && (dive || opening) && !bare && !TurretFalls(o, s, attackers)) dive = opening = false;
            // Amber Classic (owner, 18 December 2026, Twisted Treeline: "Ryze and Skarner go forward and back, they don't crush the wave that
            // would take them to the turret / nexus"): an enemy wave in front of the structure (within its reach + 700, and 1600 of the bot)
            // is cleared before a dive without minions, so its own wave comes up to tank.
            if (dive && !bare && under < 2 && o.Minions.Any(m => m.Team != me.Team && !m.Dead && m.Targetable &&
                    Distance(m.Position, s.Position) < s.AttackRange + 700.0 && Distance(m.Position, me.Position) < 1600.0))
            {
                dive = false;
                _crushWave = true;
            }
            if (!s.Targetable && !dive) continue;
            // Game 625 at 28:20: Urgot and Ryze went push / turret-cover every two seconds for 20 s at the mid turret: a wave push (0.65)
            // counted minions within the turret's reach + 150 and wanted none of the health the cover rule wants, so the cover sent back
            // whom the push sent in. A wave push now asks what the cover asks: two minions within its reach + 50, and the health to
            // walk out of its reach twice under its shots.
            var tanked = o.Minions.Count(m => m.Team == me.Team && !m.Dead && Distance(m.Position, s.Position) < s.AttackRange + 50.0) >= 2 &&
                me.Health > s.AttackDamage * 2.0 * (s.AttackRange + s.Radius + me.Radius + TurretMargin) / Math.Max(me.MoveSpeed, 1.0);
            if (s.Kind == UnitKind.Turret && !(siege || opening || dive) && !tanked) continue;
            var v = s.Kind == UnitKind.Turret
                ? ((under >= 2 || opening || dive) && (s.AttackTarget != me.Id || dive) && (held || dive) ? (siege || opening || dive ? 0.86 : 0.65) : 0.0)
                : (held && !UnderEnemyTurret(o, s.Position, -100.0) ? (late || opening ? 0.88 : 0.7) : 0.0);
            // The nearest of equal worth: the base is taken from its edge in.
            if (v > bestPush + 1e-9 || (v > 0.0 && Math.Abs(v - bestPush) < 1e-9 && Distance(s.Position, me.Position) < pushDistance))
            {
                bestPush = v;
                _pushTarget = s.Id;
                pushDistance = Distance(s.Position, me.Position);
            }
        }
        _scores[(int)Option.Push] = bestPush;
        // Amber Classic (owner, 18 December 2026, game 625: "almost no turret fell, it is a disaster": in 20 minutes the Order bots left an
        // enemy turret's cover 24 to 39 times each and spent a third of the game grouping): the cover retreat (0.8, under two of its minions
        // there) beat a dive the push rules had judged good (the turret falls first, a kill's pressure, a stalled group), so they walked
        // in and out. A dive on the turret that covers it now holds.
        if (bestPush >= 0.86 && RetreatWhy == "turret-cover" && TurretCovering(o, me.Position, 0.0) is { } cover && cover.Id == _pushTarget)
        {
            _scores[(int)Option.Retreat] = 0.0;
            RetreatWhy = "";
        }
        // 1.0.0.150 (23 December 2026): so does the team's own dive. Its shots are weighed already, shared between those who strike it; each turned back at
        // the first one, and four in full health stood eighteen seconds before the nexus's turret, nobody there to defend it, without a blow.
        if (bestPush >= 0.86 && RetreatWhy == "turret-aggro" && Storms(o))
        {
            _scores[(int)Option.Retreat] = 0.0;
            RetreatWhy = "";
        }
        Sacrifice(o);
        _scores[(int)Option.Farm] = !Marches(o) && o.Minions.Any(m => m.Team != me.Team && !m.Dead && m.Targetable && Waves(o, m) &&
            Distance(m.Position, me.Position) < 1600.0 && (_crushWave || !BehindTheirTurret(o, m))) ? (_crushWave ? 0.7 : 0.45) : 0.0;   // 1200 before (game 582: Caitlyn grouped 204 s of 300, 3 minions)
        _scores[(int)Option.Group] = 0.3;
    }

    private bool Resting(Observation o) => !Brawls(o) && o.Time >= _tradeUntil && o.Time < _tradeRest;

    /// <summary>The lengths of this trade and of the pause after it, its own each time, from a temper fixed all game.</summary>
    private void BeginTrade(Observation o)
    {
        var h = unchecked(o.Self.Unit.Id * 2654435761u ^ (_trades++ * 40503u + 0x9E3779B9u));
        h ^= h >> 15;
        h = unchecked(h * 2246822519u);
        h ^= h >> 13;
        var t = unchecked((o.Self.Unit.Id ^ _seed) * 2246822519u);
        t ^= t >> 15;
        t = unchecked(t * 2654435761u);
        t ^= t >> 13;
        var temper = TemperLow + (TemperHigh - TemperLow) * (t & 0xFF) / 255.0;
        _tradeUntil = o.Time + (Tuning.TradeBurst + Tuning.TradeBurstSpread * (h & 0xFF) / 255.0) / temper;
        _tradeRest = _tradeUntil + (Tuning.TradePause + Tuning.TradePauseSpread * ((h >> 8) & 0xFF) / 255.0) * temper;
    }

    private UnitView? Presser(Observation o)
    {
        var me = o.Self.Unit;
        UnitView? by = null;
        foreach (var e in o.Enemies)
        {
            var d = Distance(e.Position, me.Position);
            if (!e.Dead && e.AttackTarget == me.Id && d < e.AttackRange + e.Radius + me.Radius + 300.0 &&
                (by is null || d < Distance(by.Position, me.Position)))
                by = e;
        }
        return by;
    }

    /// <summary>Damage a second from the enemy minions attacking it (anywhere), or from those within their call of a point.</summary>
    private static double MinionsOn(Observation o, Position2? at)
    {
        var me = o.Self.Unit;
        var taken = 100.0 / (100.0 + Math.Max(0.0, me.Armor));
        var dps = 0.0;
        foreach (var m in o.Minions)
            if (m.Team != me.Team && !m.Dead && m.Lane == o.LaneId &&
                (at is Position2 p ? Distance(m.Position, p) < MinionCall : m.AttackTarget == me.Id))
                dps += MinionHitsASecond * m.AttackDamage * taken;
        return dps;
    }

    /// <summary>What it and the allies near the target take off it in a few seconds (Sundial's kill estimate).</summary>
    /// <summary>A basic spell's damage at its rank: its 1.0.0.132 reading at rank 5 (ultimate 3) scaled down, plus its AP ratio; 0 unknown.</summary>
    private static double SpellHit(Observation o, SpellView s)
    {
        if (s.Facts.Damage <= 0.0) return 0.0;
        var top = s.Slot == Ultimate ? 3.0 : 5.0;
        return s.Facts.Damage * (0.3 + 0.7 * Math.Clamp(s.Rank, 1, (int)top) / top) + s.Facts.ApRatio * o.Self.Unit.AbilityPower;
    }

    /// <summary>
    /// A laning wave spell worth its mana: it kills two minions or more around <paramref name="center"/>, and the mana left after it still
    /// pays for the other ready basic spells. A spell whose damage is unknown keeps the older rule.
    /// </summary>
    private static bool FarmKills(Observation o, SpellView s, UnitView center, double area, List<UnitView> foes)
    {
        var hit = SpellHit(o, s);
        if (hit <= 0.0) return true;
        var me = o.Self.Unit;
        var kept = o.Self.Spells.Where(x => x.Slot != s.Slot && x.Slot != Ultimate && x.Rank > 0 && x.Ready).Sum(x => Math.Max(0.0, x.ManaCost));
        if (o.Self.UsesMana && me.Mana - s.ManaCost < kept) return false;
        var kills = foes.Count(m => Distance(m.Position, center.Position) <= area + m.Radius &&
            m.Health <= (s.Facts.Physical ? hit * 100.0 / (100.0 + Math.Max(0.0, m.Armor)) : hit * 100.0 / (100.0 + Math.Max(0.0, m.SpellBlock))));
        return kills >= 2;
    }

    /// <summary>
    /// Amber Classic (owner, 18 December 2026, game 610): the enemy hero under its own turret that it kills now, or null. The hero stands in
    /// one of its team's turrets' reach and within the reach of its basic attack or of a ready damaging spell; one basic attack, its ready
    /// spells, its allies near the hero and one shot of that turret take the hero's health; no other enemy hero is within 1100 of it; and
    /// one basic attack of the hero, when it is in the hero's reach, does not kill it first. Its own health does not matter: the turret covers it, and the kill is its gold.
    /// </summary>
    private UnitView? TurnOn(Observation o)
    {
        var me = o.Self.Unit;
        if (me.Dead || o.Self.Channeling) return null;
        foreach (var e in o.Enemies.Where(x => !x.Dead && x.Targetable && x.Kind == UnitKind.Hero).OrderBy(x => x.Health))
        {
            var turret = o.Structures.FirstOrDefault(s => s.Kind == UnitKind.Turret && s.Team == me.Team && !s.Dead &&
                Distance(s.Position, e.Position) <= s.AttackRange + s.Radius + e.Radius);
            if (turret is null) continue;
            var reach = me.AttackRange + me.Radius + e.Radius;
            foreach (var s in o.Self.Spells)
                if (s.Ready && s.Rank > 0 && (s.Facts.Damage > 0.0 || (s.Flags & AffectEnemies) != 0)) reach = Math.Max(reach, s.Range);
            if (Distance(e.Position, me.Position) > reach) continue;
            if (o.Enemies.Any(x => !x.Dead && x.Id != e.Id && Distance(x.Position, me.Position) < 1100.0)) continue;
            if (Distance(e.Position, me.Position) <= e.AttackRange + e.Radius + me.Radius + 100.0 &&
                e.AttackDamage * 100.0 / (100.0 + Math.Max(0.0, me.Armor)) >= me.Health) continue;
            var shot = TurretShot(turret, e.Armor);
            if (Burst(o, e, autos: 1.0) + shot >= e.Health) return e;
        }
        return null;
    }

    /// <summary>
    /// Amber Classic (owner, 18 December 2026, a player on game 597: "the J4 bot was scary at level 1, then at level 2 a joke: E Q on sight,
    /// you kill him in your minions, or bait and dodge"; "the bots don't use their spells without thinking but build a plan to a kill"),
    /// for every champion: what an engage on this hero would deal and cost.
    /// <list type="bullet">
    /// <item>Dealt: its ready spells and the attacks of the window (2 s and the longest hold of its ready spells, 2.5 s at most), the
    /// allies near the target; a short-range champion that cannot reach a hero beyond its reach (no ready mover, the hero not held) gets one
    /// attack.</item>
    /// <item>Taken: the enemy heroes' threat where it would stand, the enemy minions within 700 of the target turning on it for the window
    /// (they answer an attack on their champion), the turret's shots if it stands under one.</item>
    /// <item>InWave: two or more enemy minions within 600 of the target. Bait: the hero walks off toward its turret or its wave
    /// (three minions within 500 of where it goes) while out of reach.</item>
    /// </list>
    /// </summary>
    internal readonly record struct EngagePlan(double Dealt, double Taken, bool InWave, bool Bait, double DealtSoon = 0.0)
    {
        /// <summary>With its spells back within SoonSeconds, it would take the hero; not now.</summary>
        public bool KillsSoon(UnitView target, double share) => !Kills(target, share) && DealtSoon >= share * target.Health;
        public bool Kills(UnitView target, double share) => Dealt >= share * target.Health;
        /// <summary>A trade that pays: its share of the target's health beats the share of its own it loses.</summary>
        public bool Pays(UnitView me, UnitView target, double learned = 1.0) =>
            Dealt / Math.Max(1.0, target.Health) >= 1.2 / learned * Taken / Math.Max(1.0, me.Health);
    }

    /// <summary>
    /// A mover onto a hero out of reach (Jarvan's Dragon Strike, Xin Zhao's charge, Irelia's Bladesurge, Pantheon's leap...) goes in an all-in
    /// whose plan takes the hero (or with an ally already on it, or a dive), or after a hero under 40% walking off; never into a bait.
    /// </summary>
    private bool DashEngage(Observation o, UnitView target)
    {
        var me = o.Self.Unit;
        if (o.Lanes.Count == 3 && Dive(o, target)) return true;
        var plan = PlanOn(o, target);
        var fleeing = target.Path.Count > 0 && Distance(target.Path[^1], me.Position) > Distance(target.Position, me.Position);
        if (target.Health < 0.4 * target.MaxHealth && fleeing && plan.Taken < me.Health) return true;
        if (_option != Option.Allin || plan.Taken >= 0.85 * me.Health) return false;
        if (o.Allies.Any(a => !a.Dead && Distance(a.Position, target.Position) < 700.0 && a.AttackTarget == target.Id)) return true;
        return plan.Kills(target, Tuning.BurstShare * (target.Human ? o.PersonBurst : 1.0) / Learned(o, target, "allin")) &&
            !(plan.Bait && !plan.Kills(target, 1.25));
    }

    /// <summary>Lane minions' experience reaches 1250 (Map1 EXP_GIVEN_RADIUS); the bot keeps 150 inside it.</summary>
    private const double XpReach = 1100.0;
    private static readonly HashSet<string> LifeRetreats = new(StringComparer.Ordinal)
        { "low-hp", "retreat-low", "turret-aggro", "losing", "mobbed" };

    /// <summary>
    /// Where a laner backing off stays in its wave's experience: on its lane, behind its own position, within XpReach of an enemy minion
    /// of its lane, out of every enemy hero's reach + 300 (700 at least) and out of enemy turrets; the one farthest from the heroes. Only
    /// in the laning phase, at 40% health or more, for a retreat that is not about its life (LifeRetreats); null otherwise.
    /// </summary>
    private double _lifeRetreatAt = -100;
    /// <summary>A hero in reach (+200) its burst kills now, the danger of the others around under 1.3 times its health (see the retreat score).</summary>
    private bool Finishing(Observation o)
    {
        var me = o.Self.Unit;
        return o.Enemies.Any(e => !e.Dead && e.Targetable && e.Kind == UnitKind.Hero &&
            Distance(e.Position, me.Position) <= me.AttackRange + me.Radius + e.Radius + 200.0 &&
            Burst(o, e) >= e.Health * (e.Human ? o.PersonBurst : 1.0) && Threat(o, me.Position, e.Id, 1100.0) < 1.3 * me.Health);
    }
    private Position2? XpHold(Observation o)
    {
        var me = o.Self.Unit;
        // Amber Classic (owner, 18 December 2026, game 625 at 5:01: Anivia's retreat began as "losing" at 46%, the next decision's reason
        // was not a life one and she held at the XP edge, then died at 5:10): no hold for 5 s after a life retreat, nor under half health.
        if (LifeRetreats.Contains(RetreatWhy)) _lifeRetreatAt = o.Time;
        if (o.Lanes.Count != 3 || o.Jungler || !InLaningPhase(o) || me.HealthFraction < 0.5 || LifeRetreats.Contains(RetreatWhy) ||
            o.Time - _lifeRetreatAt < 5.0 || o.Lane.Count < 2) return null;
        var wave = o.Minions.Where(m => m.Team != me.Team && !m.Dead && m.Lane == o.LaneId && Distance(m.Position, me.Position) < 2500.0).ToList();
        if (wave.Count == 0) return null;
        var here = Progress(o, me.Position);
        Position2? best = null;
        var bestGap = 0.0;
        for (var t = here; t >= here - 0.25; t -= 0.01)
        {
            if (t <= 0.0) break;
            var p = LanePoint(o, t);
            if (wave.Min(m => Distance(m.Position, p)) > XpReach || UnderEnemyTurret(o, p, TurretMargin)) continue;
            var gap = double.MaxValue;
            var safe = true;
            foreach (var e in o.Enemies)
            {
                if (e.Dead) continue;
                var dist = Distance(e.Position, p);
                if (dist < Math.Max(700.0, e.AttackRange + e.Radius + me.Radius + 300.0)) { safe = false; break; }
                gap = Math.Min(gap, dist);
            }
            if (safe && (best is null || gap > bestGap)) { best = p; bestGap = gap; }
        }
        return best;
    }

    // --- what past games taught it (BotMemory): engagements and lane duels ---

    private sealed record Engagement(string Key, string ClassKey, string? Duel, uint Target, double Start, double SelfHealth, double TargetHealth, double Self0, double Target0);
    private Engagement? _engagement;
    /// <summary>This game's engagements judged good and bad (bots-report "Learned").</summary>
    public int JudgedGood { get; private set; }
    public int JudgedBad { get; private set; }
    public double LastEngageFactor { get; private set; } = 1.0;

    /// <summary>
    /// The situation of an engagement on a hero, as the memory files it: champion, kind (allin, trade), its health (under 50%, under
    /// 75%, more), the level gap (behind, even, ahead), the numbers within 1200 (fewer, even, more), the hero in its wave, a turret.
    /// </summary>
    private string Situation(Observation o, UnitView e, string kind) => Situation(o, e, kind, o.Self.Champion);

    /// <summary>The same situation for its class (the first floor of the memory, which fills faster than a champion's).</summary>
    private string ClassSituation(Observation o, UnitView e, string kind) => Situation(o, e, kind, "class:" + o.Self.Class);

    private string Situation(Observation o, UnitView e, string kind, string who)
    {
        var me = o.Self.Unit;
        var hp = me.HealthFraction < 0.5 ? "low" : me.HealthFraction < 0.75 ? "mid" : "high";
        var gap = e.Level - me.Level;
        var levels = gap >= 2 ? "behind" : gap <= -2 ? "ahead" : "even";
        var mine = 1 + o.Allies.Count(a => !a.Dead && Distance(a.Position, me.Position) < 1200.0);
        var theirs = o.Enemies.Count(x => !x.Dead && Distance(x.Position, me.Position) < 1200.0);
        var numbers = mine < theirs ? "fewer" : mine > theirs ? "more" : "even";
        var wave = o.Minions.Count(m => m.Team != me.Team && !m.Dead && Distance(m.Position, e.Position) < 600.0) >= 2 ? "wave" : "open";
        var turret = UnderEnemyTurret(o, e.Position, 0.0) ? "turret" : "field";
        return $"{who}|{kind}|{hp}|{levels}|{numbers}|{wave}|{turret}";
    }

    private string? Duel(Observation o, UnitView e) =>
        o.Lanes.Count >= 2 && !o.Jungler && InLaningPhase(o) && e.Champion is { Length: > 0 } enemy ? $"{o.Self.Champion}|vs|{enemy}" : null;

    /// <summary>
    /// What past engagements like this one on this hero gave (BotMemory.EngageFactor of the situation, times the lane duel's in the laning
    /// phase), bounded to 0.7-1.3: above 1 it goes in more readily, below more carefully.
    /// </summary>
    private double Learned(Observation o, UnitView e, string kind)
    {
        if (o.Memory is not { } memory) return 1.0;
        // The champion's own cases once it has 20, else its class's (owner, 18 December 2026: "do what you think relevant").
        var own = Situation(o, e, kind);
        var factor = memory.Engagements(own) is { N: >= BotMemory.MinCases } ? memory.EngageFactor(own) : memory.EngageFactor(ClassSituation(o, e, kind));
        if (Duel(o, e) is { } duel) factor *= memory.EngageFactor(duel);
        return Math.Clamp(factor, 1.0 - BotMemory.Bound, 1.0 + BotMemory.Bound);
    }

    /// <summary>A new all-in or trade on a hero is filed with its situation and both healths, to be judged 8 s later (CloseEngagement).</summary>
    private void OpenEngagement(Observation o)
    {
        if (o.Memory is null || _option is not (Option.Allin or Option.Trade) || Enemy(o, _focus) is not { } e) return;
        if (_engagement is { } open && open.Target == e.Id) return;
        if (_engagement is not null) CloseEngagement(o, force: true);
        var kind = _option == Option.Allin ? "allin" : "trade";
        LastEngageFactor = Learned(o, e, kind);
        var me = o.Self.Unit;
        _engagement = new Engagement(Situation(o, e, kind), ClassSituation(o, e, kind), Duel(o, e), e.Id, o.Time, me.HealthFraction, e.Health / Math.Max(1.0, e.MaxHealth),
            me.Health, e.Health);
    }

    /// <summary>
    /// The engagement's outcome, 8 s on (or when it dies, or the hero does): good when the hero died or lost a sixth more of its health
    /// than it did; bad when it died or lost a sixth more than the hero; filed under its situation and its lane duel.
    /// </summary>
    private void CloseEngagement(Observation o, bool force = false)
    {
        if (_engagement is not { } open || o.Memory is not { } memory) return;
        var me = o.Self.Unit;
        var target = o.Enemies.FirstOrDefault(e => e.Id == open.Target);
        var killed = o.DeadEnemies.Contains(open.Target) || target is { Dead: true };
        if (!force && !killed && !me.Dead && o.Time - open.Start < 8.0) return;
        var lost = open.SelfHealth - (me.Dead ? 0.0 : me.HealthFraction);
        var dealt = target is { Visible: true } seen && !killed ? open.TargetHealth - seen.Health / Math.Max(1.0, seen.MaxHealth) : killed ? 1.0 : 0.0;
        var good = killed || (!me.Dead && dealt - lost >= 1.0 / 6.0);
        var bad = me.Dead || (!killed && lost - dealt >= 1.0 / 6.0);
        memory.Judge(open.Key, good, bad);
        memory.Judge(open.ClassKey, good, bad);
        if (open.Duel is { } duel) memory.Judge(duel, good, bad);
        if (good) JudgedGood++;
        if (bad) JudgedBad++;
        _engagement = null;
    }

    /// <summary>A plan over the next seconds: spells back within this long count for the kill it waits for.</summary>
    internal const double SoonSeconds = 1.5;
    private double _waitSaid = -100.0;

    internal static EngagePlan PlanOn(Observation o, UnitView e, bool reached = false)
    {
        var me = o.Self.Unit;
        var d = Distance(e.Position, me.Position);
        var strike = me.AttackRange + me.Radius + e.Radius;
        var hold = 0.0;
        var mover = false;
        foreach (var s in o.Self.Spells)
        {
            if (!s.Ready || s.Rank == 0 || (s.Flags & AffectEnemies) == 0) continue;
            hold = Math.Max(hold, s.Effect.Hold);
            if ((s.Facts.Move & (SpellMove.Dash | SpellMove.Blink)) != 0 || Dashes.Contains(s.Name)) mover = true;
        }
        var window = 2.0 + Math.Min(hold, 2.5);
        var sticks = reached || d <= strike + 50.0 || mover || e.Immobile || me.AttackRange >= 400.0;
        // Its attacks in the window at its own attack speed (the server's attack period), 0.7 a second where unknown.
        var rate = me.AttackPeriod > 0.05 ? 1.0 / me.AttackPeriod : 0.7;
        var dealt = Burst(o, e, sticks ? 1.0 + rate * window : 1.0);
        var standAt = d > strike ? Toward(e.Position, me.Position, strike) : me.Position;
        var taken = Threat(o, standAt, 0);
        var armour = 100.0 / (100.0 + Math.Max(0.0, me.Armor));
        var wave = 0;
        foreach (var m in o.Minions)
        {
            if (m.Team == me.Team || m.Dead) continue;
            if (Distance(m.Position, e.Position) < 600.0) wave++;
            if (Distance(m.Position, e.Position) < 700.0) taken += MinionHitsASecond * m.AttackDamage * armour * window;
        }
        if (TurretCovering(o, standAt, 0.0) is { Team: var team } turret && team != me.Team && !turret.Guardian)
            taken += o.Gen1 ? turret.AttackDamage * armour * window / 0.83 : MinimalBrain.TurretShot(turret, me.Armor) * window / 0.83;
        var bait = false;
        if (d > strike && e.Path.Count > 0 && Distance(e.Path[^1], me.Position) > d + 150.0)
        {
            var to = e.Path[^1];
            bait = UnderEnemyTurret(o, to, 300.0) ||
                o.Minions.Count(m => m.Team != me.Team && !m.Dead && Distance(m.Position, to) < 500.0) >= 3;
        }
        return new EngagePlan(dealt, taken, wave >= 2, bait, Burst(o, e, sticks ? 1.0 + rate * window : 1.0, SoonSeconds));
    }

    private static double Burst(Observation o, UnitView target, double autos = 3.0, double soon = 0.0)
    {
        var me = o.Self.Unit;
        // Amber Classic (owner, 18 December 2026: "like a human player would"): its attacks with its critical strikes on average, and what
        // its attacks were seen to deal on heroes beyond that (items and procs: SelfView.AttackFactor).
        var physical = autos * me.AttackDamage * (1.0 + Math.Clamp(me.CritChance, 0.0, 1.0) * Math.Max(0.0, me.CritMultiplier - 1.0)) *
            o.Self.AttackFactor;
        var magic = 0.0;
        // The combo it can pay: its ready spells (and those back within `soon` seconds), the hardest-hitting first, while its mana lasts.
        var pool = o.Self.UsesMana ? me.Mana : double.MaxValue;
        foreach (var s in o.Self.Spells.Where(s => s.Ready || (soon > 0.0 && s.Rank > 0 && s.Cooldown <= soon))
                     .OrderByDescending(s => s.RankDamage >= 0.0 ? s.RankDamage : s.Facts.Damage))
        {
            if (s.ManaCost > pool) continue;
            pool -= s.ManaCost;
            // Amber Classic (1.0.0.132 spell knowledge): the spell's own damage, scaled from its rank 5 (ultimate 3) reading to its rank,
            // plus its ability power ratio; Sundial's rough guess where the script gave none.
            if (s.Facts.Damage > 0.0)
            {
                var top = s.Slot == Ultimate ? 3.0 : 5.0;
                // Its damage at its rank from the spell data (RankDamage), else the old guess from the rank-5 reading.
                var atRank = s.RankDamage >= 0.0 ? s.RankDamage : s.Facts.Damage * (0.3 + 0.7 * Math.Clamp(s.Rank, 1, (int)top) / top);
                var hit = atRank + s.Facts.ApRatio * me.AbilityPower;
                if (s.Facts.Physical) physical += hit; else magic += hit;
            }
            else if ((s.Flags & AffectEnemies) != 0) magic += (s.Slot == Ultimate ? 100.0 : 40.0) * s.Rank + 8.0 * me.Level + 0.5 * me.AbilityPower;
        }
        foreach (var a in o.Allies)
        {
            if (a.Dead || Distance(a.Position, target.Position) >= 900.0) continue;
            physical += 2.0 * a.AttackDamage;
            magic += 20.0 * a.Level;
        }
        var dealt = (physical * 100.0 / (100.0 + Math.Max(0.0, target.Armor)) + magic * 100.0 / (100.0 + Math.Max(0.0, target.SpellBlock))) * o.DamageRead;
        // 1.0.0.150 (22 December 2026): nobody dies under Undying Rage, nor is hurt under an Intervention or an Hourglass; the last second of either is none.
        return target.InvulnerableFor > 1.0 ? 0.0 : target.UndyingFor > 1.0 ? Math.Min(dealt, Math.Max(0.0, target.Health - 1.0)) : dealt;
    }

    /// <summary>What the visible enemy heroes within 1100 of a point can take off it in a few seconds (Sundial's threat).</summary>
    /// <summary>A hero's edge from its gold earned (items): 1 at none, about 1.7 at 3000, 2.2 at 6000.</summary>
    private static double Edge(UnitView u) => Math.Sqrt(1.0 + Math.Max(0.0, u.Gold) / 1500.0);

    private static double ehpOf(UnitView u) => u.MaxHealth > 0.0 ? u.Health / u.MaxHealth : 1.0;

    /// <summary>A hero clearly ahead of <paramref name="me"/>: three levels up, or five kills more than its deaths and two more than its own
    /// score. Amber Classic (owner, 17 December 2026: "the bots call someone fed quite fast"): was two levels, 1500 gold or +3; gold dropped
    /// (players farm more than bots).</summary>
    internal static bool Ahead(UnitView me, UnitView e) =>
        e.Level - me.Level >= 3 || (e.Kills - e.Deaths >= 5 && e.Kills - e.Deaths >= me.Kills - me.Deaths + 2);

    private static double Threat(Observation o, Position2 at, uint except, double reach = 1100.0) =>
        RawThreat(o, at, except, reach) * (o.Memory?.Danger(o.Map, o.Self.Unit.Team.ToString(), at.X, at.Z) ?? 1.0) * o.DangerRead;

    /// <summary>One enemy hero's share of RawThreat on a target (its estimate before learning), for BrainSeats to learn against.</summary>
    internal static double HeroThreat(double attackDamage, int level, double abilityPower, bool human, double armor, double spellBlock) =>
        (human ? 1.4 : 1.0) * (3.0 * attackDamage * 100.0 / (100.0 + Math.Max(0.0, armor)) +
            (50.0 + 25.0 * level + 1.2 * abilityPower) * 100.0 / (100.0 + Math.Max(0.0, spellBlock)));

    private static double RawThreat(Observation o, Position2 at, uint except, double reach)
    {
        var me = o.Self.Unit;
        double physical = 0, magic = 0;
        var humans = 0;
        var heroes = 0;
        foreach (var e in o.Enemies)
        {
            if (e.Dead || e.Id == except || Distance(e.Position, at) > reach) continue;
            // Amber Classic (owner, 18 December 2026: "learn what is relevant"): what heroes of its kind really dealt when they fought a
            // bot, against this estimate (BotMemory.ThreatFactor: class, level band, person or bot; 0.5-2, from 20 windows).
            var learned = o.Memory?.ThreatFactor(BotMemory.ThreatKey(e.Class?.ToString(), e.Level, e.Human)) ?? 1.0;
            physical += 3.0 * e.AttackDamage * learned;
            // Amber Classic (owner, 17 December 2026, game 580: a fed Vladimir): its ability power counts (a combo at about 1.2 of it).
            magic += (50.0 + 25.0 * e.Level + 1.2 * e.AbilityPower) * learned;
            // Amber Classic (owner, 17 December 2026: Caitlyn, Singed and Vladimir died after all-ins against people): a person's combo
            // counts 1.4 times (the estimate is a bot's rotation; people land their whole combo).
            humans += e.Human ? 1 : 0;
            heroes++;
        }
        var scale = heroes == 0 ? 1.0 : 1.0 + (o.PersonThreat - 1.0) * humans / heroes;
        return scale * (physical * 100.0 / (100.0 + Math.Max(0.0, me.Armor)) + magic * 100.0 / (100.0 + Math.Max(0.0, me.SpellBlock)));
    }

    // --- summoner spells (Sundial's cast_summoners(), Summoner's Rift) ---

    // Amber Classic (owner, 18 December 2026: "the bots may pick Garrison / Revive on the Crystal Scar and understand them"):
    // SummonerOdinGarrison.inibin CastRange 1250, centre to centre.
    private const double GarrisonRange = 1250.0;
    // A line missile at a moving hero beyond this is thrown only when the hero cannot step out in time (owner, 18 December 2026).
    private const double SkillshotSure = 600.0;
    // Revive only when the respawn is at least this far off (Crystal Scar deaths are short: a revive on a 6 s wait wastes it).
    private const double ReviveAfter = 12.0;

    private SummonerView? GarrisonReady(Observation o) =>
        o.Map == CrystalScar ? o.Self.Summoners.FirstOrDefault(s => s.Ready && s.Name == "SummonerOdinGarrison") : null;

    /// <summary>
    /// A dive under an enemy point that Garrison makes possible: Garrison ready, the hero under a point of the other team (not already under
    /// its Garrison) within Garrison's reach, the bot above half health and its side at least as many within 1200. The point it would hit.
    /// </summary>
    private UnitView? GarrisonDive(Observation o, UnitView e)
    {
        var me = o.Self.Unit;
        if (GarrisonReady(o) is null || me.HealthFraction < 0.5) return null;
        if (MinimalBrain.EnemyTurretCovering(o, e.Position, 0.0) is not { Guardian: true } point) return null;
        if (Distance(point.Position, me.Position) > GarrisonRange) return null;
        var mine = 1 + o.Allies.Count(a => !a.Dead && Distance(a.Position, me.Position) < 1200.0);
        var theirs = o.Enemies.Count(x => !x.Dead && Distance(x.Position, me.Position) < 1200.0);
        return mine >= theirs ? point : null;
    }

    /// <summary>
    /// Amber Classic (owner, 18 December 2026: "the bots sometimes flash for nothing", the kill case): Flash onto an all-in's target under 25% only
    /// when it is just out of reach (within reach + 400), walking would not do (it is not immobile and walks away at least as fast), the landing
    /// is out of an enemy turret, no ally already stands in reach of it, and the bot's burst there takes it.
    /// </summary>
    private bool FlashKillWorth(Observation o, UnitView target)
    {
        var me = o.Self.Unit;
        var d = Distance(target.Position, me.Position);
        var reach = me.AttackRange + me.Radius + target.Radius;
        if (d <= reach || d >= reach + 400.0 || target.Immobile) return false;
        var away = target.Path.Count > 0 && Distance(target.Path[^1], me.Position) > d + 50.0;
        if (!away || target.MoveSpeed < me.MoveSpeed - 10.0) return false;
        var landing = Toward(me.Position, target.Position, 400.0);
        if (UnderEnemyTurret(o, landing, TurretMargin)) return false;
        if (o.Allies.Any(a => !a.Dead && Distance(a.Position, target.Position) <= a.AttackRange + a.Radius + target.Radius + 50.0)) return false;
        // Flash puts it in reach: the plan as if it stuck to the hero. Amber Classic (owner, 18 December 2026: "no Flash for an unsure kill
        // when the enemy still has his"): sure means 1.2 times its health, unless he was seen without Flash.
        return PlanOn(o, target, reached: true).Dealt >= target.Health && FlashSure(o, target);
    }

    private bool CastSummoners(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        var hp = me.HealthFraction;
        var target = Enemy(o, _focus);
        UnitView? closest = null;
        foreach (var e in o.Enemies)
            if (!e.Dead && (closest is null || Distance(e.Position, me.Position) < Distance(closest.Position, me.Position))) closest = e;
        var near = closest is not null ? Distance(closest.Position, me.Position) : 1e9;
        foreach (var s in o.Self.Summoners)
        {
            if (!s.Ready || o.Time - _summonerTried[s.Slot] < 1.0) continue;
            BrainAction? act = null;
            var why = "";
            var self = new BrainAction(BrainActionKind.Summoner, s.Slot, me.Id, me.Position, me.Position);
            switch (s.Name)
            {
                case "SummonerHeal" or "SummonerBarrier":
                    if ((hp < HealSelf && near < 900.0) || (s.Name == "SummonerHeal" && o.Allies.Any(al => !al.Dead &&
                            al.Health < HealAlly * al.MaxHealth && Distance(al.Position, me.Position) < HealReach &&
                            o.Enemies.Any(e => !e.Dead && Distance(e.Position, al.Position) < 900.0))))
                        act = self;
                    break;
                case "SummonerDot":
                    foreach (var e in o.Enemies)
                        if (e.Targetable && !e.Dead && Distance(e.Position, me.Position) < 600.0 &&
                            (e.Health < 70.0 + 20.0 * me.Level || (e.Id == _focus && _option == Option.Allin && e.Health < Tuning.IgniteBelow * e.MaxHealth)))
                        {
                            act = self with { Target = e.Id, Point = e.Position, End = e.Position };
                            break;
                        }
                    break;
                case "SummonerExhaust":
                    // Amber Classic (owner, 17 December 2026: "the bots throw Exhaust for nothing"): an all-in alone is no reason, now that
                    // all-ins are frequent (f68126f). Exhaust goes on a hero of the all-in that gets away from it while half dead, or that
                    // is beating it or an ally (hitting it below 60%, or an ally below 50%).
                    if (target is not null && target.Targetable && target.Kind == UnitKind.Hero && _option == Option.Allin &&
                        Distance(target.Position, me.Position) < 650.0 &&
                        ((target.Health < 0.5 * target.MaxHealth && Distance(target.Position, me.Position) > me.AttackRange + me.Radius + target.Radius + 50.0) ||
                         (target.AttackTarget == me.Id && hp < 0.6) ||
                         o.Allies.Any(al => !al.Dead && al.Id == target.AttackTarget && al.Health < 0.5 * al.MaxHealth)))
                        act = self with { Target = target.Id, Point = target.Position, End = target.Position };
                    else if (_option == Option.Retreat && closest is not null && closest.Targetable && near < 450.0 && hp < 0.4)
                        act = self with { Target = closest.Id, Point = closest.Position, End = closest.Position };
                    break;
                case "SummonerHaste":
                    // Amber Classic (owner, 18 December 2026, game 625: "Urgot ghosts into nothing", at 2:16 on a Sona at full health): in an
                    // all in, Ghost only to catch a kill: the hero out of reach, under half health, and its damage once in contact kills.
                    if ((_option == Option.Allin && target is not null && Distance(target.Position, me.Position) > me.AttackRange + 200.0 &&
                         target.HealthFraction < 0.5 && PlanOn(o, target, reached: true).Dealt >= target.Health) ||
                        (_option == Option.Retreat && near < 700.0 && hp < 0.4) ||
                        // Amber Classic (bots-report review: 27 of 98 deaths began as a retreat at 75%+ health, caught by two to four heroes).
                        (_option == Option.Retreat && o.Enemies.Count(e => !e.Dead && Distance(e.Position, me.Position) < 900.0) >= 2 && hp < 0.8))
                        act = self;
                    break;
                case "SummonerFlash":
                    var doomed = hp < 0.35 && near < 600.0 && Threat(o, me.Position, 0) >= me.Health;
                    var chased = hp < Tuning.FlashAway && closest is not null && near < 500.0 && closest.AttackTarget == me.Id;
                    if (_option == Option.Retreat && ((hp < 0.2 && near < 450.0) || doomed || chased))
                    {
                        // 1.0.0.150: onto ground it can stand on, over the wall that lengthens the chase if there is one.
                        if ((Tuning.CastSense ? WayOut(o, 400.0) : Toward(me.Position, o.OwnFountain, 400.0)) is not { } to) break;
                        act = self with { Point = to, End = to };
                        why = doomed ? "escape-doomed" : chased ? "escape-chased" : "escape-low";
                    }
                    else if (_option == Option.Allin && target is not null && target.Health < Tuning.FlashKill * target.MaxHealth && FlashKillWorth(o, target))
                    {
                        if ((Tuning.CastSense ? Landing(o, Toward(me.Position, target.Position, 400.0), 400.0) : Toward(me.Position, target.Position, 400.0)) is not { } to) break;
                        act = self with { Point = to, End = to };
                        why = "kill";
                    }
                    break;
                case "SummonerOdinGarrison" when o.Map == CrystalScar:
                {
                    UnitView? at = null;
                    // On an enemy point: the all-in's hero (or the bot itself) is under it, so the dive goes in with the point at a fifth.
                    if (_option == Option.Allin && target is not null && target.Kind == UnitKind.Hero &&
                        (MinimalBrain.EnemyTurretCovering(o, target.Position, 0.0) ?? MinimalBrain.EnemyTurretCovering(o, me.Position, 0.0)) is
                            { Guardian: true } enemyPoint && Distance(enemyPoint.Position, me.Position) <= GarrisonRange)
                    { at = enemyPoint; why = "dive"; }
                    // On its own point: an enemy hero is capturing it.
                    else if (o.Points.FirstOrDefault(p => p.Team == me.Team && !p.Garrisoned && Distance(p.Position, me.Position) <= GarrisonRange &&
                                 o.Enemies.Any(e => !e.Dead && e.Capturing == p.Id)) is { } held)
                    { at = held; why = "defend"; }
                    // On its own point: dived beside it, below half health, by a hero hitting it.
                    else if (hp < 0.5 && o.Enemies.Any(e => !e.Dead && e.AttackTarget == me.Id && Distance(e.Position, me.Position) < 900.0) &&
                             o.Points.FirstOrDefault(p => p.Team == me.Team && !p.Garrisoned && Distance(p.Position, me.Position) <= 600.0) is { } refuge)
                    { at = refuge; why = "safety"; }
                    if (at is not null) act = self with { Target = at.Id, Point = at.Position, End = at.Position };
                    break;
                }
                case "SummonerMana":
                    if (o.Self.UsesMana && me.MaxMana > 0.0 && me.Mana < 0.3 * me.MaxMana) act = self;
                    break;
                case "SummonerBoost":
                    if (me.Immobile && near < 900.0) act = self;
                    break;
            }
            if (act is not BrainAction chosen) continue;
            acts.Add(chosen);
            _summonerTried[s.Slot] = o.Time;
            var around = o.Enemies.Count(e => !e.Dead && Distance(e.Position, me.Position) < 1200.0);
            _summonerNotes.Add($"{s.Name}{(why.Length > 0 ? " " + why : "")} hp {hp:0.00} enemies {around}" +
                (target is not null ? $" target {target.Champion} {target.Health / Math.Max(1.0, target.MaxHealth):0.00}" : ""));
            Task = s.Name;
            return true;
        }
        return false;
    }

    // --- spells: a generic rule by targeting type (Sundial's cast_spells() is step 2b) ---

    /// <summary>
    /// Sundial's cast_spells() without its effects table (combos, heals and shields, toggles: step 2b): one cast per decision, the
    /// ultimate first when it may finish its target or an all-in is on, then the basic spells least recently tried. It casts at the
    /// fight's hero, else the nearest one in sight within 1300, holding fire between trades; farms with a unit spell that hits
    /// minions above half its mana; keeps a fifth of its mana; never spends the ultimate on a minion; retreating, it only dashes
    /// home. It aims by the slot's targeting type, leads a missile at the target's path, and does not fire a line a minion blocks
    /// unless the spell passes through minions.
    /// </summary>
    private bool CastSpells(Observation o, List<BrainAction> acts, UnitView? monster = null)
    {
        var me = o.Self.Unit;
        if (me.Dead || o.Self.Casting || o.Self.AttackWindup) return false;
        var hp = me.HealthFraction;
        var mana = o.Self.UsesMana && me.MaxMana > 0.0 ? me.Mana / me.MaxMana : 1.0;
        var fighting = _option is Option.Trade or Option.Allin;
        var escaping = _option == Option.Retreat;
        // The hero to cast at: the fight's, else the nearest one the team sees within 1300 (Sundial's focus_target).
        var focusTarget = monster ?? Enemy(o, _focus);
        if (focusTarget is null)
        {
            var best = 1300.0;
            foreach (var e in o.Enemies)
                if (!e.Dead && e.Targetable && Distance(e.Position, me.Position) < best)
                {
                    best = Distance(e.Position, me.Position);
                    focusTarget = e;
                }
        }
        UnitView? chaser = null;
        if (escaping)
            foreach (var e in o.Enemies)
                if (!e.Dead && Distance(e.Position, me.Position) < 700.0 &&
                    (chaser is null || Distance(e.Position, me.Position) < Distance(chaser.Position, me.Position)))
                    chaser = e;
        // Between trades its spells are kept from heroes (unless one presses it, or it has the better of a hurt one).
        var holdFire = monster is null && !fighting && !escaping && Resting(o) && Presser(o) is null &&
            !(focusTarget is not null && focusTarget.HealthFraction < Tuning.FinishBelow && hp - focusTarget.HealthFraction >= Tuning.FinishLead);
        // The ultimate first, then the basic spells least recently tried (an inexpensive Q must not starve W and E); then
        // (Sundial server.bot.utility.combo) the spell that holds an enemy hero goes first, one that slows it next, the rest in that order.
        static int Opener(SpellView s) => s.Effect.Hold >= OpenerHold ? 0 : s.Effect.Slow >= OpenerSlow ? 1 : 2;
        var order = new[] { 0, 1, 2 }.OrderBy(slot => _slotTried[slot]).Prepend(Ultimate)
            .OrderBy(slot => Opener(o.Self.Spells[slot])).ToList();
        var enemiesNear = o.Enemies.Count(e => !e.Dead && Distance(e.Position, me.Position) < 1000.0);
        if (monster is null && CougarForm(o, acts, focusTarget, chaser, escaping))
        {
            Task = $"cast-{Ultimate}";
            return true;
        }
        // Sundial (server.bot.utility.roster-hints): a fight is its fight, or a hero (or the camp's monster) within 900.
        var inFight = fighting || (focusTarget is not null && Distance(focusTarget.Position, me.Position) < 900.0);
        // Sundial server.bot.utility.lane-mana (RiotZed 4ad76616, an invention, not Riot): a Rift laner keeps enough mana for its most
        // expensive learned basic spell after a routine poke or wave clear; an all-in, an escape, the ultimate, a heal or a shield spend it.
        var laneReserve = 0.0;
        if (o.Lanes.Count == 3 && !Tt(o) && !o.Jungler && o.Self.UsesMana)
            foreach (var basic in o.Self.Spells)
                if (basic.Rank > 0 && basic.Slot < Ultimate) laneReserve = Math.Max(laneReserve, basic.ManaCost);
        foreach (var slot in order)
        {
            var s = o.Self.Spells[slot];
            if (Card(o, s, slot, inFight, mana, acts) is bool carded)
            {
                if (carded) return true;
                continue;
            }
            if (Detonate(o, s, slot, acts) is bool detonated)
            {
                if (detonated) return true;
                continue;
            }
            if (Resonate(o, s, slot, escaping, acts) is bool resonated)
            {
                if (resonated) return true;
                continue;
            }
            if (ChargedShot(o, s, slot, focusTarget, acts) is bool released)
            {
                if (released) return true;
                continue;
            }
            if (ForceOfWill(o, s, slot, monster is null ? focusTarget : null, acts) is bool grabbed)
            {
                if (grabbed) return true;
                continue;
            }
            if (Crowstorm(o, s, slot, acts) is bool crows)
            {
                if (crows) return true;
                continue;
            }
            if (Monsoon(o, s, slot, acts) is bool blew)
            {
                if (blew) return true;
                continue;
            }
            if (Ultimate150(o, s, slot, focusTarget, monster, chaser, escaping, acts) is bool ulted)
            {
                if (ulted) return true;
                continue;
            }
            if (Feast(o, s, slot, monster is null ? focusTarget : null, acts) is bool fed)
            {
                if (fed) return true;
                continue;
            }
            if (EliseCamp(o, s, slot, monster, acts) is bool turned)
            {
                if (turned) return true;
                continue;
            }
            if (Forms150(o, s, slot, monster is null ? focusTarget : null, chaser, escaping, acts) is bool swapped)
            {
                if (swapped) return true;
                continue;
            }
            if (Ferocity(o, s, slot, focusTarget, monster, acts) is bool fierce)
            {
                if (fierce) return true;
                continue;
            }
            if (!s.Ready || s.Rank == 0 || s.Targeting < 0 || Passives.Contains(s.Name) || Toggles(s.Name, out _) || s.Name == TurretSpell ||
                s.Name == CougarSpell || LastStands.Contains(s.Name) || s.Name == "KarmaChakra" ||
                // Amber Classic (owner, 18 December 2026): Sivir's Spell Shield only against a spell about to hit her (SpellShieldUp).
                s.Name == "SpellShield" || !RecastNow(o, s, escaping) ||
                // 1.0.0.150 (25 December 2026): Soraka's Wish only heals; GlobalUltimate casts it for allies in trouble. The rule below also
                // cast it on a hurt enemy champion near her, with her whole team at full health.
                (Tuning.CastSense && s.Name.Equals("Wish", StringComparison.OrdinalIgnoreCase)) ||
                (RunningSpells.Contains(s.Name) && o.Self.Buffs.Contains(s.Name)) ||
                o.Time - _slotTried[slot] < 0.5 || o.Time - _slotRefused[slot] < 2.0)
                continue;
            // 1.0.0.150: a spell its players keep for champions (Elise's Cocoon, Wukong's Decoy, Nautilus' Dredge Line).
            if (monster is not null && KeptFromCamps(o, s)) continue;
            var dash = IsDash(s);
            BrainAction? act;
            if (monster is null && !escaping && SetupTrap(o, s, slot, acts)) return true;
            // Sundial server.bot.utility.heals-shields: a heal or a shield the table shows goes first where it is wanted.
            if (monster is null && !(s.Name == "Bloodlust" && me.UndyingFor > RageHeal) && Protect(o, s, slot, enemiesNear) is BrainAction care)
            {
                acts.Add(care);
                _slotTried[slot] = o.Time;
                Task = $"cast-{slot}";
                return true;
            }
            if (ProtectOnly.Contains(s.Name)) continue;
            if (escaping)
            {
                // Amber Classic: LeBlanc's way back (leblancslidereturn) is her escape once Distortion has been cast.
                if (chaser is not null && s.Name.Equals("leblancslidereturn", StringComparison.OrdinalIgnoreCase))
                {
                    acts.Add(BrainAction.Cast(slot, me.Position, me.Id));
                    _slotTried[slot] = o.Time;
                    Task = $"cast-{slot}";
                    return true;
                }
                // Amber Classic: Vayne's Condemn peels the hero on her as she goes (or pins it on a wall).
                if (chaser is not null && s.Name.Equals("VayneCondemn", StringComparison.OrdinalIgnoreCase) && chaser.Targetable &&
                    Distance(chaser.Position, me.Position) <= EffectiveRange(s) + chaser.Radius && CondemnNow(o, s, chaser))
                {
                    acts.Add(BrainAction.Cast(slot, chaser.Position, chaser.Id));
                    _slotTried[slot] = o.Time;
                    Task = $"cast-{slot}";
                    return true;
                }
                // Retreating: only a dash, toward home, with a hero close and its health low.
                if (chaser is null || !dash || hp >= 0.4) continue;
                act = DashAway(o, s);
            }
            else
            {
                // Below a fifth of its mana, only the ultimate and an all-in.
                if (mana < Tuning.ManaReserve && s.ManaCost > 0.0 && slot != Ultimate && _option != Option.Allin) continue;
                var enemies = (s.Flags & AffectEnemies) != 0;
                var friendsOnly = (s.Flags & AffectFriends) != 0 && !enemies;
                if (laneReserve > 0.0 && s.ManaCost > 0.0 && me.Mana - s.ManaCost < laneReserve && slot != Ultimate && _option != Option.Allin &&
                    !escaping && monster is null && enemies && !friendsOnly) continue;
                var target = focusTarget;
                // Amber Classic (owner, 18 December 2026: teamwork): the hero diving its carry, or the one to grab onto a teammate's trap.
                var forced = false;
                if (monster is null && (SetupGrab(o, s) ?? PeelTarget(o, s, slot)) is { } teamTarget) { target = teamTarget; forced = true; }
                // Amber Classic (owner, 18 December 2026: "Poppy should not use her ultimate for nothing, only in precise cases").
                // Amber Classic (owner, 18 December 2026: "Kennen uses his combos and ultimate badly"; game 625: in 10 minutes 8 Q, 2 W,
                // 3 E, no R, one all in).
                if (monster is null && Kennen(o, s, slot) is { } storm)
                {
                    if (storm.Target is null) continue;
                    target = storm.Target;
                    forced = true;
                }
                if (s.Name == "PoppyDiplomaticImmunity")
                {
                    if (monster is not null || PoppyTarget(o, s) is not { } immune) continue;
                    target = immune;
                    forced = true;
                }
                // Sundial server.bot.utility.roster-hints (RiotZed af26a1eb, Summoner's Rift only): Twisted Fate's Destiny, then Gate,
                // joins a distant fight 250 from an ally who has an enemy in sight within 900, landing at least 1500 away, out of an enemy
                // turret and where the threat stays below its health. Destiny is saved for that, except to finish an all-in or flee hurt.
                if (slot == Ultimate && o.Lanes.Count == 3 && !Tt(o) && s.Name is "Destiny" or "Gate" && s.Ready &&
                    hp >= 0.55 && !escaping && focusTarget is null && !UnderEnemyTurret(o, me.Position, TurretMargin))
                {
                    var reach = s.Range > 0.0 ? s.Range : s.DisplayRange > 0.0 ? s.DisplayRange : 5500.0;
                    foreach (var ally in o.Allies)
                    {
                        var landing = Toward(ally.Position, me.Position, 250.0);
                        var gap = Distance(me.Position, landing);
                        if (ally.Dead || ally.Recalling || gap < 1500.0 || gap > reach || UnderEnemyTurret(o, landing, TurretMargin) ||
                            Threat(o, landing, 0) >= me.Health) continue;
                        if (!o.Enemies.Any(e => !e.Dead && e.Targetable && Distance(e.Position, ally.Position) < 900.0)) continue;
                        var reveal = s.Name == "Destiny";
                        var point = reveal ? me.Position : landing;
                        acts.Add(BrainAction.Cast(slot, point, reveal ? me.Id : 0u));
                        _slotTried[slot] = o.Time;
                        return true;
                    }
                }
                if (s.Name == "Destiny" && o.Lanes.Count == 3 && !Tt(o) && _option != Option.Allin && !(escaping && hp < 0.4)) continue;
                if (s.Targeting is Unit or UnitOrLocation && !friendsOnly && target is { Targetable: false }) target = null;
                // Amber Classic (owner, 18 December 2026, game 597: "J4 E Q on sight at level 2, you kill him in your minions"): a spell that
                // carries it onto a hero out of its reach is kept to finish or chase (DashEngage), not spent opening a trade.
                if (monster is null && target is { Kind: UnitKind.Hero } && enemies && (s.Facts.Move & (SpellMove.Dash | SpellMove.Blink)) != 0 &&
                    Distance(target.Position, me.Position) > me.AttackRange + me.Radius + target.Radius + 50.0 && !DashEngage(o, target))
                    continue;
                // Farming takes enemy minions only, and not on a lane short of mana (Sundial: half of it).
                var frozen = Freezing(o);
                if (target is null && s.Targeting == Unit && !friendsOnly && !frozen && (s.Flags & 0x8000) != 0 &&
                    ((mana >= 0.5 && !(o.Lanes.Count == 3 && InLaningPhase(o) && SpellHit(o, s) > 0.0)) || (_crash && mana >= 0.1 && Clears(o, s))))
                {
                    var nearest = EffectiveRange(s) + 150.0;
                    foreach (var m in o.Minions)
                        if (!m.Dead && m.Team != me.Team && m.Targetable && m.Lane == o.LaneId && Distance(m.Position, me.Position) < nearest &&
                            !LeavesWave(o, m))
                        {
                            nearest = Distance(m.Position, me.Position);
                            target = m;
                        }
                }
                // Amber Classic (owner, 17 December 2026: "Galio uses NO spell to kill minions; maybe others too?"): only unit spells farmed.
                // A ground area or cone spell that hits minions now farms too, on the spot of its lane where it catches three or more.
                // Amber Classic (owner, 18 December 2026: "Talon clears the whole lane with his blades to finish the nexus, that is GOOD;
                // crushing a wave to take a tower or a building is welcome"): after the laning phase, a wave within 2500 of a standing enemy
                // structure is cleared from 30% of its mana (50% elsewhere), and the laning-phase rule below (kill two) does not apply.
                var siegeWave = o.Lanes.Count == 3 && !InLaningPhase(o) && o.Minions.Any(m => !m.Dead && m.Team != me.Team &&
                    o.Structures.Any(st => st.Team != me.Team && !st.Dead && !st.Guardian && Distance(st.Position, m.Position) < 2500.0));
                var crash = _crash && Clears(o, s);
                if (target is null && slot != Ultimate && !friendsOnly && !frozen && (s.Flags & 0x8000) != 0 && mana >= (crash ? 0.1 : siegeWave ? 0.3 : 0.5) &&
                    s.Targeting is Area or Location or Cone && !NoFarm.Contains(s.Name))
                {
                    var area = Math.Max(s.Targeting == Cone ? Math.Max(s.LineWidth, s.Radius) : s.Radius, 100.0);
                    var foes = o.Minions.Where(m => !m.Dead && m.Team != me.Team && m.Targetable && (m.Lane == o.LaneId || siegeWave) && !LeavesWave(o, m) &&
                        Hittable(o, m)).ToList();
                    var caught = 0;
                    foreach (var c in foes)
                    {
                        if (Distance(c.Position, me.Position) > EffectiveRange(s)) continue;
                        var count = foes.Count(m => Distance(m.Position, c.Position) <= area + m.Radius);
                        if (count > caught) { caught = count; target = c; }
                    }
                    if (caught < (crash ? 2 : 3)) target = null;
                    // Amber Classic (owner, 18 December 2026, game 608: "Ahri burns her mana on spells at random / on minions"): in the laning
                    // phase a wave spell is a last hit: it goes out only where it kills two minions or more, and only above what keeps
                    // its other ready spells castable.
                    else if (!crash && o.Lanes.Count == 3 && InLaningPhase(o) && !FarmKills(o, s, target!, area, foes)) target = null;
                }
                // Amber Classic (owner, 18 December 2026: "Soraka can farm with her Q if needed"): a self-centred area spell that hits
                // minions (Starcall) clears a wave around the caster: three or more with half its mana, or two or more under its own
                // turret, or two or more once the laning phase is over and it is farming.
                if (target is null && slot != Ultimate && !friendsOnly && (s.Flags & AffectMinions) != 0 && s.Targeting == SelfAoe &&
                    s.Facts.Damage > 0.0 && !NoFarm.Contains(s.Name))
                {
                    var area = Math.Max(s.Radius, 200.0);
                    var near = o.Minions.Where(m => !m.Dead && m.Team != me.Team && m.Targetable && Distance(m.Position, me.Position) <= area).ToList();
                    var ownTurret = o.Structures.Any(t => t.Kind == UnitKind.Turret && t.Team == me.Team && !t.Dead &&
                        near.Any(m => Distance(m.Position, t.Position) <= t.AttackRange + 150.0));
                    var late = o.Lanes.Count == 3 ? !InLaningPhase(o) : o.Time >= 900.0;
                    if ((near.Count >= 3 && mana >= 0.5) || (near.Count >= 2 && ownTurret && mana >= 0.25) ||
                        (near.Count >= 2 && late && _option == Option.Farm && mana >= 0.3))
                        target = near.OrderBy(m => Distance(m.Position, me.Position)).First();
                }
                if (target is null) continue;
                var hero = target.Kind == UnitKind.Hero;
                if (!hero && slot == Ultimate) continue;
                // Sundial server.bot.utility.combo: a hero that cannot move is cast at whatever the rest between trades says, and
                // while its opener is on its way to a hero the spells that have to be aimed wait for it to land.
                var pinned = hero && target.Immobile;
                if (hero && holdFire && slot != Ultimate && !pinned && !forced) continue;
                // Amber Classic (owner, 18 December 2026, game 625: "Urgot burns his mana": 10 Acid Hunters in 3 minutes, one every two
                // seconds at Sona while farming): a poke (a spell at a hero outside a trade, an all in, an escape) in the laning phase keeps
                // half its mana and the cost of its other ready spells, and comes once every 6 s at most.
                if (hero && !pinned && !forced && !fighting && !escaping && slot != Ultimate && !PokeAffordable(o, s)) continue;
                // Amber Classic (teamwork): no hold on a hero a teammate's hold covers until that one ends; its holds kept for the jungler's
                // arrival on a gank; a grab that waits a moment for a teammate's trap.
                if (hero && Holds(s) && !forced && ChainWait(o, s, target)) continue;
                if (hero && Holds(s) && !forced && target.Id == _gankHolding && o.Time < _gankHoldingUntil && !pinned) continue;
                if (hero && !forced && WaitForSetup(o, s, target)) continue;
                if (hero && !pinned && Opener(s) != 0 && target.Id == _comboTarget && o.Time < _comboUntil &&
                    s.Targeting is Area or Cone or Location or Direction or UnitOrLocation or DragLine or OffsetAoe)
                    continue;
                if (hero && slot == Ultimate && _option != Option.Allin && target.HealthFraction >= Tuning.UltBelow &&
                    o.Enemies.Count(e => !e.Dead && Distance(e.Position, target.Position) < 500.0) < 2) continue;
                // 1.0.0.150: a jungler's damaging dash hits its camp's monster (Jarvan IV, Jax, Xin Zhao, Lee Sin took theirs at level one and
                // never used it on a camp), with no enemy hero seen within 1800.
                var campDash = monster is not null && o.Jungler && s.Facts.Damage > 0.0 && slot != Ultimate &&
                    !o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 1800.0);
                if (dash && !campDash && !(hero && _option == Option.Allin && (target.HealthFraction < 0.5 || s.Effect.Hold >= OpenerHold) &&
                        !UnderEnemyTurret(o, target.Position, 0.0))) continue;
                if (s.Name.Equals("Expunge", StringComparison.OrdinalIgnoreCase) && !ExpungeNow(o, s)) continue;
                // Amber Classic (owner, 18 December 2026: "check every spell of that kind, every champion"): a spell whose data does not
                // reach champions (Nunu's Consume: enemies, neutral and minions only) is never cast at one: it is refused or does nothing.
                // Amber Classic (spells audit, 18 December 2026): only for a spell cast at a unit. The empowered attacks (Garen's Decisive Strike,
                // Leona's Shield of Dawn, Renekton's Ruthless Predator, Volibear's Rolling Thunder and Majestic Roar, Trundle's Chomp) are cast on
                // the caster, and their data scans minions and neutrals but not heroes: the check kept them from every fight.
                if (hero && s.Targeting == Unit && (s.Flags & AffectHeroes) == 0 && (s.Flags & (AffectMinions | AffectNeutral)) != 0) continue;
                if (s.Name.Equals("VayneCondemn", StringComparison.OrdinalIgnoreCase) && hero && !CondemnNow(o, s, target)) continue;
                if (hero && UltimateKind(s.Name) is { } kind)
                {
                    var ok = kind switch
                    {
                        UltKind.Execute => ExecuteKills(o, s, target),
                        UltKind.Channel => target.Immobile || o.Enemies.Count(e => !e.Dead && e.Kind == UnitKind.Hero &&
                            Distance(e.Position, target.Position) <= Math.Max(Math.Max(s.Radius, 300.0), 0.6 * EffectiveRange(s))) >= 2,
                        _ => true,
                    };
                    if (!ok) continue;
                    if (kind == UltKind.Execute) { act = Aim(o, s, target); goto aimed; }
                }
                // Amber Classic (spells review): Cassiopeia's Twin Fang on a poisoned champion (its short cooldown) or one nearly dead.
                if (hero && s.Name.Equals("CassiopeiaTwinFang", StringComparison.OrdinalIgnoreCase) &&
                    !target.Buffs.Any(b => b.Contains("Poison", StringComparison.OrdinalIgnoreCase)) && target.HealthFraction >= 0.2) continue;
                if (Tuning.CastSense && s.Name.Equals("Drain", StringComparison.OrdinalIgnoreCase) && !DrainNow(o, s, target)) continue;
                // Annie: with her stun ready (Pyromania), her spells go to champions only.
                if (!hero && o.Self.Buffs.Contains("Pyromania_particle")) continue;
                act = Aim(o, s, target);
            }
            aimed:
            if (act is not BrainAction chosen) continue;
            // Amber Classic (mistakes by difficulty): an aimed shot at a hero lands off by up to AimError.
            if (chosen.Kind == BrainActionKind.Cast && chosen.Target == 0 && focusTarget is { Kind: UnitKind.Hero } &&
                Distance(chosen.Point, focusTarget.Position) < 500.0 && chosen.Point != me.Position)
            {
                var off = AimSlop(chosen.Point);
                var (dx, dz) = (off.X - chosen.Point.X, off.Z - chosen.Point.Z);
                if (dx != 0.0 || dz != 0.0) chosen = chosen with { Point = off, End = new Position2(chosen.End.X + dx, chosen.End.Z + dz) };
            }
            // 1.0.0.150 (owner, 22 December 2026: "Tryndamere dashed into a wall he cannot cross"): a dash or a leap lands on ground it can stand on.
            if (Tuning.CastSense && !escaping && chosen is { Kind: BrainActionKind.Cast, Target: 0 } && (s.Facts.Move & (SpellMove.Dash | SpellMove.Blink)) != 0 &&
                !NoWayOut.Contains(s.Name) && chosen.Point != me.Position)
            {
                if (Landing(o, chosen.Point, Math.Min(EffectiveRange(s), LongestDash)) is not { } spot) continue;
                if (spot != chosen.Point) chosen = chosen with { Point = spot, End = spot };
            }
            acts.Add(chosen);
            if (focusTarget is { Kind: UnitKind.Hero } && !fighting && !escaping) _lastPoke = o.Time;
            if (Holds(s) && chosen.Target != 0 && Enemy(o, chosen.Target) is { Kind: UnitKind.Hero } heldHero) TellCc(o, s, heldHero);
            else if (Holds(s) && focusTarget is { Kind: UnitKind.Hero } aimedHero && Distance(chosen.Point, aimedHero.Position) < 400.0) TellCc(o, s, aimedHero);
            _slotTried[slot] = o.Time;
            Task = $"cast-{slot}";
            // An opener at a hero: the other aimed spells wait for it to land (cast time, flight, and a margin).
            if (Opener(s) == 0)
            {
                var opened = chosen.Target != 0 ? Enemy(o, chosen.Target) : null;
                if (opened is null && focusTarget is { Kind: UnitKind.Hero } aimedAt && Distance(chosen.Point, aimedAt.Position) < 400.0) opened = aimedAt;
                if (opened is not null)
                {
                    var flight = s.MissileSpeed is > 0.0 and < 10000.0 ? Distance(me.Position, opened.Position) / s.MissileSpeed : 0.0;
                    _comboTarget = opened.Id;
                    _comboUntil = o.Time + s.CastTime + flight + ComboWait;
                }
            }
            return true;
        }
        return false;
    }

    /// <summary>
    /// Amber Classic (owner, 18 December 2026: "Twitch casts E with no stacks / no enemy hit"; 1.0.0.132 Expunge.luaobj only hurts units
    /// carrying DeadlyVenom, with no cast condition): Expunge waits for an enemy hero in its area with venom on it, and then for 3 stacks,
    /// unless that hero is under 25% health or about to leave the area (beyond 80% of it, walking away).
    /// </summary>
    private const int ExpungeStacks = 3;

    /// <summary>
    /// Amber Classic (owner, 18 December 2026, the spells-of-that-kind check): a slot a first cast turns into its second cast (the scripts'
    /// BBSetSpell) holds an undo, not a new spell; cast at once it throws the first away. Rammus's DefensiveBallCurlCancel ends his
    /// Defensive Ball Curl: never, it runs out. LeBlanc's leblancslidereturn takes her back to where Distortion began: only on her way
    /// out (retreating, or under 35% health). Xerath's XerathLocusOfPowerToggle leaves Locus of Power: Toggle's business.
    /// </summary>
    /// <summary>
    /// Lee Sin's Resonating Strike flies to what his Sonic Wave marked (BlindMonkQOne, BlindMonkQOneChaos), not while retreating, out of a
    /// turret, and with no more champions of the other side within 800 than of his within 1000, one over. A marked champion comes first and
    /// wants over 50% health. A marked monster or minion counts too: in the 150 replays 991 of 1,530 marks were on those, and 75% of them
    /// were followed (owner, 23 December 2026: every robot understands its spells). Null: not this spell; else whether it was cast.
    /// </summary>
    private bool? Resonate(Observation o, SpellView s, int slot, bool escaping, List<BrainAction> acts)
    {
        if (Tuning.Gen1 || !s.Name.Equals("BlindMonkQTwo", StringComparison.OrdinalIgnoreCase)) return null;
        var me = o.Self.Unit;
        if (!s.Ready || s.Rank == 0 || o.Time - _slotTried[slot] < 0.5 || o.Time - _slotRefused[slot] < 2.0) return false;
        static bool Marked(UnitView u) => !u.Dead && (u.Buffs.Contains("BlindMonkQOne") || u.Buffs.Contains("BlindMonkQOneChaos"));
        bool Into(UnitView u) => !UnderEnemyTurret(o, u.Position, 0.0) &&
            o.Enemies.Count(e => !e.Dead && e.Kind == UnitKind.Hero && Distance(e.Position, u.Position) < 800.0) <=
            1 + o.Allies.Count(a => !a.Dead && Distance(a.Position, u.Position) < 1000.0);
        var hero = o.Enemies.FirstOrDefault(e => e.Kind == UnitKind.Hero && Marked(e));
        var go = hero is not null ? me.HealthFraction >= 0.5 && Into(hero)
            : !escaping && o.Monsters.Concat(o.Minions.Where(m => m.Team != me.Team)).Any(u => Marked(u) && Into(u));
        if (!go) return false;
        acts.Add(BrainAction.Cast(slot, me.Position, me.Id));
        _slotTried[slot] = o.Time;
        Task = $"cast-{slot}";
        return true;
    }

    private bool RecastNow(Observation o, SpellView s, bool escaping)
    {
        var me = o.Self.Unit;
        return s.Name.ToLowerInvariant() switch
        {
            "defensiveballcurlcancel" => false,
            "leblancslidereturn" => escaping || me.HealthFraction < 0.35,
            "blindmonkqtwo" when Tuning.Gen1 => o.Enemies.FirstOrDefault(e => !e.Dead && e.Kind == UnitKind.Hero && e.Buffs.Contains("BlindMonkSonicWave")) is { } marked &&
                me.HealthFraction >= 0.5 && !UnderEnemyTurret(o, marked.Position, 0.0) &&
                o.Enemies.Count(e => !e.Dead && e.Kind == UnitKind.Hero && Distance(e.Position, marked.Position) < 800.0) <=
                1 + o.Allies.Count(a => !a.Dead && Distance(a.Position, marked.Position) < 1000.0),
            "xerathlocusofpowertoggle" when Tuning.Gen1 => !o.Enemies.Any(e => !e.Dead && e.Kind == UnitKind.Hero && Distance(e.Position, me.Position) < 1600.0),
            // Toggle presses Locus of Power, Resonate the Strike.
            "xerathlocusofpowertoggle" or "blindmonkqtwo" => false,
            // Owner, 23 December 2026 (spell check of every robot): the second press cuts the spin short. The robots pressed it after
            // about a second, Judgment half the time and Cyclone most of the time; Riot's players did 26 times in 484 and once in 54.
            "garenbladestormleave" or "monkeykingspintowinleave" => !Tuning.CastSense || Tuning.Gen1,
            _ => true,
        };
    }

    /// <summary>
    /// Amber Classic (the spells-of-that-kind check): the walk home under 30% health (Sustain) used no spell at all. Below 40% with an enemy
    /// champion within 700, before that walk: LeBlanc takes her Distortion back (leblancslidereturn), Vayne condemns the champion on her
    /// (CondemnNow), and a dash of the list goes toward the fountain.
    /// </summary>
    private Position2? _flagAt;
    private double _flagTime = -100;

    private bool EscapeCast(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        // Amber Classic (owner, 18 December 2026: "escape combos, like J4 E + Q"): the Demacian Standard planted toward home is followed by
        // the Dragon Strike onto it, within 1.5 s.
        if (_flagAt is Position2 flag && o.Time - _flagTime < 1.5 && !me.Dead && !o.Self.Casting)
            foreach (var q in o.Self.Spells)
                if (q.Ready && q.Rank > 0 && q.Name.Equals("JarvanIVDragonStrike", StringComparison.OrdinalIgnoreCase))
                {
                    acts.Add(BrainAction.Cast(q.Slot, flag));
                    _slotTried[q.Slot] = o.Time;
                    _flagAt = null;
                    Task = $"escape-{q.Slot}";
                    return true;
                }
        if (me.Dead || o.Self.Casting || me.HealthFraction >= 0.4) return false;
        UnitView? chaser = null;
        foreach (var e in o.Enemies)
            if (!e.Dead && e.Kind == UnitKind.Hero && Distance(e.Position, me.Position) < 700.0 &&
                (chaser is null || Distance(e.Position, me.Position) < Distance(chaser.Position, me.Position)))
                chaser = e;
        if (chaser is null) return false;
        foreach (var s in o.Self.Spells)
        {
            if (!s.Ready || s.Rank == 0 || o.Time - _slotTried[s.Slot] < 0.5 || o.Time - _slotRefused[s.Slot] < 2.0) continue;
            BrainAction? act = null;
            if (s.Name.Equals("leblancslidereturn", StringComparison.OrdinalIgnoreCase)) act = BrainAction.Cast(s.Slot, me.Position, me.Id);
            else if (s.Name.Equals("VayneCondemn", StringComparison.OrdinalIgnoreCase) && chaser.Targetable &&
                     Distance(chaser.Position, me.Position) <= EffectiveRange(s) + chaser.Radius && CondemnNow(o, s, chaser))
                act = BrainAction.Cast(s.Slot, chaser.Position, chaser.Id);
            else if (IsDash(s) && s.Name != "Gate")
                act = DashAway(o, s);
            else if (s.Name.Equals("JarvanIVDemacianStandard", StringComparison.OrdinalIgnoreCase) &&
                     o.Self.Spells.Any(q => q.Ready && q.Rank > 0 && q.Name.Equals("JarvanIVDragonStrike", StringComparison.OrdinalIgnoreCase) &&
                         (!o.Self.UsesMana || me.Mana >= s.ManaCost + q.ManaCost)))
            {
                var standard = Toward(me.Position, o.OwnFountain, Math.Max(AimFloor, Math.Min(EffectiveRange(s) - 50.0, 800.0)));
                if (o.Walkable is { } walkable && !walkable(standard)) continue;
                _flagAt = standard;
                _flagTime = o.Time;
                act = BrainAction.Cast(s.Slot, standard);
            }
            else if (UnitDashes.TryGetValue(s.Name, out var onto) && EscapeUnit(o, s, onto, chaser) is { } hop)
                act = BrainAction.Cast(s.Slot, hop.Position, hop.Id);
            else if (Traps.Contains(s.Name)) act = BrainAction.Cast(s.Slot, me.Position);
            if (act is not BrainAction chosen) continue;
            acts.Add(chosen);
            _slotTried[s.Slot] = o.Time;
            Task = $"escape-{s.Slot}";
            return true;
        }
        return false;
    }

    /// <summary>
    /// Amber Classic (owner, 18 December 2026: "ultimates by kind"): executions go only when the data's damage kills (Cho'Gath's Feast
    /// has its own rule: UtilityBrain.Feast.cs; Garen's Judgment: Effect1 175-525 + 1 per Effect2 (3.5-2.5) missing health, magic; Veigar's
    /// Primordial Burst: Effect1 250-500 + 1.2 AP, magic); channels (Miss Fortune, Nunu, Galio, Katarina) only on two champions in their
    /// area or a held one; Karthus's Requiem and Soraka's Wish reach the whole map (GlobalUltimate).
    /// </summary>
    private enum UltKind { Execute, Channel }

    private static UltKind? UltimateKind(string name) => name switch
    {
        "GarenJustice" or "VeigarPrimordialBurst" => UltKind.Execute,
        "MissFortuneBulletTime" or "AbsoluteZero" or "GalioIdolOfDurand" or "DeathLotus" => UltKind.Channel,
        _ => null,
    };

    private static bool ExecuteKills(Observation o, SpellView s, UnitView target)
    {
        var me = o.Self.Unit;
        var magic = 100.0 / (100.0 + Math.Max(0.0, target.SpellBlock));
        var damage = s.Name switch
        {
            "GarenJustice" => (s.Amount + (s.Amount2 > 0.0 ? (target.MaxHealth - target.Health) / s.Amount2 : 0.0)) * magic,
            _ => (s.Amount + s.Coefficient * me.AbilityPower) * magic,
        };
        return damage > 0.0 && target.Health <= 0.95 * damage;
    }

    /// <summary>Karthus's Requiem on a visible champion anywhere it kills (Effect1 250-550 + 0.6 AP, magic); Soraka's Wish (heals every ally)
    /// for an ally under 25% with an enemy near, or two allies under 45%.</summary>
    private bool GlobalUltimate(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        var r = o.Self.Spells[Ultimate];
        if (me.Dead || o.Self.Casting || !r.Ready || r.Rank == 0 || o.Time - _slotTried[Ultimate] < 1.0 || o.Time - _slotRefused[Ultimate] < 2.0) return false;
        var fire = false;
        if (r.Name == "FallenOne")
            fire = o.Enemies.Any(e => !e.Dead && e.Kind == UnitKind.Hero && e.Visible &&
                e.Health <= 0.9 * (r.Amount + r.Coefficient * me.AbilityPower) * 100.0 / (100.0 + Math.Max(0.0, e.SpellBlock))) &&
                !o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 900.0);
        else if (r.Name == "Wish")
        {
            var pressed = o.Allies.Count(a => !a.Dead && a.Kind == UnitKind.Hero && a.HealthFraction < 0.25 &&
                o.Enemies.Any(e => !e.Dead && Distance(e.Position, a.Position) < 900.0));
            var hurt = o.Allies.Count(a => !a.Dead && a.Kind == UnitKind.Hero && a.HealthFraction < 0.45) + (me.HealthFraction < 0.45 ? 1 : 0);
            fire = pressed >= 1 || hurt >= 2;
        }
        if (!fire) return false;
        acts.Add(BrainAction.Cast(Ultimate, me.Position, me.Id));
        _slotTried[Ultimate] = o.Time;
        Task = $"cast-{Ultimate}";
        return true;
    }

    /// <summary>
    /// Amber Classic (owner, 18 December 2026: "the bots must know their spells and act on them like real players"): an enemy champion seen
    /// channelling (Katarina's Death Lotus, Nunu's Absolute Zero, Fiddlesticks's Drain, Malzahar's Nether Grasp...) is stopped with a
    /// spell that holds, silences or moves it, the longest hold first, when it is in reach and not under its turret with the bot hurt.
    /// </summary>
    private bool Interrupt(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        if (me.Dead || o.Self.Casting) return false;
        foreach (var e in o.Enemies)
        {
            if (e.Dead || !e.Visible || e.Kind != UnitKind.Hero || !e.Channeling) continue;
            if (UnderEnemyTurret(o, e.Position, 0.0) && me.HealthFraction < 0.5) continue;
            foreach (var s in o.Self.Spells.OrderByDescending(x => x.Effect.Hold))
            {
                if (!s.Ready || s.Rank == 0 || s.Targeting < 0 || o.Time - _slotTried[s.Slot] < 0.5 || o.Time - _slotRefused[s.Slot] < 2.0) continue;
                var stops = s.Effect.Hold >= 0.25 || s.Facts.Silence > 0.0 || (s.Facts.Move & SpellMove.Displaces) != 0;
                if (!stops || ((s.Flags & AffectEnemies) == 0 && (s.Flags & AffectFriends) != 0)) continue;
                if (Aim(o, s, e) is not BrainAction act) continue;
                acts.Add(act);
                _slotTried[s.Slot] = o.Time;
                Task = $"interrupt-{s.Slot}";
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Amber Classic (owner, 18 December 2026: "giving mana to an ally helps when it is low"): a spell that gives an allied champion mana
    /// (Soraka's Infuse, read from its script) goes to the one in reach under 20% of its mana (a mana user), outside an all-in, when the
    /// caster has 30% of its own.
    /// </summary>
    private bool GiveMana(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        if (me.Dead || o.Self.Casting || _option == Option.Allin) return false;
        foreach (var s in o.Self.Spells)
        {
            if (!s.Ready || s.Rank == 0 || s.Facts.AllyMana <= 0.0 || (s.Flags & AffectFriends) == 0 ||
                o.Time - _slotTried[s.Slot] < 0.5 || o.Time - _slotRefused[s.Slot] < 2.0) continue;
            if (me.MaxMana > 0.0 && me.Mana - s.ManaCost < 0.3 * me.MaxMana) continue;
            var range = EffectiveRange(s);
            var ally = o.Allies.Where(a => !a.Dead && a.Kind == UnitKind.Hero && a.Targetable && a.MaxMana > 0.0 &&
                    !NoMana.Contains(a.Champion ?? "") && a.Mana < 0.2 * a.MaxMana && Distance(a.Position, me.Position) <= range + a.Radius)
                .OrderBy(a => a.Mana / a.MaxMana).FirstOrDefault();
            if (ally is null) continue;
            acts.Add(BrainAction.Cast(s.Slot, ally.Position, ally.Id));
            _slotTried[s.Slot] = o.Time;
            Task = $"mana-{s.Slot}";
            return true;
        }
        return false;
    }

    /// <summary>Champions whose bar is not mana (energy, fury, heat, nothing): no mana to give them.</summary>
    private static readonly HashSet<string> NoMana = new(StringComparer.OrdinalIgnoreCase)
    {
        "Akali", "Kennen", "LeeSin", "Shen", "Zed", "Tryndamere", "Renekton", "Rumble", "Mordekaiser", "Vladimir", "Katarina", "Garen",
        "DrMundo", "Shyvana", "Riven", "Rengar", "Zac", "Aatrox",
    };

    // Karma's Mantra: the follow-up it was cast for.
    private int _mantraSlot = -1;
    private double _mantraUntil = -100;

    /// <summary>
    /// Amber Classic (owner, 18 December 2026: "Karma must know what her Mantra does and adapt"). 1.0.0.132 KarmaChakra.luaobj: Mantra
    /// swaps her Q, W and E for their empowered forms (BBSetSpell ...C) for 8 seconds, and has two charges. The empowered forms (their
    /// scripts): Heavenly Wave also heals the allies in its cone (35-135 + 5% of missing health), Spirit Bond doubles its slow and haste
    /// (20-40%) and links its damage along the tether, Soul Shield also deals its shield amount (80-280 + 0.8 AP) to the enemies within 500
    /// of the shielded unit. She casts Mantra only for one of these, then casts that one:
    /// Soul Shield on an ally (or herself) being hit with an enemy champion within 500 of it; Heavenly Wave with an enemy champion in its
    /// cone and an ally in it under 70%; Spirit Bond on the hero her all-in chases or the one chasing her when she flees.
    /// </summary>
    private bool Mantra(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        if (me.Dead || o.Self.Casting || o.Self.Champion != "Karma") return false;
        var spells = o.Self.Spells;
        var on = spells[0].Name.EndsWith("C", StringComparison.Ordinal) && spells[0].Name.StartsWith("Karma", StringComparison.Ordinal);
        if (on)
        {
            // The planned follow-up first; else whichever empowered spell has its use now; else the usual rules (a spell still beats none).
            var plans = _mantraSlot >= 0 && o.Time < _mantraUntil ? new[] { _mantraSlot, 2, 0, 1 } : new[] { 2, 0, 1 };
            foreach (var slot in plans.Distinct())
                if (MantraUse(o, slot) is BrainAction act)
                {
                    acts.Add(act);
                    _slotTried[slot] = o.Time;
                    _mantraSlot = -1;
                    Task = $"mantra-{slot}";
                    return true;
                }
            return false;
        }
        var r = spells[Ultimate];
        if (!r.Ready || r.Rank == 0 || r.Name != "KarmaChakra" || o.Time - _slotRefused[Ultimate] < 2.0 || o.Time - _slotTried[Ultimate] < 1.0) return false;
        foreach (var slot in new[] { 2, 0, 1 })
        {
            if (!spells[slot].Ready || spells[slot].Rank == 0) continue;
            if (MantraUse(o, slot) is not BrainAction) continue;
            acts.Add(BrainAction.Cast(Ultimate, me.Position, me.Id));
            _slotTried[Ultimate] = o.Time;
            _mantraSlot = slot;
            _mantraUntil = o.Time + 3.0;
            Task = $"mantra-for-{slot}";
            return true;
        }
        return false;
    }

    /// <summary>Whether an empowered Karma spell has its use now, and the cast (the same test before Mantra and after it).</summary>
    private BrainAction? MantraUse(Observation o, int slot)
    {
        var me = o.Self.Unit;
        var s = o.Self.Spells[slot];
        if (!s.Ready || s.Rank == 0) return null;
        bool Hit(UnitView u) => o.Enemies.Any(x => !x.Dead && x.AttackTarget == u.Id && Distance(x.Position, u.Position) < 900.0) ||
            o.Structures.Any(t => t.Kind == UnitKind.Turret && t.Team != me.Team && !t.Dead && t.AttackTarget == u.Id);
        switch (slot)
        {
            case 2:
            {
                var range = Math.Max(EffectiveRange(s), 650.0);
                UnitView? best = null;
                var bestCount = 0;
                foreach (var u in o.Allies.Prepend(me))
                {
                    if (u.Dead || u.Kind != UnitKind.Hero || Distance(u.Position, me.Position) > range + u.Radius || !Hit(u)) continue;
                    var count = o.Enemies.Count(x => !x.Dead && x.Kind == UnitKind.Hero && x.Targetable && Distance(x.Position, u.Position) <= 500.0);
                    if (count > bestCount || (count == bestCount && best is not null && u.HealthFraction < best.HealthFraction)) { best = u; bestCount = count; }
                }
                return best is null || bestCount == 0 ? null : BrainAction.Cast(slot, best.Position, best.Id);
            }
            case 0:
            {
                var reach = Math.Max(EffectiveRange(s), 400.0) + Math.Max(s.Radius, 0.0) * 0.5;
                foreach (var e in o.Enemies)
                {
                    if (e.Dead || e.Kind != UnitKind.Hero || !e.Targetable || Distance(e.Position, me.Position) > reach) continue;
                    var hurt = o.Allies.Prepend(me).Any(a => !a.Dead && a.Kind == UnitKind.Hero && a.HealthFraction < 0.7 &&
                        Distance(a.Position, me.Position) <= reach && Angle(me.Position, e.Position, a.Position) <= 30.0);
                    if (hurt) return Aim(o, s, e);
                }
                return null;
            }
            case 1:
            {
                var range = EffectiveRange(s);
                if (_option == Option.Allin && Enemy(o, _focus) is { Kind: UnitKind.Hero, Targetable: true } chased &&
                    Distance(chased.Position, me.Position) <= range + chased.Radius && Distance(chased.Position, me.Position) > me.AttackRange)
                    return BrainAction.Cast(slot, chased.Position, chased.Id);
                if (_option == Option.Retreat && o.Enemies.Where(x => !x.Dead && x.Kind == UnitKind.Hero && x.Targetable &&
                        Distance(x.Position, me.Position) <= range + x.Radius).OrderBy(x => Distance(x.Position, me.Position)).FirstOrDefault() is { } chaser)
                    return BrainAction.Cast(slot, chaser.Position, chaser.Id);
                return null;
            }
        }
        return null;
    }

    /// <summary>The angle in degrees at <paramref name="from"/> between the directions to <paramref name="a"/> and <paramref name="b"/>.</summary>
    private static double Angle(Position2 from, Position2 a, Position2 b)
    {
        double ax = a.X - from.X, az = a.Z - from.Z, bx = b.X - from.X, bz = b.Z - from.Z;
        var la = Math.Sqrt(ax * ax + az * az);
        var lb = Math.Sqrt(bx * bx + bz * bz);
        if (la < 1.0 || lb < 1.0) return 0.0;
        return Math.Acos(Math.Clamp((ax * bx + az * bz) / (la * lb), -1.0, 1.0)) * 180.0 / Math.PI;
    }

    /// <summary>
    /// Amber Classic (owner, 18 December 2026: "Karthus should use his spells when dead"). 1.0.0.132 DeathDefiedBuff.luaobj: after his death
    /// Karthus stays up for a few seconds, unable to move or attack, his Q, E and R costs cancelled (BBSetPARCostInc), his R sealed once
    /// 3.25 s have passed. In that life the bot does nothing but cast: Requiem first while it can (a champion it kills, or two champions
    /// under 40%), Defile on with an enemy champion near, then Lay Waste and Wall of Pain at the weakest champion in reach (minions when no
    /// champion is), and no move or attack order (each would be refused).
    /// </summary>
    private void Zombie(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        Task = "zombie";
        if (o.Self.Casting || o.Self.Channeling) return;
        var heroes = o.Enemies.Where(e => !e.Dead && e.Kind == UnitKind.Hero && e.Visible && e.Targetable).ToList();
        bool Usable(SpellView s) => s.Ready && s.Rank > 0 && s.Targeting >= 0 && o.Time - _slotTried[s.Slot] >= 0.3 && o.Time - _slotRefused[s.Slot] >= 1.0;
        var r = o.Self.Spells[Ultimate];
        if (Usable(r) && r.Name == "FallenOne")
        {
            var dmg = r.Facts.Damage > 0.0 ? r.Facts.Damage * (0.3 + 0.7 * Math.Clamp(r.Rank, 1, 3) / 3.0) + r.Facts.ApRatio * me.AbilityPower
                : r.Amount + r.Coefficient * me.AbilityPower;
            var kills = heroes.Any(e => e.Health <= 0.9 * dmg * 100.0 / (100.0 + Math.Max(0.0, e.SpellBlock)));
            if (kills || heroes.Count(e => e.HealthFraction < 0.4) >= 2)
            {
                acts.Add(BrainAction.Cast(Ultimate, me.Position, me.Id));
                _slotTried[Ultimate] = o.Time;
                return;
            }
        }
        foreach (var s in o.Self.Spells)
        {
            if (s.Slot == Ultimate || !Usable(s)) continue;
            if (Toggles(s.Name, out var toggled))
            {
                // Defile: on with a champion near (it is free now), never switched off in this life.
                if (!o.Self.Buffs.Contains(toggled) && heroes.Any(e => Distance(e.Position, me.Position) < Math.Max(s.Radius, 425.0) + 75.0))
                {
                    acts.Add(BrainAction.Cast(s.Slot, me.Position, me.Id));
                    _slotTried[s.Slot] = o.Time;
                    return;
                }
                continue;
            }
            foreach (var e in heroes.OrderBy(e => e.Health))
                if (Aim(o, s, e) is BrainAction hit)
                {
                    acts.Add(hit);
                    _slotTried[s.Slot] = o.Time;
                    return;
                }
            // No champion in reach: the minions it can hit, for the gold.
            if ((s.Flags & AffectMinions) == 0) continue;
            foreach (var m in o.Minions.Where(m => !m.Dead && m.Team != me.Team && m.Targetable).OrderBy(m => Distance(m.Position, me.Position)))
                if (Aim(o, s, m) is BrainAction farm)
                {
                    acts.Add(farm);
                    _slotTried[s.Slot] = o.Time;
                    return;
                }
        }
    }

    /// <summary>Amber Classic (spells review): Sivir's Spell Shield and Morgana's Black Shield on itself when a line missile it does not side-step
    /// is about to reach it (within 0.4 s).</summary>
    private bool SpellShieldUp(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        if (me.Dead || o.Self.Casting || o.Time < _dodgeUntil) return false;
        foreach (var s in o.Self.Spells)
        {
            if (!s.Ready || s.Rank == 0 || s.Name is not ("SpellShield" or "BlackShield") || o.Time - _slotTried[s.Slot] < 0.5) continue;
            foreach (var shot in o.Shots)
            {
                var (dx, dz) = (shot.Direction.X, shot.Direction.Z);
                var norm = Math.Sqrt(dx * dx + dz * dz);
                if (norm < 1e-6 || shot.Speed <= 0.0) continue;
                (dx, dz) = (dx / norm, dz / norm);
                var (rx, rz) = (me.Position.X - shot.Position.X, me.Position.Z - shot.Position.Z);
                var along = rx * dx + rz * dz;
                var side = Math.Abs(rx * -dz + rz * dx);
                if (along <= 0.0 || along > shot.RangeLeft + me.Radius || side >= shot.Width + me.Radius) continue;
                if (shot.Delay + along / shot.Speed > 0.4) continue;
                acts.Add(BrainAction.Cast(s.Slot, me.Position, me.Id));
                _slotTried[s.Slot] = o.Time;
                Task = $"cast-{s.Slot}";
                return true;
            }
            // Amber Classic (owner, 18 December 2026): a spell an enemy champion cast at it, landing within 0.4 s.
            if (o.Incoming.Any(i => i.Eta <= 0.4))
            {
                acts.Add(BrainAction.Cast(s.Slot, me.Position, me.Id));
                _slotTried[s.Slot] = o.Time;
                Task = $"cast-{s.Slot}";
                return true;
            }
        }
        return false;
    }

    /// <summary>Amber Classic (spells review): traps dropped where it stands as it flees (Teemo's mushroom, Caitlyn's trap, Nidalee's
    /// Bushwhack, Shaco's box), for the champion on its heels.</summary>
    private static readonly HashSet<string> Traps = new(StringComparer.OrdinalIgnoreCase) { "BantamTrap", "CaitlynYordleTrap", "Bushwhack", "JackInTheBox" };

    /// <summary>
    /// Amber Classic (owner, 18 December 2026, escape combos): dashes onto a unit, and which units they take: Katarina's Shadow Step and
    /// Jax's Leap Strike any unit, Lee Sin's Safeguard an ally, Irelia's Bladesurge an enemy (a minion will do).
    /// </summary>
    private enum Onto { Any, Ally, Enemy }

    private static readonly Dictionary<string, Onto> UnitDashes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ShadowStep"] = Onto.Any, ["JaxLeapStrike"] = Onto.Any, ["BlindMonkWOne"] = Onto.Ally, ["IreliaGatotsu"] = Onto.Enemy,
    };

    /// <summary>The unit in the dash's range that takes it furthest toward its fountain (300 at least), away from the chaser (400).</summary>
    private static UnitView? EscapeUnit(Observation o, SpellView s, Onto onto, UnitView chaser)
    {
        var me = o.Self.Unit;
        var range = EffectiveRange(s);
        var mine = Distance(me.Position, o.OwnFountain);
        IEnumerable<UnitView> units = onto switch
        {
            Onto.Ally => o.Allies.Concat(o.Minions.Where(m => m.Team == me.Team)),
            Onto.Enemy => o.Minions.Where(m => m.Team != me.Team).Concat(o.Enemies.Where(e => e.Id != chaser.Id)),
            _ => o.Allies.Concat(o.Minions).Concat(o.Enemies.Where(e => e.Id != chaser.Id)),
        };
        return units.Where(u => !u.Dead && u.Targetable && u.Id != me.Id && Distance(u.Position, me.Position) <= range + u.Radius &&
                Distance(u.Position, o.OwnFountain) <= mine - 300.0 && Distance(u.Position, chaser.Position) > 400.0 &&
                !UnderEnemyTurret(o, u.Position, 0.0))
            .OrderBy(u => Distance(u.Position, o.OwnFountain)).FirstOrDefault();
    }

    /// <summary>
    /// Amber Classic (the spells-of-that-kind check; 1.0.0.132 VayneCondemn: a bolt that knocks its target back and stuns it only when it
    /// meets terrain): Condemn at a champion goes when ground behind it, along the line from Vayne and within the push (450), is a wall;
    /// else only to peel a champion that is on her (within 350, attacking her) while she is under half health.
    /// </summary>
    private const double CondemnPush = 450.0;

    private static bool CondemnNow(Observation o, SpellView s, UnitView target)
    {
        var me = o.Self.Unit;
        var d = Distance(me.Position, target.Position);
        if (d <= 1.0) return false;
        if (o.Walkable is { } walkable)
            for (var step = 50.0; step <= CondemnPush; step += 50.0)
            {
                var behind = Toward(target.Position, me.Position, -step);
                if (!walkable(behind)) return true;
            }
        return d < 350.0 && target.AttackTarget == me.Id && me.HealthFraction < 0.5;
    }

    private static bool ExpungeNow(Observation o, SpellView s)
    {
        var me = o.Self.Unit;
        var area = Math.Max(s.Radius, s.Range);
        foreach (var e in o.Enemies)
        {
            if (e.Dead || e.Kind != UnitKind.Hero || e.Venom == 0) continue;
            var d = Distance(e.Position, me.Position);
            if (d > area + e.Radius) continue;
            var leaving = d > 0.8 * area && e.Path.Count > 0 && Distance(e.Path[^1], me.Position) > d;
            if (e.Venom >= ExpungeStacks || e.HealthFraction < 0.25 || leaving) return true;
        }
        return false;
    }

    /// <summary>
    /// Amber Classic (owner, 17 December 2026, "logique de formes"): Nidalee's Aspect of the Cougar is a free form swap, not a finisher
    /// (1.0.0.132: AspectOfTheCougar in slot R of both forms; the cougar's Takedown, Pounce and Swipe take Q, W and E, melee range 100). She
    /// turns cougar to fight up close (her trade or all-in hero within 450) or to run from a hero within 700 (the form is faster), and back
    /// to human when no enemy hero is within 1000, or when her hero stands beyond 700 and she is not all in. 1.5 s at least between swaps.
    /// </summary>
    private const string CougarSpell = "AspectOfTheCougar";
    private double _formSwapped = -100;

    private bool CougarForm(Observation o, List<BrainAction> acts, UnitView? target, UnitView? chaser, bool escaping)
    {
        var r = o.Self.Spells[Ultimate];
        if (r.Name != CougarSpell || !r.Ready || r.Rank == 0 || o.Time - _formSwapped < 1.5 || o.Time - _slotRefused[Ultimate] < 2.0) return false;
        var me = o.Self.Unit;
        var cougar = o.Self.Spells[0].Name == "Takedown";
        var hero = target is { Kind: UnitKind.Hero, Dead: false } ? target : null;
        var gap = hero is null ? double.MaxValue : Distance(hero.Position, me.Position);
        var running = escaping && chaser is not null;
        bool swap;
        if (!cougar) swap = running || (!escaping && hero is not null && gap <= 450.0 && _option is Option.Trade or Option.Allin);
        else
        {
            var anyNear = o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 1000.0);
            swap = !running && (!anyNear || (hero is not null && gap > 700.0 && _option != Option.Allin));
        }
        if (!swap) return false;
        acts.Add(BrainAction.Cast(Ultimate, me.Position, me.Id));
        _formSwapped = o.Time;
        _slotTried[Ultimate] = o.Time;
        return true;
    }

    /// <summary>
    /// Sundial server.bot.utility.heals-shields, from the spell-effects table: a heal for itself or an allied hero in reach whose health
    /// has room for most of it (below 65%; an ultimate below 50% in a fight, 40% alone, an ally's below 40% with an enemy near); a shield
    /// on itself when an enemy hero or turret is attacking it; a unit spell that shields allies on the most hurt allied hero in range
    /// an enemy is attacking, or that is attacking an enemy hero in a fight. Null: nothing to protect with this spell now.
    /// </summary>
    private BrainAction? Protect(Observation o, SpellView s, int slot, int enemiesNear)
    {
        // Yorick's Omen of Death: on an allied champion (himself included) under a quarter of its health with an enemy champion within 800.
        if (s.Name.Equals("YorickReviveAlly", StringComparison.OrdinalIgnoreCase))
        {
            var self = o.Self.Unit;
            foreach (var a in o.Allies.Prepend(self))
                if (!a.Dead && a.Kind == UnitKind.Hero && a.HealthFraction < ReviveBelow && Distance(a.Position, self.Position) <= EffectiveRange(s) &&
                    o.Enemies.Any(x => !x.Dead && x.Kind == UnitKind.Hero && Distance(x.Position, a.Position) < 800.0))
                    return BrainAction.Cast(slot, a.Position, a.Id);
            return null;
        }
        var e = s.Effect;
        if (e.Heal < OwnEffect && e.AllyHeal < OwnEffect && e.Shield < OwnEffect && e.AllyShield < OwnEffect) return null;
        var me = o.Self.Unit;
        var range = Math.Max(EffectiveRange(s), s.Radius);
        // Amber Classic (owner, 17 December 2026: "Karma uses her shield whenever it is up; supports should heal and shield in fights"): a
        // hero fight around a unit is an enemy hero within 800 hitting it or being hit by it; a shield then needs the fight to matter (its
        // side trading or all-in, the unit under 70%, two heroes on it, or a turret on it); a heal outside a fight waits for 35%.
        bool Fight(UnitView u) => o.Enemies.Any(x => !x.Dead && Distance(x.Position, u.Position) < 800.0 &&
            (x.AttackTarget == u.Id || u.AttackTarget == x.Id));
        bool TurretOn(UnitView u) => o.Structures.Any(t => t.Kind == UnitKind.Turret && t.Team != me.Team && !t.Dead && t.AttackTarget == u.Id);
        bool Struck(UnitView u) => TurretOn(u) || (Fight(u) && o.Enemies.Any(x => !x.Dead && x.AttackTarget == u.Id) &&
            (_option is Option.Trade or Option.Allin || u.HealthFraction < 0.7 || o.Enemies.Count(x => !x.Dead && x.AttackTarget == u.Id) >= 2));
        bool Wants(UnitView u, double heal, bool self)
        {
            if (heal < OwnEffect || u.Dead || u.MaxHealth <= 0.0) return false;
            var share = u.Health / u.MaxHealth;
            if (share + HealRoom * heal > 1.0) return false;
            if (slot != Ultimate) return share < (Fight(u) ? HealBelow : 0.35);
            var pressed = o.Enemies.Any(x => !x.Dead && Distance(x.Position, u.Position) < 1000.0);
            return share < (pressed ? (self ? UltHealFight : UltHealAlly) : (self ? UltHealAlone : 0.0));
        }
        var inFight = _option is Option.Trade or Option.Allin || enemiesNear > 0;
        switch (s.Targeting)
        {
            case Self or SelfAoe:
                if (Wants(me, e.Heal, true) ||
                    o.Allies.Any(a => Distance(a.Position, me.Position) <= range && Wants(a, e.AllyHeal, false)) ||
                    (e.Shield >= OwnEffect && Struck(me) && inFight))
                    return BrainAction.Cast(slot, me.Position, me.Id);
                return null;
            case Unit:
            {
                // Amber Classic (1.0.0.132 spell knowledge): a unit spell for enemies only that heals its caster (Trundle's Pain, Nunu's
                // Consume) is aimed at an enemy, never at a friend: its heal comes with the hit.
                if ((s.Flags & AffectFriends) == 0) return null;
                UnitView? ward = null;
                if (e.AllyShield >= OwnEffect || e.Shield >= OwnEffect)
                {
                    if (e.Shield >= OwnEffect && Struck(me) && !NoSelf.Contains(s.Name)) ward = me;
                    foreach (var a in o.Allies)
                    {
                        if (a.Dead || Distance(a.Position, me.Position) > range || e.AllyShield < OwnEffect) continue;
                        if (slot == Ultimate && a.Health >= UltHealAlly * a.MaxHealth) continue;
                        var diving = _option is Option.Trade or Option.Allin && o.Enemies.Any(x => !x.Dead && a.AttackTarget == x.Id &&
                            Distance(x.Position, a.Position) < 800.0);
                        if ((Struck(a) || diving) && (ward is null || a.HealthFraction < ward.HealthFraction)) ward = a;
                    }
                }
                if (ward is null && (e.Heal >= OwnEffect || e.AllyHeal >= OwnEffect))
                {
                    if (Wants(me, e.Heal, true) && !NoSelf.Contains(s.Name)) ward = me;
                    foreach (var a in o.Allies)
                        if (Distance(a.Position, me.Position) <= range && Wants(a, e.AllyHeal, false) &&
                            (ward is null || a.HealthFraction < ward.HealthFraction))
                            ward = a;
                }
                return ward is null ? null : BrainAction.Cast(slot, ward.Position, ward.Id);
            }
            default:
                // An area heal or shield (Sundial's sr-protection): on itself when it is the one hurt or struck, else on the ally in need.
                if (Wants(me, e.Heal, true) || (e.Shield >= OwnEffect && Struck(me) && inFight))
                    return BrainAction.Cast(slot, me.Position);
                foreach (var a in o.Allies)
                    if (!a.Dead && Distance(a.Position, me.Position) <= range &&
                        (Wants(a, e.AllyHeal, false) || (e.AllyShield >= OwnEffect && Struck(a))))
                        return BrainAction.Cast(slot, a.Position);
                return null;
        }
    }

    private readonly (string Key, uint Target, double Deadline)?[] _aimed = new (string, uint, double)?[4];

    /// <summary>The aimed throw at a hero behind the cast of this slot (BrainSeats watches whether it hits); taken once.</summary>
    internal (string Key, uint Target, double Deadline)? TakeAim(int slot)
    {
        if (slot is < 0 or > 3) return null;
        var aimed = _aimed[slot];
        _aimed[slot] = null;
        return aimed;
    }

    private BrainAction? Aim(Observation o, SpellView s, UnitView target)
    {
        var me = o.Self.Unit;
        var enemies = (s.Flags & AffectEnemies) != 0;
        var friends = (s.Flags & AffectFriends) != 0;
        var range = EffectiveRange(s);
        var d = Distance(me.Position, target.Position);
        var helps = s.Effect.Heal >= OwnEffect || s.Effect.AllyHeal >= OwnEffect || s.Effect.Shield >= OwnEffect || s.Effect.AllyShield >= OwnEffect;
        switch (s.Targeting)
        {
            case Self:
                if (Tuning.CastSense && s.Name.Equals("Meditate", StringComparison.OrdinalIgnoreCase))
                    return me.HealthFraction < HealBelow ? BrainAction.Cast(s.Slot, me.Position, me.Id) : null;
                // A self buff, cast with its target in reach of its basic attack.
                return d <= me.AttackRange + me.Radius + target.Radius + 150.0 ? BrainAction.Cast(s.Slot, me.Position, me.Id) : null;
            case SelfAoe:
                if (Tuning.CastSense && s.Name.Equals("DianaVortex", StringComparison.OrdinalIgnoreCase))
                    return MoonfallCatches(o) ? BrainAction.Cast(s.Slot, me.Position, me.Id) : null;
                if (Tuning.CastSense && !Tuning.Gen1 && SelfHitReach.TryGetValue(s.Name, out var hit))
                    return Reaches(o, target, hit) ? BrainAction.Cast(s.Slot, me.Position, me.Id) : null;
                var area = SelfAoeReach.TryGetValue(s.Name, out var reach150) ? reach150 : Math.Max(s.Radius, s.Range);
                return !enemies ? (d <= me.AttackRange + 300.0 ? BrainAction.Cast(s.Slot, me.Position, me.Id) : null)
                    : d <= area + target.Radius ? BrainAction.Cast(s.Slot, me.Position, me.Id) : null;
            case Unit:
                // Amber Classic (game 584: Pantheon's Aegis leap never cast): a unit spell whose data names no side is for enemies.
                if ((enemies || (!friends && !helps)) && target.Targetable && d <= range + target.Radius) return BrainAction.Cast(s.Slot, target.Position, target.Id);
                if (friends && !enemies && me.HealthFraction < 0.7 && !NoSelf.Contains(s.Name)) return BrainAction.Cast(s.Slot, me.Position, me.Id);
                // Amber Classic (spells audit, 18 December 2026: Nunu's Blood Boil and Mordekaiser's Creeping Death were never cast): a
                // friends-only spell that neither heals nor shields is a fight buff: in a trade or an all-in, on the allied champion within its
                // range that is hitting an enemy champion (the one with the most attack damage), else on itself with its target within reach.
                if (friends && !enemies && !helps && target.Kind == UnitKind.Hero && _option is Option.Trade or Option.Allin)
                {
                    UnitView? buffed = null;
                    foreach (var a in o.Allies)
                        if (!a.Dead && a.Kind == UnitKind.Hero && Distance(a.Position, me.Position) <= range + a.Radius &&
                            o.Enemies.Any(x => !x.Dead && x.Kind == UnitKind.Hero && x.Id == a.AttackTarget) &&
                            (buffed is null || a.AttackDamage > buffed.AttackDamage))
                            buffed = a;
                    if (buffed is not null) return BrainAction.Cast(s.Slot, buffed.Position, buffed.Id);
                    if (d <= me.AttackRange + me.Radius + target.Radius + 300.0 && !NoSelf.Contains(s.Name)) return BrainAction.Cast(s.Slot, me.Position, me.Id);
                }
                return null;
            case UnitOrLocation or Area or Location or Cone or Direction:
                // Amber Classic (game 569: Graves never threw his W in 42 minutes): a ground spell whose data names no side
                // (GravesSmokeGrenade) is aimed at enemies when the effects table says it slows or holds.
                // Amber Classic (bots-report review, 17 December 2026: Caitlyn's trap, Maokai's sapling and Urgot's grenade were never cast in
                // 20-27 minute games): a ground spell whose data names no side is aimed at enemies unless it is for friends.
                // Amber Classic (bilan des bots du 17 décembre 2026, read on the server's 1.0.0.132 data: CaitlynYordleTrap, MaokaiSapling2,
                // UrgotPlasmaGrenade, GravesSmokeGrenade, LuxLightStrikeKugel and Bushwhack all carry the friends scan bit 0x800 and not the
                // enemies one, so the rule above never let them out): a ground spell is for friends only when the effects table shows it heal
                // or shield (Protect casts those).
                if (!enemies && friends && helps) return null;
                var leads = s.CastType is 1 or 2 or 3 && s.MissileSpeed is > 0.0 and < 10000.0;
                var aim = Intercept(me.Position, target, s.CastTime, leads ? s.MissileSpeed : 0.0);
                // Amber Classic (owner, 18 December 2026, game 590: Nidalee's spears missed a lot; "both"): against a hero, a line missile
                // aims halfway between where the hero stands at the release and where its path takes it (a turn costs less), and from beyond
                // 600 it flies only at a hero that cannot step out in time: held, standing (no path), or too close to the line for its speed
                // after a quarter second to react.
                // Amber Classic (owner, 18 December 2026: "learn what is relevant"; a player: "bait and dodge"): how often this spell hit a
                // hero at this distance, moving or standing (BotMemory.HitRate, from 20 throws): under a quarter it is not thrown (unless the
                // hero is held); from half, the 600 rule below is lifted.
                // Amber Classic (owner, 20 December 2026: "Ashe's E, a vision spell, is counted as a missed throw, so the bot stops casting
                // it"): a throw is judged a hit by the spell's damage on the hero (BrainSeats.WatchHit), so only a spell the table shows
                // dealing damage is kept in that memory; one without (Ashe's Hawkshot) is neither learned nor held back by it.
                var throwKey = target.Kind == UnitKind.Hero && leads && s.Facts.Damage > 0.0 ? BotMemory.ThrowKey(s.Name, Distance(me.Position, target.Position), target.Path.Count > 0) : null;
                var rate = throwKey is null ? null : o.Memory?.HitRate(throwKey);
                if (rate < 0.25 && !target.Immobile) return null;
                if (leads && s.LineWidth > 0.0 && target.Kind == UnitKind.Hero && !target.Immobile && target.Path.Count > 0)
                {
                    var release = Predict(target, s.CastTime);
                    aim = new Position2((release.X + aim.X) / 2.0, (release.Z + aim.Z) / 2.0);
                    var flight = s.CastTime + Distance(me.Position, aim) / s.MissileSpeed;
                    if (Distance(me.Position, aim) > SkillshotSure && (flight - 0.25) * target.MoveSpeed > s.LineWidth + target.Radius &&
                        !(rate >= 0.5)) return null;
                }
                if (throwKey is not null)
                    _aimed[s.Slot] = (throwKey, target.Id, o.Time + s.CastTime + Distance(me.Position, aim) / Math.Max(1.0, s.MissileSpeed) + 0.5);
                var reach = Distance(me.Position, aim);
                // 1.0.0.150 (22 December 2026): a line missile strikes as its head passes the unit's centre, and nothing past its range.
                if (reach > range + (s.Targeting is Area or Location ? s.Radius : leads && s.LineWidth > 0.0 ? 0.0 : target.Radius)) return null;
                if (s.Targeting is Cone or Direction or UnitOrLocation && s.LineWidth > 0.0 && leads && !Pierces.Contains(s.Name) &&
                    Blocked(o, me.Position, aim, s.LineWidth))
                    return null;
                if (s.Targeting is Cone or Direction && reach < AimFloor) aim = Toward(me.Position, aim, AimFloor);
                // Sundial server.bot.utility.cast-rules and server.spell.cone-target-execute (RiotZed 4ad76616): a cone ultimate needs a visible
                // hero whose centre is in the aimed sector both now and at the predicted end of the cast (cast distance, half angle on each
                // side), as a lead inside cast range can leave every hero outside the real cone. Radius grazes do not count.
                if (s.Slot == 3 && s.Targeting == Cone && s.ConeDistance > 0.0)
                {
                    var cosine = Math.Cos(s.ConeAngle * 0.017453292);
                    var along = Distance(me.Position, aim);
                    bool Inside(Position2 p)
                    {
                        var gap = Distance(me.Position, p);
                        var dot = (p.X - me.Position.X) * (aim.X - me.Position.X) + (p.Z - me.Position.Z) * (aim.Z - me.Position.Z);
                        return gap <= s.ConeDistance && dot > along * gap * cosine;
                    }
                    if (!o.Enemies.Any(x => x.Kind == UnitKind.Hero && !x.Dead && x.Visible && x.Targetable && Inside(x.Position) &&
                            Inside(Predict(x, s.CastTime)))) return null;
                }
                return s.Targeting == UnitOrLocation && target.Targetable && !leads
                    ? BrainAction.Cast(s.Slot, target.Position, target.Id)
                    : BrainAction.Cast(s.Slot, aim);
            case DragLine:
            {
                // Amber Classic (spells audit, 18 December 2026: Viktor's Death Ray and Rumble's Equalizer were never cast; a drag cast carries
                // its start and its end): the line starts 250 short of the hero on the way to it, within the spell's range, and runs 300 past it.
                var at = Intercept(me.Position, target, s.CastTime, 0.0);
                var start = Toward(me.Position, at, Math.Min(range, Math.Max(AimFloor, Distance(me.Position, at) - 250.0)));
                if (Distance(start, at) > DragReach) return null;
                var end = Toward(start, at, Distance(start, at) + 300.0);
                return new BrainAction(BrainActionKind.Cast, s.Slot, 0u, start, end);
            }
            case OffsetAoe:
            {
                // Amber Classic (spells audit, 18 December 2026: Orianna's Command: Dissonance and Shockwave were never cast): they go off
                // around her ball, wherever it is (on the ground, on an ally, or on her): Dissonance with the hero in its area, Shockwave with two
                // heroes in it, or one under half its health.
                var ball = BallAt(o);
                var radius = s.Name.Equals("OrianaDetonateCommand", StringComparison.OrdinalIgnoreCase) ? ShockwaveRadius : DissonanceRadius;
                if (Distance(ball, Predict(target, s.CastTime)) > radius) return null;
                if (radius == ShockwaveRadius && target.HealthFraction >= 0.5 &&
                    o.Enemies.Count(x => !x.Dead && x.Kind == UnitKind.Hero && Distance(x.Position, ball) <= radius) < 2) return null;
                return BrainAction.Cast(s.Slot, me.Position);
            }
            default:
                return null;
        }
    }

    private const double DragReach = 600.0, DissonanceRadius = 225.0, ShockwaveRadius = 375.0, ReviveBelow = 0.25;

    /// <summary>
    /// Ally spells the caster cannot take itself (refusal bench, 18 December 2026: Shen's Stand United, "cannot target itself", 31 refusals in
    /// two games).
    /// </summary>
    private static readonly HashSet<string> NoSelf = new(StringComparer.OrdinalIgnoreCase) { "ShenStandUnited", "BlindMonkWOne" };

    /// <summary>Omen of Death is cast by Protect only.</summary>
    private static readonly HashSet<string> ProtectOnly = new(StringComparer.OrdinalIgnoreCase) { "YorickReviveAlly" };

    /// <summary>Where Orianna's ball is: its unit, else on the allied champion carrying it (OrianaGhost), else on her.</summary>
    private static Position2 BallAt(Observation o)
    {
        if (o.Self.Ball is Position2 ball) return ball;
        foreach (var a in o.Allies)
            if (!a.Dead && a.Buffs.Contains("OrianaGhost")) return a.Position;
        return o.Self.Unit.Position;
    }

    /// <summary>The range it casts within: the drawn one, else the cast range; a location spell with a range of thousands aims within 1100.</summary>
    private static double EffectiveRange(SpellView s)
    {
        if (s.DisplayRange > 1.0) return s.DisplayRange;
        if (s.Range < 4000.0) return s.Range;
        return s.Targeting == Area ? 25000.0 : 1100.0;
    }

    /// <summary>An enemy minion on the line from the caster to the aim (its width and the minion's radius).</summary>
    private static bool Blocked(Observation o, Position2 from, Position2 to, double width)
    {
        foreach (var m in o.Minions)
        {
            if (m.Team == o.Self.Unit.Team || m.Dead) continue;
            var vx = to.X - from.X;
            var vz = to.Z - from.Z;
            var len = vx * vx + vz * vz;
            var t = len > 0.0 ? Math.Clamp(((m.Position.X - from.X) * vx + (m.Position.Z - from.Z) * vz) / len, 0.0, 1.0) : 0.0;
            if (t < 0.98 && Distance(m.Position, new Position2(from.X + t * vx, from.Z + t * vz)) < 0.5 * width + m.Radius) return true;
        }
        return false;
    }

    /// <summary>Where a unit walking its path stands after some seconds.</summary>
    internal static Position2 Predict(UnitView u, double seconds)
    {
        if (u.Path.Count < 1 || u.MoveSpeed <= 0.0 || u.Immobile) return u.Position;
        var left = seconds * u.MoveSpeed;
        var at = u.Position;
        foreach (var next in u.Path)
        {
            var leg = Distance(at, next);
            if (leg >= left) return Toward(at, next, left);
            left -= leg;
            at = next;
        }
        return at;
    }

    /// <summary>The point to aim a missile at so it meets the unit on its path (a fixed-point iteration on the flight time).</summary>
    internal static Position2 Intercept(Position2 from, UnitView u, double delay, double speed)
    {
        var aim = Predict(u, delay);
        if (speed <= 0.0) return aim;
        for (var i = 0; i < 4; i++) aim = Predict(u, delay + Distance(from, aim) / speed);
        return aim;
    }

    // --- the hunt (Sundial's hunt()) ---

    private bool Hunt(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        var seen = Enemy(o, _prey);
        if (seen is not null) _huntUntil = -100;
        else if (_prey != 0 && o.Time >= _huntUntil && o.Time - _preyTime < 1.0 && o.EnemiesDead == _deadSeen)
        {
            _huntUntil = o.Time + HuntSeconds;
            _huntPoint = _preyAt;
            _huntOn = false;
        }
        _prey = 0;
        var nearest = HuntNear;
        foreach (var e in o.Enemies)
        {
            var d = Distance(e.Position, me.Position);
            if (e.Dead || e.Kind != UnitKind.Hero || e.Health >= HuntHealth * e.MaxHealth || d >= nearest || (Tuning.CastSense && e.Buffs.Contains(Trail))) continue;
            nearest = d;
            _prey = e.Id;
            _preyAt = e.Position;
            _preyTime = o.Time;
        }
        _deadSeen = o.EnemiesDead;
        if (o.Time >= _huntUntil) return false;
        if (me.HealthFraction < 0.5 || o.Self.Casting || _option is Option.Retreat or Option.Allin or Option.Trade)
        {
            _huntUntil = -100;
            return false;
        }
        if (!_huntOn && Distance(me.Position, _huntPoint) < 200.0)
        {
            _huntPoint = Toward(_huntPoint, o.EnemyFountain, HuntBeyond);
            _huntOn = true;
        }
        else if (_huntOn && Distance(me.Position, _huntPoint) < 150.0)
        {
            _huntUntil = -100;
            return false;
        }
        var foes = o.Enemies.Count(e => !e.Dead && Distance(e.Position, _huntPoint) < 1200.0);
        var friends = 1 + o.Allies.Count(a => !a.Dead && Distance(a.Position, me.Position) < 1200.0);
        if (foes > friends || UnderEnemyTurret(o, _huntPoint, TurretMargin) || UnderEnemyTurret(o, me.Position, 0.0))
        {
            _huntUntil = -100;
            return false;
        }
        Move(o, _huntPoint, acts);
        return true;
    }

    // --- playing the chosen option (Sundial's play()) ---

    /// <summary>Sundial 93af415c (sr-policy, decide()): on Summoner's Rift, the untanked enemy turret whose reach (plus the margin) it stands in.</summary>
    private void HoldTurret(Observation o)
    {
        var me = o.Self.Unit;
        if (o.Lanes.Count != 3 || Tt(o)) { _turretHeld = 0; return; }
        if (MinimalBrain.EnemyTurretCovering(o, me.Position, TurretMargin) is { } inside && !MinimalBrain.TurretTanked(o, inside))
            _turretHeld = inside.Id;
        else if (o.Structures.FirstOrDefault(t => t.Id == _turretHeld) is not { Dead: false } held ||
                 Distance(me.Position, held.Position) >= held.AttackRange + held.Radius + me.Radius + 2 * TurretMargin + 100.0)
            _turretHeld = 0;
    }

    /// <summary>
    /// Sundial server.bot.blocked-move (RiotZed clear_path, 4ad76616): a walk that makes no headway for a second because one living minion
    /// of either team stands ahead within 35 of contact steps 180 across the route, to the side with more room, outside enemy turret reach.
    /// </summary>
    private bool SidestepBlocker(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        if (_goal is not Position2 goal || me.Path.Count == 0 || o.Time - _progressTime < 1.0 || me.Dead || me.Immobile || o.Self.Casting ||
            o.Self.AttackWindup || o.Time - _sidestepAt < 1.0) return false;
        var gap = Distance(goal, me.Position);
        if (gap < 100.0) return false;
        double dx = (goal.X - me.Position.X) / gap, dz = (goal.Z - me.Position.Z) / gap;
        if (!o.Minions.Any(m => !m.Dead && (m.Position.X - me.Position.X) * dx + (m.Position.Z - me.Position.Z) * dz > 0.0 &&
                Distance(me.Position, m.Position) < me.Radius + m.Radius + 35.0)) return false;
        Position2? step = null;
        var bestSpace = 0.0;
        foreach (var side in new[] { 180.0, -180.0 })
        {
            var point = new Position2(me.Position.X - side * dz, me.Position.Z + side * dx);
            var space = 300.0;
            foreach (var m in o.Minions)
                if (!m.Dead) space = Math.Min(space, Distance(point, m.Position) - me.Radius - m.Radius);
            if (space <= bestSpace || o.Structures.Any(t => !t.Dead && t.Team != me.Team && t.Kind == UnitKind.Turret &&
                    Distance(point, t.Position) < t.AttackRange + t.Radius + me.Radius + 100.0)) continue;
            bestSpace = space;
            step = point;
        }
        if (step is not Position2 target) return false;
        acts.Add(BrainAction.Move(target));
        _sidestepAt = o.Time;
        _goal = null;
        _attacking = 0;
        Task = "sidestep";
        return true;
    }

    private double _sidestepAt = -100;

    /// <summary>
    /// Sundial f252daa6 (idle_hold, server.bot.utility.minion-aggro and options): grouping or farming, standing still for over a second
    /// with no attack, walk, cast or crowd control.
    /// </summary>
    private bool IdleHold(Observation o)
    {
        var me = o.Self.Unit;
        return _option is Option.Group or Option.Farm && !o.Self.Casting && !o.Self.AttackWindup && !me.Immobile && me.AttackTarget == 0 &&
            me.Path.Count == 0 && o.Time - _progressTime > 1.0;
    }

    /// <summary>
    /// Sundial server.bot.utility.minion-aggro (RiotZed af26a1eb, Summoner's Rift only): a bot grouping or farming that has stood still
    /// for a second while an enemy minion shoots it answers that minion if in reach and out of an enemy turret, even off its lane, else
    /// steps 600 back toward its fountain; an idle support hits the minion that attacks its marksman when the hit cannot be the last.
    /// </summary>
    private bool AnswerMinionFire(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        if (o.Lanes.Count != 3 || Tt(o) || !IdleHold(o)) return false;
        UnitView? help = null;
        var exposed = false;
        foreach (var m in o.Minions)
        {
            if (m.Dead || m.Team == me.Team || m.AttackTarget == 0) continue;
            var onMe = m.AttackTarget == me.Id;
            exposed |= onMe;
            if (!m.Targetable || Distance(me.Position, m.Position) > me.AttackRange + me.Radius + m.Radius ||
                UnderEnemyTurret(o, me.Position, 0.0)) continue;
            if (onMe)
            {
                Attack(o, m.Id, m.Position, acts);
                Task = "minion-fire";
                return true;
            }
            if (o.Self.Class == ChampionClass.Support && m.HealthAtAttack > me.AttackDamage &&
                o.Allies.Any(a => a.Id == m.AttackTarget && !a.Dead && a.Class == ChampionClass.Marksman))
                help = m;
        }
        if (exposed)
        {
            Move(o, Toward(me.Position, o.OwnFountain, 600.0), acts);
            Task = "minion-fire";
            return true;
        }
        if (help is not null)
        {
            Attack(o, help.Id, help.Position, acts);
            Task = "help-carry";
            return true;
        }
        return false;
    }

    private void Play(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        if (AnswerMinionFire(o, acts)) return;
        if (Leash(o, acts)) return;
        if (Heed(o, acts)) return;
        CallGank(o);
        var front = 0.25;
        var minionFront = false;
        foreach (var m in o.Minions)
            if (m.Team == me.Team && !m.Dead && m.Lane == o.LaneId)
            {
                front = Math.Max(front, Progress(o, m.Position));
                minionFront = true;
            }
        if (!minionFront)
            foreach (var a in o.Allies)
                if (!a.Dead && NearLane(o, a.Position)) front = Math.Max(front, Progress(o, a.Position) - 0.02);
        var hp = me.HealthFraction;
        var back = ((me.Melee ? 120.0 : 0.5 * Math.Min(me.AttackRange, 550.0)) + (hp < 0.4 ? 700.0 : 0.0)) / LaneLength(o);
        var stand = LanePoint(o, front - back);
        // Spacing: at the edge of its reach from the nearest enemy hero in sight, its side not outweighed.
        UnitView? nearest = null;
        foreach (var e in o.Enemies)
            if (!e.Dead && e.Targetable && (nearest is null || Distance(e.Position, me.Position) < Distance(nearest.Position, me.Position)))
                nearest = e;
        if (nearest is not null)
        {
            var allyPower = o.Allies.Count(a => !a.Dead && Distance(a.Position, nearest.Position) < 1600.0);
            var enemyPower = o.Enemies.Count(e => !e.Dead && Distance(e.Position, nearest.Position) < 1000.0);
            // Amber Classic (owner, game 582 at 19 min: "Caitlyn and Singed are lost and don't know what to do"; both stood 30 s by the
            // enemy's mid turret going retreat/group every half second): no stepping back up to a hero for 6 s after a retreat, nor up to
            // a hero clearly ahead of it; it goes back to its lane's spot instead.
            if (hp >= 0.4 && Distance(nearest.Position, me.Position) < 2000.0 && enemyPower <= allyPower + 1 &&
                !UnderEnemyTurret(o, nearest.Position, 0.0) && o.Time - _retreatEnded >= 6.0 &&
                !o.Enemies.Any(e => !e.Dead && Ahead(me, e) && Distance(e.Position, nearest.Position) < 1200.0))
            {
                var keep = me.Melee ? Math.Max(nearest.AttackRange + nearest.Radius + me.Radius + 150.0, 400.0)
                    : me.AttackRange + me.Radius + nearest.Radius + 50.0;
                var edge = Toward(nearest.Position, me.Position, keep);
                if (Progress(o, edge) <= 0.65) stand = edge;
            }
        }
        // As deep as the team's mind says it is safe with the enemies it sees.
        if (Minded(o) && _errand.Kind is TeamMind.Errand.Lane or TeamMind.Errand.Press && Progress(o, stand) > _errand.Depth) stand = LanePoint(o, _errand.Depth);
        // Called to a defence: by the place it was given, not where its minions stand.
        if (Guards(o) && Distance(stand, _errand.At) > 700.0) stand = _errand.At;
        if (Brawls(o)) stand = AbyssStand(o, front);
        if (_breach is { } inside) stand = BreachStand(o, inside);
        // A hurt bot holds where it would not back off again.
        bool BacksOff(Position2 p) => Threat(o, p, 0) >= 1.3 * me.Health ||
            (hp < 0.35 && o.Enemies.Any(e => !e.Dead && Distance(e.Position, p) < 1400.0));
        if (hp < Tuning.ThreatHealth && !Brawls(o))
        {
            var step = 150.0 / LaneLength(o);
            var steps = 0;
            while (steps < 12 && BacksOff(stand))
            {
                stand = LanePoint(o, Progress(o, stand) - step);
                steps++;
            }
            if (steps > 0) stand = LanePoint(o, Progress(o, stand) - step);
        }
        // Sundial server.bot.utility.separation: the group and farm spot keeps 300 from every living ally (a hurt bot takes no
        // such spot it would back off from again).
        if (_option is Option.Group or Option.Farm && (o.Lanes.Count == 3 || o.Map is CrystalScar or Aram))
        {
            var spaced = Apart(o, stand);
            if (Brawls(o) || !(hp < Tuning.ThreatHealth && BacksOff(spaced))) stand = spaced;
        }
        // Amber Classic (bots-report review: group/retreat switches in every game, 392 in game 579): for 3 s after a retreat the group or farm
        // spot is no further forward than where it stands.
        if (!Brawls(o) && _option is Option.Group or Option.Farm && o.Time - _retreatEnded < 3.0 &&
            Distance(stand, o.EnemyFountain) < Distance(me.Position, o.EnemyFountain))
            stand = me.Position;
        // Heimerdinger holds by his turrets, 250 behind their middle on his fountain's side, when they stand within 1500 of his spot.
        if (_option is Option.Group or Option.Farm && Heimer(o) && TurretNest(o) is { } nest && Distance(nest, stand) < 1500.0)
            stand = Toward(nest, o.OwnFountain, 250.0);
        // The short way to it, and no wave on the way.
        if (Guards(o) && _option is not (Option.Retreat or Option.Allin or Option.Trade) && Distance(_errand.At, me.Position) > 1200.0)
        {
            Task = "to-defend";
            Move(o, _errand.At, acts);
            return;
        }
        switch (_option)
        {
            case Option.Retreat:
            {
                // Amber Classic (owner, 18 December 2026, game 597: "the bots let themselves be zoned and miss experience after one bad trade;
                // J4 level 2 when I hit 5"): in the laning phase, a retreat that is not about its life stops at the edge of the wave's
                // experience (1250, here 1100) out of the enemy heroes' reach, rather than walking on toward its fountain.
                if (Bait(o, acts)) break;
                if (RetreatWhy is not ("mobbed" or "") && MindFlee(o, acts)) break;
                if (XpHold(o) is { } edge)
                {
                    if (Distance(edge, me.Position) > 80.0) MoveOnLane(o, edge, acts);
                    else Hold(o, edge, acts);
                    Task = "xp-hold";
                    break;
                }
                // Amber Classic (owner, 20 December 2026, Twisted Treeline game f70c57a3 at 6:05: Master Yi, top laner, retreated from the
                // enemy's altar side toward their base and died there): far off its lane, its place on the lane is the route's nearest point,
                // which can be the far end in the enemy's base; walking back along the lane from there goes through it. It walks home.
                var t = Math.Min(Progress(o, me.Position) - 0.08, front - 0.06);
                if (t <= 0.0 || OffLane(o, me.Position) || Distance(LanePoint(o, t), o.OwnFountain) >= Distance(me.Position, o.OwnFountain))
                    Move(o, o.OwnFountain, acts);
                else MoveOnLane(o, KeepOutOfTurrets(o, LanePoint(o, t)), acts);
                break;
            }
            case Option.Allin or Option.Trade:
                if (Enemy(o, _focus) is { } e) Orbwalk(o, e, acts);
                break;
            case Option.Push:
                foreach (var s in o.Structures)
                    if (s.Id == _pushTarget)
                    {
                        if (o.Time >= 1200.0 && 1 + o.Allies.Count(a => !a.Dead && Distance(a.Position, me.Position) < 1500.0) >= 3)
                        {
                            if (s.Kind == UnitKind.Nexus) Say(o, "push-nexus", "On finit le nexus !", "Ending it, hit the nexus!", 60.0);
                            else if (s.Kind == UnitKind.Inhibitor) Say(o, "push-inhib", "On prend l'inhib, on reste ensemble", "Taking the inhib, stay grouped", 90.0);
                            else Say(o, "push-tower", "On prend la tour, on reste ensemble", "Taking the tower, stay grouped", 90.0);
                        }
                        // Out of sight (the base's inner structures): it walks there first.
                        // 1.0.0.150 (22 December 2026): so for any structure out of sight: an attack on it is no order, and three bots stood 16 s
                        // on one spot between two lanes. They come to it by its lane, to where they see it from outside its reach: straight for it, the edge
                        // of that reach was a jungle wall, and four of them stood behind it for eighty seconds.
                        if (Minded(o) && !s.Visible && s.RoleLane >= 0 && s.RoleLane == o.LaneId && Distance(s.Position, me.Position) > s.AttackRange)
                        {
                            var before = LanePoint(o, Progress(o, s.Position) - (s.AttackRange + s.Radius + me.Radius + 250.0) / LaneLength(o));
                            Move(o, Distance(before, me.Position) > 200.0 ? before : s.Position, acts, avoidTurrets: Distance(before, me.Position) > 200.0);
                        }
                        // The open base's own, of no lane, likewise (23 December 2026: five in full health stood 24 s at the inhibitor, two of theirs alive).
                        else if (s.Targetable && (s.Visible || !Minded(o) || !o.Mind!.Closes)) Attack(o, s.Id, s.Position, acts);
                        else Move(o, Toward(s.Position, me.Position, s.Radius + 300.0), acts);
                    }
                break;
            case Option.Farm:
                Farm(o, stand, acts);
                break;
            case Option.Group:
                // Far from the structure the team goes for, with no wave at hand: the short way there, not the length of a lane.
                if (Marches(o) || Minded(o) && _errand.Kind == TeamMind.Errand.Press && Distance(_errand.At, me.Position) > 3000.0 &&
                    !o.Minions.Any(m => m.Team != me.Team && !m.Dead && m.Targetable && Distance(m.Position, me.Position) < 900.0))
                {
                    Move(o, Progress(o, _errand.At) > _errand.Depth ? LanePoint(o, _errand.Depth) : Toward(_errand.At, me.Position, 1800.0), acts);
                    Task = "to-siege";
                    break;
                }
                // Amber Classic (game 569: 57 to 119 lane minions in 42 minutes, about 1000 s a bot spent waiting): from 20 minutes, with
                // no enemy hero within 2500, it takes the nearest enemy wave it sees within 3500, out of the turrets' reach.
                if ((o.Time >= 1200.0 || (o.Lanes.Count == 3 && !InLaningPhase(o))) && LateWave(o) is { } wave)
                {
                    if (Distance(wave.Position, me.Position) <= me.AttackRange + me.Radius + wave.Radius) Attack(o, wave.Id, wave.Position, acts);
                    else Move(o, wave.Position, acts);
                    Task = "late-farm";
                    break;
                }
                // Amber Classic (owner, 17 December 2026: "the farm is catastrophic"; game 582: the lane bots spent 36-59% of their time
                // grouping, 22 to 55 minions died within their reach untaken): grouping by its lane's wave is farming it. Only a defender at
                // its turret post holds.
                if (o.Minions.Any(m => m.Team != me.Team && !m.Dead && m.Targetable && Waves(o, m) &&
                        Distance(m.Position, me.Position) < 1600.0))
                {
                    Farm(o, stand, acts);
                    Task = "farm";
                    break;
                }
                if (o.Time < _backOffUntil && Distance(me.Position, _backOffPoint) > 200.0)
                {
                    Move(o, _backOffPoint, acts, avoidTurrets: false);
                    Task = "back-off";
                    break;
                }
                Hold(o, KeepOutOfTurrets(o, stand), acts);
                break;
        }
    }

    private uint _lateWave;
    private double _lateBlockedUntil = -100;

    /// <summary>
    /// Amber Classic (bots-report review: 27 of 98 deaths began as a retreat at 75%+ health, alone against two to four): a spot on the enemy's
    /// half with no ally within 2500 while two or more living enemy heroes are out of sight.
    /// </summary>
    private static bool Exposed(Observation o, Position2 at)
    {
        if (Distance(at, o.EnemyFountain) >= Distance(at, o.OwnFountain)) return false;
        if (o.Allies.Any(a => !a.Dead && Distance(a.Position, at) < 2500.0)) return false;
        var unseen = o.EnemyChampions.Count - o.EnemiesDead - o.Enemies.Count(e => !e.Dead);
        return unseen >= 2;
    }

    /// <summary>
    /// Amber Classic (owner, 18 December 2026, game 608 at 18:20: Shen went back and forth between Order's bottom T2 and T3, their T1
    /// standing): an enemy wave between two of their turrets, behind a living enemy turret of its own lane (seen from this team's side), is
    /// no wave to farm: walking there goes through their base, and the turrets turn the walk back (unstick, again and again).
    /// </summary>
    private static bool BehindTheirTurret(Observation o, UnitView m)
    {
        if (o.Lanes.Count != 3 || m.Lane is < 0 or > 2 || o.Lanes[m.Lane].Count < 2) return false;
        var route = o.Lanes[m.Lane];
        double Along(Position2 p) => AlongRoute(route, p).Along;
        var me = o.Self.Unit;
        var at = Along(m.Position);
        return o.Structures.Any(t => t.Kind == UnitKind.Turret && t.Team != me.Team && !t.Dead && !t.Guardian && t.RoleLane == m.Lane &&
            Along(t.Position) < at - 100.0);
    }

    /// <summary>A point's distance along a route (from its start) and its distance off the route.</summary>
    private static (double Along, double Off) AlongRoute(List<Position2> route, Position2 p)
    {
        double along = 0.0, bestAlong = 0.0, best = double.MaxValue;
        for (var i = 1; i < route.Count; i++)
        {
            var a = route[i - 1];
            var b = route[i];
            var dx = b.X - a.X;
            var dz = b.Z - a.Z;
            var squared = dx * dx + dz * dz;
            var length = Math.Sqrt(squared);
            var t = squared > 0.0 ? Math.Clamp(((p.X - a.X) * dx + (p.Z - a.Z) * dz) / squared, 0.0, 1.0) : 0.0;
            var x = p.X - (a.X + t * dx);
            var z = p.Z - (a.Z + t * dz);
            if (x * x + z * z < best) { best = x * x + z * z; bestAlong = along + t * length; }
            along += length;
        }
        return (bestAlong, Math.Sqrt(best));
    }

    /// <summary>
    /// An enemy hero past this team's outermost living turret of the lane it stands in (within 1500 of the lane), so behind the turret seen
    /// from the enemy's side: farming its waves there ("proxy"). A lane without a living turret of its own is the defence's business.
    /// </summary>
    private static bool PastOurTurret(Observation o, Position2 p)
    {
        if (o.Lanes.Count != 3) return false;
        var me = o.Self.Unit;
        for (var l = 0; l < 3; l++)
        {
            var route = o.Lanes[l];
            if (route.Count < 2) continue;
            var (at, off) = AlongRoute(route, p);
            if (off > 1500.0) continue;
            var outer = -1.0;
            foreach (var t in o.Structures)
                if (t.Kind == UnitKind.Turret && t.Team == me.Team && !t.Dead && !t.Guardian && t.RoleLane == l)
                    outer = Math.Max(outer, AlongRoute(route, t.Position).Along);
            if (outer > 0.0 && at < outer - 300.0) return true;
        }
        return false;
    }

    /// <summary>
    /// Amber Classic (owner, 18 December 2026: "Skarner ults but stays in place; he should bring me back to his teammates, even under his
    /// tower"): while Impale holds its target (the caster carries SkarnerImpaleBuff, 1.0.0.132 SkarnerImpale.luaobj, 2 s, no attacks) he walks
    /// it to his nearest living turret within 2500, else to his allied heroes within 3000, else 800 toward his fountain.
    /// </summary>
    private bool ImpaleDrag(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        if (me.Dead || !o.Self.Buffs.Any(b => string.Equals(b, "SkarnerImpaleBuff", StringComparison.OrdinalIgnoreCase))) return false;
        var turret = o.Structures.Where(t => t.Kind == UnitKind.Turret && t.Team == me.Team && !t.Dead && !t.Guardian &&
                Distance(t.Position, me.Position) < 2500.0)
            .OrderBy(t => Distance(t.Position, me.Position)).FirstOrDefault();
        Position2 goal;
        if (turret is not null) goal = turret.Position;
        else
        {
            var friends = o.Allies.Where(a => !a.Dead && a.Kind == UnitKind.Hero && Distance(a.Position, me.Position) < 3000.0).ToList();
            goal = friends.Count > 0
                ? new Position2(friends.Average(a => a.Position.X), friends.Average(a => a.Position.Z))
                : Toward(me.Position, o.OwnFountain, 800.0);
        }
        Move(o, goal, acts, avoidTurrets: false);
        Task = "impale-drag";
        return true;
    }

    private uint _intruder;
    private Position2 _backOffPoint;
    private double _backOffUntil = -100;
    private double _intruderSince = -100;

    /// <summary>
    /// Amber Classic (owner, 18 December 2026, game 608: "if a Singed proxy farms, the bots don't know what to do at all"; Singed farmed
    /// Chaos's top waves between their T1 and T2, then between T2 and T3, alone, for minutes): a lone enemy hero past one of its turrets
    /// (no other enemy hero within 2500 of it), seen for 4 s, is answered on the Rift by the nearest healthy bots of the team (60% health,
    /// not recalling), as many as make 1.2 times its strength, two at most, from 7000 at most. They walk to it; within 1100 the ordinary
    /// fight takes over. Not a jungler on its first full clear.
    /// </summary>
    private bool AnswerIntruder(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        if (o.Lanes.Count != 3 || Tt(o) || me.Dead || _rest != Rest.Lane || (o.Jungler && FullClearCamp(o) is not null))
            return false;
        UnitView? intruder = null;
        foreach (var e in o.Enemies)
        {
            if (e.Dead || !e.Visible || !e.Targetable || e.Kind != UnitKind.Hero) continue;
            if (o.Enemies.Any(x => x.Id != e.Id && !x.Dead && Distance(x.Position, e.Position) < 2500.0)) continue;
            if (!PastOurTurret(o, e.Position)) continue;
            if (intruder is null || Distance(e.Position, me.Position) < Distance(intruder.Position, me.Position)) intruder = e;
        }
        if (intruder is null) { _intruder = 0; return false; }
        if (_intruder != intruder.Id) { _intruder = intruder.Id; _intruderSince = o.Time; }
        if (o.Time - _intruderSince < 4.0) return false;
        if (me.HealthFraction < 0.6 || o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 1100.0)) return false;
        static double Power(UnitView u) => (u.Health / Math.Max(1.0, u.MaxHealth) + 0.2) * (u.Level + 3.0) * Edge(u);
        var bots = o.Allies.Where(a => !a.Dead && !a.Human && !a.Recalling && a.HealthFraction >= 0.6 &&
                (!a.Jungler || o.Time >= 600.0)).Append(me)
            .OrderBy(a => Distance(a.Position, intruder.Position)).ThenBy(a => a.Id).ToList();
        var need = 1.2 * Power(intruder);
        var sum = 0.0;
        var mine = false;
        foreach (var b in bots.Take(2))
        {
            sum += Power(b);
            if (b.Id == me.Id) mine = true;
            if (sum >= need) break;
        }
        if (!mine || sum < need || Distance(me.Position, intruder.Position) > 7000.0) return false;
        var who = Pretty(intruder.Champion);
        Say(o, "intruder-" + intruder.Id, $"{who} farme chez nous, j'y vais", $"{who} is farming our side, on it", 60.0);
        Move(o, intruder.Position, acts);
        Task = "intruder";
        return true;
    }

    private UnitView? LateWave(Observation o)
    {
        var me = o.Self.Unit;
        // Amber Classic (game 582: Caitlyn stood still 5 s going late-farm/group every half second as a hero came in and out of 2500): a
        // wave it is already taking is kept until a hero comes within 2000.
        var keep = _lateWave != 0 ? o.Minions.FirstOrDefault(m => m.Id == _lateWave && !m.Dead && m.Targetable) : null;
        // Amber Classic (bots review, 18 December 2026: group / late-farm switches every second, 37 to 53 times a game for Twitch, Twisted
        // Fate, Master Yi, Shen in games 606 and 608): a late wave dropped for a hero is not taken again for 4 s.
        if (o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < (keep is null ? 2500.0 : 2000.0)))
        {
            if (_lateWave != 0) _lateBlockedUntil = o.Time + 4.0;
            _lateWave = 0;
            return null;
        }
        if (o.Time < _lateBlockedUntil) return null;
        if (keep is not null && Distance(keep.Position, me.Position) <= 3500.0 && !UnderEnemyTurret(o, keep.Position, 0.0) && !Exposed(o, keep.Position)) return keep;
        _lateWave = 0;
        UnitView? best = null;
        foreach (var m in o.Minions)
        {
            if (m.Team == me.Team || m.Dead || !m.Targetable || UnderEnemyTurret(o, m.Position, 0.0) || Exposed(o, m.Position)) continue;
            if (Distance(m.Position, me.Position) > 3500.0 || BehindTheirTurret(o, m)) continue;
            // The team's plan keeps it on the group's lane.
            if ((_plan != Plan.None || Waved(o)) && m.Lane >= 0 && m.Lane != o.LaneId || TooDeep(o, m)) continue;
            if (best is null || Distance(m.Position, me.Position) < Distance(best.Position, me.Position)) best = m;
        }
        _lateWave = best?.Id ?? 0;
        return best;
    }

    private void Farm(Observation o, Position2 stand, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        if (Outwaved(o))
        {
            var foremost = Progress(o, me.Position) + WaveStandoff / LaneLength(o);
            foreach (var m in o.Minions)
                if (m.Team != me.Team && !m.Dead && m.Lane == o.LaneId && Distance(m.Position, me.Position) < WaveNear)
                    foremost = Math.Min(foremost, Progress(o, m.Position));
            Hold(o, KeepOutOfTurrets(o, LanePoint(o, foremost - WaveStandoff / LaneLength(o))), acts);
            return;
        }
        // 1.0.0.150 (owner, 21 December 2026: smarter bots): on five bot matches more than a quarter of the minions lost near a laner had been
        // struck by it a moment too early: its next swing came after they were dead. It looks one swing ahead: it does not strike a minion
        // while the swing would leave this one, or another in reach, to die before the next.
        UnitView? kill = null, weakest = null, next = null;
        var wait = Math.Max(0.0, o.Self.AttackWait);
        var period = me.AttackPeriod > 0.05 ? me.AttackPeriod : 1.5;
        UnitView? later = null;
        double nextStart = double.MaxValue, laterStart = double.MaxValue;
        foreach (var m in o.Minions)
        {
            if (m.Team == me.Team || m.Dead || !m.Targetable || !Waves(o, m) || !Hittable(o, m) ||
                LeavesWave(o, m) || TooDeep(o, m)) continue;
            var gap = Distance(m.Position, me.Position) - me.AttackRange - me.Radius - m.Radius;
            if (gap > LastHitWalk) continue;
            var slips = Slips(m.Id);
            // Amber Classic (owner, 18 December 2026: farming): a last hit is swung only from within reach (+50); one further away is walked
            // to as the next (the forecast counts the wind-up and the flight, not a walk, so it died on the way).
            if (!slips && gap <= 50.0 && wait <= SwingReady && LastHitNow(me, m) && (kill is null || LostSooner(m, kill))) kill = m;
            // A minion it does not follow well (LastHitSlip) neither holds its swing back nor is waited for, and is let go at its last hit.
            if (slips && m.HealthAtAttack <= Hit(me, m)) continue;
            if (!slips && LastHitStart(me, m, wait) is { } start)
            {
                if (start < nextStart && (start <= WaitForHit || m.HealthAt(wait + period + m.LandsIn) <= 0.0)) (next, nextStart) = (m, start);
                if (start < laterStart) (later, laterStart) = (m, start);
            }
            if (gap > 300.0) continue;
            var left = m.HealthAt(wait + period + m.LandsIn) - Hit(me, m);
            if ((slips || left > 0.0) && (weakest is null || m.Health < weakest.Health)) weakest = m;
        }
        var heroesNear = o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 800.0);
        if (Shoving(o) && _call.Stance is TeamMind.Stance.None or TeamMind.Stance.Engage or TeamMind.Stance.Even)
        {
            heroesNear = false;
            if (kill is null && weakest is not null && nextStart > 0.25) next = later = null;
        }
        if (kill is not null) Orbwalk(o, kill, acts);
        else if (next is not null || ((weakest is null || heroesNear) && later is not null))
        {
            // With nothing else worth a swing it waits for the soonest one, however far off.
            if (next is null) (next, nextStart) = (later!, laterStart);
            var reach = me.AttackRange + me.Radius + next.Radius;
            if (Distance(next.Position, me.Position) > reach - 10.0)
                Hold(o, KeepOutOfTurrets(o, Toward(next.Position, me.Position, reach - 60.0)), acts);
            else StandReady(o, nextStart, acts);
        }
        else if (weakest is not null && !heroesNear) Orbwalk(o, weakest, acts);
        else if (!heroesNear && o.Minions.Where(m => m.Team != me.Team && !m.Dead && m.Targetable && Waves(o, m) && Hittable(o, m) &&
                     !LeavesWave(o, m) && !TooDeep(o, m)).OrderBy(m => Distance(m.Position, me.Position)).FirstOrDefault() is { } wave &&
                 Distance(wave.Position, me.Position) > me.AttackRange + me.Radius + wave.Radius + 300.0)
            // A wave out of reach (Farm starts at 1600 now): it walks up to it rather than holding back.
            Hold(o, KeepOutOfTurrets(o, Toward(wave.Position, me.Position, me.AttackRange + me.Radius + wave.Radius)), acts);
        else if (_attacking == 0 || o.Minions.All(m => m.Id != _attacking)) Hold(o, KeepOutOfTurrets(o, stand), acts);
    }

    /// <summary>
    /// 1.0.0.150 (owner, 21 December 2026: junglers struggling): a champion standing idle near the Dragon, Baron or Vilemaw strikes it on its
    /// own (the idle scan takes any enemy in acquisition range), and a Warwick waiting beside the Dragon died to it alone at six minutes.
    /// Fighting one it is on no trip for, above 70% of its health and with no ally on it, the bot walks away towards its side.
    /// </summary>
    private bool LeaveBoss(Observation o, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        if (me.Dead || o.Self.Casting || o.Allies.Any(a => a.Player)) return false;
        var rift = o.Lanes.Count == 3;
        var dragon = o.DragonCamp >= 0 ? o.DragonCamp : rift ? 6 : -1;
        var baron = o.BaronCamp >= 0 ? o.BaronCamp : rift ? 12 : -1;
        var boss = o.Monsters.FirstOrDefault(m => !m.Dead && m.Lane >= 0 && (m.Lane == dragon || m.Lane == baron) && m.Lane != _camp &&
            m.Id != _attacking && m.Health > 0.7 * m.MaxHealth && (me.AttackTarget == m.Id || m.AttackTarget == me.Id) && Distance(m.Position, me.Position) < 1200.0);
        if (boss is null || o.Allies.Any(a => !a.Dead && a.AttackTarget == boss.Id) ||
            o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 900.0)) return false;
        Task = "leave-boss";
        MoveOnLane(o, Toward(me.Position, o.OwnFountain, 1000.0), acts);
        return true;
    }

    /// <summary>A swing is as good as ready; a minion due within this time is waited for.</summary>
    private const double SwingReady = 0.15, WaitForHit = 0.5;

    /// <summary>Of two minions a swing kills now, the one that would be lost first; the weaker when neither dies soon.</summary>
    private static bool LostSooner(UnitView a, UnitView b)
    {
        double Death(UnitView m)
        {
            var health = m.Health;
            foreach (var (at, damage) in m.Incoming)
                if ((health -= damage) <= 0.0) return at;
            return double.MaxValue;
        }
        double x = Death(a), y = Death(b);
        return x == y ? a.Health < b.Health : x < y;
    }

    /// <summary>In how many seconds a swing at the minion would be its last hit (0: now), or null when its forecast shows no such moment.</summary>
    private static double? LastHitStart(UnitView me, UnitView m, double wait)
    {
        var hit = Hit(me, m);
        var lands = wait + m.LandsIn;
        var health = m.HealthAt(lands);
        if (health <= 0.0) return null;
        if (health <= hit) return wait;
        foreach (var (at, damage) in m.Incoming)
        {
            if (at <= lands) continue;
            health -= damage;
            if (health <= 0.0) return null;
            if (health <= hit) return at - m.LandsIn;
        }
        return null;
    }

    /// <summary>
    /// Waiting in reach for a minion to come down to its last hit: a champion left on its target, or standing idle, swings on its own, and
    /// that swing is the one it lacks a moment later. It presses stop, as a player does; with a hero near and time left it steps aside.
    /// </summary>
    private void StandReady(Observation o, double start, List<BrainAction> acts)
    {
        var me = o.Self.Unit;
        if (o.Self.AttackWindup) return;
        if (start > 0.8 && o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 1600.0))
        {
            Hold(o, me.Position, acts);
            return;
        }
        if (me.AttackTarget == 0 && me.Path.Count == 0) return;
        if (o.Time - _stoodAt < 0.3) return;
        _stoodAt = o.Time;
        _attacking = 0;
        _goal = null;
        acts.Add(BrainAction.Stop(me.Position));
    }

    private double _stoodAt = -100.0;

    /// <summary>An enemy wave it would face alone and that would cost it too much.</summary>
    private static bool Outwaved(Observation o)
    {
        var me = o.Self.Unit;
        if (Progress(o, me.Position) < WaveHome) return false;
        var taken = 100.0 / (100.0 + Math.Max(0.0, me.Armor));
        var dps = 0.0;
        foreach (var m in o.Minions)
        {
            if (m.Dead || m.Lane != o.LaneId || Distance(m.Position, me.Position) >= WaveNear) continue;
            if (m.Team == me.Team) return false;
            dps += MinionHitsASecond * m.AttackDamage * taken;
        }
        if (o.Structures.Any(s => s.Team == me.Team && !s.Dead && s.Kind == UnitKind.Turret && Distance(s.Position, me.Position) < s.AttackRange))
            return false;
        return dps * TradeSeconds > WaveCost * me.Health;
    }

    // --- spacing (Sundial's apart(), server.bot.utility.separation) ---

    /// <summary>The spot moved to at least 300 from every living ally, twice over; a spot on an ally moves across the lane by id.</summary>
    private static Position2 Apart(Observation o, Position2 p)
    {
        var me = o.Self.Unit;
        for (var pass = 0; pass < 2; pass++)
            foreach (var a in o.Allies)
            {
                if (a.Dead) continue;
                var dx = p.X - a.Position.X;
                var dz = p.Z - a.Position.Z;
                var d = Math.Sqrt(dx * dx + dz * dz);
                if (d >= Separation) continue;
                if (d < 1.0)
                {
                    var side = me.Id < a.Id ? 1.0 : -1.0;
                    dx = -(o.EnemyFountain.Z - o.OwnFountain.Z) * side;
                    dz = (o.EnemyFountain.X - o.OwnFountain.X) * side;
                    d = Math.Sqrt(dx * dx + dz * dz);
                    if (d < 1.0) continue;
                }
                p = new Position2(a.Position.X + dx * Separation / d, a.Position.Z + dz * Separation / d);
            }
        return p;
    }

    // --- Dragon and Baron (Sundial's RiftPolicy::neutral for a laner: server.bot.utility.sr-pit, sr-contest, sr-dragon) ---

    private readonly record struct NeutralTrip(Position2 Point, UnitView? Monster, uint Contest);

    private static bool FightingBoss(Observation o, UnitView m) =>
        !m.Dead && m.Targetable && m.Health < m.MaxHealth * 0.99 &&
        (o.Self.Unit.AttackTarget == m.Id || o.Allies.Any(a => !a.Dead && a.AttackTarget == m.Id));

    /// <summary>
    /// Basic-attack rounds after armor against the heroes' health above a 30% reserve, at the pit (or within
    /// <paramref name="reach"/>, counting teammates on their way): Baron retaliates through timers, one hit in four rounds.
    /// </summary>
    private static bool CanFinish(Observation o, UnitView boss, int baronCamp, double reach = 1600.0)
    {
        double damage = 0, health = 0;
        var count = 0;
        void Gather(UnitView u)
        {
            if (u.Dead || u.Recalling || Distance(u.Position, boss.Position) >= reach || u.Health <= 0.3 * u.MaxHealth) return;
            count++;
            damage += u.AttackDamage * 100.0 / (100.0 + Math.Max(0.0, boss.Armor));
            health += (u.Health - 0.3 * u.MaxHealth) * (1.0 + Math.Max(0.0, u.Armor) / 100.0);
        }
        Gather(o.Self.Unit);
        foreach (var a in o.Allies) Gather(a);
        var foes = o.Enemies.Count(e => !e.Dead && Distance(e.Position, boss.Position) < 1800.0);
        if (count <= foes || damage <= 0.0) return false;
        var underway = FightingBoss(o, boss);
        if (!underway && count < (o.EnemiesDead >= 2 ? 2 : 3)) return false;
        var cost = boss.AttackDamage * (boss.Lane == baronCamp ? 0.25 : 1.0);
        return damage * health >= boss.Health * cost * (underway ? 0.75 : 1.0);
    }

    /// <summary>
    /// The health relic to take now, or null. With no enemy hero within 900: under 60% of its health, within 1500 (ARAM, 1.0.0.150, owner,
    /// 21 December 2026: 75%, or short of mana, within 2000: nobody goes home there). ARAM too: under half its health with an enemy near, one
    /// it reaches well before any of them. Never under an enemy turret; left to a teammate worse off and no farther from it.
    /// </summary>
    private static UnitView? WantsRelic(Observation o, bool threatened)
    {
        var me = o.Self.Unit;
        var aram = o.Map == Aram;
        if (o.Relics.Count == 0 || (threatened && !aram)) return null;
        var thirsty = aram && o.Self.UsesMana && me.MaxMana > 0.0 && me.Mana < 0.2 * me.MaxMana && me.HealthFraction < 0.9;
        if (!(me.HealthFraction < (threatened ? 0.5 : aram ? 0.75 : 0.6) || (thirsty && !threatened))) return null;
        UnitView? best = null;
        var reach = threatened ? 1000.0 : aram ? 2000.0 : 1500.0;
        foreach (var r in o.Relics)
        {
            var d = Distance(r.Position, me.Position);
            if (d >= reach) continue;
            if (aram && (UnderEnemyTurret(o, r.Position, TurretMargin) ||
                o.Enemies.Any(e => !e.Dead && Distance(e.Position, r.Position) < (threatened ? d + 300.0 : 700.0)) ||
                o.Allies.Any(a => !a.Dead && a.HealthFraction < me.HealthFraction && Distance(a.Position, r.Position) <= d + 200.0))) continue;
            reach = d;
            best = r;
        }
        return best;
    }

    private const int TreelineDragonLevel = 6;

    private bool Neutral(Observation o, out NeutralTrip trip)
    {
        trip = default;
        var me = o.Self.Unit;
        var hp = me.HealthFraction;
        // The camps by their Rift numbers when the roster names did not say.
        var rift = o.Lanes.Count == 3;
        var dragon = o.DragonCamp >= 0 ? o.DragonCamp : rift && o.Camps.Any(c => c.Index == 6) ? 6 : -1;
        var baron = o.BaronCamp >= 0 ? o.BaronCamp : rift && o.Camps.Any(c => c.Index == 12) ? 12 : -1;
        var objectiveTrip = _camp != 0 || (o.Jungler && o.Monsters.Any(m => StartedBuff(o, m)));
        if (me.Dead || hp < (objectiveTrip || Called(baron) || Called(dragon) ? 0.3 : 0.45) || _rest != Rest.Lane || o.Self.Buffs.Contains("ExaltedWithBaronNashor") ||
            (dragon < 0 && baron < 0 && !o.Jungler))
        {
            _camp = 0;
            return false;
        }
        int alive = 1, lost = 0, destroyed = 0;
        foreach (var a in o.Allies) if (!a.Dead) alive++;
        foreach (var s in o.Structures)
        {
            if (s.Dead && s.Kind == UnitKind.Turret) { if (s.Team == me.Team) lost++; else destroyed++; }
            // Defending a threatened base comes before any trip.
            if (s.Team == me.Team && !s.Dead && s.Kind is UnitKind.Nexus or UnitKind.Inhibitor &&
                o.Enemies.Any(e => !e.Dead && Distance(e.Position, s.Position) < 1800.0))
            {
                _camp = 0;
                return false;
            }
        }
        var enemiesAlive = o.Allies.Count + 1 - Math.Min(o.EnemiesDead, o.Allies.Count + 1);
        var ahead = destroyed > lost || alive > enemiesAlive;
        UnitView? Monster(int camp)
        {
            UnitView? best = null;
            foreach (var m in o.Monsters)
                if (m.Lane == camp && !m.Dead && m.Targetable && (best is null || m.MaxHealth > best.MaxHealth)) best = m;
            return best;
        }
        double Until(Dictionary<int, double> times, int camp) => times.TryGetValue(camp, out var t) ? t : 0.0;
        // A site it stands at and finds empty is not scouted again for 45 s; a monster in sight clears that.
        foreach (var c in o.Camps)
        {
            if (c.Index != dragon && c.Index != baron) continue;
            if (Monster(c.Index) is not null) Mark(c.Index, 0.0);
            else if (Distance(me.Position, c.Position) < 650.0) Mark(c.Index, o.Time + 45.0);
        }
        bool Fight(UnitView m) => (m.Lane == baron || m.Lane == dragon) && Distance(me.Position, m.Position) < 1600.0 && FightingBoss(o, m);
        string Name(int camp) => camp == baron ? "Baron" : "Dragon";
        // Amber Classic (owner, 17 December 2026: "décider que c'est pas forcément le moment"): no objective while the team is down in
        // numbers, a turret of its own is under siege, an ally is losing a fight, or the enemies at the pit match those who would come.
        // While a team call holds, a turret under siege or a teammate losing a fight concerns only the bot that would answer it: the one
        // whose lane turret it is, within 1600 (the sr-defense post), or the one within 2000 of that teammate (the join rule's reach).
        string? NotNow(CampView site, bool held)
        {
            if (enemiesAlive > alive) return "outnumbered";
            foreach (var s in o.Structures)
            {
                if (s.Team != me.Team || s.Dead || s.Kind != UnitKind.Turret) continue;
                if (held && (s.RoleLane != o.LaneId || Distance(s.Position, me.Position) > 1600.0)) continue;
                var near = o.Enemies.Count(e => !e.Dead && Distance(e.Position, s.Position) < 1200.0);
                if (near >= 2 || o.Enemies.Any(e => !e.Dead && e.AttackTarget == s.Id)) return "defend";
            }
            if (o.Allies.Any(a => !a.Dead && a.HealthFraction < 0.5 && (!held || Distance(a.Position, me.Position) <= 2000.0) &&
                o.Enemies.Any(e => !e.Dead && e.AttackTarget == a.Id))) return "ally-fight";
            var ours = (Distance(me.Position, site.Position) < 3000.0 ? 1 : 0) + o.Allies.Count(a => !a.Dead && Distance(a.Position, site.Position) < 3000.0);
            var theirs = o.Enemies.Count(e => !e.Dead && Distance(e.Position, site.Position) < 2500.0);
            return theirs > 0 && theirs >= ours ? "contested" : null;
        }
        var inPit = o.Monsters.Any(Fight);
        CampView? selected = null;
        foreach (var objective in new[] { baron, dragon })
        {
            if (objective < 0) continue;
            var isBaron = objective == baron;
            var site = o.Camps.FirstOrDefault(c => c.Index == objective);
            if (site is null) continue;
            // 1.0.0.150 (owner, 22 December 2026): the team's mind calls Dragon and Baron (three bots left a turret at 700 health for one).
            // A person's call still counts.
            if (Minded(o) && !(_errand.Kind == TeamMind.Errand.Boss && _errand.Target == objective) &&
                !(o.Allies.Any(a => a.Player) && _callHeld.TryGetValue(objective, out var asking) && o.Time < asking)) continue;
            // Amber Classic (owner, 18 December 2026: "Renekton calls Dragon, the Dragon was dead"): a Dragon or Baron known to be down
            // (its kill is announced to both teams) is no trip until 30 s before it comes back.
            if (site.DownUntil > o.Time + 30.0) continue;
            if (Called(objective)) { selected = site; break; }
            var m = Monster(objective);
            if (inPit && (m is null || !Fight(m))) continue;
            var engaged = m is not null && FightingBoss(o, m);
            var contested = m is not null && m.Health < m.MaxHealth * 0.99 && Distance(me.Position, m.Position) < 2500.0 &&
                o.Enemies.Any(e => !e.Dead && Distance(e.Position, m.Position) < 1600.0);
            var held = _callHeld.TryGetValue(objective, out var holdUntil) && o.Time < holdUntil;
            var committed = (_camp == objective && o.Time - _campSince <= TripLimit) ||
                (_joinUntil.TryGetValue(objective, out var call) && o.Time < call && hp >= 0.4) || (held && hp >= 0.4);
            // Owner (18 December 2026, game 626: "he says 'going Dragon' while in the laning phase, bottom, on the Twisted Treeline"): on the
            // Twisted Treeline a laner in the laning phase starts no Dragon trip of its own; it comes on a teammate's call (the jungler's,
            // a person's order or ping) or to a fight at the pit within 2500. Owner (same evening: "I don't want them stuck on objectives"):
            // on a Twisted Treeline team with a person, no bot (jungler included) starts one at all, at any time; the people call it.
            if (!isBaron && Tt(o) && ((!o.Jungler && InLaningPhase(o)) || o.Allies.Any(a => a.Player)) && !engaged && !contested &&
                !(_joinUntil.TryGetValue(objective, out var asked) && o.Time < asked) && !(held && _camp != objective)) continue;
            // Called only when those who would come could finish it (the same estimate the pit uses, counting teammates within 4500).
            if (!engaged && !committed && rift && m is not null && !CanFinish(o, m, baron, 4500.0)) continue;
            // Amber Classic (owner, 18 December 2026: "laners move only once their wave is handled"): a laner not yet on its way finishes the
            // wave in front of it first.
            if (!engaged && !committed && WaveFirst(o) && _camp != objective) continue;
            if (!engaged && NotNow(site, held) is { } why)
            {
                // Amber Classic (owner, 18 December 2026: "objective trade"): the enemy at a pit the team cannot contest: a turret on the other side.
                if (why == "contested" && Laned(o) && o.Time >= (Tt(o) ? 600.0 : 840.0))
                {
                    var far = (o.Lanes.Count == 3 ? new[] { 0, 1, 2 } : new[] { 0, 2 }).OrderByDescending(l => LaneGap(o, l, site.Position)).First();
                    _events.Add(new TeamEvent("trade", far, 0, site.Position));
                }
                // A held team call: a reason of its own (defending its turret, helping a teammate next to it) keeps this bot out, the call
                // stands for the others.
                if (held && why is "defend" or "ally-fight")
                {
                    if (_camp == objective) _camp = 0;
                    continue;
                }
                if (committed)
                {
                    _retryUntil[objective] = o.Time + NotNowRetry;
                    _callHeld.Remove(objective);
                    _camp = 0;
                    Say(o, "leave-" + objective, $"On laisse le {Name(objective)}, pas le moment", $"Skip {Name(objective)}, not now", 45.0);
                    _events.Add(new TeamEvent("leave", objective, 0, default));
                }
                continue;
            }
            if (!engaged && !committed && rift)
            {
                bool Near(UnitView u) => !u.Dead && !u.Recalling && u.Health >= 0.5 * u.MaxHealth && Distance(u.Position, site.Position) < 4500.0;
                if (o.Allies.Count(Near) + (Near(me) ? 1 : 0) < (o.EnemiesDead >= 2 ? 2 : 3)) continue;
                if (hp < 0.5) continue;
            }
            var healthy = (hp >= 0.5 ? 1 : 0) + o.Allies.Count(a => !a.Dead && a.Health >= a.MaxHealth * 0.5);
            // Amber Classic (owner, 18 December 2026: "a Dragon call on the Twisted Treeline, two players should do"): two healthy there.
            if (!engaged && !committed && (healthy < (isBaron ? 4 : rift ? 3 : 2) || (isBaron && !ahead))) continue;
            if (alive < 2) continue;
            // 1.0.0.150 (owner, 21 December 2026): on the Twisted Treeline a jungler neither leaves a camp it is clearing nor goes at a low level
            // or hurt to call Dragon (Jarvan IV left golems at half health for it at level two, alone).
            if (!isBaron && !engaged && !committed && Tt(o) && o.Jungler &&
                (me.Level < TreelineDragonLevel || hp < 0.7 || Clearing(o, _camp, dragon, baron))) continue;
            // Dragon from a team level that outlasts it, while the top laner keeps its lane, and not in front of an enemy hero.
            if (!isBaron && !engaged && rift)
            {
                var levels = me.Level + o.Allies.Sum(a => a.Level);
                var young = levels < DragonLevel * (o.Allies.Count + 1);
                var stays = _role == 0 && o.Time < 1200.0;
                var faced = o.Enemies.Any(e => !e.Dead && Distance(e.Position, site.Position) < DragonContest);
                if (young || stays || faced) continue;
            }
            // The two teams' clocks run apart, so a window does not send both to the pit at once.
            var apart = !isBaron && rift && me.Team == Team.Chaos ? DragonClockApart : 0.0;
            var opens = (isBaron ? 930.0 : 270.0) + apart;
            var period = isBaron ? 240.0 : 180.0;
            var window = o.Time >= opens && (o.Time - opens) % period < (isBaron ? 100.0 : 80.0);
            if (!window && !committed && !contested && !(engaged && Distance(me.Position, m!.Position) < 2500.0)) continue;
            if (o.Time >= Until(_checkedUntil, objective) && o.Time >= Until(_retryUntil, objective))
            {
                selected = site;
                break;
            }
        }
        if (selected is null && o.Jungler && (rift || Tt(o)) && (_plan == Plan.None || CampOnTheWay(o)) && !WaveCalls(o) &&
            // Called by a person: it goes once the camp it is at is cleared.
            !(Minded(o) && _errand.Kind == TeamMind.Errand.Come && !Clearing(o, _camp, dragon, baron))) return Jungle(o, out trip);
        if (selected is null) { _camp = 0; return false; }
        // Danger and stalled approaches end the attempt; the next waits a minute.
        var friends = 1 + o.Allies.Count(a => !a.Dead && Distance(a.Position, me.Position) < 1600.0);
        var enemies = o.Enemies.Count(e => !e.Dead && Distance(e.Position, me.Position) < 1400.0);
        var unsafeTrip = enemies > friends;
        if (Distance(me.Position, selected.Position) > 2500.0 &&
            o.Enemies.Any(e => !e.Dead && Distance(e.Position, me.Position) < 1100.0 && (e.AttackTarget == me.Id || o.Time - _damaged < 2.0)))
            unsafeTrip = true;
        if (TurretTargetsMe(o)) unsafeTrip = true;
        if (selected.Index != _camp)
        {
            _camp = selected.Index;
            _campSince = o.Time;
            if (!inPit)
                if (!(_joinUntil.TryGetValue(_camp, out var joined) && o.Time < joined) &&
                    !(_callHeld.TryGetValue(_camp, out var holding) && o.Time < holding))
                {
                    _events.Add(new TeamEvent("go", _camp, 0, default));
                    _callHeld[_camp] = o.Time + CallHold;
                }
                Say(o, "go-" + _camp, _camp == baron ? "Baron, on se regroupe !" : "Je vais au Dragon, venez",
                    _camp == baron ? "Baron, group up!" : "Going Dragon, come", 90.0);
        }
        if (!Called(_camp) && (unsafeTrip || (!inPit && o.Time - _campSince > TripLimit)))
        {
            _retryUntil[_camp] = o.Time + PitRetry;
            _camp = 0;
            return false;
        }
        trip = new NeutralTrip(selected.Position, null, 0);
        if (Monster(_camp) is not { } boss) return true;
        // Sundial server.bot.utility.tt-policy (classic Twisted Treeline): the team waits 900 from the Dragon on its fountain's side
        // until three gather, starts it only when their health outlasts it trading basic attacks after armour, and leaves a fight
        // down to one bot, or one it is clearly losing, while the Dragon keeps a quarter of its health.
        if (!rift && _camp == dragon)
        {
            var gathered = (Distance(me.Position, boss.Position) < 1600.0 ? 1 : 0) + o.Allies.Count(a => !a.Dead && Distance(a.Position, boss.Position) < 1600.0);
            var underway = FightingBoss(o, boss);
            if (!underway && gathered < GroupSize(o))
            {
                // Amber Classic (owner, 17 December 2026, game 576: Lee Sin stood "AFK in the Dragon pit" at 5:20, his team elsewhere):
                // three must be on their way (within 4500) and gather within 15 s, else it leaves and retries in a minute.
                var coming = 1 + o.Allies.Count(a => !a.Dead && Distance(a.Position, boss.Position) < PitGather);
                var post = Toward(boss.Position, o.OwnFountain, 900.0);
                if (Distance(me.Position, post) < 400.0 && _pitWait < _campSince) _pitWait = o.Time;
                if (coming < GroupSize(o) || (_pitWait >= _campSince && o.Time - _pitWait > PitWait))
                {
                    Say(o, "alone-" + _camp, "Personne ne vient, je laisse le Dragon", "Nobody's coming, leaving Dragon", 90.0);
                    _events.Add(new TeamEvent("leave", _camp, 0, default));
                    _retryUntil[_camp] = o.Time + PitRetry;
                    _camp = 0;
                    return false;
                }
                trip = new NeutralTrip(post, null, 0);
                return true;
            }
            double output = 0, pool = 0, armor = 0;
            var fighters = 0;
            void Fighter(UnitView u)
            {
                if (u.Dead || Distance(u.Position, boss.Position) >= 1600.0) return;
                output += u.AttackDamage * 100.0 / (100.0 + Math.Max(0.0, boss.Armor));
                pool += u.Health;
                armor += Math.Max(0.0, u.Armor);
                fighters++;
            }
            Fighter(me);
            foreach (var a in o.Allies) Fighter(a);
            var taken = fighters > 0 ? boss.AttackDamage * 100.0 / (100.0 + armor / fighters) : 0.0;
            var margin = output > 0.0 && taken > 0.0 ? pool / (boss.Health / output * taken) : 0.0;
            if ((!underway && margin < 1.0) || (underway && boss.Health > boss.MaxHealth * 0.25 && (fighters < 2 || margin < 0.6)))
            {
                _retryUntil[_camp] = o.Time + 60.0;
                _camp = 0;
                return false;
            }
        }
        if (rift && Distance(me.Position, boss.Position) < 1600.0)
        {
            // Sundial server.bot.utility.sr-contest: an opponent at the pit first (one attacking it, a teammate or the boss by 400).
            var best = double.MaxValue;
            uint contest = 0;
            foreach (var e in o.Enemies)
            {
                var d = Distance(me.Position, e.Position);
                if (e.Dead || !e.Targetable || d > 1100.0 || Distance(e.Position, boss.Position) > 1600.0) continue;
                var attacking = e.AttackTarget == me.Id || e.AttackTarget == boss.Id || o.Allies.Any(a => !a.Dead && e.AttackTarget == a.Id);
                var priority = d - (attacking ? 400.0 : 0.0);
                if (priority >= best) continue;
                best = priority;
                contest = e.Id;
            }
            if (contest != 0)
            {
                trip = new NeutralTrip(selected.Position, null, contest);
                return true;
            }
            // Amber Classic (owner, 17 December 2026: Veigar called the Dragon with a player, the Dragon near half health, then "Not enough
            // of us" and left): a boss already below 70% that its side is fighting is finished unless an enemy hero contests it (above) or
            // its own health drops under 30%.
            var halfway = FightingBoss(o, boss) && boss.Health < 0.7 * boss.MaxHealth && hp >= 0.3;
            if (!halfway && !Mustered(o, boss) && !CanFinish(o, boss, baron))
            {
                // Finish the approach while teammates converge; never wait at attack reach.
                if (!inPit && Distance(me.Position, boss.Position) > me.AttackRange + me.Radius + boss.Radius) return true;
                // Wait there up to 15 s for teammates on their way when they would make the finish viable.
                // Amber Classic (owner, 18 December 2026, game 608: Galio called the Dragon, reached it in 10 s and left at once, Yorick
                // 1500 from it and Talon on his way): the teammates counted for the call (within 4500) are waited for too, up to 20 s from
                // its arrival; once they would finish it from within 2700, the 8 s wait applies.
                var gathered = CanFinish(o, boss, baron, PitGather);
                if (!FightingBoss(o, boss) && (gathered || CanFinish(o, boss, baron, 4500.0)))
                {
                    if (_pitWait < _campSince) _pitWait = o.Time;
                    if (!gathered) _pitGathered = -100;
                    else if (_pitGathered < _pitWait) _pitGathered = o.Time;
                    if (gathered ? o.Time - _pitGathered <= PitWait && o.Time - _pitWait <= PitWait + PitConverge : o.Time - _pitWait <= PitConverge)
                    {
                        trip = new NeutralTrip(Distance(me.Position, boss.Position) <= me.AttackRange + me.Radius + boss.Radius + 200.0
                            ? Toward(boss.Position, me.Position, me.AttackRange + me.Radius + boss.Radius + 250.0) : me.Position, null, 0);
                        return true;
                    }
                }
                Say(o, "alone-" + _camp, $"Pas assez de monde, je laisse le {Name(_camp)}", $"Not enough of us, leaving {Name(_camp)}", 90.0);
                _events.Add(new TeamEvent("leave", _camp, 0, default));
                _retryUntil[_camp] = o.Time + PitRetry;
                _camp = 0;
                return false;
            }
        }
        // Approach first; Dragon only from close to its marker, so it is not drawn beyond its leash.
        if (Distance(me.Position, boss.Position) >= 1600.0) return true;
        if (_camp == dragon && Distance(me.Position, selected.Position) > 350.0) return true;
        trip = new NeutralTrip(boss.Position, boss, 0);
        return true;
    }

    // --- the lane share (Sundial's RiftPolicy::leaves_wave, server.bot.utility.sr-lane-share) ---

    /// <summary>Its lane has a partner (an allied laner of the same lane) and every one is dead, recalling or 2500 away.</summary>
    private bool PartnerGone(Observation o)
    {
        if (o.Lanes.Count != 3 || o.Jungler || !InLaningPhase(o)) return false;
        var me = o.Self.Unit;
        var any = false;
        foreach (var a in o.Allies)
        {
            if (a.Jungler) continue;
            var lane = a.Player && _people.TryGetValue(a.Id, out var read) && read.Lane >= 0 ? read.Lane : a.RoleLane;
            if (lane != o.LaneId) continue;
            any = true;
            if (!a.Dead && !a.Recalling && Distance(a.Position, me.Position) <= 2500.0) return false;
        }
        return any;
    }

    private bool InLaningPhase(Observation o)
    {
        if (Minded(o)) return o.Mind!.Laning;
        var h = unchecked(o.Self.Unit.Id * 2654435761u);
        h ^= h >> 15;
        h = unchecked(h * 2246822519u);
        h ^= h >> 13;
        return o.Time < LaningFrom + LaningSpread * (h & 0xFF) / 255.0;
    }

    /// <summary>
    /// An enemy lane minion it leaves to a teammate: a jungler (before twenty minutes) leaves those within 2000 of a living allied laner,
    /// a laner in its laning phase those within 2000 of a living person on its team who is not its jungler.
    /// </summary>
    private bool LeavesWave(Observation o, UnitView m)
    {
        if (Brawls(o) && _errand.Depth < 1.0 && Progress(o, m.Position) > _errand.Depth + 700.0 / LaneLength(o)) return true;
        if (o.Lanes.Count != 3 || m.Kind != UnitKind.Minion || m.Team == o.Self.Unit.Team) return false;
        // Amber Classic (owner, 18 December 2026): a support leaves the wave to its lane partner while the partner is near (1200), alive
        // and not recalling; alone it farms.
        if (PlaysSupport(o) && LanePartner(o) is { Dead: false, Recalling: false } mate && Distance(mate.Position, o.Self.Unit.Position) < 1200.0)
            return true;
        var jungler = o.Jungler && o.Time < JungleUntil;
        if (!jungler && !InLaningPhase(o)) return false;
        return o.Allies.Any(a => !a.Dead && !a.Jungler && (jungler || a.Player) && Distance(a.Position, m.Position) < ShareWave);
    }

    // --- the jungle (Sundial's RiftPolicy::neutral for its jungler: server.bot.utility.sr-clear, sr-gank, sr-roles) ---

    private static readonly int[] InnerCamps = [2, 3, 8, 9];
    private readonly HashSet<int> _campAlive = new();

    private static bool RiftBuff(int index) => index is 1 or 4 or 7 or 10;

    /// <summary>
    /// A buff camp of the match's map: the Rift's four, the old Twisted Treeline's Lizard Elder (map 4, camp 8, between the two jungles; Amber Classic,
    /// 17 December 2026: the owner's request for a Twisted Treeline bot jungler). The new Twisted Treeline (Map10) has no buff camp: its
    /// Vilemaw is the map's epic camp (BrainSeats' BaronCamp).
    /// </summary>
    private static bool BuffCamp(Observation o, int index) => o.Map == OldTwistedTreeline ? index == 8 : !Tt(o) && RiftBuff(index);

    /// <summary>A small camp the jungler opens at or favours before 160 s: the Rift's wolves and wraiths, any other Twisted Treeline camp.</summary>
    private static bool InnerCamp(Observation o, int index) => Tt(o) ? !BuffCamp(o, index) : InnerCamps.Contains(index);

    /// <summary>
    /// The first camps' spawn and a second of sight: the Rift's at 115 s, the Twisted Treeline's from 121 s (its wolves 136, its Lizard
    /// Elder 151, Map4's NeutralMinionSpawn as this server spawned them on 17 December 2026); the new Twisted Treeline's (Map10) at 100 s
    /// (INITIAL_TIME_TO_SPAWN 75 + 10 + GroupDelaySpawnTime 15). A site found empty before then is not empty.
    /// </summary>
    private static double FirstSpawn(Observation o) => o.Map == OldTwistedTreeline ? 122.0 : Tt(o) ? 101.0 : 116.0;
    private static double AllSpawned(Observation o) => o.Map == OldTwistedTreeline ? 152.0 : Tt(o) ? 101.0 : 116.0;

    /// <summary>A safe ordinary clear in progress: a living monster of the camp it fights, that fights it, or within 900.</summary>
    private bool Clearing(Observation o, int camp, int dragon, int baron) =>
        camp != 0 && camp != dragon && camp != baron && o.Monsters.Any(m => m.Lane == camp && !m.Dead && m.Targetable &&
            (o.Self.Unit.AttackTarget == m.Id || m.AttackTarget == o.Self.Unit.Id || Distance(o.Self.Unit.Position, m.Position) < 900.0 ||
             StartedBuff(o, m)));

    /// <summary>
    /// Amber Classic (17 December 2026, game 564: Jax hit red to 42% of his own health, its Lizard Elder stepped back past 900 and he
    /// left it for the wolves): a buff it has started, hurt and within 1600, stays its camp.
    /// </summary>
    private static bool StartedBuff(Observation o, UnitView m) =>
        BuffCamp(o, m.Lane) && !m.Dead && m.Health < 0.98 * m.MaxHealth && Distance(o.Self.Unit.Position, m.Position) < 1600.0;

    /// <summary>The buff camp a strong jungler opens at (blue 1 or 7 for a mana user, red 4 or 10 otherwise); 0: a small camp first.</summary>
    private int OpeningBuff(Observation o)
    {
        if (!o.Jungler || Tt(o)) return 0;
        var order = o.Self.Unit.Team == Team.Order;
        if (FullClearOn(o)) return FullClearCamp(o) ?? 0;
        if (!Tuning.OpensAtBuff(o.Self.Champion)) return 0;
        var index = o.Self.UsesMana ? (order ? 1 : 7) : (order ? 4 : 10);
        return o.Camps.Any(c => c.Own && c.Index == index) ? index : 0;
    }

    // Amber Classic (owner, 18 December 2026): the first full clear, blue > wolves > wraiths > red > golems (camps 1-5 for Order, 7-11 for
    // Chaos), then its own choice. A camp of the route is done once it is marked empty or cleared (_checkedUntil) after the spawn, or given
    // up (_retryUntil); the route ends there, or at 10 minutes.

    /// <summary>
    /// Amber Classic (owner, 18 December 2026): seconds until one of its own camps (not Dragon or Baron) can be taken again, 0 when one is up
    /// now (not marked empty or cleared, not given up). Its camps' times come from <see cref="_checkedUntil"/> and <see cref="_retryUntil"/>.
    /// </summary>
    private double CampsFreeFor(Observation o)
    {
        double Until(Dictionary<int, double> times, int camp) => times.TryGetValue(camp, out var t) ? t : 0.0;
        var dragon = o.DragonCamp >= 0 ? o.DragonCamp : Tt(o) ? -1 : 6;
        var baron = o.BaronCamp >= 0 ? o.BaronCamp : 12;
        var next = double.MaxValue;
        foreach (var c in o.Camps)
        {
            if (!c.Own || c.Index == dragon || c.Index == baron) continue;
            next = Math.Min(next, Math.Max(0.0, Math.Max(Until(_checkedUntil, c.Index), Until(_retryUntil, c.Index)) - o.Time));
        }
        return next == double.MaxValue ? double.MaxValue : next;
    }

    private bool _invading;
    private uint _enemyJungler;
    private (Position2 At, double Time) _junglerSeen = (default, -100);

    /// <summary>
    /// Amber Classic (owner, 18 December 2026, game 602: "Skarner cleared all his camps and then did not know what to do; he should gank
    /// while they respawn, or invade / counter-jungle"): with its own camps down for at least the walk and 20 s more, a jungler of level 4
    /// or more with 60% of its health takes an enemy camp it has not seen cleared, out of enemy turret cover, with no enemy champion seen
    /// within 1600 of it, when the enemy jungler (the champion with Smite) is dead or seen at least 4000 from it. Small camps first; their
    /// buffs only with their jungler dead or seen far, from level 6. A Faille rule (three lanes).
    /// </summary>
    private CampView? Invade(Observation o, int dragon, int baron)
    {
        var me = o.Self.Unit;
        if (!o.Jungler || o.Lanes.Count != 3 || Tt(o) || me.Level < 4 || me.HealthFraction < 0.6 || o.Time < AllSpawned(o) + 60.0)
            return null;
        if (FullClearCamp(o) is not null) return null;
        double Until(int camp) => Math.Max(_checkedUntil.TryGetValue(camp, out var a) ? a : 0.0, _retryUntil.TryGetValue(camp, out var b) ? b : 0.0);
        // Amber Classic (owner, 18 December 2026: "I don't remember a bot ever trying to invade"; no invade in games 606, 608, 610): the
        // enemy jungler (the hero seen with Smite) counts as away when dead, or last seen within 25 s at least 4000 from the camp (before:
        // only while in sight, which a jungler rarely is); and its own camps need to stay free for the walk and 10 s (20 before).
        bool JunglerAway(Position2 camp) =>
            _enemyJungler != 0 && (o.DeadEnemies.Contains(_enemyJungler) || o.Enemies.Any(e => e.Id == _enemyJungler && e.Dead) ||
                (o.Time - _junglerSeen.Time <= 25.0 && Distance(_junglerSeen.At, camp) >= 4000.0) ||
                // Amber Classic (owner, 18 December 2026: "a team ahead invades"): well ahead (5 kills or more), from level 6.
                (_lead >= 0.5 && me.Level >= 6 && !(o.Time - _junglerSeen.Time <= 25.0 && Distance(_junglerSeen.At, camp) < 2500.0)));
        var free = CampsFreeFor(o);
        CampView? best = null;
        var bestCost = double.MaxValue;
        foreach (var c in o.Camps)
        {
            if (c.Own || c.Index == dragon || c.Index == baron || o.Time < Until(c.Index)) continue;
            var walk = Distance(me.Position, c.Position);
            if (walk > 6000.0 || free < walk / Math.Max(1.0, me.MoveSpeed) + 10.0) continue;
            if (UnderEnemyTurret(o, c.Position, 300.0)) continue;
            if (o.Enemies.Any(e => !e.Dead && e.Visible && Distance(e.Position, c.Position) < 1600.0)) continue;
            if (!JunglerAway(c.Position)) continue;
            if (BuffCamp(o, c.Index) && me.Level < 6) continue;
            var cost = walk + (BuffCamp(o, c.Index) ? 800.0 : 0.0);
            if (cost < bestCost) { bestCost = cost; best = c; }
        }
        return best;
    }

    private bool FullClearOn(Observation o) => Tuning.FullClear && o.Jungler && o.Lanes.Count == 3 && !Tt(o);

    private readonly HashSet<int> _clearDone = new();

    private int? FullClearCamp(Observation o)
    {
        if (!FullClearOn(o) || o.Time > 600.0) return null;
        int[] route = o.Self.Unit.Team == Team.Order ? [1, 2, 3, 4, 5] : [7, 8, 9, 10, 11];
        double Until(Dictionary<int, double> times, int camp) => times.TryGetValue(camp, out var t) ? t : 0.0;
        var me = o.Self.Unit;
        var spawned = o.Time >= AllSpawned(o) + 5.0;
        var left = new List<int>();
        foreach (var camp in route)
        {
            if (_clearDone.Contains(camp)) continue;
            if (!o.Camps.Any(c => c.Own && c.Index == camp) || (spawned && o.Time < Until(_checkedUntil, camp)) || o.Time < Until(_retryUntil, camp))
            {
                _clearDone.Add(camp);
                continue;
            }
            left.Add(camp);
        }
        if (left.Count == 0) return null;
        // Amber Classic (owner, 18 December 2026: "check that the jungle route is the best one for the damage values"): the route's order
        // stands, but a camp the jungler cannot clear with its health now (CampDamage, from the 1.0.0.132 monster stats) waits for a later
        // pass; with none clearable, the one that costs least. The camp it fights stays its camp.
        if (_camp != 0 && left.Contains(_camp)) return _camp;
        // 1.0.0.150: the blue buff first at level one with Smite and full health, as their players took it (BotTuning.BlueOpeners).
        if (left[0] == route[0] && me.Level == 1 && me.HealthFraction >= 0.8 && Tuning.OpensAtBlue(o.Self.Champion) &&
            o.Self.Summoners.Any(s => s.Name == "SummonerSmite" && s.Ready)) return left[0];
        foreach (var camp in left)
            if (CampClearable(o, camp)) return camp;
        return left.OrderBy(c => CampDamage(o, c)).First();
    }

    /// <summary>
    /// The Rift's camps by index, from the 1.0.0.132 inibins (BaseHP, BaseDamage, Armor, attack speed 0.625 / (1 + AttackDelayOffsetPercent),
    /// critical chance x bonus): blue and red, Ancient Golem or Lizard Elder with two Young Lizards; wolves, Giant Wolf and two Wolves;
    /// wraiths, Wraith and three Lesser Wraiths; golems, Golem and Small Golem. The biggest first, the order the jungler attacks them.
    /// </summary>
    private static (double Hp, double Ad, double Armor, double Hits)[] CampMonsters(int camp) => (camp >= 7 ? camp - 6 : camp) switch
    {
        1 or 4 => [(1250, 65, 20, 0.613), (250, 10, 8, 0.679), (250, 10, 8, 0.679)],
        2 => [(550, 22 * 1.5, 9, 0.679), (360, 14 * 1.25, 6, 0.658), (360, 14 * 1.25, 6, 0.658)],
        3 => [(400, 24, 15, 0.638), (275, 17, 5, 0.638), (275, 17, 5, 0.638), (275, 17, 5, 0.638)],
        5 => [(800, 51, 12, 0.613), (600, 33, 12, 0.613)],
        _ => [],
    };

    /// <summary>
    /// The damage the jungler takes clearing a camp as it stands: its basic attacks (0.68 attacks a second, a little more each level) after
    /// the monsters' armour, one cast of its ready damaging basic spells and Smite (ready: 420 + 25 a level) on the biggest, the monsters
    /// attacking it after its armour until each dies. Spells over time and its runes' and items' attack speed are not counted.
    /// </summary>
    private static double CampDamage(Observation o, int camp)
    {
        var me = o.Self.Unit;
        // 1.0.0.150: the game's own statistics when the camp has come up once, in the order the jungler attacks them.
        var monsters = o.Camps.FirstOrDefault(c => c.Index == camp) is { Monsters.Count: > 0 } seen
            ? (Tt(o) ? seen.Monsters.OrderByDescending(m => m.Ad * m.Hits / Math.Max(1.0, m.Hp * (100.0 + m.Armor))) : seen.Monsters.OrderByDescending(m => m.Hp))
                .Select(m => (m.Hp, m.Ad, m.Armor, m.Hits)).ToList()
            : CampMonsters(camp).ToList();
        if (monsters.Count == 0) return 0.0;
        var hp = monsters.Select(m => m.Hp).ToArray();
        var opening = o.Self.Spells.Where(s => s.Slot != Ultimate && s.Rank > 0 && s.Ready && (s.Flags & AffectEnemies) != 0).Sum(s => SpellHit(o, s));
        if (o.Self.Summoners.Any(s => s.Name == "SummonerSmite" && s.Ready)) opening += 420.0 + 25.0 * me.Level;
        var biggest = Array.IndexOf(hp, hp.Max());
        hp[biggest] = Math.Max(0.0, hp[biggest] - opening);
        var speed = me.AttackPeriod > 0.0 ? 1.0 / me.AttackPeriod : 0.68 * (1.0 + 0.03 * Math.Max(0, me.Level - 1));
        // 1.0.0.150: and its spells again as they come back, as long as its mana pays for them.
        double spells = 0.0, drain = 0.0;
        foreach (var s in o.Self.Spells)
        {
            if (s.Slot == Ultimate || s.Rank == 0 || (s.Flags & AffectEnemies) == 0 || s.Rank1Cooldown <= 0.0 || SpellHit(o, s) <= 0.0) continue;
            spells += SpellHit(o, s) / Math.Max(2.0, s.Rank1Cooldown);
            drain += s.ManaCost / Math.Max(2.0, s.Rank1Cooldown);
        }
        if (o.Self.UsesMana && drain > 0.0)
        {
            var fight = hp.Sum() / Math.Max(1.0, Math.Max(1.0, me.AttackDamage) * speed + spells);
            spells *= Math.Min(1.0, me.Mana / Math.Max(1.0, drain * fight));
        }
        var taken = 0.0;
        var mitigation = 100.0 / (100.0 + Math.Max(0.0, me.Armor));
        for (var i = 0; i < monsters.Count; i++)
        {
            var dps = Math.Max(1.0, me.AttackDamage) * speed * 100.0 / (100.0 + monsters[i].Armor) + spells;
            var seconds = hp[i] / dps;
            for (var j = i; j < monsters.Count; j++) taken += seconds * monsters[j].Ad * monsters[j].Hits * mitigation;
        }
        return taken;
    }

    /// <summary>A camp it clears keeping a sixth of its health, counting one health potion (150) when it carries one.</summary>
    private static bool CampClearable(Observation o, int camp)
    {
        var me = o.Self.Unit;
        var potion = o.Self.Actives.Any(a => a.Item == BrainSeats.HealthPotion) ? 150.0 : 0.0;
        return CampDamage(o, camp) <= me.Health + potion - me.MaxHealth / 6.0;
    }

    /// <summary>A gank toward <paramref name="at"/>: its time (the walk by the brush beside the lane, then a stay), its lane, its way in.</summary>
    private void StartGank(Observation o, Position2 at)
    {
        var me = o.Self.Unit;
        _gankPoint = at;
        _gankEntry = GankEntry(o, at);
        _entryDone = _gankEntry is null;
        var walk = _gankEntry is { } entry ? Distance(me.Position, entry) + Distance(entry, at) : Distance(me.Position, at);
        _gankUntil = o.Time + RecallDetour * walk / Math.Max(1.0, me.MoveSpeed) + GankStay;
        _gankStarted = o.Time;
        _nextGank = _gankUntil + Tuning.GankPause;
        _camp = 0;
        if (o.Lanes.Count == 3) _lastGankLane = NearestLane(o, at);
        // Amber Classic (teamwork): the laners are told, so they keep their holds for its arrival and go in with it.
        var prey = o.Enemies.Where(e => !e.Dead && Distance(e.Position, at) < 1500.0).OrderBy(e => Distance(e.Position, at)).FirstOrDefault();
        _events.Add(new TeamEvent("gank", 0, prey?.Id ?? 0, at, o.Time, _gankUntil));
    }

    /// <summary>
    /// The way into a gank: the brush (its cells are walkable and out of the lane's sight) 450 to 1600 from the target, at least 400 off
    /// every lane, out of enemy turret cover, that makes the shortest walk; none on a map without brush data (the Rift's only).
    /// </summary>
    private Position2? GankEntry(Observation o, Position2 at)
    {
        if (o.Brush.Count == 0 || o.Lanes.Count == 0) return null;
        if (!ReferenceEquals(_brushFor, o.Brush))
        {
            _brushFor = o.Brush;
            _brushCenters = o.Brush.Where(patch => patch.Count > 0)
                .Select(patch => patch.OrderBy(cell => Distance(cell, new Position2(patch.Average(c => c.X), patch.Average(c => c.Z)))).First())
                .ToArray();
        }
        double OffLane(Position2 p)
        {
            var away = double.MaxValue;
            foreach (var route in o.Lanes)
                for (var i = 1; i < route.Count; i++)
                {
                    var (a, b) = (route[i - 1], route[i]);
                    var (dx, dz) = (b.X - a.X, b.Z - a.Z);
                    var squared = dx * dx + dz * dz;
                    var t = squared > 0.0 ? Math.Clamp(((p.X - a.X) * dx + (p.Z - a.Z) * dz) / squared, 0.0, 1.0) : 0.0;
                    away = Math.Min(away, Distance(p, new Position2(a.X + t * dx, a.Z + t * dz)));
                }
            return away;
        }
        var me = o.Self.Unit.Position;
        Position2? best = null;
        var shortest = double.MaxValue;
        foreach (var c in _brushCenters)
        {
            var d = Distance(c, at);
            if (d < EntryNear || d > EntryFar || OffLane(c) < EntryOffLane || UnderEnemyTurret(o, c, 200.0)) continue;
            var walk = Distance(me, c) + d;
            if (walk < shortest) { shortest = walk; best = c; }
        }
        return best;
    }

    /// <summary>
    /// A player of its team asked for a gank in team chat: <paramref name="lane"/> 0 top, 1 mid, 2 bot (the ally laning there), -1 the
    /// player <paramref name="from"/> itself; <paramref name="label"/> is the word its answer repeats.
    /// </summary>
    public void RequestGank(int lane, uint from, string label, double now) => _request = (lane, from, label, now + RequestWait, false);

    /// <summary>A player of its team called the gank off: the request and the gank under way end, and no gank of its own for 45 s.</summary>
    public void CancelGank(double now)
    {
        _request = null;
        _cancelled = true;
        _gankUntil = Math.Min(_gankUntil, now);
        _nextGank = Math.Max(_nextGank, now + 45.0);
    }
    private bool _cancelled;

    /// <summary>Where a request points: the asking player, or the ally (not a jungler) farthest forward on the lane it named.</summary>
    private Position2? RequestPoint(Observation o, (int Lane, uint From, string Label, double Until, bool Answered) asked)
    {
        if (asked.Lane < 0 || o.Lanes.Count != 3)
            return o.Allies.FirstOrDefault(a => a.Id == asked.From && !a.Dead)?.Position;
        var laner = o.Allies.Where(a => !a.Dead && !a.Jungler && NearestLane(o, a.Position) == asked.Lane)
            .OrderByDescending(a => Progress(o, a.Position)).FirstOrDefault();
        if (laner is not null) return laner.Position;
        var route = o.Lanes[asked.Lane];
        return route.Count > 0 ? route[route.Count / 2] : null;
    }

    /// <summary>The hero of a jungler's fight (Sundial 00b6e318, sr-gank), or 0.</summary>
    private uint _jungleFight;

    /// <summary>
    /// Sundial 2026-12-18 (00b6e318, server.bot.utility.sr-gank), judged by this port's damage plan: the visible targetable enemy hero within
    /// 650 (1100 on a gank), out of enemy turret range + 300, that its side does not face outnumbered within 1200 and whose plan is a kill
    /// or a trade that pays, taking under 85% of its health and no bait; the one nearest the gank point on a gank, nearest it otherwise. A
    /// hero walking off out of reach at least as fast as it, not held, is not followed (Amber Classic, game 590: the chase gives way).
    /// </summary>
    private UnitView? JungleFight(Observation o, bool ganking)
    {
        var me = o.Self.Unit;
        UnitView? chosen = null;
        var bestPriority = double.MaxValue;
        foreach (var e in o.Enemies)
        {
            var d = Distance(me.Position, e.Position);
            if (e.Dead || !e.Targetable || e.Kind != UnitKind.Hero || d >= (ganking ? 1100.0 : 650.0) ||
                UnderEnemyTurret(o, e.Position, 300.0 - TurretMargin)) continue;
            var priority = ganking ? Distance(e.Position, _gankPoint) : d;
            if (priority >= bestPriority) continue;
            if (!e.Immobile && d > me.AttackRange + me.Radius + e.Radius && e.MoveSpeed >= me.MoveSpeed - 10.0 && e.Path.Count > 0 &&
                Distance(e.Path[^1], me.Position) > d + 50.0) continue;
            bool Near(UnitView u) => !u.Dead && Distance(u.Position, e.Position) < 1200.0;
            if (1 + o.Allies.Count(Near) < o.Enemies.Count(Near)) continue;
            var plan = PlanOn(o, e);
            var share = Tuning.BurstShare * (e.Human ? o.PersonBurst : 1.0);
            if (plan.Taken >= 0.85 * me.Health || (plan.Bait && !plan.Kills(e, 1.25))) continue;
            if (!plan.Kills(e, share / Learned(o, e, "allin")) && !plan.Pays(me, e, Learned(o, e, "trade"))) continue;
            bestPriority = priority;
            chosen = e;
        }
        return chosen;
    }


    private bool Jungle(Observation o, out NeutralTrip trip)
    {
        trip = default;
        var me = o.Self.Unit;
        var hp = me.HealthFraction;
        var dragon = o.DragonCamp >= 0 ? o.DragonCamp : Tt(o) ? -1 : 6;
        var baron = o.BaronCamp >= 0 ? o.BaronCamp : 12;
        var active = Clearing(o, _camp, dragon, baron);
        double Until(Dictionary<int, double> times, int camp) => times.TryGetValue(camp, out var t) ? t : 0.0;
        UnitView? Monster(int camp)
        {
            UnitView? best = null;
            foreach (var m in o.Monsters)
                if (m.Lane == camp && !m.Dead && m.Targetable && (best is null || m.MaxHealth > best.MaxHealth)) best = m;
            return best;
        }
        double Scout(int index) => BuffCamp(o, index) ? 250.0 : 650.0;
        // 1.0.0.150 (owner, 21 December 2026: the Twisted Treeline junglers): a site is found empty in sight only. The new Twisted
        // Treeline's golems stand behind a wall, 600 from the path beside them: walking past marked them empty all game.
        bool AtSite(CampView c) => Distance(me.Position, c.Position) < Scout(c.Index) &&
            (Distance(me.Position, c.Position) < 250.0 || OpenLine(o, me.Position, c.Position));
        // A site it stands at and finds empty is not scouted again for 45 s (after the first spawn and a second of sight).
        foreach (var c in o.Camps)
        {
            if (c.Index == dragon || c.Index == baron) continue;
            if (Monster(c.Index) is not null) { Mark(c.Index, 0.0); _campAlive.Add(c.Index); }
            // 1.0.0.150: a camp whose fall its team saw is back at a known time.
            else if (c.BackAt > 0.0)
            {
                if (Until(_checkedUntil, c.Index) != c.BackAt) Mark(c.Index, c.BackAt);
                _campAlive.Remove(c.Index);
            }
            // Amber Classic (owner, 17 December 2026, game 576: Lee Sin stood 16 s at the wraiths he had just cleared): a camp it saw
            // alive and sees empty from 1500 is cleared at once, whatever the clock (the spawn-time guard is for camps never seen).
            // Amber Classic (owner, 18 December 2026, game 602: Skarner had cleared everything and wandered between empty camps): a camp it
            // saw die is back after the map's respawn delay, as a player times it (it was taken for empty 45 s only, then scouted again).
            // (Without the game's camp statistics only: with them, the time above is exact, and a camp out of sight behind a wall stays up.)
            else if (_campAlive.Remove(c.Index) && c.Monsters.Count == 0 && Distance(me.Position, c.Position) < 1500.0)
                Mark(c.Index, o.Time + (c.RespawnDelay > 0.0 ? c.RespawnDelay : 45.0));
            // (Not in the seconds after a known time: the monsters are coming up.)
            else if (AtSite(c) && o.Time >= AllSpawned(o) && !(c.Monsters.Count > 0 && Math.Abs(o.Time - Until(_checkedUntil, c.Index)) < 2.0))
                Mark(c.Index, o.Time + 45.0);
        }
        // Leave a contested camp before going on: a hero on it within 1200, or within 800 while it just lost health, is a 900 step away.
        foreach (var e in o.Enemies)
        {
            var d = Distance(me.Position, e.Position);
            if (e.Dead || d > 1200.0 || (e.AttackTarget != me.Id && (o.Time - _damaged > 1.0 || d > 800.0))) continue;
            if (_camp == 0 && o.Time >= _escapeUntil) continue;
            // Between camps a lone attacker is the ordinary combat's to judge.
            if (!active && hp >= 0.55 && e.AttackTarget == me.Id &&
                !o.Enemies.Any(other => !other.Dead && other.Id != e.Id && Distance(other.Position, me.Position) < 1400.0))
                return false;
            _escapeUntil = o.Time + 3.0;
            _escapeFrom = e.Position;
            break;
        }
        if (o.Time < _escapeUntil)
        {
            if (_camp != 0) _retryUntil[_camp] = o.Time + 20.0;
            _camp = 0;
            var away = Distance(me.Position, _escapeFrom);
            trip = new NeutralTrip(away < 1.0 ? o.OwnFountain : Toward(me.Position, _escapeFrom, -900.0), null, 0);
            Task = "escape";
            return true;
        }
        // 1.0.0.150 (22 December 2026): the Treeline's camps come back in 50 s, a wave's worth each: with a team mind, taken all game.
        if (o.Time >= JungleUntil && !(Tt(o) && Minded(o)))
        {
            if (_request is not null) { Say(o, "request-late", "Je suis avec l'equipe maintenant", "I'm with the team now", 20.0); _request = null; }
            _camp = 0;
            return false;
        }
        // The opening: its side's inner camp nearest its fountain until the spawn and a second of sight. Amber Classic: Sundial (4.17)
        // opens at its side's bottom buff, but a 1.0.0.132 buff at level one, with no laner's leash, outlasts a lone jungler (the owner's
        // Maokai left red at a quarter of its health): the buffs come from 160 s, at level two or three, with Smite.
        // Owner, 17 December 2026: with runes, 30 mastery points and Smite since 3746de9, a strong jungler (BotTuning.BuffFirst) opens at
        // its blue (a mana user) or red buff, and takes it at level one.
        var openingBuff = OpeningBuff(o);
        if (o.Time < FirstSpawn(o) && !active)
        {
            var opening = openingBuff != 0 ? openingBuff
                : o.Camps.Where(c => c.Own && InnerCamp(o, c.Index)).OrderBy(c => Distance(c.Position, o.OwnFountain))
                    .Select(c => c.Index).DefaultIfEmpty(me.Team == Team.Order ? 4 : 7).First();
            if (o.Camps.FirstOrDefault(c => c.Index == opening) is { } start && o.Time >= Until(_retryUntil, opening) &&
                // 1.0.0.150: cleared before the others are up (the classic Twisted Treeline's come at 100 to 150 s): on to the next one.
                !(Tt(o) && start.BackAt > 0.0))
            {
                TellOpening(opening, start.Position);
                _camp = opening;
                _campSince = o.Time;
                trip = new NeutralTrip(Apart(o, start.Position), null, 0);
                Task = "jungle";
                return true;
            }
        }
        // Sundial 2026-12-18 (00b6e318, server.bot.utility.sr-gank): between clears, outside an objective, a jungler favours a fight it
        // meets (within 650, 1100 on a gank), both sides of the approach outside enemy turret range + 300; on a gank, the opponent nearest
        // the gank point, and each favourable contact renews the visit for GankStay. Amber Classic (owner, 18 December 2026, choice A):
        // "favourable" is the damage plan (PlanOn: a kill, or a trade that pays, not outnumbered), not Sundial's health x level sum; not
        // during the first full clear unless ganking; the Rift only, as Sundial.
        var ganking = o.Time < _gankUntil;
        if (o.Lanes.Count == 3 && !Tt(o) && !active && (ganking ? hp >= 0.45 : hp >= 0.55 && FullClearCamp(o) is null) &&
            !UnderEnemyTurret(o, me.Position, 300.0 - TurretMargin) && JungleFight(o, ganking) is { } rival)
        {
            _camp = 0;
            if (ganking)
            {
                _gankPoint = rival.Position;
                _gankUntil = Math.Max(_gankUntil, o.Time + GankStay);
                _nextGank = _gankUntil + Tuning.GankPause;
            }
            if (_jungleFight != rival.Id) _summonerNotes.Add($"jungle-fight: {rival.Champion} hp {rival.HealthFraction:0.00}{(ganking ? " gank" : "")}");
            _jungleFight = rival.Id;
            trip = new NeutralTrip(rival.Position, null, rival.Id);
            Task = "jungle-fight";
            return true;
        }
        _jungleFight = 0;
        // A gank between clears (server.bot.utility.sr-gank).
        if (!active && hp >= 0.55 && o.Time < _gankUntil)
        {
            _camp = 0;
            UnitView? prey = null;
            foreach (var e in o.Enemies)
            {
                if (e.Dead || !e.Targetable || Distance(e.Position, _gankPoint) >= GankFollow ||
                    (prey is not null && Distance(e.Position, _gankPoint) >= Distance(prey.Position, _gankPoint))) continue;
                if (!UnderEnemyTurret(o, e.Position, 300.0 - TurretMargin)) prey = e;
            }
            if (prey is not null) _gankPoint = prey.Position;
            var foe = o.Enemies.FirstOrDefault(e => !e.Dead && Distance(me.Position, e.Position) < 1100.0);
            // Sundial 2026-12-18 (00b6e318, sr-gank, sr-lane-share): no opponent to follow or within 1100, the rest of the visit clears
            // an unattended wave: the enemy lane minion nearest it within 1100, within GankFollow of the gank point, out of enemy turret
            // range + 300, not a wave left to an allied laner (LeavesWave: a laner within 2000, so a freezing laner's wave too). Basic
            // attacks only; hitting minions never extends the visit.
            if (foe is null && prey is null && o.Lanes.Count == 3 && !Tt(o) && !UnderEnemyTurret(o, me.Position, 300.0 - TurretMargin) &&
                o.Minions.Where(m => !m.Dead && m.Targetable && m.Team != me.Team && m.Kind == UnitKind.Minion &&
                        Distance(m.Position, me.Position) < 1100.0 && Distance(m.Position, _gankPoint) < GankFollow &&
                        !LeavesWave(o, m) && !UnderEnemyTurret(o, m.Position, 300.0 - TurretMargin))
                    .OrderBy(m => Distance(m.Position, me.Position)).FirstOrDefault() is { } shove)
            {
                trip = new NeutralTrip(shove.Position, shove, 0);
                Task = "gank-wave";
                return true;
            }
            // Amber Classic (owner, 18 December 2026, game 608: Yorick answered "omw top", walked 15 s toward top, then went back to his
            // camps): the walk estimate is a straight line, and the jungle's walls make it longer. Until it gets within 1500 of the gank,
            // the window stays open, at most 40 s from the start.
            if (foe is null && Distance(me.Position, _gankPoint) > 1500.0 && o.Time - _gankStarted < GankTravelLimit)
                _gankUntil = Math.Max(_gankUntil, o.Time + 3.0);
            if (foe is null && prey is null && Distance(me.Position, _gankPoint) < 400.0)
            {
                _gankUntil = o.Time;
                _nextGank = o.Time + Tuning.GankPause;
                return false;
            }
            var held = foe ?? (prey is not null && prey.Health < GankChase * prey.MaxHealth ? prey : null);
            if (held is not null)
            {
                bool Near(UnitView u) => !u.Dead && Distance(u.Position, held.Position) < 1200.0;
                if (1 + o.Allies.Count(Near) > o.Enemies.Count(Near)) _gankUntil = Math.Max(_gankUntil, o.Time + GankHold);
            }
            _nextGank = _gankUntil + Tuning.GankPause;
            if (foe is not null) return false;  // in combat range the ordinary policy fights or leaves
            var goal = _gankPoint;
            if (_gankEntry is { } entry && !_entryDone)
            {
                if (Distance(me.Position, entry) < 250.0 || Distance(me.Position, _gankPoint) <= Distance(entry, _gankPoint)) _entryDone = true;
                else goal = entry;
            }
            trip = new NeutralTrip(goal, null, 0);
            Task = "gank";
            return true;
        }
        // A player's request (team chat "gank top / mid / bot / me"): answered once; the gank goes to the place asked for.
        if (_request is { } asked)
        {
            var askedAt = RequestPoint(o, asked);
            if (o.Time > asked.Until || askedAt is null) _request = null;
            else if (hp < 0.55 || o.Self.Unit.Dead)
            {
                Say(o, "request-no", "Pas maintenant, je suis low", "Can't now, I'm low", 20.0);
                _request = null;
            }
            else if (active)
            {
                if (!asked.Answered) { Say(o, "request-later", "Apres ce camp", "After this camp", 20.0); _request = asked with { Answered = true }; }
            }
            else if (FullClearCamp(o) is not null)
            {
                // Owner, 18 December 2026: the first full clear comes first.
                if (!asked.Answered) { Say(o, "request-clear", "Apres mon full clear", "After my full clear", 20.0); _request = asked with { Answered = true }; }
            }
            else if (me.Level < 3)
            {
                // Owner, 17 December 2026: "the jungler thinks before accepting: too low a level, or the other end of the map, is not worth it".
                Say(o, "request-level", "Trop bas niveau, apres le niveau 3", "Too low level, after level 3", 20.0);
                _request = null;
            }
            else if (Distance(me.Position, askedAt!.Value) / Math.Max(1.0, me.MoveSpeed) > 17.0)   // owner: 18 s was a lot, then 10; 17 since game 586 (red buff to his own bot lane was refused)
            {
                Say(o, "request-far", "Trop loin, je suis de l'autre cote", "Too far, I'm on the other side", 20.0);
                _request = null;
            }
            else if (Minded(o) && o.Mind!.GankOdds(o, askedAt!.Value) < -0.3)
            {
                Say(o, "request-lost", "Ils sont trop forts la, je n'y vais pas", "We'd lose that fight, not coming", 20.0);
                _request = null;
            }
            else
            {
                var at = askedAt!.Value;
                Say(o, "request-yes", $"J'arrive {asked.Label}", $"omw {asked.Label}", 20.0);
                var prey = o.Enemies.Where(e => !e.Dead && e.Targetable && Distance(e.Position, at) < RequestReach &&
                        !UnderEnemyTurret(o, e.Position, 300.0 - TurretMargin))
                    .OrderBy(e => Distance(e.Position, at)).FirstOrDefault();
                StartGank(o, prey?.Position ?? at);
                _request = null;
                trip = new NeutralTrip(_gankEntry ?? _gankPoint, null, 0);
                Task = "gank";
                return true;
            }
        }
        var clearing = FullClearCamp(o);
        if (!active && hp >= 0.55 && o.Time >= _nextGank && o.Time >= _gankUntil && clearing is null)
        {
            UnitView? target = null;
            var cheapest = double.MaxValue;
            foreach (var e in o.Enemies)
            {
                var d = Distance(me.Position, e.Position);
                // Top and bottom too (out to 5500, was 3500), the lane ganked last coming second.
                var cost = d + (o.Lanes.Count == 3 && NearestLane(o, e.Position) == _lastGankLane ? 1500.0 : 0.0);
                if (e.Dead || !e.Targetable || d > GankReach || UnderEnemyTurret(o, e.Position, 300.0 - TurretMargin) || cost >= cheapest)
                    continue;
                // Amber Classic (game 554: Warwick left his camps at level 2 for mid): no gank before level three on a healthy hero.
                if (me.Level < 3 && e.HealthFraction > 0.5) continue;
                var alone = !o.Enemies.Any(other => !other.Dead && other.Id != e.Id && Distance(other.Position, e.Position) < 1200.0);
                var ok = alone ? o.Allies.Any(a => !a.Dead && Distance(a.Position, e.Position) < 1600.0)
                    : e.HealthFraction <= 0.75 && o.Allies.Any(a => !a.Dead && Distance(a.Position, e.Position) < 1000.0);
                // Owner, 18 December 2026 (replaces the 17 December "farm first, a level up" rule): camps come first; a gank is the jungler's
                // free time, while its camps respawn: none of its own camps is up, and the next one is back no sooner than the walk there
                // plus the stay.
                if (ok && CampsFreeFor(o) < d / Math.Max(1.0, me.MoveSpeed) + GankStay) ok = false;
                // Amber Classic (owner, 18 December 2026: "the jungler should not come when the cooldowns are spent"): a lane whose allied bot
                // is low or has its holds on cooldown is not ganked; a hero seen without Flash is worth 1000 of walk.
                if (ok && !LaneReady(o, e)) ok = false;
                if (ok && e.FlashDown > 0.0) cost -= 1000.0;
                if (ok && cost >= cheapest) ok = false;
                if (ok) { target = e; cheapest = cost; }
            }
            if (target is not null)
            {
                StartGank(o, target.Position);
                trip = new NeutralTrip(_gankEntry ?? _gankPoint, null, 0);
                Task = "gank";
                var prey = Pretty(target.Champion);
                Say(o, "gank", prey.Length > 0 ? $"J'arrive en gank sur {prey}" : "J'arrive en gank",
                    prey.Length > 0 ? $"Coming to gank {prey}" : "Coming to gank", 40.0);
                return true;
            }
        }
        // The nearest own camp it may take: wolves or wraiths favoured before 160 s, then its buffs until 255 s; the one it is at kept.
        CampView? selected = clearing is { } routeCamp ? o.Camps.FirstOrDefault(c => c.Index == routeCamp) : null;
        var best = double.MaxValue;
        // 1.0.0.150: on the Twisted Treeline, the camps it can clear with its health first (CampDamage); with none, the one that costs least.
        bool Takes(CampView c) => c.Monsters.Count == 0 || active && c.Index == _camp || CampClearable(o, c.Index);
        foreach (var c in selected is null ? o.Camps : [])
        {
            // The Twisted Treeline's Lizard Elder stands between the two jungles: either team's jungler takes it.
            if (c.Index == dragon || c.Index == baron ||
                (!c.Own && !(Tt(o) && BuffCamp(o, c.Index)) && !(_invading && c.Index == _camp))) continue;
            if (o.Time < Until(_retryUntil, c.Index)) continue;
            // 1.0.0.150: a camp whose return is known is walked to in time for it: there at most CampEarly seconds before it.
            var steps = c.Walk > 0.0 ? c.Walk : Distance(me.Position, c.Position);
            var walk = steps / Math.Max(1.0, me.MoveSpeed);
            var due = Until(_checkedUntil, c.Index) - o.Time;
            if (due > (c.BackAt > 0.0 ? walk + CampEarly : 0.0)) continue;
            var wait = Math.Max(0.0, due - walk);
            if (active && c.Index != _camp) continue;
            if (Tt(o) && !Takes(c)) continue;
            // Amber Classic (game 553): a buff only from level three with 70% of its health (or with Smite ready from 55%); a lone
            // 1.0.0.132 jungler at level two lost both buffs. The camp it is already fighting is finished.
            var smiteReady = o.Self.Summoners.Any(s => s.Name == "SummonerSmite" && s.Ready);
            var hurtBuff = Monster(c.Index) is { } buffMonster && buffMonster.Health < 0.5 * buffMonster.MaxHealth;
            // Owner, 17 December 2026 (game 554: Warwick, level 2 with full health after wolves, walked past his buff): with runes and
            // masteries since 3746de9, level two takes a buff with Smite ready and 70% of its health; level three needs 55% with Smite.
            var buffReady = me.Level >= 3 ? hp >= (smiteReady ? 0.55 : 0.7) : me.Level == 2 && smiteReady && hp >= 0.7;
            var opens = c.Index == openingBuff && o.Time < 160.0 && hp >= 0.8;
            var started = Monster(c.Index) is { } startedMonster && StartedBuff(o, startedMonster);
            if (BuffCamp(o, c.Index) && !(active && c.Index == _camp) && !hurtBuff && !buffReady && !opens && !started) continue;
            var cross = BuffCamp(o, c.Index) && o.Time >= 160.0 && o.Time < 255.0;
            var inner = o.Time < 160.0 && (opens || (openingBuff == 0 && InnerCamp(o, c.Index)));
            var d = steps + wait * me.MoveSpeed - (c.Index == _camp ? 900.0 : 0.0) - (cross ? 7000.0 : inner ? 1000.0 : 0.0);
            if (d < best) { best = d; selected = c; }
        }
        if (selected is null && Tt(o) && hp >= 0.9)
            selected = o.Camps.Where(c => c.Own && c.Index != dragon && c.Index != baron && !BuffCamp(o, c.Index) &&
                    o.Time >= Until(_checkedUntil, c.Index) && o.Time >= Until(_retryUntil, c.Index))
                .OrderBy(c => CampDamage(o, c.Index)).FirstOrDefault();
        if (selected is null && Invade(o, dragon, baron) is { } raid)
        {
            selected = raid;
            if (!_invading) Say(o, "invade", "Je vais dans leur jungle", "Going into their jungle", 60.0);
            _invading = true;
        }
        // 1.0.0.150: a camp is up on the Twisted Treeline but none it can clear with its health: it goes home for it below three quarters, and
        // plays its lane above, rather than stand among the monsters.
        if (selected is null && Tt(o) && o.Camps.Any(c => c.Own && c.Index != dragon && c.Index != baron && c.Monsters.Count > 0 &&
                o.Time >= Until(_checkedUntil, c.Index) && o.Time >= Until(_retryUntil, c.Index)))
        {
            _camp = 0;
            if (hp < 0.75) _campHeal = o.Time;
            return false;
        }
        if (selected is null)
        {
            // No camp to take: it waits at its side's camp expected back first (sr-lane-share), not in a lane.
            _camp = 0;
            var back = o.Camps.Where(c => c.Own && c.Index != dragon && c.Index != baron)
                .OrderBy(c => Math.Max(Until(_checkedUntil, c.Index), Until(_retryUntil, c.Index))).FirstOrDefault();
            if (back is null) return false;
            // Amber Classic (owner, 17 December 2026: "much more reactive, no dead time"): with its next camp more than 15 s away it
            // does not stand and wait; it plays its lane (farms its wave, joins a fight) until a camp is due, then comes back.
            if (Math.Max(Until(_checkedUntil, back.Index), Until(_retryUntil, back.Index)) - o.Time > JungleIdleWait) return false;
            trip = new NeutralTrip(Apart(o, back.Position), null, 0);
            Task = "jungle-wait";
            return true;
        }
        if (selected.Index != _camp) { _camp = selected.Index; _campSince = o.Time; }
        if (selected.Own) _invading = false;
        // Arrival with no visible monster after 8 s is a failed scout; a stalled trip (100 s) waits a minute.
        // Amber Classic: once every camp has spawned, two seconds at an empty site are enough (it was eight).
        if (Monster(_camp) is null && AtSite(selected) && o.Time >= Until(_checkedUntil, _camp) + 2.0 &&
            o.Time - _campSince >= (o.Time >= AllSpawned(o) + 5.0 ? 2.0 : 8.0))
        {
            Mark(_camp, o.Time + 45.0);
            _camp = 0;
            return false;
        }
        if (!active && o.Time - _campSince > 100.0)
        {
            _retryUntil[_camp] = o.Time + 60.0;
            _camp = 0;
            return false;
        }
        Task = "jungle";
        trip = (Tt(o) ? CampTarget(o, _camp) : Monster(_camp)) is { } monster && Distance(me.Position, monster.Position) < 1600.0
            ? new NeutralTrip(monster.Position, monster, 0)
            : new NeutralTrip(Apart(o, selected.Position), null, 0);
        return true;
    }

    private double _campHeal = -100;

    /// <summary>
    /// 1.0.0.150 (owner, 21 December 2026): on the Twisted Treeline a jungler whose team groups on a lead or on the clock still takes its own
    /// camps on the way (one it can clear, up, within 2500 of it on foot) while no enemy hero is seen near a teammate: from ten minutes on its
    /// camps stood untaken. Not a push on numbers, with Baron's buff, a defence or a person's order.
    /// </summary>
    private bool CampOnTheWay(Observation o)
    {
        if (!Tt(o) || !o.Jungler || _plan != Plan.Group ||
            (Minded(o) ? _errand.Kind != TeamMind.Errand.Lane : _planWhy is not ("lead" or "inhib" or "time"))) return false;
        if (o.Enemies.Any(e => !e.Dead && (Distance(e.Position, o.Self.Unit.Position) < 1500.0 ||
                o.Allies.Any(a => !a.Dead && Distance(e.Position, a.Position) < 1400.0)))) return false;
        double Until(Dictionary<int, double> times, int camp) => times.TryGetValue(camp, out var t) ? t : 0.0;
        return o.Camps.Any(c => c.Own && c.Index != o.DragonCamp && c.Index != o.BaronCamp && c.Walk is > 0.0 and < 2500.0 && o.Time >= c.BackAt &&
            o.Time >= Until(_checkedUntil, c.Index) && o.Time >= Until(_retryUntil, c.Index) && CampClearable(o, c.Index));
    }

    /// <summary>
    /// The lane phase over, the Treeline team sends its jungler to a wave that comes at our side with nobody else by it: three minions or more
    /// take a turret down, a camp waits.
    /// </summary>
    private bool WaveCalls(Observation o) => Tt(o) && Minded(o) && !o.Mind!.Laning && _errand.Kind == TeamMind.Errand.Lane && Progress(o, _errand.At) < 0.45 &&
        o.Minions.Count(m => !m.Dead && m.Team != o.Self.Unit.Team && Distance(m.Position, _errand.At) < 1200.0) >= 3 &&
        !o.Allies.Any(a => !a.Dead && !a.Recalling && Distance(a.Position, _errand.At) < 1800.0);

    /// <summary>How early the jungler comes to a camp whose return its team timed.</summary>
    private const double CampEarly = 6.0;

    /// <summary>
    /// 1.0.0.150 (owner, 21 December 2026): the monster of a Twisted Treeline camp to hit now: the one whose death saves the most damage for
    /// the time it takes (its damage a second over its health after armour), the one it is on kept, one out of reach behind the others later.
    /// The biggest first left the three small wraiths hitting all along, and the jungler pushing against them to reach it.
    /// </summary>
    private static UnitView? CampTarget(Observation o, int camp)
    {
        var me = o.Self.Unit;
        UnitView? best = null;
        var bestValue = -1.0;
        foreach (var m in o.Monsters)
        {
            if (m.Lane != camp || m.Dead || !m.Targetable) continue;
            var value = Math.Max(1.0, m.AttackDamage) / (m.AttackPeriod > 0.0 ? m.AttackPeriod : 1.6) /
                Math.Max(1.0, m.Health * (100.0 + Math.Max(0.0, m.Armor)) / 100.0);
            if (m.Id == me.AttackTarget) value *= 1.5;
            if (Distance(m.Position, me.Position) > me.AttackRange + me.Radius + m.Radius + 100.0) value *= 0.5;
            if (value > bestValue) { bestValue = value; best = m; }
        }
        return best;
    }

    /// <summary>Walkable ground all along the segment, sampled every 50; true without the map's grid.</summary>
    private static bool OpenLine(Observation o, Position2 from, Position2 to)
    {
        if (o.Walkable is not { } walkable) return true;
        var steps = (int)(Distance(from, to) / 50.0);
        for (var i = 1; i < steps; i++)
            if (!walkable(new Position2(from.X + (to.X - from.X) * i / steps, from.Z + (to.Z - from.Z) * i / steps))) return false;
        return true;
    }

    // --- what it reads of the world ---

    private static UnitView? Enemy(Observation o, uint id)
    {
        if (id == 0) return null;
        foreach (var e in o.Enemies)
            if (e.Id == id) return e;
        return null;
    }

    /// <summary>More than 1200 from its lane's route (Sundial's retreat-home distance).</summary>
    private static bool OffLane(Observation o, Position2 p) => o.Lane.Count >= 2 && Distance(LanePoint(o, Progress(o, p)), p) > 1200.0;

    private static bool NearLane(Observation o, Position2 p)
    {
        var t = Progress(o, p);
        return Distance(LanePoint(o, t), p) < 1000.0;
    }

    private static UnitView? TurretCovering(Observation o, Position2 p, double margin)
    {
        var me = o.Self.Unit;
        foreach (var s in o.Structures)
            if (s.Kind == UnitKind.Turret && s.Team != me.Team && !s.Dead && Distance(s.Position, p) <= s.AttackRange + s.Radius + me.Radius + margin)
                return s;
        return null;
    }

    /// <summary>
    /// Sundial's avoid_turrets: the held turret's edge is waited at (93af415c), and (f252daa6, server.bot.utility.options) a retreat that
    /// the edge would send back to the same waiting spot, after a second without progress or once 20 beyond the edge, aims 600 beyond it.
    /// </summary>
    private Position2 AvoidTurrets(Observation o, Position2 point)
    {
        // Owner (18 December 2026, game 625 at 26:50: Anivia dove past the mid outer turret, backed off under the inner one's fire and stood
        // at the outer one's edge, between the two, until she was nearly dead): a retreat from inside an enemy turret's reach with its way
        // home through another enemy turret's reach walks on through it (a few shots on the way out) rather than waiting at its edge.
        var me = o.Self.Unit;
        if (_option == Option.Retreat && TurretCovering(o, me.Position, 0.0) is { } inside &&
            o.Structures.Any(s => s.Kind == UnitKind.Turret && s.Team != me.Team && !s.Dead && s.Id != inside.Id &&
                Crosses(s, me.Position, point, s.AttackRange + s.Radius + me.Radius + TurretMargin)))
            return point;
        // Sundial server.bot.utility.retreat-home (RiotZed 4ad76616): a long step (over 200) repeatedly clipped near the held edge needs the
        // same clearance as a retreat: three seconds to settle, then 600 beyond the edge, until the turret is released.
        var requested = point;
        var returning = _rest == Rest.Returning;
        return MinimalBrain.AvoidTurretsOf(o, point, _turretHeld, (s, edge) =>
        {
            if (Tt(o) || s.Id != _turretHeld) return false;
            var retreat = _option == Option.Retreat;
            var blocked = (returning || o.Time - _progressTime > 8.0) && Distance(requested, me.Position) > 200.0 &&
                Distance(me.Position, s.Position) > edge - 60.0;
            return (retreat || blocked) && (o.Time - _progressTime > (retreat ? 1.0 : 3.0) || Distance(me.Position, s.Position) > edge + 20.0);
        });
    }

    /// <summary>The walk from <paramref name="a"/> to <paramref name="b"/> passes within <paramref name="reach"/> of the unit.</summary>
    private static bool Crosses(UnitView s, Position2 a, Position2 b, double reach)
    {
        var dx = b.X - a.X;
        var dz = b.Z - a.Z;
        var squared = dx * dx + dz * dz;
        var t = squared > 0.0 ? Math.Clamp(((s.Position.X - a.X) * dx + (s.Position.Z - a.Z) * dz) / squared, 0.0, 1.0) : 0.0;
        return Distance(s.Position, new Position2(a.X + t * dx, a.Z + t * dz)) < reach;
    }
}
