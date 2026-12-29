using Amberline.Core;

namespace Amberline.Simulation.Bots.Brains;

public sealed partial class TeamMind
{
    /// <summary>What a bot does about the fight it stands in: go in with its side, wait for those on their way, hold, or leave.</summary>
    public enum Stance { None, Engage, Gather, Even, Leave }

    /// <summary>The team's word on one fight: the same for every bot in it. Edge: heroes' worth the fight is expected to win (or lose).</summary>
    public readonly record struct Call(Stance Stance, uint Focus, double Edge, Position2 At, int Ours, int Theirs, Position2 Rally);

    /// <summary>One hero (or turret) in the fight estimate, from what its client's portrait and scoreboard show.</summary>
    internal struct Fighter
    {
        public uint Id;
        public double Health, Armor, Resist;
        /// <summary>Damage a second it keeps up, and its spells' damage spread over their first seconds.</summary>
        public double Physical, Magic, BurstPhysical, BurstMagic;
        /// <summary>Seconds until it is in the fight; how sure it is to come (1 seen there); its worth.</summary>
        public double Arrives, Weight, Worth;
        public bool Turret;
        /// <summary>A capture point's guardian: it does not strike the one that channels its point, so it wins nothing once its side's heroes are gone.</summary>
        public bool Guardian;
        /// <summary>A turret whose shots pierce no armor (BotTuning.Gen1).</summary>
        public bool Whole;
        /// <summary>1.0.0.150 (owner, 22 December 2026): seconds from now during which it cannot die (Undying Rage), or is not hurt at all
        /// (Intervention, Zhonya's Hourglass); Stasis: it strikes nobody meanwhile.</summary>
        public double Undying, Immune;
        public bool Stasis;
    }

    /// <summary>What Chrono Shift gives back to the one it raises, at its first rank (ChronoShift, Effect1 of the 1.0.0.150 client).</summary>
    private const double Raised = 600.0;

    private const double BurstSeconds = 2.5, SpellsAgain = 9.0, StepSeconds = 0.5, FightSeconds = 12.0;

    /// <summary>
    /// How strong a hero is in a fight, the same measure for both sides: its attacks at its own speed, critical strikes counted, and its
    /// spells by its level and ability power, less with little mana.
    /// </summary>
    internal static Fighter Strength(UnitView u, double arrives = 0.0, double weight = 1.0)
    {
        var rate = u.AttackPeriod > 0.05 ? 1.0 / u.AttackPeriod : 0.7;
        var swing = u.AttackDamage * (1.0 + Math.Clamp(u.CritChance, 0.0, 1.0) * Math.Max(0.0, u.CritMultiplier - 1.0));
        var caster = u.Class is ChampionClass.Mage or ChampionClass.Support || u.AbilityPower > 40.0 + 8.0 * u.Level;
        var tank = u.Class is ChampionClass.Tank or ChampionClass.Support;
        var spells = (70.0 + 32.0 * u.Level) * (tank ? 0.7 : 1.0) + 1.5 * u.AbilityPower + (caster ? 0.0 : 0.6 * u.AttackDamage);
        if (u.MaxMana > 200.0 && u.Mana < 0.15 * u.MaxMana) spells *= 0.35;
        return new Fighter
        {
            Id = u.Id, Health = Math.Max(1.0, u.Health) + (u.RevivesFor > 1.0 ? Math.Min(Raised, u.MaxHealth) : 0.0), Armor = Math.Max(0.0, u.Armor), Resist = Math.Max(0.0, u.SpellBlock),
            Physical = swing * rate * (u.Melee ? 0.65 : 0.8),
            Magic = 0.0,
            BurstPhysical = caster ? 0.0 : spells, BurstMagic = caster ? spells : 0.0,
            Arrives = arrives, Weight = weight,
            Worth = 1.0 + 0.15 * Math.Clamp(u.Kills - u.Deaths, -3, 6),
            Undying = u.UndyingFor, Immune = u.InvulnerableFor, Stasis = u.Stasis,
        };
    }

    /// <summary>The same as this team reads it (BotTuning.Gen1: a turret pierces no armor).</summary>
    private Fighter Guard(UnitView t) => Turret(t) with { Whole = _tuning.Gen1 };

    internal static Fighter Turret(UnitView t) => new()
    {
        // A guardian shoots every 1.5 s: its spell's half second and a second of cooldown.
        Id = t.Id, Turret = true, Guardian = t.Guardian, Health = 1e9, Physical = t.AttackDamage / (t.Guardian ? 1.5 : 0.83), Weight = 1.0,
    };

