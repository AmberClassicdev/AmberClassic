namespace Amberline.Simulation.Maps.TowerDefense.Rules;

public enum TdMode
{
    /// <summary>One to five players on one field, with common lives.</summary>
    Coop,
    /// <summary>Two players, a field each, the same waves at the same time, and <see cref="TdSend"/>.</summary>
    Duel,
}

public enum TdMatchState
{
    Playing,
    /// <summary>Coop: every wave of the difficulty is cleared; <see cref="TdMatch.ContinueEndless"/> goes on from here.</summary>
    Won,
    Over,
}

/// <summary>
/// The rules of one Tower Defense game, without the engine: no unit, map or packet. The engine side gives it the time and what happens on the
/// field (<see cref="Tick"/>, <see cref="EnemyKilled"/>, <see cref="EnemyLeaked"/>, <see cref="EnemyHealth"/>), the players' gifts and
/// sends, and does what <see cref="TakeOrders"/> returns. Players are 0 to n-1; in a duel player n has field n.
/// </summary>
public sealed class TdMatch
{
    private sealed class Field(int id, int lives, int[] players)
    {
        public int Id { get; } = id;
        public int[] Players { get; } = players;
        public int Lives { get; set; } = lives;
        /// <summary>The bet its players have not all answered yet.</summary>
        public (int Wave, TdMutation Mutation, HashSet<int> Taken)? Offer { get; set; }
        /// <summary>The bets taken, by wave.</summary>
        public Dictionary<int, TdMutation> Mutations { get; } = [];
        public Dictionary<int, Enemy> Alive { get; } = [];
        public List<(double At, TdPlannedSpawn Spawn, int Wave, bool Sent)> Pending { get; } = [];
        public bool Has(int wave) => Pending.Exists(pending => pending.Wave == wave) || Alive.Values.Any(enemy => enemy.Wave == wave);
    }

    private sealed class Enemy(int id, int wave, Field field, int lane, TdEnemyKind kind, int lives, double health, double bounty, double cargoHealth,
        double cargoBounty, TdMutation? mutation)
    {
        public int Id { get; } = id;
        /// <summary>The wave it came with, or during for a sent one.</summary>
        public int Wave { get; } = wave;
        public Field Field { get; } = field;
        public int Lane { get; } = lane;
        public TdEnemyKind Kind { get; } = kind;
        public int Lives { get; } = lives;
        public double Health { get; } = health;
        public double Bounty { get; } = bounty;
        /// <summary>The health and gold of all it still carries (a carrier's cargo).</summary>
        public double CargoHealth { get; } = cargoHealth;
        public double CargoBounty { get; } = cargoBounty;
        public TdMutation? Mutation { get; } = mutation;
        public int PhasesDone { get; set; }
        public TdTraits Traits { get; set; } = kind.Traits;
    }

    private sealed class Player
    {
        public int Income { get; set; }
        public Dictionary<string, int> SentThisWave { get; } = new(StringComparer.Ordinal);
    }

    private readonly List<Field> fields = [];
    private readonly Player[] seats;
    private readonly ITdGold gold;
    private readonly TdMutations? mutations;
    private readonly int lanes;
    private readonly List<TdOrder> orders = [];
    private readonly int playersPerField;
    private int nextEnemy = 1;
    private int endedWave;

    /// <param name="lanes">The map's lanes. A duel has one for each player; one player alone has only the first.</param>
    /// <param name="gold">The players' gold, already at <see cref="TdBalance.StartingGold"/>.</param>
    /// <param name="firstWave">The wave the preparation leads to; later than 1 only to try the mode.</param>
    /// <param name="mutations">The game's mutant waves; null for none.</param>
    public TdMatch(TdMode mode, TdDifficulty difficulty, int players, int lanes = 1, ITdGold? gold = null, int firstWave = 1,
        TdMutations? mutations = null)
    {
        if (mode == TdMode.Duel ? players != 2 : players is < 1 or > TdBalance.MaxCoopPlayers)
            throw new ArgumentOutOfRangeException(nameof(players), players, $"Not a number of players for {mode}.");
        Mode = mode;
        Difficulty = difficulty;
        this.gold = gold ?? new TdPurses(players);
        this.mutations = mutations;
        this.lanes = mode == TdMode.Duel || players == 1 ? 1 : lanes;
        seats = Enumerable.Range(0, players).Select(_ => new Player()).ToArray();
        if (mode == TdMode.Duel)
        {
            fields.Add(new Field(0, difficulty.Lives, [0]));
            fields.Add(new Field(1, difficulty.Lives, [1]));
        }
        else
        {
            fields.Add(new Field(0, difficulty.Lives, Enumerable.Range(0, players).ToArray()));
        }

        playersPerField = fields[0].Players.Length;
        SecondsToNextWave = TdBalance.PreparationSeconds;
        Wave = endedWave = firstWave - 1;
    }

