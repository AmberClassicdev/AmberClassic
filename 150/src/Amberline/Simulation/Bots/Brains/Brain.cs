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

public enum UnitKind : byte { Hero, Minion, Turret, Inhibitor, Nexus, Relic, Monster }

/// <summary>A unit as the bot's team sees it. Enemy units appear only while the team sees them; structures always appear.</summary>
public sealed class UnitView
{
    /// <summary>What an allied brain seat is doing (<see cref="IBrain.Task"/>); for the trace only, empty for everyone else.</summary>
    public string Task = "";
    public uint Id;
    /// <summary>1.0.0.150 (owner, 23 December 2026): when a bot saw this enemy so, and whether it has weighed what he did to it before (UtilityBrain.Person.cs).</summary>
    public double SeenAt;
    public bool Judged;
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
    /// <summary>Amber Classic: seconds between two of its attacks (the server's own attack period, its attack speed included); 0 unknown.</summary>
    public double AttackPeriod;
    /// <summary>Amber Classic: its critical strike chance (0-1) and multiplier, the server's own stats.</summary>
    public double CritChance, CritMultiplier = 2.0;
    public double Armor;
    public double SpellBlock;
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
    /// <summary>1.0.0.150 (owner, 21 December 2026: smarter bots): how long a basic attack ordered now takes to hit it (walk, wind-up, flight).</summary>
    public double LandsIn = 0.3;
    /// <summary>The hits the units striking it now are expected to land in the next seconds, in time order: seconds from now and health taken.</summary>
    public List<(double At, double Damage)> Incoming = new();