    /// <summary>
    /// The fight played out: each side strikes one enemy at a time, the soonest dead for its worth, those on their way joining as they
    /// arrive. The result is what theirs lose less what ours lose (a death its worth, a wound a third of its share), averaged over a poor,
    /// an even and a good fight of ours, so that a hair's difference does not read as a certain win.
    /// </summary>
    internal static double Judge(IReadOnlyList<Fighter> ours, IReadOnlyList<Fighter> theirs)
    {
        if (ours.Count == 0 || theirs.Count == 0) return ours.Count == 0 ? -theirs.Sum(f => f.Turret ? 0.0 : f.Weight) : ours.Count;
        return (Play(ours, theirs, 0.8) + 2.0 * Play(ours, theirs, 1.0) + Play(ours, theirs, 1.25)) / 4.0;
    }

    /// <summary>
    /// The same fight when some of theirs may come: either they do, whole and together, or they do not, each outcome by its chance (the
    /// likeliest one's weight). Three heroes at a chance of a third are not three heroes at a third of their health, whom one bot beats: that
    /// reading sent lone bots deep into lanes with three to five enemies out of sight.
    /// </summary>
    internal static double Expect(IReadOnlyList<Fighter> ours, IReadOnlyList<Fighter> seen, IReadOnlyList<Fighter> maybe)
    {
        var without = seen.Count == 0 ? 0.0 : Judge(ours, seen);
        if (maybe.Count == 0) return without;
        var chance = Math.Clamp(maybe.Max(f => f.Weight), 0.0, 1.0);
        return (1.0 - chance) * without + chance * Judge(ours, [.. seen, .. maybe.Select(f => f with { Weight = 1.0 })]);
    }

    private static double Play(IReadOnlyList<Fighter> ours, IReadOnlyList<Fighter> theirs, double fortune)
    {
        Span<double> a = stackalloc double[ours.Count];
        Span<double> b = stackalloc double[theirs.Count];
        for (var i = 0; i < a.Length; i++) a[i] = ours[i].Health;
        for (var i = 0; i < b.Length; i++) b[i] = theirs[i].Health * theirs[i].Weight;
        for (var time = 0.0; time < FightSeconds; time += StepSeconds)
        {
            Volley(ours, a, theirs, b, time, fortune, out var hitB, out var damageB);
            Volley(theirs, b, ours, a, time, 1.0, out var hitA, out var damageA);
            if (hitB < 0 && hitA < 0 && time > 6.0) break;
            Take(theirs, b, time, hitB, damageB);
            Take(ours, a, time, hitA, damageA);
        }
        var edge = 0.0;
        for (var i = 0; i < b.Length; i++)
            if (!theirs[i].Turret) edge += theirs[i].Weight * theirs[i].Worth * (b[i] <= 0.0 ? 1.0 : 0.35 * (1.0 - b[i] / (theirs[i].Health * theirs[i].Weight)));
        for (var i = 0; i < a.Length; i++)
            if (!ours[i].Turret) edge -= ours[i].Worth * (a[i] <= 0.0 ? 1.0 : 0.35 * (1.0 - a[i] / ours[i].Health));
        return edge;
    }

    /// <summary>One step of a side's damage and whom it goes to.</summary>
    private static void Volley(IReadOnlyList<Fighter> by, Span<double> health, IReadOnlyList<Fighter> on, Span<double> left, double time,
        double fortune, out int target, out double damage)
    {
        double physical = 0.0, magic = 0.0, turrets = 0.0;
        var defended = false;
        for (var i = 0; i < by.Count; i++) defended |= !by[i].Turret && health[i] > 0.0;
        for (var i = 0; i < by.Count; i++)
        {
            if (health[i] <= 0.0 || time < by[i].Arrives || by[i].Guardian && !defended || by[i].Stasis && time < by[i].Immune) continue;
            var since = time - by[i].Arrives;
            var casting = !by[i].Turret && since % SpellsAgain < BurstSeconds ? (since < SpellsAgain ? 1.0 : 0.6) / BurstSeconds : 0.0;
            // A lane's turret pierces armor.
            if (by[i].Turret && !by[i].Guardian && !by[i].Whole) { turrets += by[i].Weight * by[i].Physical; continue; }
            physical += by[i].Weight * (by[i].Physical + casting * by[i].BurstPhysical);
            magic += by[i].Weight * (by[i].Magic + casting * by[i].BurstMagic);
        }
        target = -1;
        damage = 0.0;
        var best = double.MaxValue;
        for (var i = 0; i < on.Count; i++)
        {
            // Nobody strikes one that is not hurt, nor one that cannot fall and has nothing left to lose.
            if (left[i] <= 0.0 || on[i].Turret || time < on[i].Arrives || time < on[i].Immune || time < on[i].Undying && left[i] <= 1.0) continue;
            var hit = fortune * StepSeconds * (physical * 100.0 / (100.0 + on[i].Armor) + turrets * 100.0 / (100.0 + (1.0 - MinimalBrain.TurretPierce) * on[i].Armor) +
                magic * 100.0 / (100.0 + on[i].Resist));
            var cost = left[i] / Math.Max(1e-6, hit) / Math.Max(0.3, on[i].Worth);
            if (cost < best) (best, target, damage) = (cost, i, hit);
        }
    }