    public TdMode Mode { get; }
    public TdDifficulty Difficulty { get; }
    public TdMatchState State { get; private set; }
    public bool Endless { get; private set; }
    public double Time { get; private set; }

    /// <summary>The last wave that started; 0 during the preparation.</summary>
    public int Wave { get; private set; }

    /// <summary>The countdown to the next wave; null after the difficulty's last wave.</summary>
    public double? SecondsToNextWave { get; private set; }

    public int Players => seats.Length;
    public int Lives(int field) => fields[field].Lives;
    public double Gold(int player) => gold.Gold(player);
    public int Income(int player) => seats[player].Income;
    public int AliveOn(int field) => fields[field].Alive.Count;
    public int FieldOf(int player) => Mode == TdMode.Duel ? player : 0;

    /// <summary>The next wave's groups, for the announcement.</summary>
    public IReadOnlyList<TdGroup> NextWave => TdWaves.Groups(Wave + 1, Difficulty, playersPerField);

    /// <summary>What a field's players took for a wave, if anything.</summary>
    public TdMutation? MutationOf(int field, int wave) => fields[field].Mutations.GetValueOrDefault(wave);

    /// <summary>
    /// A player takes or refuses the mutation offered for the next wave. On a common field everybody has to take it, and one refusal ends it: no
    /// one gets a harder wave against their will. In a duel each one bets on their own field.
    /// </summary>
    public bool AnswerMutation(int player, bool take)
    {
        var field = fields[FieldOf(player)];
        if (State != TdMatchState.Playing || field.Offer is not { } offer)
            return false;
        if (take)
            offer.Taken.Add(player);
        if (!take || offer.Taken.Count == field.Players.Length)
            Settle(field, take);
        return true;
    }

    private void Settle(Field field, bool taken)
    {
        if (field.Offer is not { } offer)
            return;
        field.Offer = null;
        if (taken)
            field.Mutations[offer.Wave] = offer.Mutation;
        orders.Add(new TdMutationSettled(field.Id, offer.Wave, offer.Mutation, taken));
    }

    /// <summary>The orders since the last call, oldest first.</summary>
    public IReadOnlyList<TdOrder> TakeOrders()
    {
        var taken = orders.ToArray();
        orders.Clear();
        return taken;
    }

    public void Tick(double seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        if (State != TdMatchState.Playing)
            return;
        Time += seconds;
        if (SecondsToNextWave is { } left)
        {
            SecondsToNextWave = left - seconds;
            // A long tick keeps its excess, so the waves stay on the clock.
            while (SecondsToNextWave is <= 0)
                StartWave(-SecondsToNextWave.Value);
        }

        foreach (var field in fields)
            SpawnDue(field);
        CheckEnd();
    }

    /// <summary>
    /// Starts the next wave now and pays every player for the seconds given up. Coop only (a duel's fields share the clock), and only once the
    /// current wave has fully appeared.
    /// </summary>
    public bool TryCallWave()
    {
        if (!CanCallWave)
            return false;
        double left = SecondsToNextWave!.Value;
        double full = Wave == 0 ? TdBalance.PreparationSeconds : TdBalance.SecondsUntilNext(Wave);
        double bonus = Math.Floor(TdBalance.Purse(Wave + 1) * TdBalance.EarlyCallShare * left / full);
        for (int player = 0; player < seats.Length; player++)
            Pay(player, bonus, TdGoldReason.EarlyCall);
        StartWave(0);
        SpawnDue(fields[0]);
        return true;
    }

    public bool CanCallWave => State == TdMatchState.Playing && Mode == TdMode.Coop && SecondsToNextWave is not null
        && fields[0].Pending.Count == 0;

    /// <summary>After a coop victory: the same game goes on, without an end, until the lives run out.</summary>
    public bool ContinueEndless()
    {
        if (State != TdMatchState.Won)
            return false;
        State = TdMatchState.Playing;
        Endless = true;
        SecondsToNextWave = TdBalance.WaveSeconds;
        return true;
    }