    /// <summary>Its health <paramref name="seconds"/> from now, by <see cref="Incoming"/>.</summary>
    public double HealthAt(double seconds)
    {
        var health = Health;
        foreach (var (at, damage) in Incoming)
        {
            if (at > seconds) break;
            health -= damage;
        }
        return health;
    }
    /// <summary>A hero channelling Recall, as its ring shows to everyone who sees it.</summary>
    public bool Recalling;
    /// <summary>Crowd control keeps it from moving (stun, root, suppression, ...).</summary>
    public bool Immobile;
    /// <summary>1.0.0.150 (owner, 22 December 2026): seconds left during which blows cannot take its last point of health (Undying Rage), and
    /// during which they take nothing (Kayle's Intervention, Zhonya's Hourglass), as its aura shows; 0 without. Stasis: it does nothing either.</summary>
    public double UndyingFor, InvulnerableFor;
    public bool Stasis;
    /// <summary>1.0.0.150: seconds left of Zilean's Chrono Shift on it: killed, it comes back.</summary>
    public double RevivesFor;
    /// <summary>Amber Classic: a champion carrying Smite (its summoner spells are shown to every player): the jungler.</summary>
    public bool Smite;
    /// <summary>Amber Classic: a hero channelling a spell (Katarina's Death Lotus, Nunu's Absolute Zero, ...), as everyone who sees it can tell.</summary>
    public bool Channeling;
    /// <summary>A hero's role lane by the role rule (0 L, 1 C, 2 R), -1 unknown; a structure's lane, -1 for the base.</summary>
    public int RoleLane = -1;
    /// <summary>A Crystal Scar capture point's guardian held by the other team: it shoots like a turret but cannot be attacked.</summary>
    public bool Guardian;
    /// <summary>A fountain's turret: nothing ever takes it, so it is neither a goal nor something to hold.</summary>
    public bool Shrine;
    /// <summary>Amber Classic (Crystal Scar): a point under its own team's Garrison (SummonerOdinGarrison) or the other's (the debuff).</summary>
    public bool Garrisoned, GarrisonDebuffed;
    /// <summary>1.0.0.150 (Crystal Scar): a point's capture meter as its ring shows it, -100 (Chaos holds it) to 100 (Order holds it).</summary>
    public double Meter;
    /// <summary>1.0.0.150: seconds until a dead teammate is back, as the scoreboard shows; 0 when alive.</summary>
    public double BackIn;
    /// <summary>1.0.0.150 (Crystal Scar): the point a quest names: the team that does not hold it is asked to take it, its holder to keep it.</summary>
    public bool Quest;
    /// <summary>Amber Classic: Twitch's Deadly Venom stacks on this unit (BBGetBuffCountFromAll DeadlyVenom), shown over the unit to all.</summary>
    public int Venom;
    /// <summary>Amber Classic (owner, 18 December 2026: "Kennen uses his combos and ultimate badly"): Kennen's Mark of the Storm stacks on this
    /// hero (KennenMarkofStorm; the third one stuns).</summary>
    public int StormMarks;
    /// <summary>1.0.0.150: Darius's Hemorrhage stacks on this hero (DariusHemo), which Noxian Guillotine's damage counts.</summary>
    public int Hemorrhage;
    /// <summary>Amber Classic: a champion's buffs by name (its marks and debuffs: poison, Ablaze, Sonic Wave...), shown to all; empty for other units.</summary>
    public HashSet<string> Buffs = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Amber Classic (Crystal Scar): the point (guardian id) this hero is channeling a capture on, 0 when none.</summary>
    public uint Capturing;
    /// <summary>A hero's Sundial class (support, marksman, ...), for the roles Sundial reads (BotRole::support and carry).</summary>
    public ChampionClass? Class;
    /// <summary>
    /// A hero's ability power, kills, deaths and gold earned: what a player reads off the scoreboard (Amber Classic, owner 17 December 2026:
    /// "the bots don't understand level gaps or a fed player, so they walk to their death").
    /// </summary>
    public double AbilityPower;
    public int Kills, Deaths;
    /// <summary>Amber Classic: seconds its Flash stays down, known only when its team saw it flash (0 otherwise).</summary>
    public double FlashDown;
    /// <summary>A hero a person plays, of either team (Amber Classic: people combo harder than the brain's estimate of a bot).</summary>
    public bool Human;
    public double Gold;
    /// <summary>A hero's champion name (its chat calls), none for other units.</summary>
    public string? Champion;
    /// <summary>An allied hero a person plays (Sundial's UnitView::player); for an allied brain seat, <see cref="RoleLane"/> is its assigned lane.</summary>
    public bool Player;
    /// <summary>An allied brain seat that jungles.</summary>
    public bool Jungler;
    /// <summary>Its path from where it stands, empty while it stands.</summary>
    public List<Position2> Path = new();
    /// <summary>Amber Classic (owner, 18 December 2026: "know the other champions' spells"): an allied brain seat's spells as of its last
    /// decision (the bots of a team share them as players would talk); null for a person and for every other unit.</summary>
    public SpellView[]? Kit;

    public double HealthFraction => MaxHealth > 0.0 ? Health / MaxHealth : 0.0;

    /// <summary>A shallow copy (the human brain's snapshot of what it saw).</summary>
    public UnitView Copy() => (UnitView)MemberwiseClone();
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
    public double ManaCost;
    /// <summary>TargettingType (0 self, 1 unit, 2 area, 3 cone, 4 self area, 5 unit or location, 6 location, 7 direction, 8 drag).</summary>
    public int Targeting;
    /// <summary>SpellData*Flags (0x400 affects enemies, 0x800 friends, 0x8000 minions).</summary>
    public int Flags;
    public double Range;
    public double DisplayRange;
    public double Radius;
    public double LineWidth;
    /// <summary>CastConeAngle (half angle, degrees) and CastConeDistance of a cone spell (Sundial server.spell.cone-target-execute).</summary>
    public double ConeAngle = 45.0, ConeDistance;
    public double MissileSpeed;
    public int CastType;
    public double CastTime;
    public double Rank1Cooldown;
    /// <summary>Amber Classic: the spell data's Effect1 amount at its rank and its ability-power coefficient (Veigar's Baleful Strike 80-260, 0.6).</summary>
    public double Amount, Coefficient, Amount2;
    /// <summary>
    /// Amber Classic (owner, 18 December 2026: "find a fix" for damage estimated from the rank-5 reading): the spell's damage at its
    /// current rank, ability power aside: the scripts' rank-5 (ultimate 3) damage moved by the spell data's own EffectN amounts between
    /// that rank and this one (see BrainSeats.RankDamage); -1 where the data does not say.
    /// </summary>
    public double RankDamage = -1.0;
    /// <summary>Sundial server.bot.utility.spell-effects (<see cref="SpellEffects"/>): what the spell was seen to do; none where unlisted.</summary>
    public SpellEffect Effect;
    /// <summary>Amber Classic: what the 1.0.0.132 scripts say the spell does (<see cref="SpellKnowledge"/>); empty where nothing was read.</summary>
    public SpellFacts Facts;

