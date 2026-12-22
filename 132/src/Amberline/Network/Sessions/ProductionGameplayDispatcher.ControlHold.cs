using Amberline.Core;
using Amberline.Simulation.Buffs;

namespace Amberline.Network.Sessions;

/// <summary>
/// 1.0.0.132: a click given while a control effect holds the hero is kept and carried out when the effect ends.
/// <para>
/// Evidence, the 264 recorded 1.0.0.132 games: after a control effect of 0.4 s or more, the hero's first route comes 40 to 60 ms after the
/// buff's removal (two server frames) far more often than at any other moment. Counts in steps of 20 ms from the removal: stun 683, 727, 2968,
/// 1037, 1263, 432, 198; root 61, 86, 397, 140, 155, 49, 33; taunt 29, 66, 315, 106, 142, 33, 21; fear 20, 32, 178, 84, 86, 28, 4; a
/// displacement 126, 136, 679, 198, 280, 79, 46; Zhonya's stasis 3, 8, 33, 7, 9, 1, 0. After a stun the same peak stands for the routes that end
/// elsewhere than the route walked before it, with no attack around (809 against 171 and 186 in the two steps before).
/// </para>
/// <para>
/// A spell pressed under the effect is not kept: the first champion spell after a stun has no such peak (69, 27, 18, 10, 49, 42, 40 in the same
/// steps) and rises only from 160 ms, a player's own reaction. Reconstruction: of several clicks the last one counts; the replays do not
/// show the content of a command. AMBERLINE_HOLD_CONTROL=0 in the server's environment drops these clicks again, as before.
/// </para>
/// </summary>
internal sealed partial class ProductionGameplayDispatcher
{
    private static readonly bool HoldControl = Environment.GetEnvironmentVariable("AMBERLINE_HOLD_CONTROL") != "0";

    // Steps from the one that ends the effect (its own flush carries the buff's removal) to the one that carries out the click.
    private const int ClickStepsAfterControl = 2;

    private sealed class ControlHeldClick(Entity hero, SessionGameplayContext click)
    {
        public readonly Entity Hero = hero;
        public readonly SessionGameplayContext Click = click;
        public int Steps;
    }

    private readonly Dictionary<uint, ControlHeldClick> _clicksBehindControl = new();

    /// <summary>Keeps a click the hero cannot follow now; it replaces the one kept before, here or behind a windup or a dash.</summary>
    private void HoldClickBehindControl(SessionGameplayContext context)
    {
        if (!HoldControl) return;
        if (_windupQueued.TryGetValue(context.Hero.NetId, out var older) && older.Payload.Span[0] == 0x76) ReleaseHeld(context.Hero);
        _clicksBehindControl[context.Hero.NetId] = new ControlHeldClick(context.Hero, context with { Payload = context.Payload.ToArray() });
        context.Hero.CastPostponedOrder = null;
        context.Hero.HeldPlayerOrder = true;
    }

    /// <summary>A newer click, or a use of an object, was carried out.</summary>
    private void DropClickBehindControl(Entity hero)
    {
        if (_clicksBehindControl.Remove(hero.NetId)) hero.HeldPlayerOrder = false;
    }

    /// <summary>
    /// Runs once at the end of each step: a click whose hero is free goes through <see cref="Dispatch"/> again, which checks it like a fresh
    /// order. A hero that died loses it.
    /// </summary>
    private void ApplyClicksBehindControl()
    {
        if (_clicksBehindControl.Count == 0) return;
        foreach (var (netId, held) in _clicksBehindControl.ToArray())
        {
            var hero = held.Hero;
            if (!hero.Alive || _world.Get(netId) != hero)
            {
                _clicksBehindControl.Remove(netId);
                hero.HeldPlayerOrder = false;
                continue;
            }
            held.Steps = ControlBlocksClicks(hero) ? 0 : held.Steps + 1;
            if (held.Steps <= ClickStepsAfterControl) continue;
            DropClickBehindControl(hero);
            // An enemy that went out of sight meanwhile: the client would not send this attack now, and it would give the unit's place away.
            var click = held.Click;
            if (click.Payload.Span[5] != 3 || click.Target is not { } target || !WorldState.IsEnemy(hero, target) || _heroOrderVisible(hero, target))
                Dispatch(click);
        }
    }

    private static bool ControlBlocksClicks(Entity hero) =>
        hero.ForcedMove is not null || IsActionLocked(hero) || IsRooted(hero) || AiControlled(hero);

    /// <summary>Taunt and fear: Hero.luaobj's OnOrder answers no order in these states (AI_TAUNTED, AI_FEARED).</summary>
    private static bool AiControlled(Entity hero)
    {
        var state = CharacterState.Of(hero);
        return state.Taunted || state.Feared;
    }
}
