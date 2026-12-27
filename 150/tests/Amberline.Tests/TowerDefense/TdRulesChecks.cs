using Amberline.Simulation.Maps.TowerDefense.Rules;

namespace Amberline.Tests;

/// <summary>The Tower Defense rules (TowerDefense/Rules), without the engine.</summary>
public static class TdRulesChecks
{
    private static TdMatch Started(TdMode mode = TdMode.Coop, int players = 1, TdDifficulty? difficulty = null)
    {
        var match = new TdMatch(mode, difficulty ?? TdDifficulty.Normal, players);
        match.Tick(TdBalance.PreparationSeconds);
        return match;
    }

    private static TdSpawnOrder[] Spawns(TdMatch match) => match.TakeOrders().OfType<TdSpawnOrder>().ToArray();

    /// <summary>Plays with every enemy killed as it appears, up to the given wave's start.</summary>
    private static void KillUntilWave(TdMatch match, int wave)
    {
        while (match.State == TdMatchState.Playing && match.Wave < wave)
        {
            match.Tick(0.5);
            foreach (var spawn in Spawns(match))
                match.EnemyKilled(spawn.Enemy);
        }
    }

    [Check("td.rules.waves-share-their-health-and-purse")]
    public static void WavesShareTheirBudget()
    {
        foreach (var difficulty in TdDifficulty.All)
        foreach (int players in new[] { 1, 3, 5 })
        {
            for (int wave = 1; wave <= difficulty.Waves + 15; wave++)
            {
                string name = $"{difficulty.Id} wave {wave} for {players}";
                var plan = TdWaves.Plan(wave, difficulty, players);
                double health = TdBalance.WaveHealth(wave, difficulty, players);
                TestAssert.Near(health, plan.Sum(spawn => spawn.Health / spawn.Kind.HealthFactor), health * 1e-9, name + " health");
                TestAssert.Near(TdBalance.Purse(wave) * (1 - TdBalance.WaveBonusShare), plan.Sum(spawn => spawn.Bounty), 1e-6, name + " gold");
                TestAssert.True(plan[^1].At < TdBalance.SecondsUntilNext(wave) - 10, name + " ends too late");
                TestAssert.Equal(TdBalance.IsBossWave(wave) ? 1 : 0, plan.Count(spawn => spawn.Kind.Is(TdTraits.Boss)), name + " bosses");
            }

            TestAssert.Equal(TdEnemyKinds.BossTitan, TdWaves.BossOf(difficulty.Waves, difficulty));
        }
    }

    [Check("td.rules.gold-before-a-wave-is-the-sum-of-the-purses")]
    public static void GoldBeforeIsTheSum()
    {
        double sum = TdBalance.StartingGold;
        for (int wave = 1; wave <= 80; wave++)
        {
            TestAssert.Near(sum, TdBalance.GoldBefore(wave), 1e-6, $"wave {wave}");
            sum += TdBalance.Purse(wave);
        }
    }

    [Check("td.rules.coop-victory-then-endless")]
    public static void VictoryThenEndless()
    {
        var match = Started(players: 2, difficulty: TdDifficulty.Easy);
        KillUntilWave(match, 21);
        TestAssert.Equal(TdMatchState.Won, match.State);
        TestAssert.Equal(20, match.Wave);
        TestAssert.Equal(100, match.Lives(0));
        TestAssert.False(match.TryGive(0, 1, 1), "nothing moves on a finished match");
        TestAssert.True(match.ContinueEndless());
        KillUntilWave(match, 32);
        TestAssert.Equal(32, match.Wave);
        TestAssert.Equal(TdMatchState.Playing, match.State);
    }

    [Check("td.rules.gold-kill-interest-gift")]
    public static void Gold()
    {
        var purses = new TdPurses(2);
        var match = new TdMatch(TdMode.Coop, TdDifficulty.Normal, 2, gold: purses);
        TestAssert.Near(650, match.Gold(0), 1e-6);
        purses.Change(0, -600, TdGoldReason.Send);
        TestAssert.False(match.TryGive(0, 1, 51), "more than it has");
        TestAssert.True(match.TryGive(1, 0, 150));
        TestAssert.False(match.TryGive(0, 0, 1));
        TestAssert.Near(200, match.Gold(0), 1e-6);
        TestAssert.Near(500, match.Gold(1), 1e-6);
        // Wave 1: purse 110, bonus 33, interest 5 % of 200 = 10 for one and capped at 22 for the other.
        match.Tick(TdBalance.PreparationSeconds);
        TestAssert.Near(200 + 10 + 33, match.Gold(0), 1e-6);
        TestAssert.Near(500 + 22 + 33, match.Gold(1), 1e-6);
        // The wave's enemies pay the other 77 to both.
        for (int step = 0; step < 60; step++)
        {
            match.Tick(0.5);
            foreach (var spawn in Spawns(match))
                TestAssert.True(match.EnemyKilled(spawn.Enemy));
        }

        TestAssert.Equal(1, match.Wave);
        TestAssert.Near(243 + 77, match.Gold(0), 1e-6);
        TestAssert.Near(555 + 77, match.Gold(1), 1e-6);
    }

