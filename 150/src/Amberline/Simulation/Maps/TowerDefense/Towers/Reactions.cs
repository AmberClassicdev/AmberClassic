namespace Amberline.Simulation.Maps.TowerDefense.Towers;

/// <summary>
/// What the effects of two different towers do together on one enemy. The two halves of a fusion are one tower: its strength is its own bonus.
/// </summary>
public static class Reactions
{
    /// <summary>Slowed by one tower and burning from another: this many seconds of the burn strike at once.</summary>
    public const double ShockSeconds = 2.5;
    /// <summary>The least time between two of them on one enemy.</summary>
    public const double ShockRest = 4.0;
    /// <summary>What a physical tower adds to its blows on an enemy that another tower stunned.</summary>
    public const double ShatterBonus = 0.25;

    /// <param name="slower">The tower whose slow holds the enemy now, if any.</param>
    /// <param name="burner">The tower whose burn is on it now, if any.</param>
    public static bool Shocks(object? slower, object? burner, double now, double restUntil) =>
        slower is not null && burner is not null && !ReferenceEquals(slower, burner) && now >= restUntil;

    /// <param name="stunner">The tower whose stun holds the enemy now, if any.</param>
    public static double Shatter(object? stunner, object striker, bool magic) =>
        stunner is not null && !magic && !ReferenceEquals(stunner, striker) ? 1.0 + ShatterBonus : 1.0;
}
