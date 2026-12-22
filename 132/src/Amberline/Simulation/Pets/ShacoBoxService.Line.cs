using Amberline.Core;
using Amberline.Data;

namespace Amberline.Simulation.Pets;

/// <summary>The release line's part of <see cref="ShacoBoxService"/>.</summary>
public sealed partial class ShacoBoxService
{
    /// <summary>A box carries its record's pool (60), which its script empties by 0.5 every half second: the time bar of the recorded 1.0.0.132 games.</summary>
    static partial void ApplyLinePool(Entity box, ChampionData record) => SpawnedUnitRecord.ApplyPool(box, record);
}
