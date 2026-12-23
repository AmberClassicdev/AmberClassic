namespace Amberline.Simulation.Maps.TowerDefense.Rules;

/// <param name="Start">Seconds after the wave's start.</param>
/// <param name="Interval">Seconds between two enemies of the group.</param>
public sealed record TdGroup(string Kind, int Count, double Start, double Interval);

/// <summary>One enemy of a wave, with its part of the wave's health and purse.</summary>
/// <param name="Bounty">What its death, and its cargo's, pays to each player of the field.</param>
/// <param name="Lives">What it costs at the end of the path, its cargo not counted.</param>
/// <param name="Lane">The field's lane it walks, from 0.</param>
public sealed record TdPlannedSpawn(double At, TdEnemyKind Kind, double Health, double Bounty, int Lives, int Lane = 0);

/// <summary>The waves: the same for a wave number and a difficulty in every game, so that players can learn them.</summary>
public static class TdWaves
{
    // One new idea at a time over the first twenty waves, each alone the first time. Counts are for one player.
    private static readonly TdGroup[][] Opening =
    [
        [new(TdEnemyKinds.Grunt, 10, 0, 1.4)],
        [new(TdEnemyKinds.Grunt, 14, 0, 1.1)],
        [new(TdEnemyKinds.Runner, 12, 0, 1.0)],
        [new(TdEnemyKinds.Grunt, 10, 0, 1.0), new(TdEnemyKinds.Runner, 8, 8, 0.8)],
        [new(TdEnemyKinds.Swarmling, 30, 0, 0.45)],
        [new(TdEnemyKinds.Armored, 8, 0, 2.0)],
        [new(TdEnemyKinds.Grunt, 12, 0, 0.9), new(TdEnemyKinds.Armored, 5, 5, 2.0)],
        [new(TdEnemyKinds.Warded, 9, 0, 1.8)],
        [new(TdEnemyKinds.Runner, 14, 0, 0.6), new(TdEnemyKinds.Warded, 5, 6, 1.8)],
        [new(TdEnemyKinds.BossJuggernaut, 1, 0, 0), new(TdEnemyKinds.Grunt, 8, 4, 1.5)],
        [new(TdEnemyKinds.Swarmling, 36, 0, 0.4), new(TdEnemyKinds.Armored, 4, 8, 2.0)],
        [new(TdEnemyKinds.Phantom, 10, 0, 1.4)],
        [new(TdEnemyKinds.Grunt, 14, 0, 0.8), new(TdEnemyKinds.Phantom, 6, 6, 1.4)],
        [new(TdEnemyKinds.Flyer, 11, 0, 1.3)],
        [new(TdEnemyKinds.Flyer, 8, 0, 1.2), new(TdEnemyKinds.Runner, 14, 5, 0.6)],
        [new(TdEnemyKinds.Armored, 8, 0, 1.6), new(TdEnemyKinds.Mender, 3, 3, 4.0)],
        [new(TdEnemyKinds.Warded, 8, 0, 1.6), new(TdEnemyKinds.Phantom, 8, 6, 1.0)],
        [new(TdEnemyKinds.Carrier, 5, 0, 3.0)],
        [new(TdEnemyKinds.Flyer, 8, 0, 1.0), new(TdEnemyKinds.Carrier, 3, 4, 4.0), new(TdEnemyKinds.Mender, 2, 6, 5.0)],
        [new(TdEnemyKinds.BossBroodmother, 1, 0, 0), new(TdEnemyKinds.Runner, 12, 6, 1.0)],
    ];

    // Then a round of ten that mixes them; every tenth is a boss (BossOf).
    private static readonly TdGroup[][] Rounds =
    [
        [new(TdEnemyKinds.Swarmling, 45, 0, 0.35), new(TdEnemyKinds.Mender, 3, 4, 4.0)],
        [new(TdEnemyKinds.Armored, 9, 0, 1.4), new(TdEnemyKinds.Warded, 9, 1, 1.4)],
        [new(TdEnemyKinds.Phantom, 14, 0, 0.9), new(TdEnemyKinds.Runner, 14, 5, 0.6)],
        [new(TdEnemyKinds.Flyer, 16, 0, 0.8), new(TdEnemyKinds.Armored, 6, 5, 2.0)],
        [new(TdEnemyKinds.Carrier, 7, 0, 2.4), new(TdEnemyKinds.Grunt, 12, 4, 0.8)],
        [new(TdEnemyKinds.Runner, 34, 0, 0.4)],
        [new(TdEnemyKinds.Warded, 10, 0, 1.4), new(TdEnemyKinds.Mender, 4, 3, 3.5), new(TdEnemyKinds.Phantom, 6, 8, 1.0)],
        [new(TdEnemyKinds.Flyer, 12, 0, 0.9), new(TdEnemyKinds.Phantom, 10, 5, 0.9)],
        [new(TdEnemyKinds.Carrier, 6, 0, 2.4), new(TdEnemyKinds.Armored, 8, 2, 1.8), new(TdEnemyKinds.Mender, 3, 5, 4.0)],
        [new(TdEnemyKinds.Grunt, 10, 6, 1.0), new(TdEnemyKinds.Mender, 2, 8, 5.0)],
    ];