    /// <summary>What is left of a volley past its target's health goes on to the next.</summary>
    private static void Take(IReadOnlyList<Fighter> on, Span<double> left, double time, int target, double damage)
    {
        while (target >= 0 && damage > 0.0)
        {
            var undying = time < on[target].Undying;
            var taken = Math.Min(undying ? Math.Max(0.0, left[target] - 1.0) : left[target], damage);
            left[target] -= taken;
            damage = (damage - taken) * 0.5;
            if (left[target] > (undying ? 1.0 : 0.0)) return;
            target = -1;
            for (var i = 0; i < on.Count; i++)
                if (left[i] > (time < on[i].Undying ? 1.0 : 0.0) && !on[i].Turret && time >= on[i].Arrives && time >= on[i].Immune) { target = i; break; }
        }
    }

    // ---- The fights on the map now ----

    private const double InFight = 1300.0, FoesTogether = 900.0, MatesTogether = 900.0;
    private readonly Dictionary<uint, Call> _calls = new();
    private readonly Dictionary<uint, (Position2 At, double Until)> _joins = new();

    /// <summary>The team's call on the fight a hero stands in; <see cref="Stance.None"/> out of any.</summary>
    public Call FightOf(uint hero) => _calls.TryGetValue(hero, out var call) ? call : default;

    /// <summary>The fight a hero away from it should walk to: it arrives in time and changes how it ends.</summary>
    public Position2? JoinOf(uint hero, double now) => _joins.TryGetValue(hero, out var join) && now < join.Until ? join.At : null;

    private void ReadFights(Observation o, List<UnitView> ours)
    {
        var before = new Dictionary<uint, Call>(_calls);
        _calls.Clear();
        var foes = o.Enemies.Where(e => !e.Dead && e.Kind == UnitKind.Hero).ToList();
        var mates = ours.Where(u => !u.Dead).ToList();
        var taken = new HashSet<uint>();
        foreach (var seed in foes.OrderBy(e => e.Id))
        {
            if (taken.Contains(seed.Id)) continue;
            var theirs = new List<UnitView> { seed };
            var us = new List<UnitView>();
            taken.Add(seed.Id);
            for (var grew = true; grew;)
            {
                grew = false;
                foreach (var e in foes)
                    if (!taken.Contains(e.Id) && (theirs.Any(x => Gap(x, e) < FoesTogether) || us.Any(x => Gap(x, e) < InFight)))
                    {
                        theirs.Add(e);
                        taken.Add(e.Id);
                        grew = true;
                    }
                foreach (var m in mates)
                    if (!taken.Contains(m.Id) && (theirs.Any(x => Gap(x, m) < InFight) || us.Any(x => Gap(x, m) < MatesTogether && theirs.Any(t => Gap(t, m) < InFight + 500.0))))
                    {
                        us.Add(m);
                        taken.Add(m.Id);
                        grew = true;
                    }
            }
            if (us.Count > 0) Decide(o, us, theirs, mates.Where(m => !us.Contains(m)).ToList(), before);
        }
    }

    private static double Gap(UnitView a, UnitView b) => MinimalBrain.Distance(a.Position, b.Position);

