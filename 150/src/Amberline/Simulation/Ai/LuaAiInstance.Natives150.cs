using System.Runtime.CompilerServices;
using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Scripting.Lua;
using Amberline.Simulation.Buffs;
using Amberline.Simulation.Combat;
using LuaValue = Amberline.Scripting.Lua.LuaValue;

namespace Amberline.Simulation.Ai;

/// <summary>
/// What the 150 natives need from the match and no engine interface of host/ carries. A composition root attaches one to an engine
/// (<see cref="For"/>); an engine with none (a bare check) gets the defaults, which touch nothing outside the unit.
/// </summary>
public sealed class LuaAiHooks150
{
    private static readonly ConditionalWeakTable<ILuaAiEngine, LuaAiHooks150> Attached = new();

    /// <summary>Sends the unit's facing to the clients (<c>SetLeashOrientation</c>). Null: the facing is only stored.</summary>
    public Action<Entity, Position2>? FaceDirection { get; set; }

    /// <summary>
    /// <c>AIScriptSpellBuffAdd</c>: adds the named buff to <c>holder</c> with <c>caster</c> as its caster, the wire type byte and the
    /// duration the script gave. Null: the mark is only remembered.
    /// </summary>
    public Action<Entity, Entity, string, byte, double>? AddScriptBuff { get; set; }

    /// <summary>A pet's <c>SpellBuffRemoveType</c>: removes from the unit the marks <see cref="AddScriptBuff"/> added with that type byte.</summary>
    public Action<Entity, byte>? RemoveScriptBuffs { get; set; }

    /// <summary><c>Die(unit, damageSource)</c> on a spawned unit's host (LuluFairyAI). Null: the native does nothing.</summary>
    public Action<Entity, double>? Die { get; set; }

    /// <summary>
    /// <c>FindTargetNearPosition(point, radius)</c> for a camp monster: the enemy it can attack and see that is closest to the point.
    /// Null: the engine keeps the shipped Leashed.luaobj's choice of target (LuaAiInstance.Leashed152.cs).
    /// </summary>
    public Func<Entity, Position2, double, Entity?>? FindTargetNearPosition { get; set; }

    /// <summary>The hooks of one engine, created on first use.</summary>
    public static LuaAiHooks150 For(ILuaAiEngine engine) => Attached.GetValue(engine, _ => new LuaAiHooks150());
}

/// <summary>
/// The natives the 1.0.0.150 AI scripts (DATA/Scripts) name and the 1.0.0.132 ones did not. The 150 client has none of them: they ran
/// on Riot's server, and the client exe only proves the buff type <c>BUFF_Flee</c> (28, the object after <c>BUFF_Shred</c> in its
/// constant table) and the action-state flag <c>IsFleeing</c>. Each native here is read from its name and from how the scripts call
/// it; what is a choice is marked <c>Reconstruction:</c>.
/// </summary>
public sealed partial class LuaAiInstance
{
    /// <summary>
    /// Reconstruction: how far <c>MakeFleePoint()</c> runs when the script sets no <c>FLEE_RUN_DISTANCE</c>. Hero.luaobj and
    /// Aggro.luaobj set that global to 2000 and never read it, so the native is taken to read it; Leashed, the pets and minionLib set
    /// none, and 500 is their <c>FEAR_WANDER_DISTANCE</c>.
    /// </summary>
    public const double DefaultFleeDistance = 500.0;

    private Position2? _leashedOrientation;
    private double? _petReturnRadius;
    private double _roamState;
    private bool _fleeing;
    private readonly HashSet<(uint Target, string Name)> _scriptBuffs = new();

    /// <summary>The marks <c>AIScriptSpellBuffAdd</c> put on a unit (its net id) and nothing removed yet, for the checks.</summary>
    public IReadOnlyCollection<(uint Target, string Name)> ScriptBuffs => _scriptBuffs;

    /// <summary>The facing <c>SetMyLeashedOrientation</c> took, for the checks.</summary>
    public Position2? LeashedOrientation => _leashedOrientation;