    [Check("td.rules.two-lanes-share-a-wave")]
    public static void TwoLanes()
    {
        foreach (int wave in new[] { 1, 7, 10, 20, 40 })
        {
            var one = TdWaves.Plan(wave, TdDifficulty.Normal, 4);
            var two = TdWaves.Plan(wave, TdDifficulty.Normal, 4, 2);
            double health = one.Sum(spawn => spawn.Health);
            TestAssert.Near(health, two.Sum(spawn => spawn.Health), health * 1e-9, $"wave {wave}");
            TestAssert.Near(0.5, two.Where(spawn => spawn.Lane == 1).Sum(spawn => spawn.Health) / health, 0.06, $"wave {wave}'s right lane");
            TestAssert.Equal(one.Where(spawn => spawn.Kind.Is(TdTraits.Boss)).Sum(spawn => spawn.Lives),
                two.Where(spawn => spawn.Kind.Is(TdTraits.Boss)).Sum(spawn => spawn.Lives));
        }

        var alone = new TdMatch(TdMode.Coop, TdDifficulty.Normal, 1, lanes: 2);
        alone.Tick(TdBalance.PreparationSeconds + 30);
        TestAssert.True(Spawns(alone).All(spawn => spawn.Lane == 0), "one player has one lane");
    }

    [Check("td.rules.waves-end-once-in-order")]
    public static void WavesEndInOrder()
    {
        // Wave 1 stays alive while 2 and 3 are killed at once; then its last enemy falls.
        var match = new TdMatch(TdMode.Coop, TdDifficulty.Normal, 1);
        var held = new List<int>();
        var ended = new List<int>();
        void Step()
        {
            match.Tick(0.5);
            foreach (var order in match.TakeOrders())
            {
                if (order is TdWaveEnded end)
                    ended.Add(end.Wave);
                else if (order is TdSpawnOrder spawn && match.Wave == 1)
                    held.Add(spawn.Enemy);
                else if (order is TdSpawnOrder other)
                    match.EnemyKilled(other.Enemy);
            }
        }

        while (match.Time < TdBalance.PreparationSeconds + 2 * TdBalance.WaveSeconds + 30)
            Step();
        TestAssert.Equal(3, match.Wave);
        TestAssert.Equal(0, ended.Count);
        foreach (int enemy in held)
            match.EnemyKilled(enemy);
        Step();
        TestAssert.Equal<IEnumerable<int>>(new[] { 1, 2, 3 }, ended);
        KillUntilWave(match, 4);
        TestAssert.Equal(4, match.Wave);
    }

    [Check("td.rules.early-call")]
    public static void EarlyCall()
    {
        var match = new TdMatch(TdMode.Coop, TdDifficulty.Normal, 1);
        TestAssert.True(match.TryCallWave());
        TestAssert.Equal(1, match.Wave);
        // floor(110 x 0.15) = 16, then the interest on 666 capped at 22, and the bonus 33.
        TestAssert.Near(650 + 16 + 22 + 33, match.Gold(0), 1e-6);
        TestAssert.False(match.TryCallWave(), "the wave has not fully appeared");
        match.Tick(20);
        TestAssert.True(match.TryCallWave());
        TestAssert.Equal(2, match.Wave);
        TestAssert.False(Started(TdMode.Duel, 2).TryCallWave(), "a duel's fields share the clock");
    }

