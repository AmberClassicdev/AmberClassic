using Amberline.Core;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

/// <summary>Owner, 22 December 2026: Elise, Wukong, Nautilus and Diana jungle as their players did in Riot's games (UtilityBrain.Jungle150.cs).</summary>
public static partial class BrainChecks
{
    private static Observation JungleOf(string champion)
    {
        var o = Rift(hp: 1.0, at: 1000);
        o.Time = 300;
        o.Jungler = true;
        o.Self.Champion = champion;
        o.Self.UsesMana = true;
        o.Self.Unit.MaxMana = o.Self.Unit.Mana = 400;
        string[] names = champion switch
        {
            "Elise" => ["EliseHumanQ", "EliseHumanW", "EliseHumanE", "EliseR"],
            "MonkeyKing" => ["MonkeyKingDoubleAttack", "MonkeyKingDecoy", "MonkeyKingNimbus", "MonkeyKingSpinToWin"],
            "Diana" => ["DianaArc", "DianaOrbs", "DianaVortex", "DianaTeleport"],
            _ => ["NautilusAnchorDrag", "NautilusPiercingGaze", "NautilusSplashZone", "NautilusGrandLine"],
        };
        for (var i = 0; i < 4; i++)
        {
            var s = o.Self.Spells[i];
            s.Name = names[i]; s.Rank = 1; s.Ready = true; s.Flags = 0x1C400;
            s.ManaCost = i < 3 ? 60 : 0;
        }
        return o;
    }

    /// <summary>The form Elise takes on a camp's monster this decision: "spider", "human" or "stay".</summary>
    private static string Form(UtilityBrain brain, Observation o, UnitView monster)
    {
        var acts = new List<BrainAction>();
        o.Monsters.Add(monster);
        var name = o.Self.Spells[3].Name;
        var decided = (bool?)Call(brain, "EliseCamp", o, o.Self.Spells[3], 3, monster, acts);
        if (decided is null) return "none";
        if (decided == false) return "stay";
        TestAssert.True(acts is [{ Kind: BrainActionKind.Cast, Slot: 3 }], "her R");
        return name == "EliseR" ? "spider" : "human";
    }

    [Check("brain.utility-150-jungle-elise-forms")]
    public static void JungleEliseOpensHumanAndFinishesAsASpider()
    {
        Observation Human(bool opened, double mana = 400)
        {
            var o = JungleOf("Elise");
            o.Self.Unit.Mana = mana;
            o.Self.Spells[0].Ready = o.Self.Spells[1].Ready = !opened;
            return o;
        }
        Observation Spider(double mana = 400)
        {
            var o = JungleOf("Elise");
            o.Self.Unit.Mana = mana;
            (o.Self.Spells[0].Name, o.Self.Spells[1].Name, o.Self.Spells[2].Name, o.Self.Spells[3].Name) = ("EliseSpiderQCast", "EliseSpiderW", "EliseSpiderEInitial", "EliseRSpider");
            foreach (var s in o.Self.Spells) s.ManaCost = 0;
            return o;
        }
        UtilityBrain Brain(double thrownW = -100, double turned = -100, double opening = 120)
        {
            var brain = new UtilityBrain(0, NoHand);
            GetField<double[]>(brain, "_slotTried")[1] = thrownW;
            SetField(brain, "_formSwap150", turned);
            SetField(brain, "_eliseOpening", opening);
            return brain;
        }
        UnitView Wolf(double health = 550, double x = 1300) => Camp(500, 2, x, 0, health);

        TestAssert.Equal("stay", Form(Brain(), Human(opened: false), Wolf()), "human while her Q and W are ready");
        TestAssert.Equal("spider", Form(Brain(thrownW: 297), Human(opened: true), Wolf()), "both spent and landed: spider");
        TestAssert.Equal("stay", Form(Brain(thrownW: 299.5), Human(opened: true), Wolf()), "not before Volatile Spiderling has hit and readied a spiderling");
        TestAssert.Equal("spider", Form(Brain(), Human(opened: false, mana: 30), Wolf()), "without the mana of her opening she fights as a spider");
        TestAssert.Equal("stay", Form(Brain(thrownW: 297), Human(opened: true), Wolf(x: 2200)), "not out of Venomous Bite's reach");

        TestAssert.Equal("human", Form(Brain(turned: 280), Spider(), Wolf()), "a new camp: human again for the opening");
        var hurt = Wolf(); hurt.Health = 300;
        TestAssert.Equal("stay", Form(Brain(turned: 280), Spider(), hurt), "a camp under way is finished as a spider");
        TestAssert.Equal("stay", Form(Brain(turned: 280), Spider(mana: 100), Wolf()), "a new camp without the mana: still a spider");
        TestAssert.Equal("stay", Form(Brain(turned: 297), Spider(), Wolf()), "her human spells are still coming back");

        var lane = Human(opened: true); lane.Jungler = false;
        TestAssert.Equal("none", Form(Brain(), lane, Wolf()), "an Elise in a lane keeps her other rules");
        TestAssert.Equal("none", Form(new UtilityBrain(0, NoHand with { JungleHabits = false }), Human(opened: true), Wolf()), "switched off");
    }