    /// <summary>The part of a boss wave's health that is the boss, with what it summons.</summary>
    public const double BossShare = 0.7;

    /// <summary>The part of a boss's own health that its summons have together, on top of the boss.</summary>
    public const double SummonShare = 0.3;

    /// <summary>A boss walks alone in front of every tower for its whole way, so its wave asks for more than a file of the same health.</summary>
    public static string BossOf(int wave, TdDifficulty difficulty)
    {
        if (wave == difficulty.Waves)
            return TdEnemyKinds.BossTitan;
        return (wave / TdBalance.BossEvery % 3) switch
        {
            1 => TdEnemyKinds.BossJuggernaut,
            2 => TdEnemyKinds.BossBroodmother,
            _ => TdEnemyKinds.BossShade,
        };
    }

    /// <summary>The groups of a wave, their counts for <paramref name="players"/> on the field.</summary>
    public static IReadOnlyList<TdGroup> Groups(int wave, TdDifficulty difficulty, int players)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(wave, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(players, 1);
        IEnumerable<TdGroup> groups = wave <= Opening.Length ? Opening[wave - 1] : Rounds[(wave - 1) % Rounds.Length];
        if (TdBalance.IsBossWave(wave))
        {
            groups = groups.Where(group => !TdEnemyKinds.Get(group.Kind).Is(TdTraits.Boss))
                .Prepend(new TdGroup(BossOf(wave, difficulty), 1, 0, 0));
        }

        double factor = TdBalance.CountFactor(players);
        return groups.Select(group =>
        {
            if (TdEnemyKinds.Get(group.Kind).Is(TdTraits.Boss))
                return group;
            int count = (int)Math.Round(group.Count * factor, MidpointRounding.AwayFromZero);
            // More enemies in the same time: the wave must not run into the next one's countdown.
            return group with { Count = count, Interval = group.Interval * group.Count / count };
        }).ToArray();
    }

    /// <summary>
    /// Every enemy of a wave in the order it appears, with its health and bounty. On a field of several <paramref name="lanes"/> the enemies take
    /// them in turn, and each lane has its own boss, with its share of the health, the gold and the lives.
    /// </summary>
    public static IReadOnlyList<TdPlannedSpawn> Plan(int wave, TdDifficulty difficulty, int players, int lanes = 1)
    {
        var groups = Groups(wave, difficulty, players);
        double health = TdBalance.WaveHealth(wave, difficulty, players);
        double bounties = TdBalance.Purse(wave) * (1 - TdBalance.WaveBonusShare);
        bool boss = TdBalance.IsBossWave(wave);
        double otherWeight = groups.Select(group => (group, kind: TdEnemyKinds.Get(group.Kind)))
            .Where(entry => !entry.kind.Is(TdTraits.Boss)).Sum(entry => entry.group.Count * entry.kind.Weight);

        var spawns = new List<TdPlannedSpawn>();
        foreach (var group in groups)
        {
            var kind = TdEnemyKinds.Get(group.Kind);
            double share = kind.Is(TdTraits.Boss) ? BossShare : (boss ? 1 - BossShare : 1.0) * kind.Weight / otherWeight;
            if (kind.Is(TdTraits.Boss))
            {
                for (int lane = 0; lane < lanes; lane++)
                {
                    spawns.Add(new TdPlannedSpawn(group.Start, kind, health * share * kind.HealthFactor / lanes, bounties * share / lanes,
                        (kind.Lives + lanes - 1) / lanes, lane));
                }

                continue;
            }

            for (int index = 0; index < group.Count; index++)
            {
                spawns.Add(new TdPlannedSpawn(group.Start + index * group.Interval, kind, health * share * kind.HealthFactor, bounties * share, kind.Lives,
                    index % lanes));
            }
        }

        return spawns.OrderBy(spawn => spawn.At).ToArray();
    }
}
