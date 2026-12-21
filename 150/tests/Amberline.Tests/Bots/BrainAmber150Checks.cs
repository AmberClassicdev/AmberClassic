using Amberline.Core;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

/// <summary>Owner, 20 December 2026: LeBlanc's robot keeps her passive's stealth; Nocturne's robot engages with Paranoia from afar.</summary>
public static partial class BrainChecks
{
    [Check("brain.utility-150-leblanc-keeps-mirror-image-stealth")]
    public static void LeBlancKeepsMirrorImageStealth()
    {
        // While LeblancMIApplicator is up (0.5 s), a cast would end the stealth and bring the image out at once: the decision drops its
        // casts, summoner spells and Recall, and keeps its walks and attacks.
        List<BrainAction> Kept(bool stealthed)
        {
            var o = Rift(hp: 0.3, at: 1000);
            if (stealthed) o.Self.Buffs.Add("LeblancMIApplicator");
            var acts = new List<BrainAction>
            {
                BrainAction.Cast(0, new Position2(1400, 0), 88), new BrainAction(BrainActionKind.Summoner, 4, Me, new Position2(1000, 0), new Position2(1000, 0)),
                BrainAction.Move(new Position2(600, 0)),
            };
            typeof(UtilityBrain).GetMethod("HoldMirrorImage", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
                .Invoke(null, [o, acts, 0]);
            return acts;
        }
        var held = Kept(stealthed: true);
        TestAssert.True(held.Count == 1 && held[0].Kind == BrainActionKind.Move, "stealthed: only the walk is left");
        TestAssert.Equal(3, Kept(stealthed: false).Count, "otherwise nothing is dropped");

        // The whole decision: a robot that would open with Paranoia casts nothing while the buff is up.
        var o = Rift(hp: 1.0, at: 1000);
        Paranoia(o, "NocturneParanoia");
        o.Enemies.Add(Hero(88, 2500, 600));
        TestAssert.True(Decided(o).Any(a => a.Kind == BrainActionKind.Cast && a.Slot == 3), "without the buff the robot casts");
        o = Rift(hp: 1.0, at: 1000);
        Paranoia(o, "NocturneParanoia");
        o.Enemies.Add(Hero(88, 2500, 600));
        o.Self.Buffs.Add("LeblancMIApplicator");
        TestAssert.False(Decided(o).Any(a => a.Kind is BrainActionKind.Cast or BrainActionKind.Summoner), "with it, no cast at all");
    }

    [Check("brain.utility-150-nocturne-paranoia-engages-from-afar")]
    public static void NocturneParanoiaEngagesFromAfar()
    {
        List<BrainAction> Ult(string name, double hp, Action<Observation> world)
        {
            var o = Rift(hp: hp, at: 1000);
            Paranoia(o, name);
            world(o);
            var acts = new List<BrainAction>();
            Call(new UtilityBrain(0, NoHand), "Paranoia", o, acts);
            return acts.Where(a => a.Kind == BrainActionKind.Cast && a.Slot == 3).ToList();
        }
        var alone = Ult("NocturneParanoia", 1.0, o => o.Enemies.Add(Hero(88, 2500, 600)));
        TestAssert.True(alone.Count == 1 && alone[0].Target == Me, "a lone champion 1500 away: darkness, cast on himself");
        TestAssert.Equal(0, Ult("NocturneParanoia", 1.0, o => { o.Enemies.Add(Hero(88, 2500, 600)); o.Enemies.Add(Hero(89, 2700, 600)); }).Count,
            "two healthy champions together: kept");
        TestAssert.Equal(1, Ult("NocturneParanoia", 1.0, o =>
        {
            o.Enemies.Add(Hero(88, 2500, 200)); o.Enemies.Add(Hero(89, 2700, 600)); o.Allies.Add(Ally(5, 2300, 0));
        }).Count, "a low one (200 of 600) beside a friend, with an ally there: cast");
        TestAssert.Equal(0, Ult("NocturneParanoia", 1.0, o => o.Enemies.Add(Hero(88, 1400, 600))).Count, "400 away is no engage from afar");
        TestAssert.Equal(0, Ult("NocturneParanoia", 1.0, o => o.Enemies.Add(Hero(88, 3200, 600))).Count, "beyond rank 1's 2000: kept");
        TestAssert.Equal(0, Ult("NocturneParanoia", 0.3, o => o.Enemies.Add(Hero(88, 2500, 600))).Count, "the robot under 45%: kept");
        var dash = Ult("NocturneParanoia2", 1.0, o => { o.Enemies.Add(Hero(88, 2500, 600)); o.Enemies.Add(Hero(89, 2800, 100)); });
        TestAssert.True(dash.Count == 1 && dash[0].Target == 89, "the second cast dashes on the lowest champion in reach");
    }

    private static void Paranoia(Observation o, string name)
    {
        o.Self.Champion = "Nocturne";
        var r = o.Self.Spells[3];
        r.Name = name; r.Rank = 1; r.Ready = true; r.Range = 2000; r.Targeting = name == "NocturneParanoia2" ? 1 : 4; r.Flags = 0x1C400;
    }

    [Check("brain.utility-150-cornered-retreat-fights-out")]
    public static void CorneredRetreatFightsOut()
    {
        // A retreating bot whose orders do not move it (the way out is full of enemy minions) attacks the nearest one after 2.5 s.
        var brain = new UtilityBrain(0, NoHand);
        var option = typeof(UtilityBrain).GetField("_option", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        var retreat = Enum.Parse(option.FieldType, "Retreat");
        string Step(double time)
        {
            var o = Rift(hp: 0.9, at: 1000);
            o.Time = time;
            o.Minions.Add(Minion(300, Team.Chaos, 1100));
            o.Minions.Add(Minion(301, Team.Chaos, 1150));
            option.SetValue(brain, retreat);
            var acts = new List<BrainAction>();
            brain.Decide(o, acts);
            return brain.Task + (acts.Any(a => a.Kind == BrainActionKind.Attack) ? "+attack" : "");
        }
        var first = Step(100.0);
        var second = Step(101.5);
        TestAssert.True(first != "cornered+attack" && second != "cornered+attack", $"not cornered before 2.5 s ({first}, {second})");
        TestAssert.Equal("cornered+attack", Step(103.0), "3 s without moving: it fights the minion in reach");
    }

    private static List<BrainAction> Decided(Observation o)
    {
        var acts = new List<BrainAction>();
        new UtilityBrain(0, NoHand).Decide(o, acts);
        return acts;
    }
}