    private void Decide(Observation o, List<UnitView> us, List<UnitView> theirs, List<UnitView> others, Dictionary<uint, Call> before)
    {
        var at = new Position2(theirs.Average(e => e.Position.X), theirs.Average(e => e.Position.Z));
        double Arrival(UnitView u) => Math.Max(0.0, theirs.Min(e => Gap(e, u)) - Math.Max(u.AttackRange, 500.0)) / Math.Max(200.0, u.MoveSpeed);
        var ours = us.Select(u => Strength(u, Math.Min(4.0, Arrival(u)))).ToList();
        var foes = theirs.Select(e => Strength(e, Math.Min(4.0, us.Min(u => Gap(e, u) - Math.Max(e.AttackRange, 500.0)) / Math.Max(200.0, e.MoveSpeed)))).ToList();
        var maybe = Lurkers(o, at);
        // Two questions, not one: do we win if we go to them, and do we hold if they come to us? A turret strikes whoever fights under it, so
        // theirs counts against going in as soon as one of them stands by it, against staying only if one of us is in its reach. With one
        // answer for both, a team left its siege because diving the defenders under their turret would have been lost.
        List<Fighter> hold = [.. ours], raid = [.. foes];
        foreach (var t in o.Structures)
        {
            if (t.Dead || t.Kind != UnitKind.Turret || t.AttackDamage <= 0.0) continue;
            var reach = t.AttackRange + t.Radius + 100.0;
            var under = us.Any(u => MinimalBrain.Distance(u.Position, t.Position) < reach);
            if (t.Team == _team)
            {
                if (under) hold.Add(Guard(t));
                if (under && theirs.Any(e => MinimalBrain.Distance(e.Position, t.Position) < reach + 200.0)) ours.Add(Guard(t));
            }
            else
            {
                // With our wave under it, it shoots at the wave as long as we do not go for them.
                if (under) raid.Add(Guard(t) with { Weight = (_steady || _three) && o.Minions.Count(m => m.Team == _team && !m.Dead && MinimalBrain.Distance(m.Position, t.Position) < reach) >= 3 ||
                    // Those who take the base in a won fight have weighed its shots (Press): one who comes back to life does not send four home.
                    Rout && _pressBare && t.RoleLane < 0 ? 0.4 : 1.0 });
                if (theirs.Any(e => MinimalBrain.Distance(e.Position, t.Position) < reach)) foes.Add(Guard(t));
            }
        }
        // On the Crystal Scar the guardian of a point of ours fights too, against whoever comes near without channelling it.
        foreach (var p in o.Points)
        {
            if (p.Team != _team || p.AttackDamage <= 0.0 || !us.Any(u => MinimalBrain.Distance(u.Position, p.Position) < 700.0)) continue;
            hold.Add(Guard(p));
            if (theirs.Any(e => e.Capturing != p.Id && MinimalBrain.Distance(e.Position, p.Position) < 800.0)) ours.Add(Guard(p));
        }
        // A crowd of minions at a fight is worth a hero or two: with two inhibitors down, four of ours turned back in front of the nexus from as many
        // of theirs, seventeen minions around them, again and again.
        if (_steady && Swarm(o, us, at) is { } swarm)
        {
            if (swarm.Physical > 0.0) { ours.Add(swarm); hold.Add(swarm); }
            else { foes.Add(swarm with { Physical = -swarm.Physical }); raid.Add(swarm with { Physical = -swarm.Physical }); }
        }
        var now = Expect(ours, foes, maybe);
        var held = Expect(hold, raid, maybe);
        var coming = others.Where(m => !m.Recalling && m.HealthFraction > 0.35)
            .Select(m => (Mate: m, Eta: Math.Max(0.5, Walk(m.Position, at) - 600.0) / Math.Max(200.0, m.MoveSpeed)))
            .Where(m => m.Eta <= _tuning.TeamJoin).ToList();
        var with = coming.Count == 0 ? now : Expect([.. ours, .. coming.Select(m => Strength(m.Mate, m.Eta))], foes, maybe);
        var kept = us.Select(u => before.TryGetValue(u.Id, out var was) ? was.Stance : Stance.None).ToList();
        var engaged = kept.Count(s => s == Stance.Engage) * 2 >= us.Count;
        var leaving = !engaged && kept.Count(s => s == Stance.Leave) * 2 >= us.Count;
        var stance = now >= (engaged ? _tuning.TeamKeep : _tuning.TeamEngage) ? Stance.Engage
            : with >= (engaged ? _tuning.TeamKeep : _tuning.TeamEngage) ? Stance.Gather
            : held <= (leaving ? _tuning.TeamStay : _tuning.TeamLeave) ? Stance.Leave
            : Stance.Even;
        var focus = Focus(us, theirs, us.Select(u => before.TryGetValue(u.Id, out var was) ? was.Focus : 0).FirstOrDefault(id => id != 0));
        var rally = coming.Count > 0
            ? new Position2(coming.Average(m => m.Mate.Position.X), coming.Average(m => m.Mate.Position.Z)) : o.OwnFountain;
        var edge = stance == Stance.Leave ? held : stance == Stance.Engage || now > 0.0 ? now : Math.Min(0.0, held);
        foreach (var u in us) _calls[u.Id] = new Call(stance, focus, edge, at, us.Count, theirs.Count, rally);
        if (stance is Stance.Engage or Stance.Gather && with > now + _tuning.JoinGain)
            foreach (var (mate, _) in coming) _joins[mate.Id] = (at, o.Time + 1.0);
    }

