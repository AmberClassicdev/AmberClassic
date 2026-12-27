using Amberline.Core;
using Amberline.Network.Protocol;
using Amberline.Simulation.Combat;
using Amberline.Simulation.Movement;
using Amberline.Simulation.Spells.Bb;

namespace Amberline.Simulation.Maps.TowerDefense;

/// <summary>One human (or bot) seat. <see cref="Champion"/> stays the same entity for the whole game, deaths included.</summary>
public sealed class TowerDefensePlayer(int index, int lane, Entity champion)
{
    public int Index { get; } = index;
    /// <summary>The lane this player starts on: an index of <see cref="TowerDefenseMap.Lanes"/>.</summary>
    public int Lane { get; } = lane;
    public Entity Champion { get; } = champion;
}

/// <summary>What the rules ask the engine to put on a lane.</summary>
/// <param name="Kind">The rules' own name for this enemy ("runner", "boss-10"…), carried through to every event.</param>
/// <param name="Skin">The character shown, a folder of DATA/Characters.</param>
public sealed record TowerDefenseSpawn(string Kind, string Skin, int Lane, double Health, double Speed)
{
    public double Armor { get; init; }
    public double MagicResist { get; init; }
    /// <summary>Lives lost if it reaches the nexus.</summary>
    public int Lives { get; init; } = 1;
    /// <summary>Gold for its death. Who receives it is the rules' choice.</summary>
    public double Bounty { get; init; }
    /// <summary>Where it appears, as a distance along the lane: 0 at the gate, more for an enemy born from another's death.</summary>
    public double From { get; init; }
    /// <summary>What the towers' slows and stuns keep of their strength on it.</summary>
    public double ControlTaken { get; init; } = 1.0;
    /// <summary>Fraction of its maximum health that comes back per second.</summary>
    public double Regeneration { get; init; }
}

/// <summary>A living enemy.</summary>
public sealed class TowerDefenseEnemy(Entity unit, TowerDefenseSpawn spawn)
{
    public Entity Unit { get; } = unit;
    public TowerDefenseSpawn Spawn { get; } = spawn;
    /// <summary>Distance walked along its lane, updated every step.</summary>
    public double Progress { get; internal set; } = spawn.From;
    /// <summary>The champion or tower that hit it last, after pets are given to their owner.</summary>
    internal Entity? LastHit { get; set; }
}

/// <summary>Who dealt a hit, after pets are given to their owner.</summary>
public enum TowerDefenseSource { Champion, Tower, Other }

/// <summary>
/// The running game, given to every module. Everything happens on the simulation thread. Gold is the champion's own gold, the one the
/// client shows: it is read and changed here only.
/// </summary>
public interface ITowerDefenseGame
{
    double Now { get; }
    TowerDefenseMap Map { get; }
    IReadOnlyList<TowerDefensePlayer> Players { get; }
    /// <summary>The living enemies, the most advanced first (share of its lane walked).</summary>
    IReadOnlyList<TowerDefenseEnemy> Enemies { get; }
    /// <summary>The tower units on the ground; the towers module adds and removes them.</summary>
    ICollection<Entity> Towers { get; }

    TowerDefenseEnemy? Spawn(TowerDefenseSpawn spawn);
    TowerDefenseEnemy? EnemyOf(Entity unit);
    TowerDefensePlayer? PlayerOf(Entity unit);

    double Gold(TowerDefensePlayer player);
    bool TrySpend(TowerDefensePlayer player, double amount);
    /// <summary>Adds gold; with <paramref name="from"/>, the client shows the "+n" above that unit.</summary>
    void Give(TowerDefensePlayer player, double amount, Entity? from = null);

    /// <summary>The lines at the right of the screen (wave, lives…). A key keeps its line; an empty title removes it.</summary>
    void ShowLine(int key, string title, string detail = "", TowerDefensePlayer? only = null);

    /// <summary>
    /// The one line that stays at the top of a player's screen (wave, lives, countdown). To call at every tick: it is sent only when it
    /// changes, when the countdown jumps, and every ten seconds for a client that came back. The rules own it.
    /// </summary>
    void ShowStatus(TowerDefensePlayer player, PanelStatus? status);