    /// <summary>What another view read from the spell's record: everything but the slot, its rank, cost, cooldown and whether it is ready.</summary>
    internal void TakeRecord(SpellView other)
    {
        (Name, Targeting, Flags, Range, DisplayRange, Radius) = (other.Name, other.Targeting, other.Flags, other.Range, other.DisplayRange, other.Radius);
        (LineWidth, ConeAngle, ConeDistance, MissileSpeed) = (other.LineWidth, other.ConeAngle, other.ConeDistance, other.MissileSpeed);
        (CastType, CastTime, Rank1Cooldown) = (other.CastType, other.CastTime, other.Rank1Cooldown);
        (Amount, Coefficient, Amount2, RankDamage) = (other.Amount, other.Coefficient, other.Amount2, other.RankDamage);
        (Effect, Facts) = (other.Effect, other.Facts);
    }
}

public sealed class SummonerView
{
    public int Slot;
    /// <summary>SummonerFlash, SummonerHeal, SummonerDot, ...</summary>
    public string Name = "";
    public bool Ready;
    public double Cooldown;
    public double Range;
}

/// <summary>An inventory item with an active, cast through its spell slot (inventory index + 4).</summary>
public sealed class ItemView
{
    public int Slot;
    public int Item;
}

public sealed class SelfView
{
    public UnitView Unit = new();
    /// <summary>
    /// Amber Classic (owner, 18 December 2026: item effects, "like a human player would"): what its attacks on enemy heroes really dealt
    /// against what its attack damage, critical strikes and the hero's armour predict (on-hit items, spellblade procs, penetration),
    /// learned hit by hit (BrainSeats.HitLearner); 1 until three hits are seen.
    /// </summary>
    public double AttackFactor = 1.0;
    public SpellView[] Spells = [new() { Slot = 0 }, new() { Slot = 1 }, new() { Slot = 2 }, new() { Slot = 3 }];
    public SummonerView[] Summoners = [new() { Slot = 0 }, new() { Slot = 1 }];
    /// <summary>Owned items whose active it may use (potions, ...).</summary>
    public List<ItemView> Actives = new();
    /// <summary>Its buffs' names.</summary>
    public List<string> Buffs = new();
    /// <summary>Cho'Gath's Feast stacks on itself (0 to 6).</summary>
    public int FeastStacks;
    /// <summary>Orianna's ball on the ground (its unit), when there is one.</summary>
    public Position2? Ball;
    /// <summary>Its resource is mana (not energy, fury, heat or none).</summary>
    public bool UsesMana = true;
    public int SkillPoints;
    /// <summary>1.0.0.150: evolution points left (Kha'Zix's mEvolvePoints) and the evolved slots, one bit each (mEvolveFlag).</summary>
    public int EvolvePoints;
    public uint EvolveFlags;
    public double Gold;
    public int[] Items = new int[7];
    /// <summary>The shop takes a purchase now.</summary>
    public bool CanShop;
    /// <summary>Its champion's class (Sundial's table), for its build.</summary>
    public ChampionClass Class = ChampionClass.Fighter;
    /// <summary>Its champion's name (Jax, Warwick, ...).</summary>
    public string Champion = "";
    /// <summary>How many times it died this game.</summary>
    public int Deaths;
    /// <summary>A cast is winding up or channelling.</summary>
    public bool Casting;
    /// <summary>
    /// Amber Classic (owner, 17 December 2026: Galio's, Nunu's and Katarina's ultimates cancelled right after the cast): a channel is running
    /// (a script channel, or the cast's channel window still open); any order would end it.
    /// </summary>
    public bool Channeling;
    /// <summary>Amber Classic: in a zombie life after death (Karthus's Death Defied): it cannot move or attack, its spells are free.</summary>
    public bool Zombie;
    /// <summary>Where its own living summoned units stand (Heimerdinger's turrets, Malzahar's voidlings, ...).</summary>
    public List<Position2> Pets = new();
    /// <summary>1.0.0.150: the share of its health each of them has left, in the order of <see cref="Pets"/>.</summary>
    public List<double> PetHealth = new();
    /// <summary>Amber Classic (owner, 18 December 2026: "LeBlanc's clone should move, Shaco's too"): its controllable clone (Shaco's
    /// hallucination, LeBlanc's image, Mordekaiser's ghost), 0 when none.</summary>
    public uint Clone;
    public Position2 CloneAt;
    /// <summary>A basic attack is winding up (a move now would cancel it).</summary>
    public bool AttackWindup;
    /// <summary>Seconds until its next basic attack may start, 0 now.</summary>
    public double AttackWait;
    public bool RecallReady;
    /// <summary>Amber Classic: seconds until it respawns while dead, 0 when alive.</summary>
    public double RespawnIn;
}