    [Check("td.rules.carrier-leaks-and-releases")]
    public static void Carrier()
    {
        var match = Started();
        KillUntilWave(match, 17);
        int seen = 0;
        while (seen < 2)
        {
            match.Tick(0.5);
            foreach (var spawn in Spawns(match))
            {
                if (spawn.Kind.Id != TdEnemyKinds.Carrier)
                {
                    match.EnemyKilled(spawn.Enemy);
                }
                else if (seen++ == 0)
                {
                    TestAssert.True(match.EnemyKilled(spawn.Enemy));
                    TestAssert.False(match.EnemyKilled(spawn.Enemy), "a death told twice pays once");
                    var cargo = Spawns(match);
                    TestAssert.Equal(5, cargo.Length);
                    TestAssert.True(cargo.All(each => each.Parent == spawn.Enemy && each.Kind.Id == TdEnemyKinds.Swarmling));
                    TestAssert.Near(spawn.Health * 1.5, cargo.Sum(each => each.Health), 5, "the cargo's health is 0.6 for the carrier's 0.4");
                    foreach (var each in cargo)
                        match.EnemyKilled(each.Enemy);
                }
                else
                {
                    int before = match.Lives(0);
                    match.EnemyLeaked(spawn.Enemy);
                    TestAssert.Equal(before - 7, match.Lives(0), "a carrier and the five it holds");
                }
            }
        }
    }

    [Check("td.rules.boss-phases")]
    public static void BossPhases()
    {
        var match = Started();
        KillUntilWave(match, 19);
        TdSpawnOrder? boss = null;
        while (boss is null)
        {
            match.Tick(0.5);
            foreach (var spawn in Spawns(match))
            {
                if (spawn.Kind.Is(TdTraits.Boss))
                    boss = spawn;
                else
                    match.EnemyKilled(spawn.Enemy);
            }
        }

        TestAssert.Equal(TdEnemyKinds.BossBroodmother, boss.Kind.Id);
        match.EnemyHealth(boss.Enemy, 0.8);
        TestAssert.Equal(0, match.TakeOrders().Count);
        // One great hit passes two phases; each happens once.
        match.EnemyHealth(boss.Enemy, 0.45);
        match.EnemyHealth(boss.Enemy, 0.45);
        var orders = match.TakeOrders();
        TestAssert.Equal(2, orders.OfType<TdBossPhaseOrder>().Count());
        TestAssert.Equal(14, orders.OfType<TdSpawnOrder>().Count(spawn => spawn.Parent == boss.Enemy));
    }

    [Check("td.rules.extreme-has-one-life")]
    public static void ExtremeEndsOnALeak()
    {
        var match = Started(difficulty: TdDifficulty.Extreme);
        match.EnemyLeaked(Spawns(match)[0].Enemy);
        TestAssert.Equal(TdMatchState.Over, match.State);
        TestAssert.Equal<int?>(null, match.TakeOrders().OfType<TdMatchEnded>().Single().Winner);
    }

    [Check("td.rules.duel-sends-and-winner")]
    public static void Duel()
    {
        TestAssert.Throws<ArgumentOutOfRangeException>(() => _ = new TdMatch(TdMode.Duel, TdDifficulty.Normal, 1));
        var match = Started(TdMode.Duel, 2);
        TestAssert.False(match.TrySend(0, "send_grunts"), "opens on wave 2");
        KillUntilWave(match, 2);
        Spawns(match);
        // Wave 2: purse 120, so 24 rounded to 25, and 10 % of it as income.
        double gold = match.Gold(0);
        for (int bought = 0; bought < 3; bought++)
            TestAssert.True(match.TrySend(0, "send_grunts"));
        TestAssert.False(match.TrySend(0, "send_grunts"), "three per wave");
        TestAssert.Near(gold - 75, match.Gold(0), 1e-6);
        TestAssert.Equal(6, match.Income(0));
        match.Tick(10);
        var sent = Spawns(match).Where(spawn => spawn.Sent).ToArray();
        TestAssert.Equal(15, sent.Length);
        TestAssert.True(sent.All(spawn => spawn.Field == 1), "they walk the other field");
        // Leaks until a field falls: the other wins.
        while (match.State == TdMatchState.Playing)
        {
            foreach (var spawn in sent)
            {
                if (spawn.Field == 1)
                    match.EnemyLeaked(spawn.Enemy);
                else
                    match.EnemyKilled(spawn.Enemy);
            }

            match.Tick(0.5);
            var orders = match.TakeOrders();
            if (orders.OfType<TdMatchEnded>().SingleOrDefault() is { } end)
                TestAssert.Equal<int?>(0, end.Winner);
            sent = orders.OfType<TdSpawnOrder>().ToArray();
        }

        TestAssert.Equal(TdMatchState.Over, match.State);
        TestAssert.Equal(0, match.Lives(1));
        TestAssert.Equal(75, match.Lives(0));
    }