    [Check("brain.utility-150-jungle-spells-kept-from-camps")]
    public static void JungleSpellsKeptFromCamps()
    {
        string Kept(Observation o, UtilityBrain? brain = null) => string.Concat(Enumerable.Range(0, 4)
            .Where(i => (bool)Call(brain ?? new UtilityBrain(0, NoHand), "KeptFromCamps", o, o.Self.Spells[i])!).Select(i => "QWER"[i]));
        TestAssert.Equal("E", Kept(JungleOf("Elise")), "Cocoon is for champions");
        TestAssert.Equal("W", Kept(JungleOf("MonkeyKing")), "so is Decoy");
        TestAssert.Equal("Q", Kept(JungleOf("Nautilus")), "and Dredge Line");
        TestAssert.Equal("E", Kept(JungleOf("Diana")), "and Moonfall");
        TestAssert.Equal("", Kept(JungleOf("MonkeyKing"), new UtilityBrain(0, NoHand with { JungleHabits = false })), "switched off");
        TestAssert.Equal("", Kept(JungleOf("Jax")), "no other jungler is concerned");
    }

    [Check("brain.utility-150-jungle-skill-order")]
    public static void JungleSkillOrder()
    {
        string Order(string champion)
        {
            var ranks = new int[4];
            var order = "";
            for (var level = 1; level <= 9; level++)
            {
                var o = JungleOf(champion);
                o.Self.SkillPoints = 1;
                for (var i = 0; i < 4; i++)
                {
                    o.Self.Spells[i].Rank = ranks[i];
                    o.Self.Spells[i].Upgradeable = i == 3 ? level >= 6 && ranks[3] == 0 : ranks[i] < Math.Min(5, (level + 1) / 2);
                }
                var acts = new List<BrainAction>();
                Call(new UtilityBrain(0, NoHand), "Learn", o, acts);
                ranks[acts[0].Slot]++;
                order += "QWER"[acts[0].Slot];
            }
            return order;
        }
        TestAssert.Equal("WQEWWRWQW", Order("Elise"), "Elise: W, Q, E, then W");
        TestAssert.Equal("EQWEEREQE", Order("MonkeyKing"), "Wukong: E, Q, W, then E");
        TestAssert.Equal("WEQEEREWE", Order("Nautilus"), "Nautilus: W, E, Q, then E");
        TestAssert.Equal("WQEQQRQWQ", Order("Diana"), "Diana: W, Q, E, then Q");
    }

    [Check("brain.utility-150-jungle-wukong-opens-at-blue")]
    public static void JungleWukongOpensAtBlue()
    {
        Position2 Opening(string champion, double hp = 1.0, bool smite = true)
        {
            var o = JungleOf(champion);
            o.Time = 100;
            o.Self.Unit.Level = 1;
            o.Self.Unit.MoveSpeed = 340;
            o.Self.Unit.Health = hp * 600;
            o.Self.Summoners[0].Name = "SummonerSmite";
            o.Self.Summoners[0].Ready = smite;
            foreach (var s in o.Self.Spells) s.Rank = 0;
            o.Camps.Add(new CampView { Index = 1, Position = new Position2(-2000, -6000), Own = true });
            o.Camps.Add(new CampView { Index = 2, Position = new Position2(2000, -3000), Own = true });
            return Run(new UtilityBrain(0, NoHand), o).First(a => a.Kind == BrainActionKind.Move).Point;
        }
        TestAssert.True(Opening("MonkeyKing").Z < -5500, "Wukong opens at his blue with Smite");
        TestAssert.True(Opening("MonkeyKing", smite: false).Z > -3500, "not without Smite");
        TestAssert.True(Opening("Elise").Z > -3500, "Elise opens at her wolves");
    }
}
