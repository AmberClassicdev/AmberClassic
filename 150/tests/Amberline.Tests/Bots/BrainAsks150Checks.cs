using Amberline.Core;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

/// <summary>
/// 1.0.0.150 (owner, 22 December 2026: "that the players' pings and chat commands no longer make them do nonsense"): what a person's ping or
/// chat line makes the bots of the team do, and what they answer.
/// </summary>
public static partial class BrainChecks
{
    private const uint Person = 65, OtherPerson = 66;

    [Check("brain.asks-chat-is-read-by-words")]
    public static void AsksChatIsReadByWords()
    {
        void Reads(string line, AskKind kind, int lane)
        {
            var read = AskReader.Read(line);
            TestAssert.True(read == (kind, lane), $"\"{line}\": {kind} {lane}, read {read?.Kind.ToString() ?? "nothing"} {read?.Lane}");
        }
        Reads("push top", AskKind.Push, 0);
        Reads("group mid", AskKind.Push, 1);
        Reads("go bot", AskKind.Push, 2);
        Reads("poussez en bas", AskKind.Push, 2);
        Reads("def top pls", AskKind.Defend, 0);
        Reads("Défendez mid !", AskKind.Defend, 1);
        Reads("they push mid", AskKind.Defend, 1);
        Reads("drag now", AskKind.Dragon, -1);
        Reads("nash", AskKind.Baron, -1);
        Reads("help", AskKind.Come, -1);
        Reads("i need help top", AskKind.Come, 0);
        Reads("back", AskKind.Careful, -1);
        Reads("go back", AskKind.Careful, -1);
        Reads("reculez", AskKind.Careful, -1);
        // "stop" holds the letters of "top"; what is not wanted is not an order for it.
        Reads("stop push", AskKind.Stop, -1);
        Reads("don't push mid", AskKind.Stop, 1);
        Reads("stop", AskKind.Stop, -1);
        Reads("no baron", AskKind.Stop, -1);
        foreach (var line in new[] { "gg wp", "i go top", "je vais bot", "im going mid", "why push top?", "stupid bot", "nice push", "they are bot", "top", "no", "back to lane",
                     "i'm back", "lol the bots always push top and die there every game", "go", "mid ss" })
            TestAssert.True(AskReader.Read(line) is null, $"\"{line}\" asks for nothing, read {AskReader.Read(line)}");
    }

    /// <summary><see cref="AfterLanes"/> with a person in the team, and what they ask at once.</summary>
    private static (TeamMind Mind, Observation O) Asked(Action<Observation>? change, params Ask[] asks)
    {
        var o = AfterLanes();
        var person = Ally(Person, 4800, 0);
        person.Player = true;
        o.Allies.Add(person);
        o.EnemyFountain = new Position2(10500, 0);
        change?.Invoke(o);
        var mind = new TeamMind(Team.Order, null);
        mind.See(o);
        foreach (var ask in asks) mind.Hear(ask);
        Later(mind, o, 1.1);
        return (mind, o);
    }

    private static void Later(TeamMind mind, Observation o, double seconds)
    {
        for (var until = o.Time + seconds; o.Time < until;)
        {
            o.Time += 0.55;
            mind.See(o);
        }
    }

    private static int Going(TeamMind mind) => new uint[] { Me, 60, 61, 62 }.Count(id => mind.OrdersOf(id).Why == "asked");
    private static string Answers(TeamMind mind) => string.Join(" | ", mind.TakeAnswers().Select(a => a.English));
    private static Ask Ping(double x, double z, uint from = Person) => new(AskKind.Come, from, At: new Position2(x, z), Ping: true);

    /// <summary>Theirs in sight round a point: whole, and as strong as ours or stronger.</summary>
    private static void Foes(Observation o, int count, double x, double z = 0.0, double health = 1500, double damage = 90)
    {
        for (var i = 0; i < count; i++)
        {
            var foe = Hero((uint)(77 + i), x + 60 * i, health);
            (foe.MaxHealth, foe.AttackDamage, foe.Position) = (Math.Max(600, health), damage, new Position2(x + 60 * i, z));
            o.Enemies.Add(foe);
        }
    }