    [Check("td.rules.one-wave-in-three-offers-a-bet")]
    public static void MutationsAreDrawn()
    {
        for (int seed = 0; seed < 200; seed++)
        {
            var game = new TdMutations(seed);
            TestAssert.True(Enumerable.Range(1, 10).All(wave => game.Of(wave) is null), "the first ten waves teach the enemies");
            for (int first = 11; first < 90; first += 10)
            {
                for (int block = 0; block < 3; block++)
                    TestAssert.Equal(1, Enumerable.Range(first + 3 * block, 3).Count(wave => game.Of(wave) is not null), $"seed {seed}, from {first + 3 * block}");
                TestAssert.True(game.Of(first + 9) is null, "never a boss");
            }

            var offered = Enumerable.Range(11, 60).Select(game.Of).OfType<TdMutation>().ToArray();
            TestAssert.Equal(5, offered.Take(5).Distinct().Count(), "every mutation once before one comes back");
            TestAssert.True(offered.SequenceEqual(Enumerable.Range(11, 60).Select(new TdMutations(seed).Of).OfType<TdMutation>()), "the same seed, the same game");
        }

        TestAssert.True(TdMutations.All.All(each => !(each.Name + each.Effect).Contains(',')), "the client cuts some lines at a comma");
        TestAssert.Equal("Recuperent 1.5 %", TdMutation.Plain("Récupèrent 1.5 %"));
    }

    /// <summary>Plays up to the offer of a bet, then to its wave; the spawns of that wave.</summary>
    private static (TdMutation Mutation, TdSpawnOrder[] Spawns, TdMatch Match) Bet(TdMode mode, int players, params bool[] answers)
    {
        var match = new TdMatch(mode, TdDifficulty.Normal, players, mutations: new TdMutations(7));
        TdMutationOffered? offer = null;
        while (offer is null)
        {
            match.Tick(0.5);
            foreach (var order in match.TakeOrders())
            {
                if (order is TdMutationOffered made)
                    offer = made;
                else if (order is TdSpawnOrder spawn)
                    match.EnemyKilled(spawn.Enemy);
            }
        }

        TestAssert.Equal(match.Wave + 1, offer.Wave);
        for (int player = 0; player < answers.Length; player++)
            match.AnswerMutation(player, answers[player]);
        List<TdSpawnOrder> spawns = [];
        while (match.Wave < offer.Wave || match.SecondsToNextWave > 5)
        {
            match.Tick(0.5);
            foreach (var spawn in Spawns(match))
            {
                if (match.Wave == offer.Wave)
                    spawns.Add(spawn);
                match.EnemyKilled(spawn.Enemy);
            }
        }

        return (offer.Mutation, [.. spawns], match);
    }

    [Check("td.rules.a-bet-changes-the-wave-and-its-gold")]
    public static void BetTaken()
    {
        var taken = Bet(TdMode.Coop, 1, true);
        var refused = Bet(TdMode.Coop, 1, false);
        var silent = Bet(TdMode.Coop, 1);
        TestAssert.True(taken.Spawns.Length > 0 && taken.Spawns.All(spawn => spawn.Mutation == taken.Mutation));
        foreach (var plain in new[] { refused, silent })
        {
            TestAssert.True(plain.Spawns.All(spawn => spawn.Mutation is null));
            TestAssert.Near(plain.Spawns.Sum(spawn => spawn.Bounty) * TdMutations.BountyFactor, taken.Spawns.Sum(spawn => spawn.Bounty), 1e-6);
            TestAssert.Near(plain.Spawns[0].Speed * taken.Mutation.SpeedFactor, taken.Spawns[0].Speed, 1e-6);
            TestAssert.Near(plain.Spawns.Sum(spawn => spawn.Health), taken.Spawns.Sum(spawn => spawn.Health), 1e-6);
        }

        TestAssert.False(silent.Match.AnswerMutation(0, true) && silent.Match.MutationOf(0, silent.Match.Wave) is not null, "too late for a wave that started");
    }

    [Check("td.rules.a-bet-needs-everybody-on-a-common-field")]
    public static void BetIsCommon()
    {
        TestAssert.True(Bet(TdMode.Coop, 2, true, true).Spawns.All(spawn => spawn.Mutation is not null));
        TestAssert.True(Bet(TdMode.Coop, 2, true, false).Spawns.All(spawn => spawn.Mutation is null), "one refusal");
        TestAssert.True(Bet(TdMode.Coop, 2, true).Spawns.All(spawn => spawn.Mutation is null), "one answer is missing");
        var duel = Bet(TdMode.Duel, 2, true, false).Spawns;
        TestAssert.True(duel.All(spawn => spawn.Mutation is not null == (spawn.Field == 0)), "each one on their own field");
    }
}