public enum BrainActionKind : byte { Move, Attack, Stop, Cast, Summoner, Upgrade, Buy, Use, Sell, Pet, Release, Evolve }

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
    /// <summary>1.0.0.150: lets go of a charged spell (Varus's Piercing Arrow) toward <paramref name="point"/>: the client's charge update with its release bit.</summary>
    public static BrainAction Release(int slot, Position2 point) => new(BrainActionKind.Release, slot, 0, point, point);
    public static BrainAction Upgrade(int slot) => new(BrainActionKind.Upgrade, slot);
    /// <summary>1.0.0.150: evolves the spell of <paramref name="slot"/> (Kha'Zix): the client's NPC_UpgradeSpellReq with its evolve byte set.</summary>
    public static BrainAction Evolve(int slot) => new(BrainActionKind.Evolve, slot);
    public static BrainAction Buy(int item) => new(BrainActionKind.Buy, Item: item);
    /// <summary>Sells the item in inventory slot <paramref name="slot"/> (0-5).</summary>
    public static BrainAction Sell(int slot) => new(BrainActionKind.Sell, Slot: slot);
    /// <summary>A right-click on a useable unit (a Crystal Scar capture point): the client's UseObject.</summary>
    public static BrainAction Use(uint target, Position2 at) => new(BrainActionKind.Use, Target: target, Point: at, End: at);
    /// <summary>An order to its clone, as the client's alt-click sends it: IssueOrderReq with the clone as actor, order 6 (hard move) or 5
    /// (hard attack on <paramref name="target"/>).</summary>
    public static BrainAction PetMove(uint pet, Position2 point) => new(BrainActionKind.Pet, 6, 0, point, point, (int)pet);
    public static BrainAction PetAttack(uint pet, uint target, Position2 at) => new(BrainActionKind.Pet, 5, target, at, at, (int)pet);
}

/// <summary>What became of an act of the previous decision: whether the server's handler took it.</summary>
public readonly record struct BrainActionResult(BrainAction Action, bool Accepted);

