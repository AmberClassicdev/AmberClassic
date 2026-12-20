using Amberline.Core;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

/// <summary>
/// Lee Sin's Insec (owner, 19 December 2026: "Apprendre à Leesin de InSec"): behind a lone champion, away from his turret or his allies,
/// then Dragon's Rage. A straight lane from (0, 0) to (10000, 0), Order's fountain at (-500, 0), Lee Sin on Order.
/// </summary>
public static class InsecChecks
{
    private const uint Me = 0x40000001;
    private const uint Target = 77;
    private static readonly BotTuning NoHand = BotTuning.Normal with { Human = false };

    private static Observation Lee(double at, bool ward = true, bool w = true, bool flash = false, bool turret = true)
    {
        var o = new Observation
        {
            Time = 600.0,
            OwnFountain = new Position2(-500, 0),
            EnemyFountain = new Position2(10500, 0),
            LaneId = 1,
            Lane = { new Position2(0, 0), new Position2(5000, 0), new Position2(10000, 0) },
        };
        var me = o.Self.Unit;
        me.Id = Me;
        me.Kind = UnitKind.Hero;
        me.Team = Team.Order;
        me.Position = new Position2(at, 0);
        me.MaxHealth = 1000;
        me.Health = 900;
        me.Mana = 200;
        me.MaxMana = 200;
        me.AttackRange = 125;
        me.AttackDamage = 70;
        me.Radius = 65;
        me.Level = 9;
        o.Self.Champion = "LeeSin";
        o.Self.UsesMana = false;
        o.Self.Spells[0] = new SpellView { Slot = 0, Name = "BlindMonkQOne", Rank = 3, Ready = false, Targeting = 7, Range = 1100, ManaCost = 50 };
        o.Self.Spells[1] = new SpellView { Slot = 1, Name = "BlindMonkWOne", Rank = 2, Ready = w, Targeting = 1, Range = 700, ManaCost = 50, Flags = 0x4018804 };
        o.Self.Spells[2] = new SpellView { Slot = 2, Name = "BlindMonkEOne", Rank = 2, Ready = false, Targeting = 4, Range = 350, ManaCost = 50 };
        o.Self.Spells[3] = new SpellView { Slot = 3, Name = "BlindMonkRKick", Rank = 1, Ready = true, Targeting = 1, Range = 375, Flags = 0x10400 };
        if (ward) o.Self.Actives.Add(new ItemView { Slot = 4, Item = BrainSeats.SightWard });
        o.Self.Summoners[0] = new SummonerView { Slot = 0, Name = flash ? "SummonerFlash" : "SummonerSmite", Ready = true, Range = 400 };
        o.Self.Summoners[1] = new SummonerView { Slot = 1, Name = "SummonerDot", Ready = false };
        if (turret)
            o.Structures.Add(new UnitView
            {
                Id = 801, Kind = UnitKind.Turret, Team = Team.Order, Position = new Position2(4500, 0), Health = 1300, MaxHealth = 1300,
                AttackRange = 775, AttackDamage = 150, Radius = 88,
            });
        o.Enemies.Add(Hero(Target, 5800));
        return o;
    }

    private static UnitView Hero(uint id, double x) => new()
    {
        Id = id, Kind = UnitKind.Hero, Team = Team.Chaos, Position = new Position2(x, 0), Health = 500, MaxHealth = 800, HealthAtAttack = 500,
        AttackRange = 550, AttackDamage = 60, Radius = 65, Level = 8, MoveSpeed = 330, Champion = "Ashe",
    };

    private static List<BrainAction> Run(UtilityBrain brain, Observation o)
    {
        var acts = new List<BrainAction>();
        brain.Decide(o, acts);
        return acts;
    }

