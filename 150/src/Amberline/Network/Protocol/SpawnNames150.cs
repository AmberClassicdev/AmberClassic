using System.Runtime.CompilerServices;
using Amberline.Core;

namespace Amberline.Network.Protocol;

/// <summary>
/// 1.0.0.150 (20 December 2026): the name a script unit's SpawnMinion carries at 0x28 (150) is the Name its BBSpawnMinion gave (PlagueBlock,
/// HiddenMinion, "Noxious Trap" for Nidalee's and Teemo's traps, "Cupcake Trap", Inky/Blinky/Clyde...), as Riot's 150/151 replays show (lettre C).
/// <see cref="Entity.Name"/> holds the skin, which the creation for an observer (ProductionServices) wrote in both fields. The name is kept
/// here, beside the entity (Entity is shared with the 132 line).
/// </summary>
public static class SpawnNames150
{
    private static readonly ConditionalWeakTable<Entity, string> Names = new();

    public static void Set(Entity unit, string name)
    {
        if (!string.IsNullOrWhiteSpace(name)) Names.AddOrUpdate(unit, name);
    }

    public static string? Of(Entity unit) => Names.TryGetValue(unit, out var name) ? name : null;
}