    /// <summary>
    /// Raises <c>OnFleeBegin</c> when the unit gains its first <c>BUFF_Flee</c> buff and <c>OnFleeEnd</c> when the last one leaves,
    /// read at the start of the unit's step. Reconstruction: Riot's server raised the pair from the buff itself; the shared buff code
    /// (host/) knows no flee, so the instance watches its own unit. Nothing in 1.0.0.150's data says which spell adds a flee.
    /// </summary>
    private void ObserveFlee()
    {
        var fleeing = _unit.Alive && FleeBuff() is not null;
        if (fleeing == _fleeing) return;
        _fleeing = fleeing;
        // The walk of a flee is the control walk of a fear (WalkState150); the shared buff code frees that walk only when a fear leaves.
        if (!fleeing && _unit.ForcedMove is { Effect: "Fear" } &&
            !_unit.Buffs.Any(buff => buff.Type == BuffType.Fear || buff.Name == "Fear" || buff.Payload.FearOrigin is not null))
            _unit.ForcedMove = null;
        Run(fleeing ? "OnFleeBegin" : "OnFleeEnd", () => _state.CallGlobal(fleeing ? "OnFleeBegin" : "OnFleeEnd"));
    }

    /// <summary>
    /// The state <c>SetStateAndMove</c> hands its engine. Reconstruction: the 150 scripts run a fleeing unit with
    /// <c>SetStateAndMove(AI_FLEEING, MakeFleePoint())</c> from OnFleeBegin and TimerFlee, the way they wander a feared one with
    /// <c>AI_FEARED</c>. The engines of host/ walk a unit under control only in AI_FEARED (the forced walk the client sees as a run, which
    /// drops the player's orders), so a flee of a minion, a pet, a spawned unit or a hero is handed over as that state with the flee
    /// point. A camp monster's engine walks any state, and keeps AI_FLEEING.
    /// </summary>
    private double WalkState150(double state) =>
        state == 33 && _engine is not ILuaAiLeashedEngine && FleeBuff() is not null ? 6 : state;

    private BuffState? FleeBuff() => _unit.Buffs.LastOrDefault(buff => buff.Type == BuffType.Flee);

