namespace Amberline.Simulation.Maps.TowerDefense.Rules;

/// <summary>What the rules ask of the game, or tell it, in order. The engine side reads them with <see cref="TdMatch.TakeOrders"/>.</summary>
public abstract record TdOrder;

/// <summary>
/// An enemy appears: at the start of its lane (the match's lanes, from 0), or where <paramref name="Parent"/> is or died, at the parent's progress on it.
/// </summary>
/// <param name="Bounty">What its own death pays to each player of the field.</param>
/// <param name="Mutation">What its wave gave it; its speed already counts it.</param>
public sealed record TdSpawnOrder(int Field, int Lane, int Enemy, TdEnemyKind Kind, double Health, double Speed, double Bounty, int? Parent,
    bool Sent, TdMutation? Mutation = null) : TdOrder;

/// <summary>A boss enters a phase: its speed and traits from now on. Its summons follow as <see cref="TdSpawnOrder"/>.</summary>
public sealed record TdBossPhaseOrder(int Field, int Enemy, double Speed, TdTraits Traits) : TdOrder;

/// <summary>The players of a field may take a mutation for a wave to come (<see cref="TdMatch.AnswerMutation"/>).</summary>
public sealed record TdMutationOffered(int Field, int Wave, TdMutation Mutation) : TdOrder;

/// <summary>The offer is over: everybody took it, somebody refused, or the wave started first.</summary>
public sealed record TdMutationSettled(int Field, int Wave, TdMutation Mutation, bool Taken) : TdOrder;

public sealed record TdWaveStarted(int Field, int Wave) : TdOrder;

/// <summary>
/// Every enemy of the wave appeared and none is left, on any field. Once for each wave and in their order: a wave whose last enemy falls before
/// an earlier wave's waits for it.
/// </summary>
public sealed record TdWaveEnded(int Wave) : TdOrder;

public sealed record TdLivesChanged(int Field, int Lives, int Lost) : TdOrder;

public enum TdGoldReason
{
    Kill,
    WaveBonus,
    Interest,
    EarlyCall,
    Income,
    Gift,
    Send,
}

/// <summary>The players' gold: the champions' own in a game, <see cref="TdPurses"/> without one.</summary>
public interface ITdGold
{
    double Gold(int player);

    /// <param name="change">Gold to add, or to take when it is negative; never more than the player has.</param>
    /// <param name="enemy">The enemy whose death pays it.</param>
    void Change(int player, double change, TdGoldReason reason, int? enemy = null);
}

/// <summary>Gold without the engine.</summary>
public sealed class TdPurses : ITdGold
{
    private readonly double[] gold;

    public TdPurses(int players)
    {
        gold = new double[players];
        Array.Fill(gold, TdBalance.StartingGold);
    }

    public double Gold(int player) => gold[player];

    public void Change(int player, double change, TdGoldReason reason, int? enemy = null) => gold[player] += change;
}

/// <param name="Winner">The winning field; null when the team lost.</param>
public sealed record TdMatchEnded(int? Winner, int Wave) : TdOrder;
