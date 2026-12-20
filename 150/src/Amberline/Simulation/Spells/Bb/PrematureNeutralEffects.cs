using System.Runtime.CompilerServices;
using Amberline.Core;

namespace Amberline.Simulation.Spells.Bb;

/// <summary>
/// The effects a camp monster's own scripts create while it is bound, before the create burst that announces it (JungleScheduler.SpawnMember
/// binds the character first so that the burst carries the buffs the script added). Such an effect names a unit no client knows yet, so it
/// waits here and is created right after the burst, in the order the scripts made them.
/// <para>
/// Riot's 1.0.0.151 ARAM replay 8ee38b94 (protocol 150): each Proving Grounds health relic (NeutralMinionSpawn's OdinShieldRelic camps) goes
/// out as 0xE6 (camp), 0x60 (CreateNeutral), then 0x85 FXCreateGroup of odin_heal_rune.troy bound to the relic, the effect
/// OdinShieldRelicAura's OnBuffActivate creates. The relic itself is NoRender (the same script): without the rune it is invisible. Before
/// this the create was dropped as premature and no client ever saw an ARAM relic.
/// </para>
/// </summary>
internal static class PrematureNeutralEffects
{
    private static readonly ConditionalWeakTable<Entity, List<Action>> Waiting = new();

    /// <summary>Whether a create that names <paramref name="unit"/> waits for its burst: a camp monster not yet on the wire.</summary>
    public static bool Waits(Entity? unit) => unit is { Kind: EntityKind.Neutral, Created: false, Placemarker: false };

    public static void Defer(Entity unit, Action create)
    {
        lock (Waiting) Waiting.GetOrCreateValue(unit).Add(create);
    }

    /// <summary>Creates what waited for <paramref name="unit"/>, once its create burst is out (<see cref="Entity.Created"/>).</summary>
    public static void Release(Entity unit)
    {
        List<Action>? creates;
        lock (Waiting)
        {
            if (!Waiting.TryGetValue(unit, out creates)) return;
            Waiting.Remove(unit);
        }
        foreach (var create in creates) create();
    }
}
