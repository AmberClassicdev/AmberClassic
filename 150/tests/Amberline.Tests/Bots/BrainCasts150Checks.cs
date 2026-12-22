using Amberline.Core;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

/// <summary>1.0.0.150 (owner, 22 December 2026, a Twisted Treeline game): where the bots' dashes end, and when their ultimates and channels go out.</summary>
public static partial class BrainChecks
{
    private static SpellView Known(Observation o, int slot, string name, int targeting, double range, double radius = 0.0)
    {
        var s = new SpellView
        {
            Slot = slot, Name = name, Rank = 1, Ready = true, Targeting = targeting, Flags = 0x400 | 0x10000, Range = range, Radius = radius, DisplayRange = range,
            Effect = SpellEffects.Of(name), Facts = SpellKnowledge.Of(name),
        };
        return o.Self.Spells[slot] = s;
    }

    private static BotTuning Before => NoHand with { CastSense = false };
    private static BrainAction? CastOf(List<BrainAction> acts, int slot) =>
        acts.Where(a => a.Kind == BrainActionKind.Cast && a.Slot == slot).Select(a => (BrainAction?)a).FirstOrDefault();

    /// <summary>Tryndamere in the middle of a lane, an enemy hero some way ahead of him.</summary>
    private static Observation Barbarian(double hp, double gap, double foeHealth = 600)
    {
        var o = Rift(hp: hp, at: 5000);
        o.Time = 1000.0;
        o.Self.Champion = "Tryndamere";
        o.Self.UsesMana = false;
        var me = o.Self.Unit;
        (me.AttackRange, me.Melee, me.AttackDamage, me.AttackPeriod, me.Level, me.MoveSpeed) = (125, true, 150, 0.8, 11, 345);
        (me.MaxHealth, me.Health) = (1600, 1600 * hp);
        Known(o, 2, "slashCast", 6, 650);
        var foe = Hero(77, 5000 + gap, foeHealth);
        (foe.MaxHealth, foe.Level, foe.AttackDamage, foe.AttackTarget) = (1600, 11, 90, Me);
        o.Enemies.Add(foe);
        return o;
    }