    [Check("brain.asks-a-reasonable-push-is-followed-and-ends")]
    public static void AsksAReasonablePushIsFollowed()
    {
        var (mind, o) = Asked(null, new Ask(AskKind.Push, Person, 0));
        TestAssert.True(Going(mind) >= 3, $"push top, nobody in sight: they go ({Going(mind)})");
        TestAssert.True(new uint[] { Me, 60, 61, 62 }.Where(id => mind.OrdersOf(id).Why == "asked").All(id => mind.OrdersOf(id).Lane == 0), "to the top lane");
        TestAssert.Equal("ok, going top", Answers(mind), "one of them says so, once");
        // The brain walks the lane its mind gives it: the ask went through the whole way.
        o.Mind = mind;
        var bot = new UtilityBrain(0, NoHand with { Teamwork = 1.0 });
        Run(bot, o);
        TestAssert.Equal(0, o.LaneId, "the bot takes the asked lane");
        Later(mind, o, 20.0);
        TestAssert.True(Going(mind) >= 3, "still on it after 20 s");
        Later(mind, o, 45.0);
        TestAssert.Equal(0, Going(mind), "and not for ever");
        TestAssert.Equal("", Answers(mind), "no more lines");
        // Called off, it ends at once.
        var (off, _) = Asked(null, new Ask(AskKind.Push, Person, 0));
        off.Hear(new Ask(AskKind.Stop, Person));
        var again = Asked(null).O;
        again.Time = 1010.0;
        off.See(again);
        TestAssert.Equal(0, Going(off), "stop");
    }

    [Check("brain.asks-a-suicide-is-refused")]
    public static void AsksASuicideIsRefused()
    {
        // Five of them stand at the turret they are sent to.
        var (mind, o) = Asked(o => Foes(o, 5, 7300, 2000 * 1.0), new Ask(AskKind.Push, Person, 0));
        TestAssert.Equal(0, Going(mind), "nobody goes");
        TestAssert.True(Answers(mind).StartsWith("Too many", StringComparison.Ordinal), "and says why");
        for (var i = 0; i < 10; i++) { mind.Hear(new Ask(AskKind.Push, Person, 0)); Later(mind, o, 0.6); }
        TestAssert.Equal(0, Going(mind), "asked ten times over, still not");
        TestAssert.Equal("", Answers(mind), "without an answer each time");
        // Their fountain, and an empty place in their half with nobody there.
        TestAssert.Equal(0, Going(Asked(null, Ping(10300, 0)).Mind), "a ping in their fountain");
        TestAssert.Equal(0, Going(Asked(null, Ping(6500, 1000)).Mind), "a ping on nothing, deep on their side");
        // Baron before it is there.
        var (early, _) = Asked(o => { o.BaronCamp = 12; o.Camps.Add(new CampView { Index = 12, Position = new Position2(5000, 900), DownUntil = 1200.0, Monsters = [Beast(8000, 200)] }); },
            new Ask(AskKind.Baron, Person));
        TestAssert.Equal(0, Going(early), "no Baron to go for");
        TestAssert.Equal("Baron isn't up", Answers(early), "they say it");
    }

    private static CampMonster Beast(double health, double damage) => new(health, damage, 20.0, 1.0);

    [Check("brain.asks-a-ping-brings-one-to-look-and-enough-to-a-fight")]
    public static void AsksAPingBringsAsManyAsItTakes()
    {
        var (look, o) = Asked(null, Ping(3500, 900));
        TestAssert.Equal(1, Going(look), "an empty place on their side: one goes to look");
        TestAssert.Equal("omw", Answers(look), "omw");
        var one = new uint[] { Me, 60, 61, 62 }.First(id => look.OrdersOf(id).Why == "asked");
        TestAssert.Equal(TeamMind.Errand.Come, look.OrdersOf(one).Kind, "it walks there");
        (one == Me ? o.Self.Unit : o.Allies.First(a => a.Id == one)).Position = new Position2(3500, 800);
        Later(look, o, 5.0);
        TestAssert.Equal(0, Going(look), "there is nothing there: it goes back to its game");
        // The bot itself walks to it.
        var (call, there) = Asked(o => { foreach (var a in o.Allies) a.Position = new Position2(1000, 0); }, Ping(4400, 1000));
        there.Mind = call;
        var bot = new UtilityBrain(0, NoHand with { Teamwork = 1.0 });
        Run(bot, there);
        TestAssert.Equal("ping", bot.Task, "answers the ping");
        // Two hurt enemies by the person: enough of them come to win it.
        var (fight, _) = Asked(o => { Foes(o, 2, 3400, 1500, health: 300, damage: 50); o.Allies.First(a => a.Player).Position = new Position2(3300, 1500); }, Ping(3400, 1500));
        TestAssert.True(Going(fight) is >= 1 and <= 3, $"to two of them, not the whole team ({Going(fight)})");
    }