    /// <summary>The enemies out of sight that may be at a point soon: as near as each could have come, less sure the longer ago it was seen.</summary>
    internal List<Fighter> Lurkers(Observation o, Position2 at, uint except = 0)
    {
        var maybe = new List<Fighter>();
        foreach (var (foe, since) in Unseen(o))
        {
            if (foe.Id == except) continue;
            var gap = Math.Max(0.0, Walk(foe.Position, at) - since * Math.Max(300.0, foe.MoveSpeed) - 600.0);
            var eta = Math.Max(1.5, gap / Math.Max(300.0, foe.MoveSpeed));
            if (eta <= _tuning.TeamJoin) maybe.Add(Strength(foe, eta, _tuning.LurkChance * Math.Exp(-Math.Max(0.0, since - 4.0) / _tuning.LurkFade)));
        }
        return maybe;
    }

    /// <summary>What the minions around a fight add to our side, or to theirs when below zero: a third of what they strike with goes to the heroes.</summary>
    private Fighter? Swarm(Observation o, List<UnitView> us, Position2 at)
    {
        var (balance, most) = (0.0, 0);
        foreach (var side in (Span<bool>)[true, false])
        {
            var near = o.Minions.Where(m => !m.Dead && (m.Team == _team) == side &&
                (MinimalBrain.Distance(m.Position, at) < 900.0 || us.Any(u => Gap(u, m) < 600.0))).ToList();
            most = Math.Max(most, near.Count);
            balance += (side ? 1.0 : -1.0) * near.Sum(m => m.AttackDamage * (m.AttackPeriod > 0.05 ? 1.0 / m.AttackPeriod : 0.6));
        }
        // A wave of six is in every fight of a lane.
        return most < 7 ? null : new Fighter { Turret = true, Whole = _tuning.Gen1 || _tuning.WholeSwarm, Health = 1e9, Physical = 0.33 * balance, Weight = 1.0 };
    }

    /// <summary>The hero they all strike: the soonest dead under those who reach it, a carry before a tank; kept unless another is clearly better.</summary>
    private static uint Focus(List<UnitView> us, List<UnitView> theirs, uint was)
    {
        double Worth(UnitView e)
        {
            if (!e.Targetable || e.InvulnerableFor > 1.0) return 0.0;
            double physical = 0.0, magic = 0.0;
            foreach (var u in us)
            {
                var away = Gap(u, e) - u.AttackRange - u.Radius - e.Radius;
                var share = away <= 100.0 ? 1.0 : away <= 500.0 ? 0.5 : 0.1;
                var f = Strength(u);
                physical += share * (f.Physical * 3.0 + f.BurstPhysical);
                magic += share * f.BurstMagic;
            }
            var hit = physical * 100.0 / (100.0 + Math.Max(0.0, e.Armor)) + magic * 100.0 / (100.0 + Math.Max(0.0, e.SpellBlock));
            var worth = e.Class is ChampionClass.Marksman or ChampionClass.Mage ? 1.35 : e.Class is ChampionClass.Tank ? 0.8 : 1.0;
            return hit / Math.Max(50.0, e.Health) * worth * (e.Immobile ? 1.3 : 1.0) * (e.Id == was ? 1.3 : 1.0) *
                (e.UndyingFor > 1.0 ? 0.1 : 1.0);
        }
        var best = theirs.Select(e => (e.Id, Worth: Worth(e))).OrderByDescending(x => x.Worth).First();
        return best.Worth > 0.0 ? best.Id : 0;
    }
}