    /// <summary>An enemy died on the field. False when the rules no longer know it (the same death told twice).</summary>
    public bool EnemyKilled(int id)
    {
        if (Remove(id) is not { } enemy)
            return false;
        foreach (int player in enemy.Field.Players)
            Pay(player, enemy.Bounty, TdGoldReason.Kill, enemy.Id);
        if (enemy.Kind.Cargo is { } cargo)
        {
            Release(enemy, TdEnemyKinds.Get(cargo), enemy.Kind.CargoCount, enemy.CargoHealth, enemy.CargoBounty);
        }

        CheckEnd();
        return true;
    }

    /// <summary>An enemy reached the end of the path: it takes its lives, and its cargo's, and is gone without a bounty.</summary>
    public bool EnemyLeaked(int id)
    {
        if (Remove(id) is not { } enemy)
            return false;
        int cost = enemy.Lives;
        if (enemy.Kind.Cargo is { } cargo)
            cost += enemy.Kind.CargoCount * TdEnemyKinds.Get(cargo).Lives;
        var field = enemy.Field;
        int lost = Math.Min(cost, field.Lives);
        field.Lives -= lost;
        orders.Add(new TdLivesChanged(field.Id, field.Lives, lost));
        CheckEnd();
        return true;
    }

    /// <summary>The health of an enemy, as a fraction of its maximum. Only the bosses' phases use it; a killing blow skips them.</summary>
    public void EnemyHealth(int id, double fraction)
    {
        if (State != TdMatchState.Playing || Find(id) is not { } enemy)
            return;
        while (enemy.PhasesDone < enemy.Kind.Phases.Count && fraction <= enemy.Kind.Phases[enemy.PhasesDone].AtHealth)
        {
            var phase = enemy.Kind.Phases[enemy.PhasesDone++];
            enemy.Traits |= phase.AddsTraits;
            orders.Add(new TdBossPhaseOrder(enemy.Field.Id, enemy.Id, Speed(enemy.Kind) * phase.SpeedFactor, enemy.Traits));
            if (phase.Summon is { } summon)
            {
                double health = enemy.Health * TdWaves.SummonShare / enemy.Kind.Phases.Count(each => each.Summon is not null);
                // A boss's summons pay nothing: its own bounty is for the whole fight.
                Release(enemy, TdEnemyKinds.Get(summon), phase.SummonCount, health, 0);
            }
        }
    }

    /// <summary>Coop: a player gives gold to another.</summary>
    public bool TryGive(int from, int to, int amount)
    {
        if (Mode != TdMode.Coop || State != TdMatchState.Playing || from == to || amount <= 0 || Gold(from) < amount)
            return false;
        Pay(from, -amount, TdGoldReason.Gift);
        Pay(to, amount, TdGoldReason.Gift);
        return true;
    }

    /// <summary>How many of a send the player can still buy during this wave; 0 when it is not open yet.</summary>
    public int SendsLeft(int player, TdSend send) =>
        Mode != TdMode.Duel || State != TdMatchState.Playing || Wave < send.FromWave
            ? 0
            : send.PerWave - seats[player].SentThisWave.GetValueOrDefault(send.Id);

    /// <summary>Duel: buys monsters that walk the other field, and raises the buyer's income.</summary>
    public bool TrySend(int player, string sendId)
    {
        var send = TdSend.Get(sendId);
        int price = send.Price(Math.Max(1, Wave));
        if (SendsLeft(player, send) <= 0 || Gold(player) < price)
            return false;
        Pay(player, -price, TdGoldReason.Send);
        var seat = seats[player];
        seat.SentThisWave[send.Id] = seat.SentThisWave.GetValueOrDefault(send.Id) + 1;
        seat.Income += send.Income(Wave);

        var kind = TdEnemyKinds.Get(send.Kind);
        double health = TdBalance.WaveHealth(Wave, Difficulty, 1) * send.HealthShare * kind.HealthFactor / send.Count;
        double bounty = price * TdSend.BountyShare / send.Count;
        var target = fields[1 - player];
        for (int index = 0; index < send.Count; index++)
            target.Pending.Add((Time + 1 + 0.6 * index, new TdPlannedSpawn(0, kind, health, bounty, kind.Lives), Wave, true));
        return true;
    }