    private static bool Kick(List<BrainAction> acts) => acts.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 3, Target: Target });

    [Check("brain.leesin-insec-kicks-from-behind")]
    public static void KicksFromBehind()
    {
        // Behind the target (turret at 4500, target at 5800, Lee Sin at 5980): the kick sends it 800 toward the turret, to 5000.
        var brain = new UtilityBrain(0, NoHand);
        TestAssert.True(Kick(Run(brain, Lee(5980))), "Dragon's Rage from behind");
        TestAssert.Equal("insec-kick", brain.Task, "the Insec");
        TestAssert.Equal(0, brain.InsecKicks, "counted once Dragon's Rage shows down");
        // The hand held the key back: pressed again while Dragon's Rage is up, not on the same instant.
        var again = Lee(5980);
        again.Time += 0.1;
        Run(brain, again);
        TestAssert.Equal("insec-kick", brain.Task, "still the kick");
        again = Lee(5980);
        again.Time += 0.25;
        TestAssert.True(Kick(Run(brain, again)), "pressed again 0.2 s later");
        // Bench of 19 December 2026: pressed as the hop ended, the server refused it (the dash's end holds him); pressed again.
        again = Lee(5980);
        again.Time += 0.5;
        again.Self.Unit.Immobile = true;
        again.Results.Add(new BrainActionResult(BrainAction.Cast(3, new Position2(5800, 0), Target), false));
        TestAssert.True(Kick(Run(brain, again)), "pressed again after a refusal");
        var done = Lee(5980);
        done.Time += 0.4;
        done.Self.Spells[3].Ready = false;
        Run(brain, done);
        TestAssert.Equal(1, brain.InsecKicks, "counted");
    }

    [Check("brain.leesin-insec-ward-hop")]
    public static void WardHopsThenKicks()
    {
        var brain = new UtilityBrain(0, NoHand);
        var o = Lee(6400);
        var acts = Run(brain, o);
        var ward = acts.FirstOrDefault(a => a is { Kind: BrainActionKind.Cast, Slot: 4 });
        TestAssert.Equal("insec-ward", brain.Task, "a ward behind the target first");
        TestAssert.True(ward.Point.X > 5900 && ward.Point.X < 6050, $"behind it, away from the turret ({ward.Point.X:0})");
        // The ward is up: Safeguard onto it.
        o = Lee(6400);
        o.Time += 0.25;
        o.WardUnits.Add(new UnitView { Id = 3001, Team = Team.Order, Position = ward.Point, Radius = 20 });
        acts = Run(brain, o);
        TestAssert.True(acts.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 1, Target: 3001 }), "Safeguard onto the ward");
        // Game 23 of the bench (19 December 2026): the hand held the Safeguard key back right after the ward's; still up 0.25 s later,
        // it is pressed again.
        o = Lee(6400);
        o.Time += 0.5;
        o.WardUnits.Add(new UnitView { Id = 3001, Team = Team.Order, Position = ward.Point, Radius = 20 });
        acts = Run(brain, o);
        TestAssert.True(acts.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 1, Target: 3001 }), "Safeguard pressed again");
        // Bench (19 December 2026): landed beside the spot, the target having walked on: a few steps there, no Flash spent.
        {
            var side = new UtilityBrain(0, NoHand);
            var start = Lee(6400);
            var first = Run(side, start).First(a => a is { Kind: BrainActionKind.Cast, Slot: 4 });
            var up = Lee(6400);
            up.Time += 0.1;
            up.WardUnits.Add(new UnitView { Id = 3002, Team = Team.Order, Position = first.Point, Radius = 20 });
            Run(side, up);
            var dashed = Lee(6400, ward: false, w: false, flash: true);
            dashed.Time += 0.2;
            dashed.Self.Unit.Position = new Position2(5900, 180);
            Run(side, dashed);
            var landed = Lee(6400, ward: false, w: false, flash: true);
            landed.Time += 0.8;
            landed.Self.Unit.Position = new Position2(5900, 180);
            var steps = Run(side, landed);
            TestAssert.Equal("insec-walk", side.Task, "walks to the spot");
            TestAssert.False(steps.Any(a => a.Kind == BrainActionKind.Summoner), "no Flash for 200");
        }
        // Landed behind it: the kick.
        o = Lee(ward.Point.X, ward: false, w: false);
        o.Time += 0.9;
        TestAssert.True(Kick(Run(brain, o)), "then Dragon's Rage");
    }

    [Check("brain.leesin-insec-ally-hop")]
    public static void HopsOntoAnAllyBehind()
    {
        // Owner (19 December 2026): "he can dash onto an ally too". An allied minion 250 past the target (not on the ideal spot), no ward.
        var brain = new UtilityBrain(0, NoHand);
        var o = Lee(6400, ward: false);
        o.Minions.Add(new UnitView { Id = 4001, Kind = UnitKind.Minion, Team = Team.Order, Lane = 1, Position = new Position2(6050, 60),
            Health = 400, MaxHealth = 450, Radius = 48 });
        TestAssert.True(Run(brain, o).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 1, Target: 4001 }), "Safeguard onto the minion behind it");
        TestAssert.Equal("insec-hop", brain.Task, "as the Insec's way behind");
        // One on the near side (between the target and the turret) is no way behind.
        brain = new UtilityBrain(0, NoHand);
        o = Lee(6400, ward: false);
        o.Minions.Add(new UnitView { Id = 4002, Kind = UnitKind.Minion, Team = Team.Order, Lane = 1, Position = new Position2(5600, 0),
            Health = 400, MaxHealth = 450, Radius = 48 });
        Run(brain, o);
        TestAssert.False(brain.Task.StartsWith("insec", StringComparison.Ordinal), $"not onto one in front of it ({brain.Task})");
    }

    [Check("brain.leesin-insec-flash")]
    public static void FlashesBehind()
    {
        var brain = new UtilityBrain(0, NoHand);
        var acts = Run(brain, Lee(6300, ward: false, flash: true));
        TestAssert.True(acts.Any(a => a is { Kind: BrainActionKind.Summoner, Slot: 0 } && a.Point.X > 5900), "Flash behind the target");
        var o = Lee(5970, ward: false, flash: false);
        o.Time += 0.6;
        TestAssert.True(Kick(Run(brain, o)), "then Dragon's Rage");
    }

    [Check("brain.leesin-insec-resonating-strike-first")]
    public static void StrikesFirstWhenFar()
    {
        var brain = new UtilityBrain(0, NoHand);
        var o = Lee(7100);
        o.Self.Spells[0] = new SpellView { Slot = 0, Name = "BlindMonkQTwo", Rank = 3, Ready = true, Targeting = 4, Range = 1300, ManaCost = 30 };
        o.Enemies[0].Buffs.Add("BlindMonkQOneChaos");
        TestAssert.True(Run(brain, o).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0 }), "Resonating Strike to the marked target");
        TestAssert.Equal("insec-strike", brain.Task, "as the Insec's first step");
    }

    [Check("brain.leesin-insec-conditions")]
    public static void OnlyWhereItWorks()
    {
        static bool Insec(UtilityBrain b) => b.Task.StartsWith("insec", StringComparison.Ordinal);
        // Not into two: another enemy champion within 1000 of the target.
        var brain = new UtilityBrain(0, NoHand);
        var two = Lee(6400);
        two.Enemies.Add(Hero(78, 6500));
        Run(brain, two);
        TestAssert.False(Insec(brain), $"not with a second champion by it ({brain.Task})");
        // Nowhere to send it: no turret, no ally.
        brain = new UtilityBrain(0, NoHand);
        Run(brain, Lee(6400, turret: false));
        TestAssert.False(Insec(brain), $"not with no turret or ally to kick it to ({brain.Task})");
        // His allies as the anchor instead of a turret.
        brain = new UtilityBrain(0, NoHand);
        var allies = Lee(5980, turret: false);
        allies.Allies.Add(new UnitView
        {
            Id = 2, Kind = UnitKind.Hero, Team = Team.Order, Position = new Position2(4900, 0), Health = 700, MaxHealth = 800, Radius = 65,
            AttackRange = 550, Level = 8,
        });
        TestAssert.True(Kick(Run(brain, allies)), "into his allies");
        // Lee Sin hurt.
        brain = new UtilityBrain(0, NoHand);
        var hurt = Lee(5980);
        hurt.Self.Unit.Health = 300;
        TestAssert.False(Kick(Run(brain, hurt)) && brain.Task == "insec-kick", "not under 45% health");
        // Ultimate down.
        brain = new UtilityBrain(0, NoHand);
        var down = Lee(6400);
        down.Self.Spells[3].Ready = false;
        Run(brain, down);
        TestAssert.False(Insec(brain), "not without Dragon's Rage");
        // On the wrong side (between it and his turret) with no ward, no Flash: no Insec kick, it would send it away.
        brain = new UtilityBrain(0, NoHand);
        Run(brain, Lee(5650, ward: false));
        TestAssert.False(Insec(brain), $"not from between it and his turret ({brain.Task})");
        // Owner (19 December 2026: "the Insec must be useful, toward his turret or his allies"): already by his turret, a kick would send
        // it past, farther than it was.
        brain = new UtilityBrain(0, NoHand);
        var close = Lee(5030);
        close.Enemies[0].Position = new Position2(4850, 0);
        Run(brain, close);
        TestAssert.False(Insec(brain), $"not when the kick sends it past his turret ({brain.Task})");
        // Not another champion.
        brain = new UtilityBrain(0, NoHand);
        var other = Lee(6400);
        other.Self.Champion = "Udyr";
        Run(brain, other);
        TestAssert.False(Insec(brain), "Lee Sin only");
    }
}