    private void RegisterNatives150()
    {
        var hooks = LuaAiHooks150.For(_engine);

        // DistanceBetweenObjectCenterAndPoint(object, point): Leashed's leash tests, where 132 called DistanceBetweenObjectAndPoint.
        // The name is the client's GameObjHelper::BBDistanceBetweenObjectCenterAndPointSq without the square: centre to point, flat.
        _state.Register("DistanceBetweenObjectCenterAndPoint", (_, args) => new[]
        {
            LuaValue.Of(UnitOf(args, 0) is { } unit ? Distance(unit.Position, PointOf(args, 1)) : float.MaxValue),
        });

        // DistanceBetweenObjectBounds(a, b): the pets' owner and target distances, where 132 called DistanceBetweenObjects. Read from
        // the name: the centres' distance less both units' gameplay radii (the radii an attack range is measured between), never negative.
        _state.Register("DistanceBetweenObjectBounds", (_, args) =>
        {
            var first = UnitOf(args, 0);
            var second = UnitOf(args, 1);
            if (first is null || second is null) return new[] { LuaValue.Of(float.MaxValue) };
            return new[] { LuaValue.Of(Math.Max(0.0, Distance(first.Position, second.Position) - HitRadius.Of(first) - HitRadius.Of(second))) };
        });

        // GetAmImmovable(): Leashed asks it where a monster that cannot reach its target gives up (TimerAttack) and where one that
        // cannot walk home ends its retreat (TimerRetreat). Read as the unit's Immovable status, the action-state bit the client's
        // SetImmovable / GetImmovable hold (CharacterState.ImmovableBit); a rooted or stunned monster is not immovable.
        _state.Register("GetAmImmovable", (_, _) => new[]
        {
            LuaValue.Of(_unit.BuffsAndScriptStatus().Any(buff => buff.Payload.Immovable)),
        });

        // SetMyLeashedOrientation() at OnInit, SetLeashOrientation() when the walk home ends (OnStoppedMoving): the monster turns back
        // to the way it faced in its camp.
        _state.Register("SetMyLeashedOrientation", (_, _) =>
        {
            _leashedOrientation = _unit.Facing;
            return Array.Empty<LuaValue>();
        });

        _state.Register("SetLeashOrientation", (_, _) =>
        {
            if (_leashedOrientation is not { } facing) return Array.Empty<LuaValue>();
            _unit.Facing = facing;
            if (_unit.Created) hooks.FaceDirection?.Invoke(_unit, facing);
            return Array.Empty<LuaValue>();
        });

        // MakeFleePoint(): the point a fleeing unit runs to. Reconstruction: straight away from the caster of its newest flee buff.
        _state.Register("MakeFleePoint", (_, _) => new[] { PointValue(FleePoint()) });

        // GetCanAttack(unit): TempMinionAI's gate on its attack scan; the unit's CanAttack status.
        _state.Register("GetCanAttack", (_, args) => new[] { LuaValue.Of(CharacterState.Of(SelfOr(args, 0)).CanAttack) });

        // SetPetReturnRadius(unit, radius): TempMinionAI and MalzaharVoidling shrink the radius on an attack-move order.
        // "BetPetReturnRadius", which both call on a hold order, is a misspelling in the shipped scripts and stays unbound, as it
        // must have been on Riot's server: the call raises and the order's hook ends there.
        _state.Register("SetPetReturnRadius", (_, args) =>
        {
            _petReturnRadius = Number(args, 1);
            return Array.Empty<LuaValue>();
        });
        if (_engine is ILuaAiPetEngine pet)
        {
            _state.Register("GetPetReturnRadius", (_, args) =>
            {
                var unit = args.Length > 0 ? UnitOf(args, 0) : _unit;
                return new[] { LuaValue.Of(unit == _unit && _petReturnRadius is { } set ? set : pet.GetPetReturnRadius(unit)) };
            });
        }

        // AIScriptSpellBuffAdd(target, me, "PetCommandParticle", 21, 45): Pet.luaobj's mark on a pet that took a hard order. The first
        // argument is what the pet was sent to (the unit to attack, the pet itself for a walk, its owner for a return). Riot's 150
        // server sent it as a buff add on the pet (the second argument) whose caster field is the first argument, type 21, 45 s:
        // 106 adds in the 150/151 replays, 39 of them a pet naming itself, the others naming the unit that the guide recast's
        // target list has within 150 of the cast point. The client draws the order marker from that buff (PetCommandParticle.luaobj
        // preloads generic_pet_indicator*.troy; the server sends no effect). While the pet carries the mark a second add sends
        // nothing (every add in the replays follows a removal). Type 21 is BUFF_Fear and the pet is not feared: the hook adds
        // it as a mark with that wire byte. Not reproduced: Riot's duration is cut by the pet's tenacity when the named unit is an
        // enemy (19 and 29 s on clones carrying one or two 35 % items); ours is always the script's 45 s.
        _state.Register("AIScriptSpellBuffAdd", (_, args) =>
        {
            if (UnitOf(args, 0) is not { } named || Text(args, 2) is not { Length: > 0 } name) return Array.Empty<LuaValue>();
            var holder = args.Length > 1 && UnitOf(args, 1) is { } second ? second : _unit;
            _scriptBuffs.Add((holder.NetId, name));
            LuaAiHooks150.For(_engine).AddScriptBuff?.Invoke(holder, named, name, checked((byte)Number(args, 3)), Number(args, 4));
            return Array.Empty<LuaValue>();
        });

        // SpellBuffRemoveType(me, 21): Pet.luaobj clears the mark on every plain order and when its timers find nothing to do (109
        // removals, 0x79, for the 106 adds in the replays). A hero's engine binds the real native (Hero.luaobj's BUFF_Taunt); for
        // the others this removes the marks above and no other buff: 21 is BUFF_Fear, and whether Riot's native also ended a
        // pet's fear is not known (Pet.luaobj's OnOrder returns before this call while the pet is feared).
        if (_engine is not ILuaAiHeroEngine)
        {
            _state.Register("SpellBuffRemoveType", (_, args) =>
            {
                if (UnitOf(args, 0) is not { } target) return Array.Empty<LuaValue>();
                _scriptBuffs.RemoveWhere(mark => mark.Target == target.NetId);
                LuaAiHooks150.For(_engine).RemoveScriptBuffs?.Invoke(target, checked((byte)Number(args, 1)));
                return Array.Empty<LuaValue>();
            });
        }

        // LuluFairyAI.luaobj (new in 150, Pix) is the only chunk of the spawned units' host that names GetOwner and Die: its OnOrder runs
        // owner = GetOwner(); if owner == nil then Die(me, DAMAGESOURCE_INTERNALRAW); return false end. Riot's 150 server answered nil
        // while Lulu was dead and sent Pix an NpcDie on each order (one or two per 0.26 s update, killer 0, for her whole death, 1.0.0.150/151
        // replays); Pix stayed alive. Reconstruction: the dead owner reads as nil on this host only (the pets' and camps' hosts keep theirs).
        if (_engine is ILuaAiSpawnedEngine spawned)
        {
            _state.Register("GetOwner", (_, args) => new[]
            {
                ObjectOf(spawned.GetOwner(args.Length > 0 ? NetIdOf(args, 0) : _unit.NetId) is { Alive: true } owner ? owner : null),
            });
            _state.Register("Die", (_, args) =>
            {
                hooks.Die?.Invoke(args.Length > 0 ? UnitOf(args, 0) ?? _unit : _unit, Number(args, 1));
                return Array.Empty<LuaValue>();
            });
        }

        // Aggro.luaobj's OnFleeBegin sets RUN_IN_FEAR through SetRoamState, which only a camp monster's engine binds. For the other
        // families the roam state is the instance's own number: nothing reads it but the script.
        if (_engine is not ILuaAiLeashedEngine)
        {
            _state.Register("SetRoamState", (_, args) =>
            {
                _roamState = Number(args, 0);
                return Array.Empty<LuaValue>();
            });
            _state.Register("GetRoamState", (_, _) => new[] { LuaValue.Of(_roamState) });
        }
    }