    [Check("brain.utility-150-dashes-land-on-open-ground")]
    public static void DashesLandOnOpenGround()
    {
        // The wall behind him: 300 to 1500 toward his fountain, all the way across.
        static bool Open(Position2 p) => p.X is < 3500 or > 4700;
        Observation Hurt()
        {
            var o = Barbarian(0.25, 400);
            o.Walkable = Open;
            return o;
        }
        var old = CastOf(Run(new UtilityBrain(0, Before), Hurt()), 2);
        TestAssert.True(old is { } blind && !Open(blind.Point), "the rule off: straight for the fountain, into the wall");
        var now = CastOf(Run(new UtilityBrain(0, NoHand), Hurt()), 2);
        TestAssert.True(now is null || Open(now.Value.Point), $"a dash ends where he can stand ({now})");

        // A wall thin enough is crossed: its far side is what puts the enemy a long way off.
        var thin = Barbarian(0.25, 400);
        thin.Walkable = p => p.X is < 4500 or > 4800;
        var over = CastOf(Run(new UtilityBrain(0, NoHand), thin), 2);
        TestAssert.True(over is { } leap && leap.Point.X < 4500, $"over the thin wall ({over})");

        // On the attack: a hero whose predicted place is in the wall is aimed at just short of it.
        var landing = typeof(UtilityBrain).GetMethod("Landing", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        var hunt = Barbarian(1.0, 400);
        hunt.Walkable = p => p.X < 5450;
        TestAssert.True(landing.Invoke(null, [hunt, new Position2(5500, 0), 650.0]) is Position2 { X: < 5450 and > 5300 }, "short of the wall");
        hunt.Walkable = p => p.X < 5100;
        TestAssert.True(landing.Invoke(null, [hunt, new Position2(5500, 0), 650.0]) is null, "no ground near the point: no dash");
    }

    [Check("brain.utility-150-tryndamere-fights-then-leaves-under-his-rage")]
    public static void TryndamereFightsThenLeavesUnderHisRage()
    {
        Observation Raging(double left, double foeHealth = 1200)
        {
            var o = Barbarian(0.02, 350, foeHealth);
            o.Walkable = _ => true;
            o.Self.Unit.UndyingFor = left;
            o.Self.Buffs.Add("UndyingRage");
            // Three on one: no reason to leave as long as he cannot die.
            foreach (var id in (uint[])[78, 79]) { var other = Hero(id, 5600, 600); (other.MaxHealth, other.AttackTarget) = (1600, Me); o.Enemies.Add(other); }
            return o;
        }
        var fresh = new UtilityBrain(0, NoHand);
        var strikes = Run(fresh, Raging(4.5));
        TestAssert.Equal("rage", fresh.Task, "in at the start of the rage");
        TestAssert.True(CastOf(strikes, 2) is { } slash && slash.Point.X > 5000 || strikes.Any(a => a.Kind == BrainActionKind.Attack), "toward the enemy");
        var old = Run(new UtilityBrain(0, Before), Raging(4.5));
        TestAssert.False(CastOf(old, 2) is { } fled && fled.Point.X > 5000 || old.Any(a => a.Kind == BrainActionKind.Attack), "the rule off: he runs with his rage just begun");

        var spent = new UtilityBrain(0, NoHand);
        var leaves = Run(spent, Raging(1.0));
        TestAssert.True(CastOf(leaves, 2) is { } away && away.Point.X < 5000, $"out before it ends ({spent.Task}: {string.Join(" ", leaves)})");

        // The next blow kills: he takes it.
        var last = Raging(1.0, foeHealth: 60);
        last.Enemies[0].Position = new Position2(5150, 0);
        var killer = new UtilityBrain(0, NoHand);
        Run(killer, last);
        TestAssert.Equal("rage", killer.Task, "a kill in hand is taken");

        // Before his rage: his slash is kept for the way out.
        var ready = Barbarian(0.35, 400);
        ready.Walkable = _ => true;
        Known(ready, 3, "UndyingRage", 0, 400);
        TestAssert.False(CastOf(Run(new UtilityBrain(0, NoHand), ready), 2) is { } early && early.Point.X < 5000, "no slash home with his rage ready");
    }

    [Check("brain.utility-150-upgrade-with-a-turret-that-shoots")]
    public static void UpgradeWithATurretThatShoots()
    {
        List<BrainAction> Nest(BotTuning tuning, double foe, double foeHealth, uint strikes, double turretHealth = 1.0, bool again = false)
        {
            var o = Rift(hp: 1.0, at: 5000);
            o.Time = 1000.0;
            Known(o, 3, "UPGRADE!!!", 4, 280);
            o.Self.Pets.AddRange([new Position2(5100, 0), new Position2(5100, 150)]);
            o.Self.PetHealth.AddRange([turretHealth, 1.0]);
            var e = Hero(77, foe, foeHealth);
            e.AttackTarget = strikes;
            o.Enemies.Add(e);
            var brain = new UtilityBrain(0, tuning);
            if (!again) return Run(brain, o);
            Run(brain, o);
            o.Time += 0.4;
            return Run(brain, o);
        }
        TestAssert.True(CastOf(Nest(Before, 5900, 600, 0), 3) is not null, "the rule off: on a hero his turrets do not reach");
        TestAssert.True(CastOf(Nest(NoHand, 5900, 600, 0), 3) is null, "kept while no turret reaches the hero");
        TestAssert.True(CastOf(Nest(NoHand, 5500, 600, 0), 3) is null, "kept while the hero only walks by");
        TestAssert.True(CastOf(Nest(NoHand, 5500, 250, Me), 3) is not null, "on a hurt hero who fights him in their reach");
        TestAssert.True(CastOf(Nest(NoHand, 5500, 600, Me, turretHealth: 0.3), 3) is not null, "to mend a turret under fire");
        TestAssert.True(CastOf(Nest(Before, 5500, 250, Me, again: true), 3) is not null, "the rule off: pressed again while it is being cast");
        TestAssert.True(CastOf(Nest(NoHand, 5500, 250, Me, again: true), 3) is null, "pressed once");
    }

    [Check("brain.utility-150-fiddlesticks-drains-and-crows-where-it-pays")]
    public static void FiddlesticksDrainsAndCrowsWhereItPays()
    {
        Observation Scarecrow(double gap, double foeHealth = 1200)
        {
            var o = Rift(hp: 0.9, at: 5000);
            o.Time = 1000.0;
            o.Walkable = _ => true;
            var me = o.Self.Unit;
            (me.Level, me.MaxHealth, me.Health, me.MaxMana, me.Mana, me.AttackRange, me.MoveSpeed) = (11, 1400, 1300, 900, 900, 480, 335);
            var foe = Hero(77, 5000 + gap, foeHealth);
            (foe.MaxHealth, foe.Level) = (1400, 11);
            o.Enemies.Add(foe);
            return o;
        }
        bool Drains(Observation o, UnitView target)
        {
            var w = Known(o, 1, "Drain", 1, 475);
            (w.Amount, w.Coefficient) = (120, 0.45);
            return (bool)Call(new UtilityBrain(0, NoHand), "DrainNow", o, w, target)!;
        }
        var stands = Scarecrow(400);
        TestAssert.True(Drains(stands, stands.Enemies[0]), "on a hero that stands");
        var walks = Scarecrow(460);
        walks.Enemies[0].Path.Add(new Position2(8000, 0));
        TestAssert.False(Drains(walks, walks.Enemies[0]), "not on one that walks out of it");
        walks.Enemies[0].Immobile = true;
        TestAssert.True(Drains(walks, walks.Enemies[0]), "but on that one held");
        var crowd = Scarecrow(400);
        crowd.Enemies.AddRange([Hero(78, 5500, 600), Hero(79, 5500, 600)]);
        TestAssert.False(Drains(crowd, crowd.Enemies[0]), "not alone in front of three");

        List<BrainAction> Crows(Observation o)
        {
            var r = Known(o, 3, "Crowstorm", 6, 800, 400);
            (r.Amount, r.Coefficient) = (225, 0.45);
            var acts = new List<BrainAction>();
            Call(new UtilityBrain(0, NoHand), "Crowstorm", o, r, 3, acts);
            return acts;
        }
        var pair = Scarecrow(1000);
        pair.Enemies.Add(Hero(78, 6100, 600));
        pair.Allies.Add(Ally(2, 5300, 0));
        var storm = CastOf(Crows(pair), 3);
        TestAssert.True(storm is { } on && on.Point.X is > 5700 and <= 5801, $"amid two heroes, no farther than it leaps ({storm})");
        TestAssert.True(Crows(Scarecrow(700)).Count == 0, "kept from one healthy hero");
        TestAssert.True(Crows(Scarecrow(700, foeHealth: 400)).Count == 1, "on one the crows kill");
        pair.Structures.Add(Turret(900, Team.Chaos, 6200));
        TestAssert.True(Crows(pair).Count == 0, "not under their turret");
    }

    [Check("brain.utility-150-singed-is-not-chased-through-his-trail")]
    public static void SingedIsNotChasedThroughHisTrail()
    {
        Observation Singed(double gap, double health, bool trail, bool leaves)
        {
            var o = Barbarian(1.0, gap, health);
            o.Walkable = _ => true;
            var singed = o.Enemies[0];
            (singed.Champion, singed.MoveSpeed, singed.AttackTarget) = ("Singed", 345, 0);
            if (trail) singed.Buffs.Add("PoisonTrail");
            if (leaves) singed.Path.Add(new Position2(9000, 0));
            o.Self.Spells[2] = new SpellView { Slot = 2 };
            return o;
        }
        bool Lured(Observation o) => (bool)Call(new UtilityBrain(0, NoHand), "Lures", o, o.Enemies[0])!;
        TestAssert.True(Lured(Singed(600, 1400, trail: true, leaves: true)), "he walks off with his trail on: left");
        TestAssert.False(Lured(Singed(600, 1400, trail: false, leaves: true)), "without it he is a hero like another");
        TestAssert.False(Lured(Singed(600, 1400, trail: true, leaves: false)), "he comes: he is fought");
        TestAssert.False(Lured(Singed(200, 1400, trail: true, leaves: true)), "in reach: he is struck");
        TestAssert.True(Lured(Singed(600, 100, trail: true, leaves: true)), "a kill he cannot catch is none");
        var caught = Singed(600, 100, trail: true, leaves: true);
        Known(caught, 2, "slashCast", 6, 650);
        TestAssert.False(Lured(caught), "one his dash takes him to is finished");

        string Task(BotTuning tuning)
        {
            var o = Singed(400, 500, trail: true, leaves: true);
            var brain = new UtilityBrain(0, tuning);
            Run(brain, o);
            o.Time += 0.5;
            Run(brain, o);
            return brain.Task;
        }
        TestAssert.True(Task(Before) == "allin", "the rule off: after him");
        TestAssert.True(Task(NoHand) is not ("allin" or "trade" or "hunt"), "left for the rest of the game");
    }

    [Check("brain.team-mind-150-knows-who-cannot-die")]
    public static void TeamMindKnowsWhoCannotDie()
    {
        static List<TeamMind.Fighter> Side(int count, double health = 1500) => Enumerable.Range(0, count).Select(_ => Fighting(health)).ToList();
        var plain = TeamMind.Judge([Fighting(150), Fighting()], Side(2));
        TestAssert.True(TeamMind.Judge([Fighting(150) with { Undying = 5.0 }, Fighting()], Side(2)) > plain + 0.15, "one of ours who cannot die yet fights on");
        TestAssert.True(TeamMind.Judge(Side(2), [Fighting(150) with { Undying = 5.0 }, Fighting()]) < TeamMind.Judge(Side(2), [Fighting(150), Fighting()]) - 0.15,
            "nor is theirs a free kill");
        TestAssert.True(TeamMind.Judge(Side(2), [Fighting() with { Immune = 2.5, Stasis = true }, Fighting()]) > TeamMind.Judge(Side(2), [Fighting() with { Immune = 2.5 }, Fighting()]),
            "one in his hourglass strikes nobody, one under an Intervention does");
    }
}
