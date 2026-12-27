using Amberline.Core;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

/// <summary>1.0.0.150 (23 December 2026): what a team of three does with a won fight on the Twisted Treeline (BotTuning.TreelineWins).</summary>
public static partial class BrainChecks
{
    private static readonly BotTuning Lingers = BotTuning.Normal with { TreelineWins = false };

    /// <summary>
    /// Two lanes 6000 apart, a turret of theirs at 7000 on each and three healthy ones of ours at <paramref name="x"/> between them; <paramref name="dead"/> of
    /// their three dead, the first of them back in <paramref name="back"/> seconds.
    /// </summary>
    private static Observation Three(int dead, double x = 5000, double back = 30.0, double top = 1300, double bottom = 1300)
    {
        var o = Rift(hp: 1.0, at: x);
        o.Map = GameMaps.TwistedTreeline2012;
        o.Time = 1500.0;
        o.Lanes.Clear();
        o.SideLanes[0] = [new(0, 3000), new(10000, 3000)];
        o.SideLanes[2] = [new(0, -3000), new(10000, -3000)];
        o.Self.Unit.Position = new Position2(x, 0);
        o.Allies.Add(Ally(2, x, 100));
        o.Allies.Add(Ally(3, x, -100));
        foreach (var u in o.Allies.Append(o.Self.Unit)) (u.AttackDamage, u.MoveSpeed, u.Health, u.MaxHealth) = (220, 340, 4000, 4000);
        foreach (var (id, lane, z, health) in new[] { (901u, 0, 3000.0, top), (902u, 2, -3000.0, bottom) })
        {
            var turret = Turret(id, Team.Chaos, 7000);
            (turret.Position, turret.RoleLane, turret.Visible, turret.Health) = (new Position2(7000, z), lane, true, health);
            o.Structures.Add(turret);
        }
        for (var i = 0; i < dead; i++)
        {
            o.DeadEnemies.Add((uint)(77 + i));
            o.EnemyRespawns[(uint)(77 + i)] = back + i;
        }
        o.EnemiesDead = dead;
        return o;
    }

    [Check("brain.150-a-team-of-three-knows-a-won-fight")]
    public static void ATeamOfThreeKnowsAWonFight()
    {
        TestAssert.True(Weighed(Three(2), BotTuning.Normal).Rout, "three against one");
        TestAssert.False(Weighed(Three(1), BotTuning.Normal).Rout, "three against two is no rout");
        TestAssert.False(Weighed(Three(0), BotTuning.Normal).Rout, "nor is an even fight");
        TestAssert.False(Weighed(Three(2), Lingers).Rout, "not without the rule");
        var two = Three(2);
        two.Allies[0].Dead = true;
        TestAssert.True(Weighed(two, BotTuning.Normal).Rout, "two against one is");
    }

    [Check("brain.150-three-do-not-shop-in-a-won-fight")]
    public static void ThreeDoNotShopInAWonFight()
    {
        static string After(BotTuning tuning)
        {
            var o = Three(2, 3200);
            o.Shop = new FakeShop { Recommended = [3157, 3135] };
            o.Self.Gold = 5000;
            o.Mind = Weighed(o, tuning);
            var brain = new UtilityBrain(0, NoHand with { TreelineWins = tuning.TreelineWins });
            Run(brain, o);
            return brain.Task;
        }
        TestAssert.True(After(BotTuning.Normal) is not ("recall" or "to-recall"), "it goes on with its team");
        TestAssert.Equal("recall", After(Lingers), "without the rule it goes home to spend its gold");
    }

    [Check("brain.150-three-take-what-falls-in-the-window")]
    public static void ThreeTakeWhatFallsInTheWindow()
    {
        // With one of theirs dead it is on its way to the bottom turret. That one takes longer than he is away, the top one does not.
        static uint Then(BotTuning tuning)
        {
            var before = Three(0);
            before.Time -= 1.5;
            before.Enemies.Add(Hero(77, 9900, health: 600));
            var mind = Weighed(before, tuning);
            mind.See(Three(1, back: 60.0, top: 9000, bottom: 1300));
            TestAssert.Equal(902u, mind.OrdersOf(Me).Target, "first the bottom one");
            var o = Three(1, back: 23.0, top: 1600, bottom: 2100);
            o.Time += 1.5;
            mind.See(o);
            TestAssert.True(mind.Window is > 21.0 and < 25.0, $"he is back in {mind.Window:0} s");
            return mind.OrdersOf(Me).Target;
        }
        TestAssert.Equal(901u, Then(BotTuning.Normal), "the one that falls in time");
        TestAssert.Equal(902u, Then(Lingers), "without the rule it keeps to the one that does not");
    }

    private static readonly BotTuning Holds = BotTuning.Normal with { TreelineHolds = true };

    /// <summary>The team goes for the bottom turret, one of theirs dead; then what it sees a second and a half later.</summary>
    private static TeamMind Begun(BotTuning tuning, Observation then)
    {
        var before = Three(1, back: 60.0, top: 9000, bottom: 1300);
        var mind = Weighed(before, tuning);
        TestAssert.Equal(902u, mind.OrdersOf(Me).Target, "first the bottom one");
        then.Time = before.Time + 1.5;
        mind.See(then);
        return mind;
    }

    [Check("brain.150-three-keep-to-the-turret-they-have-begun")]
    public static void ThreeKeepToTheTurretTheyHaveBegun()
    {
        // The other lane's turret now falls a little sooner: no reason to turn round.
        static uint Then(BotTuning tuning, double top) => Begun(tuning, Three(1, back: 60.0, top: top, bottom: 2500)).OrdersOf(Me).Target;
        TestAssert.Equal(902u, Then(Holds, 100), "they go on");
        TestAssert.Equal(901u, Then(BotTuning.Normal, 100), "without the rule they turn to the other lane");
        var gone = Three(1, back: 60.0, top: 1300);
        gone.Structures.RemoveAll(s => s.Id == 902u);
        TestAssert.Equal(901u, Begun(Holds, gone).OrdersOf(Me).Target, "once it has fallen they take the other");
    }

