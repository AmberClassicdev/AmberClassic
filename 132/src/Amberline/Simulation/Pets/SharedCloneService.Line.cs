using Amberline.Core;

namespace Amberline.Simulation.Pets;

/// <summary>The release line's part of <see cref="SharedCloneService"/>.</summary>
public sealed partial class SharedCloneService
{
    /// <summary>
    /// A clone regenerates at its champion's level 1 rate, whatever the champion's level, plus the flat regeneration of the items it copied. Recorded
    /// 1.0.0.132 games (136 games, 22 December 2026): the clones of 30 champions replicate the record's base and one level's gain and, beyond them, 0,
    /// 1.6, 3, 3.6, 6, 8 or 19 with the regeneration items, and their health rises at that rate. Yorick's revenant keeps 15 percent of it (its
    /// script's <c>PercentHPRegenMod</c> -0.85).
    /// </summary>
    partial void ApplyLineHealthRegen(Entity clone, Entity source)
    {
        if (_data.OptionalChampion(source.ChampionName) is not { } record) return;
        SpawnedUnitRecord.ApplyHealthRegen(clone, record);
        if (_items is null) return;
        foreach (var slot in clone.Inventory)
            if (slot is not null && _items.Get(slot.ItemId) is { } item) clone.HealthRegen += item.Modifier("FlatHPRegenMod");
    }
}