    /// <summary>The share of its lives (0 to 1) a lane's nexus shows as its health bar. A bar only: at 0 it keeps one point, the end is the rules'.</summary>
    void ShowNexus(int lane, double share);

    /// <summary>
    /// Shows one to three cards to one player and hands back the slot clicked. One question per player and owner (pass the module, usually
    /// <c>this</c>): asking again replaces it. Questions of other owners wait their turn. The game does not stop meanwhile.
    /// With <paramref name="button"/>, a button of that name stands under the cards and answers <see cref="CardPanel.ButtonSlot"/>.
    /// </summary>
    void Ask(TowerDefensePlayer player, object owner, string title, IReadOnlyList<PanelCard> cards, Action<int> picked, string? button = null);
    void Withdraw(TowerDefensePlayer player, object owner);

    /// <summary>Called by the rules module only; every module hears it.</summary>
    void RaiseWaveStarted(int wave);
    void RaiseWaveEnded(int wave);
    void RaiseGameEnded(bool won);

    event Action<int>? WaveStarted;
    event Action<int>? WaveEnded;
    event Action<bool>? GameEnded;
    /// <summary>The enemy and its credited killer (a champion, a tower, or null).</summary>
    event Action<TowerDefenseEnemy, Entity?>? EnemyKilled;
    /// <summary>It reached the nexus; it is already gone.</summary>
    event Action<TowerDefenseEnemy>? EnemyLeaked;
    /// <summary>The enemy, the unit that hit it (pets give their owner), the amount after armor, and what that unit is.</summary>
    event Action<TowerDefenseEnemy, Entity, double, TowerDefenseSource>? EnemyDamaged;

    TowerDefenseEngine Engine { get; }
}

/// <summary>The real engine's services, for what the game itself does not offer.</summary>
public sealed record TowerDefenseEngine(WorldState World, BbUnitCharacterModule Units, MovementSystem Movement, CombatService Combat,
    Action<PlaintextPacket> Send, ISessionLogSink? Log)
{
    public required Items.ShopService Shop { get; init; }
    public required Data.ItemCatalog Items { get; init; }
    public required Stats.HeroStatsService Stats { get; init; }
    public required Data.GameData Data { get; init; }
    /// <summary>One line for the card panel of a champion's own client (150/tools/towerdefense/hud), 128 bytes of UTF-8 at most. Modules use <see cref="ITowerDefenseGame.Ask"/>.</summary>
    public Action<Entity, string>? PanelLine { get; init; }
    /// <summary>A packet for a champion's own client alone.</summary>
    public required Action<Entity, PlaintextPacket> SendTo { get; init; }
    /// <summary>The ground's height under a point.</summary>
    public required Func<Position2, double> Height { get; init; }
    /// <summary>Other "!…" lines typed by a champion's player: true when a module took the line, which then stays out of the chat.</summary>
    public event Func<Entity, string, bool>? PanelHeard;
    internal bool Hear(Entity champion, string line) =>
        PanelHeard?.GetInvocationList().Cast<Func<Entity, string, bool>>().Any(heard => heard(champion, line)) ?? false;

    /// <summary>Effects, damage of a chosen type, slows and stuns.</summary>
    public required Amberline.Simulation.Spells.SpellSystem Spells { get; init; }
    /// <summary>A packet of a champion's own client as it came (132 numbers), before the game reads it: true when a module took it.</summary>
    public event Func<Entity, byte[], bool>? Input;
    internal bool Read(Entity champion, byte[] packet) =>
        Input?.GetInvocationList().Cast<Func<Entity, byte[], bool>>().Any(read => read(champion, packet)) ?? false;
}

/// <summary>One part of the mode. Start runs once, when the champions are in the world; Tick at every step after it (30 a second).</summary>
public interface ITowerDefenseModule
{
    void Start(ITowerDefenseGame game);
    void Tick(double now);
}
