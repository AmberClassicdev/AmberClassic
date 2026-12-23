namespace Amberline.Simulation.Maps.TowerDefense.Hero;

/// <summary>When augments are offered and which three. No engine in here.</summary>
public static class AugmentDraft
{
    /// <summary>A choice after every fifth wave.</summary>
    public const int Every = 5;
    public const int Cards = 3;
    /// <summary>New draws a player may ask for in a game.</summary>
    public const int Redraws = 1;

    // One tier for the three cards, so that no draw has an obvious answer. The last entry goes on for the endless mode.
    private static readonly AugmentTier[] Order =
        [AugmentTier.Silver, AugmentTier.Gold, AugmentTier.Silver, AugmentTier.Violet, AugmentTier.Gold, AugmentTier.Silver, AugmentTier.Violet, AugmentTier.Gold];

    public static AugmentTier? TierAfter(int wave) =>
        wave <= 0 || wave % Every != 0 ? null : Order[(wave / Every - 1) % Order.Length];

    /// <summary>
    /// Up to three cards of the tier, each of another family. Nothing already taken, nothing <paramref name="fits"/> refuses, and nothing of
    /// <paramref name="avoid"/> (the cards a new draw replaces) unless there is no other. A tier that runs out is filled up from the others.
    /// </summary>
    public static IReadOnlyList<Augment> Draw(AugmentTier tier, IReadOnlyCollection<string> taken, Func<Augment, bool> fits, Random random,
        IReadOnlyCollection<string>? avoid = null)
    {
        var open = AugmentCatalog.All.Where(augment => !taken.Contains(augment.Id) && fits(augment)).ToArray();
        random.Shuffle(open);
        var drawn = new List<Augment>();
        foreach (var augment in open.OrderBy(augment => avoid?.Contains(augment.Id) == true).ThenBy(augment => Math.Abs((int)augment.Tier - (int)tier)))
        {
            if (drawn.Count == Cards) break;
            if (drawn.All(card => card.Family != augment.Family)) drawn.Add(augment);
        }
        return drawn;
    }
}