    [Check("brain.asks-noise-is-ignored")]
    public static void AsksNoiseIsIgnored()
    {
        // Ten pings all over the map in five seconds: whoever set off at the first is the only one who moves.
        var (mind, o) = Asked(null);
        var most = 0;
        for (var i = 0; i < 10; i++)
        {
            mind.Hear(Ping(1000 + 700 * (i * 7 % 9), i % 2 == 0 ? 1500 : -1500));
            Later(mind, o, 0.5);
            most = Math.Max(most, Going(mind));
        }
        TestAssert.True(most <= 1, $"no more than one bot for a burst of pings ({most})");
        // The same place ten times: one ask.
        var (same, _) = Asked(null, Enumerable.Range(0, 10).Select(_ => Ping(3500, 900)).ToArray());
        TestAssert.Equal(1, Going(same), "ten pings on one place are one ask");
        TestAssert.Equal("omw", Answers(same), "and one answer");
    }

    [Check("brain.asks-at-odds")]
    public static void AsksAtOdds()
    {
        // One person changes their mind at once: the first is kept.
        var (mind, o) = Asked(null, new Ask(AskKind.Push, Person, 0));
        TestAssert.Equal("ok, going top", Answers(mind), "top");
        mind.Hear(new Ask(AskKind.Push, Person, 2));
        Later(mind, o, 1.1);
        TestAssert.True(new uint[] { Me, 60, 61, 62 }.All(id => mind.OrdersOf(id) is not { Why: "asked", Lane: 2 }), "not bot a second later");
        TestAssert.Equal("One thing at a time, top first", Answers(mind), "said once");
        // Another person asks for the opposite: what is begun is finished first.
        Later(mind, o, 25.0);
        mind.Hear(new Ask(AskKind.Push, OtherPerson, 2));
        Later(mind, o, 1.1);
        TestAssert.True(mind.OrdersOf(60).Lane != 2 || mind.OrdersOf(60).Why != "asked", "two persons at odds");
        // The same person, after a while: they may.
        Later(mind, o, 1.0);
        var (later, at) = Asked(null, new Ask(AskKind.Push, Person, 0));
        Later(later, at, 25.0);
        later.Hear(new Ask(AskKind.Push, Person, 2));
        Later(later, at, 1.1);
        TestAssert.True(Going(later) >= 3 && mind is not null && new uint[] { Me, 60, 61, 62 }.Any(id => later.OrdersOf(id) is { Why: "asked", Lane: 2 }), "a new call 25 s later is followed");
    }

    [Check("brain.asks-nothing-breaks-a-fight-or-the-end")]
    public static void AsksNothingBreaksAFight()
    {
        // Four on a hurt one, all in: "push bot" waits.
        var (mind, _) = Asked(o => o.Enemies.Add(Hero(77, 5600, health: 300)), new Ask(AskKind.Push, Person, 2));
        TestAssert.Equal(TeamMind.Stance.Engage, mind.FightOf(Me).Stance, "they are in it");
        TestAssert.Equal(0, Going(mind), "nobody leaves it");
        TestAssert.Equal("Can't, we're in a fight", Answers(mind), "and say so");
        // The fall back ping: a fight on even terms is left, one that is won is not.
        var (won, wonAt) = Asked(o => o.Enemies.Add(Hero(77, 5600, health: 300)), new Ask(AskKind.Careful, Person, At: new Position2(5500, 0), Ping: true));
        TestAssert.True(won.Warned(new Position2(5000, 0), wonAt.Time), "heard");
        TestAssert.Equal(0, Going(won), "a fall back ping brings nobody");
        wonAt.Mind = won;
        var bot = new UtilityBrain(0, NoHand with { Teamwork = 1.0 });
        Run(bot, wonAt);
        TestAssert.True(bot.Task != "retreat", $"a hurt one alone against four is finished ({bot.Task})");
        // Called back every second, they are not kept from playing.
        for (var i = 0; i < 8; i++) { won.Hear(new Ask(AskKind.Careful, Person, At: new Position2(5500, 0), Ping: true)); Later(won, wonAt, 1.0); }
        TestAssert.False(won.Warned(new Position2(5000, 0), wonAt.Time), "a second call to fall back so soon is not heard");
    }