    private void StartWave(double late)
    {
        Wave++;
        bool last = Mode == TdMode.Coop && !Endless && Wave >= Difficulty.Waves;
        SecondsToNextWave = last ? null : TdBalance.SecondsUntilNext(Wave) - late;

        int purse = TdBalance.Purse(Wave);
        for (int player = 0; player < seats.Length; player++)
        {
            // On what was kept, before this wave's own gold.
            double interest = Math.Floor(Math.Min(Gold(player) * TdBalance.InterestRate, purse * TdBalance.InterestCapShare));
            Pay(player, interest, TdGoldReason.Interest);
            Pay(player, purse * TdBalance.WaveBonusShare, TdGoldReason.WaveBonus);
            Pay(player, seats[player].Income, TdGoldReason.Income);
            seats[player].SentThisWave.Clear();
        }

        var plan = TdWaves.Plan(Wave, Difficulty, playersPerField, lanes);
        foreach (var field in fields)
        {
            // Not answered in time is refused.
            Settle(field, false);
            orders.Add(new TdWaveStarted(field.Id, Wave));
            double bounty = MutationOf(field.Id, Wave) is null ? 1 : TdMutations.BountyFactor;
            foreach (var spawn in plan)
                field.Pending.Add((Time - late + spawn.At, spawn with { Bounty = spawn.Bounty * bounty }, Wave, false));
            if (!last && mutations?.Of(Wave + 1) is { } next)
            {
                field.Offer = (Wave + 1, next, []);
                orders.Add(new TdMutationOffered(field.Id, Wave + 1, next));
            }
        }
    }

    private void SpawnDue(Field field)
    {
        var due = field.Pending.Where(pending => pending.At <= Time + 1e-9).OrderBy(pending => pending.At).ToArray();
        if (due.Length == 0)
            return;
        field.Pending.RemoveAll(pending => pending.At <= Time + 1e-9);
        foreach (var (_, spawn, wave, sent) in due)
            Spawn(wave, field, Mode == TdMode.Duel ? field.Id : spawn.Lane, spawn.Kind, spawn.Lives, spawn.Health, spawn.Bounty, null, sent,
                sent ? null : MutationOf(field.Id, wave));
    }

    private void Spawn(int wave, Field field, int lane, TdEnemyKind kind, int lives, double health, double bounty, int? parent, bool sent,
        TdMutation? mutation)
    {
        double own = kind.Cargo is null ? 1.0 : TdEnemyKinds.CarrierOwnShare;
        var enemy = new Enemy(nextEnemy++, wave, field, lane, kind, lives, health * own, bounty * own, health * (1 - own), bounty * (1 - own),
            mutation);
        field.Alive.Add(enemy.Id, enemy);
        orders.Add(new TdSpawnOrder(field.Id, lane, enemy.Id, kind, Math.Max(1, Math.Round(enemy.Health)), Speed(kind) * (mutation?.SpeedFactor ?? 1),
            enemy.Bounty, parent, sent, mutation));
    }

    private void Release(Enemy parent, TdEnemyKind kind, int count, double health, double bounty)
    {
        for (int index = 0; index < count; index++)
            Spawn(parent.Wave, parent.Field, parent.Lane, kind, kind.Lives, health / count, bounty / count, parent.Id, false, parent.Mutation);
    }

    private double Speed(TdEnemyKind kind) => kind.Speed * Difficulty.SpeedFactor;

    private Enemy? Find(int id)
    {
        foreach (var field in fields)
        {
            if (field.Alive.TryGetValue(id, out var enemy))
                return enemy;
        }

        return null;
    }

    private Enemy? Remove(int id)
    {
        if (State != TdMatchState.Playing || Find(id) is not { } enemy)
            return null;
        enemy.Field.Alive.Remove(id);
        return enemy;
    }

    private void Pay(int player, double change, TdGoldReason reason, int? enemy = null)
    {
        if (change != 0)
            gold.Change(player, change, reason, enemy);
    }

    private void CheckEnd()
    {
        if (State != TdMatchState.Playing)
            return;
        var fallen = fields.Where(field => field.Lives <= 0).ToArray();
        if (fallen.Length > 0)
        {
            // Each leak is checked as it is told, so two fields never fall together.
            End(TdMatchState.Over, Mode == TdMode.Duel ? 1 - fallen[0].Id : null);
            return;
        }

        while (endedWave < Wave && !fields.Exists(field => field.Has(endedWave + 1)))
            orders.Add(new TdWaveEnded(++endedWave));
        if (SecondsToNextWave is null && endedWave == Wave)
            End(TdMatchState.Won, 0);
    }

    private void End(TdMatchState state, int? winner)
    {
        State = state;
        SecondsToNextWave = null;
        orders.Add(new TdMatchEnded(winner, Wave));
    }
}