public sealed class Observation
{
    /// <summary>1.0.0.150 (owner, 23 December 2026): for the referee alone (<see cref="FairPlay"/>), never for a brain: the unit behind an id, and the enemy
    /// shots shown here from a place the team did not see.</summary>
    internal Func<uint, Entity?> Source = _ => null;
    internal int ShotsUnseen;
    /// <summary>Game seconds since the start.</summary>
    public double Time;
    /// <summary>Amber Classic (Crystal Scar): every capture point's guardian (any team), for Garrison.</summary>
    public List<UnitView> Points = new();
    /// <summary>1.0.0.150 (Crystal Scar): both nexuses' health, as the meters at the top of the screen show it.</summary>
    public double OwnNexus, EnemyNexus;
    public SelfView Self = new();
    /// <summary>The other heroes of its team, dead ones included.</summary>
    public List<UnitView> Allies = new();
    /// <summary>The enemy heroes its team sees.</summary>
    public List<UnitView> Enemies = new();
    /// <summary>The enemy team's champions, seen or not (the loading screen shows them).</summary>
    public List<string> EnemyChampions = new();
    /// <summary>The enemy heroes that are dead now (never "missing").</summary>
    public HashSet<uint> DeadEnemies = new();
    /// <summary>1.0.0.150: seconds until each dead enemy hero is back, as the scoreboard's timers show.</summary>
    public Dictionary<uint, double> EnemyRespawns = new();
    /// <summary>1.0.0.150 (owner, 22 December 2026): the mind the bots of its team share; null when a brain is run alone (tests).</summary>
    public TeamMind? Mind;
    /// <summary>1.0.0.150 (owner, 22 December 2026): the map's walking distances and routes; null without the grid.</summary>
    public WalkGrid? Walks;
    /// <summary>Amber Classic: what past games taught its team's bots (BotMemory); null to learn and use nothing.</summary>
    public BotMemory? Memory;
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
    /// <summary>The three lanes' routes from its own side (empty on a map without them), for a brain that changes lanes.</summary>
    public List<List<Position2>> Lanes = new();
    /// <summary>Amber Classic: the Twisted Treeline's two lane routes by lane id (0 top, 2 bottom); empty elsewhere.</summary>
    public Dictionary<int, List<Position2>> SideLanes = new();
    /// <summary>The enemy heroes dead now, as the client's scoreboard shows their respawn timers.</summary>
    public int EnemiesDead;
    /// <summary>The shop's prices and recipes, as its client knows them; null: no build purchases.</summary>
    public IBrainShop? Shop;

    /// <summary>BotTuning.Gen1, for what is reckoned from the observation alone.</summary>
    internal bool Gen1;
    /// <summary>The previous decision's acts.</summary>
    public List<BrainActionResult> Results = new();
    /// <summary>The jungle monsters its team sees, alive; <see cref="UnitView.Lane"/> holds the camp's number.</summary>
    public List<UnitView> Monsters = new();
    /// <summary>Enemy line missiles in flight within 2000 (Amber Classic, owner 17 December 2026: the bots side-step skillshots).</summary>
    public List<ShotView> Shots = new();
    /// <summary>1.0.0.150: its own Spinning Axes on their way down (DravenSpinningReturn): the missile, where it lands and in how many seconds.</summary>
    public List<(uint Missile, Position2 Point, double LandsIn)> Axes = new();
    /// <summary>Amber Classic (owner, 18 December 2026: "Sivir's E only when an enemy spell is about to hit her"): enemy champions' spells cast at this
    /// bot (a unit target), with the seconds until they land: the windup left plus the flight.</summary>
    public List<IncomingSpell> Incoming = new();
    /// <summary>The map's camps, from its spawn script (static, as the client's map knows them).</summary>
    public List<CampView> Camps = new();
    /// <summary>The Dragon's and Baron Nashor's camp numbers (-1: none on this map).</summary>
    public int DragonCamp = -1, BaronCamp = -1;
    /// <summary>The match's map id (1 Summoner's Rift, 2 and 6 its variants, 4 Twisted Treeline, 8 the Crystal Scar).</summary>
    public int Map = 1;
    /// <summary>The Crystal Scar: the capture point its team goes for (its guardian; 0 none) and where it stands.</summary>
    public uint Capture;
    public Position2 CaptureAt;
    /// <summary>This seat jungles (Sundial's BotRole::jungle): its camps until 20 minutes, ganks between them.</summary>
    public bool Jungler;
    /// <summary>The map's brush patches, each by its inner grass cells (a hero's whole circle on grass); empty off Summoner's Rift.</summary>
    public IReadOnlyList<IReadOnlyList<Position2>> Brush = [];
    /// <summary>Amber Classic (owner, 18 December 2026: "the bots ward a spot already warded"): its team's living wards, a person's too.</summary>
    public List<Position2> Wards = new();
    /// <summary>Amber Classic: whether a point is walkable ground (a wall behind a hero for Condemn); null when the map's grid is not known.</summary>
    public Func<Position2, bool>? Walkable;
    /// <summary>The Crystal Scar's health relics its team sees.</summary>
    public List<UnitView> Relics = new();
    /// <summary>Amber Classic (owner, 18 December 2026: mistakes by difficulty): how the bot reads its own damage and the danger around it
    /// for now (1: as estimated).</summary>
    public double DamageRead = 1.0, DangerRead = 1.0;
    /// <summary>Amber Classic (owner, 18 December 2026: "passive, even in hard"): how much more a person's combo is feared than a bot's,
    /// and the kill margin wanted on a person (BotTuning.PersonThreat, PersonBurst).</summary>
    public double PersonThreat = 1.4, PersonBurst = 1.25;
    /// <summary>Amber Classic (Twisted Treeline, map 10): the two Shadow Altars, West then East, as both teams see them (the altars give
    /// vision of themselves to both teams, and their lock and capture show on the map); empty elsewhere.</summary>
    public List<AltarView> Altars = new();
}