    private Position2 FleePoint()
    {
        var distance = _state.TryGetGlobal("FLEE_RUN_DISTANCE", out var set) && set.ToNumber() is { } run ? run : DefaultFleeDistance;
        var source = FleeBuff() is { } flee ? _worldGet(flee.CasterNetId) : null;
        var dx = _unit.Position.X - (source?.Position.X ?? _unit.Position.X);
        var dz = _unit.Position.Z - (source?.Position.Z ?? _unit.Position.Z);
        var length = Math.Sqrt(dx * dx + dz * dz);
        // With no source, or standing on it, the unit runs the way it faces.
        var direction = length > 1e-6 ? new Position2(dx / length, dz / length) : _unit.Facing;
        var point = _unit.Position + new Position2(direction.X * distance, direction.Z * distance);
        if (_engine is not ILuaAiLeashedEngine jungle) return point;
        // Reconstruction: a camp monster's flee point stays within the script's FEAR_WANDER_DISTANCE of its leash point, the disc its
        // fear wander stays in (MakeWanderPoint(GetFearLeashPoint(), FEAR_WANDER_DISTANCE)). Leashed's OnFleeEnd runs TimerRetreat at
        // once, which sends a monster beyond LEASH_RADIUS home with its health regenerating, and a monster that ran out of sight of
        // its target finds none and goes home too; the 1.0.0.149 note says a fear no longer resets a jungle monster.
        var home = jungle.GetMyLeashedPos(_unit);
        var limit = _state.TryGetGlobal("FEAR_WANDER_DISTANCE", out var radius) && radius.ToNumber() is { } inner ? inner : 500.0;
        var fromHome = Distance(home, point);
        if (fromHome <= limit) return point;
        var scale = limit / fromHome;
        return new Position2(home.X + (point.X - home.X) * scale, home.Z + (point.Z - home.Z) * scale);
    }
}
