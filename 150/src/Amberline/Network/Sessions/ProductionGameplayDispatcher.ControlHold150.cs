using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Simulation.Buffs;
using Amberline.Simulation.Spells;

namespace Amberline.Network.Sessions;

/// <summary>
/// 1.0.0.150: what a player presses while a control effect holds the hero is kept and carried out when the effect ends.
/// <para>
/// Evidence, Riot's replays (101 spectator files of the patches 144 to 154, two of them 1.0.0.150, and player files whose ENet
/// acknowledgements date the client's commands). After a stun, charm, taunt, fear or silence the first champion spell comes 20 to 30 ms after
/// the end of the buff (one server frame) far more often than at any later moment, and in the player files the last command had reached the
/// server 74 to 167 ms before it, during the effect. The first walk or attack comes 57 ms after the end (two frames) in the same way, also
/// after a root and Zhonya's stasis, to a new destination (stun 69 times, charm 22, root 16, stasis 3) with no command after the end.
/// The two do not replace each other: of 73 instant spells cast at the end of an effect and followed by a route within 0.4 s, 25 had it
/// 40 to 60 ms after the end.
/// </para>
/// <para>
/// Not shown by the replays, so left as it was: a summoner spell or an item pressed under control, a spell pressed in a stasis, a spell that
/// only a root blocks (CantCastWhileRooted), a spell on cooldown, sealed or without mana. Left out too: a charged spell (Varus's Piercing
/// Arrow), whose release may come before the effect ends. Reconstruction: of several clicks the last one counts, and of several
/// spells each instant one and the last normal one, as behind another spell's windup; the replays do not show the content of a command.
/// AMBERLINE_HOLD_CONTROL=0 in the server's environment drops these orders again, as before.
/// </para>
/// </summary>
internal sealed partial class ProductionGameplayDispatcher
{
    private static readonly bool HoldControl = Environment.GetEnvironmentVariable("AMBERLINE_HOLD_CONTROL") != "0";

    // Steps from the one that ends the effect (its own flush carries the buff's removal) to the one that carries out what was kept.
    private const int CastStepsAfterControl = 1, ClickStepsAfterControl = 2;

    /// <summary>What one hero was told under control: the last click, and the spells in the order of the presses.</summary>
    private sealed class ControlHeld(Entity hero)
    {
        public readonly Entity Hero = hero;
        public SessionGameplayContext? Click;
        public readonly List<(int Slot, bool Instant, SessionGameplayContext Press)> Casts = new();
        public int ClickSteps, CastSteps;
    }

    private readonly Dictionary<uint, ControlHeld> _heldBehindControl = new();
    private bool _castingControlHeld;

    private ControlHeld HeldBehindControl(Entity hero)
    {
        if (!_heldBehindControl.TryGetValue(hero.NetId, out var held) || held.Hero != hero)
            _heldBehindControl[hero.NetId] = held = new ControlHeld(hero);
        return held;
    }

    /// <summary>Keeps a click the hero cannot follow now; it replaces the one kept before, here or behind a windup or a dash.</summary>
    private void HoldClickBehindControl(SessionGameplayContext context)
    {
        if (!HoldControl) return;
        if (_windupQueued.TryGetValue(context.Hero.NetId, out var older) && older.Payload.Span[0] == 0x76) ReleaseHeld(context.Hero);
        var held = HeldBehindControl(context.Hero);
        held.Click = context with { Payload = context.Payload.ToArray() };
        held.ClickSteps = 0;
        context.Hero.CastPostponedOrder = null;
        context.Hero.HeldPlayerOrder = true;
    }

    /// <summary>Keeps a champion spell that nothing but the hero's control state refuses. False: it is refused, as any other press is.</summary>
    private bool HoldCastBehindControl(SessionGameplayContext context, SpellCastRequest request, bool normal)
    {
        if (!HoldControl || request.IsSummoner || !_spells.WaitsForControlEnd(context.Hero, request.Slot, _spells.CurrentTime)) return false;
        var held = HeldBehindControl(context.Hero);
        held.Casts.RemoveAll(press => press.Slot == request.Slot || normal && !press.Instant);
        held.Casts.Add((request.Slot, !normal, context with { Payload = context.Payload.ToArray() }));
        held.CastSteps = 0;
        return true;
    }

    /// <summary>A newer click, or a use of an object, was carried out.</summary>
    private void DropClickBehindControl(Entity hero)
    {
        if (_heldBehindControl.TryGetValue(hero.NetId, out var held)) held.Click = null;
        hero.HeldPlayerOrder = false;
    }

    /// <summary>A newer spell was cast in the step between the end of the effect and the kept press.</summary>
    private void DropCastsBehindControl(Entity hero, int slot, bool normal)
    {
        if (!_castingControlHeld && _heldBehindControl.TryGetValue(hero.NetId, out var held))
            held.Casts.RemoveAll(press => press.Slot == slot || normal && !press.Instant);
    }

    /// <summary>
    /// Runs once at the end of each step: the spells first, then the click, each through <see cref="Dispatch"/> again, which checks it like a
    /// fresh order (a click after a spell with a windup waits for its cast frame there). A hero that died loses them.
    /// </summary>
    private void ApplyHeldBehindControl()
    {
        if (_heldBehindControl.Count == 0) return;
        foreach (var (netId, held) in _heldBehindControl.ToArray())
        {
            var hero = held.Hero;
            if (!hero.Alive || _world.Get(netId) != hero)
            {
                _heldBehindControl.Remove(netId);
                if (held.Click is not null) hero.HeldPlayerOrder = false;
                continue;
            }
            held.CastSteps = SpellOwnerGate.ControlBlocks(hero) ? 0 : held.CastSteps + 1;
            held.ClickSteps = ControlBlocksClicks(hero) || IsRooted(hero) ? 0 : held.ClickSteps + 1;
            if (held.Casts.Count > 0 && held.CastSteps > CastStepsAfterControl)
            {
                var casts = held.Casts.ToArray();
                held.Casts.Clear();
                _castingControlHeld = true;
                try { foreach (var (_, _, press) in casts) Dispatch(press); }
                finally { _castingControlHeld = false; }
            }
            if (held.Click is { } click && held.ClickSteps > ClickStepsAfterControl)
            {
                DropClickBehindControl(hero);
                // An enemy that went out of sight meanwhile: the client would not send this attack now, and it would give the unit's place away.
                if (click.Payload.Span[5] != 3 || click.Target is not { } target || !WorldState.IsEnemy(hero, target) || _heroOrderVisible(hero, target))
                    Dispatch(click);
            }
            if (held.Click is null && held.Casts.Count == 0) _heldBehindControl.Remove(netId);
        }
    }

    private static bool ControlBlocksClicks(Entity hero) => hero.ForcedMove is not null || IsActionLocked(hero) || AiControlled(hero);

    /// <summary>Taunt, fear and flee: Hero.luaobj's OnOrder answers no order in these states (AI_TAUNTED, AI_FEARED, AI_FLEEING).</summary>
    private static bool AiControlled(Entity hero)
    {
        var state = CharacterState.Of(hero);
        return state.Taunted || state.Feared || hero.AnyBuffOrStatus(buff => buff.Type == BuffType.Flee);
    }
}