/// <summary>
/// NOT RETAIL (Amber Classic): one Shadow Altar of the new Twisted Treeline (<see cref="Maps.TwistedTreelineScript.AltarState"/>): who holds
/// it, until when it is locked (the opening lock included), the capture running on it and its share done.
/// </summary>
public sealed class AltarView
{
    /// <summary>0 the West altar (TT_Buffplat_L), 1 the East one (TT_Buffplat_R).</summary>
    public int Index;
    public Position2 Position;
    /// <summary>A champion within this reach of its middle stands on it (<see cref="Maps.TwistedTreelineScript.CaptureRadius"/>).</summary>
    public double Radius = 350.0;
    public Team Owner = Team.Neutral;
    /// <summary>Game seconds until which it cannot be captured: the 2:00 unlock, then 90 s after each capture.</summary>
    public double LockedUntil;
    /// <summary>The team whose capture runs on it, neutral for none.</summary>
    public Team Capturing = Team.Neutral;
    /// <summary>That capture's share done, 0 to 1 (8 s alone on it).</summary>
    public double Progress;
    /// <summary>Seconds a capture takes alone on it.</summary>
    public double CaptureSeconds = 8.0;
}

/// <summary>One neutral camp's number and spot (Sundial's CampView, without the respawn timer the 2012 client does not show).</summary>
public sealed class CampView
{
    public int Index;
    public Position2 Position;
    /// <summary>On its team's half of the map (nearer its own fountain).</summary>
    public bool Own;
    /// <summary>Amber Classic: seconds the camp takes to come back once cleared (the map's camp table, known to every player).</summary>
    public double RespawnDelay;
    /// <summary>Amber Classic (owner, 18 December 2026: "Renekton calls Dragon, the Dragon was dead"): for Dragon and Baron, whose kills are
    /// announced to both teams, the time they come back while they are down (the camp's next spawn); 0 when up or unknown.</summary>
    public double DownUntil;
    /// <summary>1.0.0.150: when the camp comes back, known only while its team saw its last monster fall (a player times it from there); 0
    /// when up or unknown.</summary>
    public double BackAt;
    /// <summary>1.0.0.150 (owner, 21 December 2026: "use the grid for the bots"): the walk to it over the map's navigation grid (the client's
    /// own AIPath.aimesh_ngrid), in units; 0 without the grid.</summary>
    public double Walk;
    /// <summary>1.0.0.150: its monsters' statistics (the last generation that came up), empty before the first spawn or unknown.</summary>
    public IReadOnlyList<CampMonster> Monsters = [];
}

/// <summary>One monster of a camp: its health, attack damage, armour and attacks a second.</summary>
public readonly record struct CampMonster(double Hp, double Ad, double Armor, double Hits);

/// <summary>An enemy line missile in flight: where it is, its unit direction, speed, width and the distance it still flies.</summary>
/// <summary>An enemy line shot: where it is (or will start), its heading, speed, width, distance left, and the seconds before it flies.</summary>
public readonly record struct IncomingSpell(uint Caster, double Eta);

public readonly record struct ShotView(uint Id, Position2 Position, Position2 Direction, double Speed, double Width, double RangeLeft, double Delay = 0.0);