    [Check("brain.team-voice")]
    public static void TeamVoiceSpeaksSeldom()
    {
        TestAssert.Equal(TeamVoice.Rank.Never, TeamVoice.RankOf("focus-77", minded: true, personNear: true), "no Focus line");
        TestAssert.Equal(TeamVoice.Rank.Never, TeamVoice.RankOf("plan-defend-1", minded: true, personNear: true), "the plan is told by the mind, not by each bot");
        TestAssert.Equal(TeamVoice.Rank.Never, TeamVoice.RankOf("flash-77", minded: true, personNear: false), "no Flash call to someone at the other end of the map");
        var voice = new TeamVoice();
        TestAssert.True(voice.Lets(TeamVoice.Rank.Plan, "plan-pushtop", "Push top together", 1, 100.0, fighting: false), "the plan");
        TestAssert.False(voice.Lets(TeamVoice.Rank.Plan, "plan-holdbot", "Defending bot", 2, 105.0, fighting: false), "not another five seconds later");
        TestAssert.True(voice.Lets(TeamVoice.Rank.Plan, "plan-holdbot", "Defending bot", 2, 121.0, fighting: false), "one that lasts is told later");
        TestAssert.False(voice.Lets(TeamVoice.Rank.Fact, "flash-77", "Annie no flash", 2, 130.0, fighting: true), "no fact in a fight");
        TestAssert.True(voice.Waiting(136.0, fighting: false) is { Text: "Annie no flash" }, "it is told once it is over");
        TestAssert.False(voice.Lets(TeamVoice.Rank.Fact, "mia-78", "Ashe missing", 2, 150.0, fighting: false), "one fact in half a minute");
        TestAssert.True(voice.Lets(TeamVoice.Rank.Answer, "order-Push", "omw", 2, 151.0, fighting: true), "a person is always answered");
    }

    /// <summary>Owner, 22 December 2026: "the Heimerdinger bot says gg for nothing": it had killed him, and "gg" was one of a calm bot's two lines for it.</summary>
    [Check("brain.small-talk-fits-the-moment")]
    public static void SmallTalkFitsTheMoment()
    {
        HashSet<string> All(string kind) => Enumerable.Range(0, 3).SelectMany(seed => new[] { "en", "fr" }.SelectMany(chat => Enumerable.Range(0, 12)
            .Select(turn => new UtilityBrain((uint)seed, NoHand with { Chat = chat }).Line(kind, turn)))).OfType<string>().ToHashSet();
        TestAssert.True(All("taunt") is { Count: > 6 } kills && kills.All(line => !line.Contains("gg", StringComparison.Ordinal)), $"a kill is no gg ({string.Join(", ", All("taunt"))})");
        TestAssert.True(All("taunt").All(line => line is not ("close one" or "almost had me" or "c'etait serre")), "nor a close one by itself");
        TestAssert.True(All("taunt-close").Contains("close one") && All("taunt-close").All(line => !line.Contains("gg", StringComparison.Ordinal)), "it is, nearly dead");
        TestAssert.Equal("taunt", BrainSeats.TauntOf(0.8), "a kill in good health");
        TestAssert.Equal("taunt-close", BrainSeats.TauntOf(0.15), "a kill at 15% health");
        TestAssert.True(All("gg").All(line => line is not ("gg, next time" or "gg, fun game" or "gg, bien joue")), "the game is not over yet");
        foreach (var line in new[] { "gg", "GG", "ggwp", "gg wp", "good game all", "gggg" }) TestAssert.Equal("gg", BrainSeats.AnswerTo(line), line);
        foreach (var line in new[] { "gj", "nice!", "wp heimer", "bien joué" }) TestAssert.Equal("thanks", BrainSeats.AnswerTo(line), line);
        foreach (var line in new[] { "nice try", "buggy", "nicely", "bigger wave top", "omg" }) TestAssert.True(BrainSeats.AnswerTo(line) is null, line);
    }
}
