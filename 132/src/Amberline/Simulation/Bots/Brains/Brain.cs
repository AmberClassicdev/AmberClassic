// Ported from the Sundial server (src/core/brain.hpp), https://git.riotzed.com/RiotZed/server-public
// Copyright (c) 2026 the Sundial authors. MIT License: see Brains/LICENSE-Sundial.txt.
using Amberline.Core;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// NOT RETAIL. A brain plays a bot's hero instead of the shipped Bot.luaobj. It sees an <see cref="Observation"/> built only from
/// what the bot's team can see and answers with <see cref="BrainAction"/>s that are exactly the acts a client can send (orders,
/// casts, summoner spells, skill points, purchases); <see cref="BrainSeats"/> builds the observation and sends each act through the
/// seat's own client path. Every brain is deterministic: it reads no clock and draws no randomness of its own.
/// </summary>
public interface IBrain
{
    /// <summary>One decision: the acts to send now, in order.</summary>
    void Decide(Observation observation, List<BrainAction> acts);

    /// <summary>Read-only diagnostics (the option it is playing); never consulted by a decision.</summary>
    string Task { get; }
}

public enum UnitKind : byte { Hero, Minion, Turret, Inhibitor, Nexus, Relic }

/// <summary>A unit as the bot's team sees it. Enemy units appear only while the team sees them; structures always appear.</summary>
public sealed class UnitView
{
    public uint Id;
    public UnitKind Kind = UnitKind.Minion;
    public Team Team = Team.Order;
    public bool Visible = true;
    public bool Dead;
    /// <summary>Whether the observing bot may select it (targetability for its team).</summary>
    public bool Targetable = true;
    /// <summary>The lane index (0 L, 1 C, 2 R) of a lane minion, -1 otherwise.</summary>
    public int Lane = -1;
    public Position2 Position;
    public double Health;
    public double MaxHealth;
    public double Mana;
    public double MaxMana;
    public int Level;
    public double AttackRange;
    public double AttackDamage;
    public double Armor;
    public double MoveSpeed;
    /// <summary>Bounding radius.</summary>
    public double Radius;
    public bool Melee;
    /// <summary>What its attack is on now, 0 for none.</summary>
    public uint AttackTarget;
    /// <summary>
    /// An enemy lane minion near the bot: the health it is expected to have when a basic attack the bot orders now lands; its
    /// health for every other unit (Sundial's server.bot.utility.last-hits claim).
    /// </summary>
    public double HealthAtAttack;
    /// <summary>A hero channelling Recall, as its ring shows to everyone who sees it.</summary>
    public bool Recalling;
    /// <summary>Its path from where it stands, empty while it stands.</summary>
    public List<Position2> Path = new();

    public double HealthFraction => MaxHealth > 0.0 ? Health / MaxHealth : 0.0;
}

/// <summary>One of the bot's own champion spell slots.</summary>
public sealed class SpellView
{
    public int Slot;
    public string Name = "";
    public int Rank;
    public bool Ready;
    /// <summary>A skill point may go to this slot now.</summary>
    public bool Upgradeable;
    public double Cooldown;
}

public sealed class SelfView
{
    public UnitView Unit = new();
    public SpellView[] Spells = [new() { Slot = 0 }, new() { Slot = 1 }, new() { Slot = 2 }, new() { Slot = 3 }];
    public int SkillPoints;
    public double Gold;
    public int[] Items = new int[7];
    /// <summary>The shop takes a purchase now.</summary>
    public bool CanShop;
    /// <summary>A cast is winding up or channelling.</summary>
    public bool Casting;
    /// <summary>A basic attack is winding up (a move now would cancel it).</summary>
    public bool AttackWindup;
    /// <summary>Seconds until its next basic attack may start, 0 now.</summary>
    public double AttackWait;
    public bool RecallReady;
}

public enum BrainActionKind : byte { Move, Attack, Stop, Cast, Summoner, Upgrade, Buy }

/// <summary>
/// One act, as its client sends it: IssueOrderReq 0x76 (move, attack, stop), CastSpellReq 0xA3 (cast, summoner), NPC_UpgradeSpellReq
/// 0x3E, BuyItemReq 0x88 (<see cref="BrainPackets"/>).
/// </summary>
public readonly record struct BrainAction(BrainActionKind Kind, int Slot = 0, uint Target = 0, Position2 Point = default,
    Position2 End = default, int Item = 0)
{
    public static BrainAction Move(Position2 point) => new(BrainActionKind.Move, Point: point, End: point);
    public static BrainAction Attack(uint target, Position2 at) => new(BrainActionKind.Attack, Target: target, Point: at, End: at);
    public static BrainAction Stop(Position2 at) => new(BrainActionKind.Stop, Point: at, End: at);
    public static BrainAction Cast(int slot, Position2 point, uint target = 0) => new(BrainActionKind.Cast, slot, target, point, point);
    public static BrainAction Upgrade(int slot) => new(BrainActionKind.Upgrade, slot);
    public static BrainAction Buy(int item) => new(BrainActionKind.Buy, Item: item);
}

/// <summary>What became of an act of the previous decision: whether the server's handler took it.</summary>
public readonly record struct BrainActionResult(BrainAction Action, bool Accepted);

public sealed class Observation
{
    /// <summary>Game seconds since the start.</summary>
    public double Time;
    public SelfView Self = new();
    /// <summary>The other heroes of its team, dead ones included.</summary>
    public List<UnitView> Allies = new();
    /// <summary>The enemy heroes its team sees.</summary>
    public List<UnitView> Enemies = new();
    /// <summary>Its team's minions and the enemy minions its team sees.</summary>
    public List<UnitView> Minions = new();
    /// <summary>Turrets, inhibitors and nexuses of both teams, standing or not.</summary>
    public List<UnitView> Structures = new();
    public Position2 OwnFountain;
    public Position2 EnemyFountain;
    /// <summary>The assigned lane's route, from its own side to the enemy's (empty: none).</summary>
    public List<Position2> Lane = new();
    /// <summary>The assigned lane (0 L, 1 C, 2 R).</summary>
    public int LaneId = 1;
    /// <summary>The previous decision's acts.</summary>
    public List<BrainActionResult> Results = new();
}