    [Check("brain.150-three-keep-to-it-against-three")]
    public static void ThreeKeepToItAgainstThree()
    {
        // Theirs is back: no reason to turn round either.
        static uint Then(BotTuning tuning) => Begun(tuning, Three(0, top: 100, bottom: 2500)).OrdersOf(Me).Target;
        TestAssert.Equal(902u, Then(Holds), "they go on");
        TestAssert.Equal(901u, Then(BotTuning.Normal), "without the rule they turn to the other lane");
    }

    [Check("brain.150-three-do-not-turn-for-one-who-comes-too-late")]
    public static void ThreeDoNotTurnForOneWhoComesTooLate()
    {
        // Two strong ones come into sight at the far end, who would be at the turret well after the three.
        static TeamMind.Errand Then(BotTuning tuning, double foes)
        {
            var o = Three(1, back: 60.0, top: 9000, bottom: 2500);
            foreach (var id in new[] { 78u, 79u })
            {
                var foe = Hero(id, foes, health: 6000);
                (foe.AttackDamage, foe.MaxHealth, foe.MoveSpeed) = (500, 6000, 340);
                o.Enemies.Add(foe);
            }
            return Begun(tuning, o).OrdersOf(Me).Kind;
        }
        TestAssert.Equal(TeamMind.Errand.Press, Then(Holds, 13500), "they go on");
        TestAssert.True(Then(BotTuning.Normal, 13500) != TeamMind.Errand.Press, "without the rule they give it up");
        TestAssert.True(Then(Holds, 7500) != TeamMind.Errand.Press, "for two who stand there they do turn");
    }

    [Check("brain.150-a-team-of-three-is-bolder")]
    public static void ATeamOfThreeIsBolder()
    {
        var set = BotTuning.Load(null);
        foreach (var mode in new[] { "treeline", "oldtreeline" })
        {
            TestAssert.True(set["hard", mode].TeamLeave < BotTuning.Hard.TeamLeave && set["hard", mode].RetreatLow < BotTuning.Hard.RetreatLow, $"it stays in a fight longer ({mode})");
            TestAssert.False(set["hard", mode].TreelineHolds, $"it does not keep to what it has begun ({mode})");
            TestAssert.Equal(set["normal", "aram"], set["normal", mode], $"the other profiles play as they do elsewhere ({mode})");
        }
        TestAssert.Equal((BotTuning.Hard.TeamLeave, BotTuning.Hard.RetreatLow), (set["hard", "aram"].TeamLeave, set["hard", "aram"].RetreatLow), "nothing changes in aram");
        TestAssert.Equal((BotTuning.Hard.TeamLeave, BotTuning.Hard.RetreatLow), (set["hard", "rift"].TeamLeave, set["hard", "rift"].RetreatLow), "nor on the rift");
    }

    [Check("brain.150-three-record-their-decisions")]
    public static void ThreeRecordTheirDecisions()
    {
        // For games to learn from: the options are written down, and the record changes no order.
        TeamMind Seen(bool records, double lots)
        {
            var o = Three(1, back: 60.0, top: 9000, bottom: 1300);
            var mind = new TeamMind(Team.Order, null, BotTuning.Normal with { Lots = lots }) { Records = records, Draw = 5 };
            for (var i = 0; i < 45; i++, o.Time += 1.0) mind.See(o);
            return mind;
        }
        var kept = Seen(true, 0.0).ChoicesSoFar(1545.0);
        TestAssert.True(kept.Count > 0 && kept.All(row => row is { Drawn: false } && row.Options.Count >= 2 && row.Options.All(x => x.Length == TeamMind.OptionColumns.Count)), $"both turrets are told ({kept.Count})");
        TestAssert.Equal(0, Seen(false, 0.0).ChoicesSoFar(1545.0).Count, "nothing is kept in a match with people");
        TestAssert.Equal(Seen(false, 0.0).OrdersOf(Me), Seen(true, 0.0).OrdersOf(Me), "the record changes nothing");
        TestAssert.True(Seen(true, 1.0).ChoicesSoFar(1545.0).Any(row => row.Drawn), "a draw may take the rules' place");
    }

    [Check("brain.150-the-duels-of-the-other-maps")]
    public static void TheDuelsOfTheOtherMaps()
    {
        // tools/selfplay/maps.json: one side is exactly what plays online, the other the same without what the Rift's hard bots left behind.
        static string Told(BotTuning tuning) => System.Text.Json.JsonSerializer.Serialize(tuning);
        var set = BotTuning.Load(WorkspaceFiles.Find(Path.Combine("tools", "selfplay", "maps.json")));
        TestAssert.True(set.Error is null, $"it loads ({set.Error})");
        foreach (var mode in new[] { "treeline", "oldtreeline", "aram", "dominion" })
        {
            var online = set["hard", mode];
            var before = mode == "oldtreeline" ? "online-treeline" : $"online-{mode}";
            TestAssert.Equal(Told(online with { Name = before }), Told(set[before, mode]), $"online ({mode})");
            TestAssert.Equal(Told(online with { Name = $"new-{mode}", Gen1 = false, Emboldens = false, FairEyes = true, DodgeReaction = 0.2, TreelineHolds = mode == "oldtreeline" }),
                Told(set[$"new-{mode}", mode]), $"new ({mode})");
        }
    }
}
