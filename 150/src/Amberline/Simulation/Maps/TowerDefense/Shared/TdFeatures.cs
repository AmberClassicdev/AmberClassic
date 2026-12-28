namespace Amberline.Simulation.Maps.TowerDefense;

/// <summary>
/// The mechanics a game can do without: AMBERLINE_TD_WITHOUT="spots,mutations,reactions,ranks" turns the named ones off, to compare or to
/// play the plain mode. Everything is on by default.
/// </summary>
public static class TdFeatures
{
    public const string Spots = "spots", Mutations = "mutations", Reactions = "reactions", Ranks = "ranks";

    /// <summary>What a game draws at random (places, bets). AMBERLINE_TD_SEED=n gives the same draw again, to try something.</summary>
    public static int Seed { get; } = int.TryParse(Environment.GetEnvironmentVariable("AMBERLINE_TD_SEED"), out var seed) ? seed : Random.Shared.Next();

    /// <summary>One against one (AMBERLINE_TD_MODE=duel); coop otherwise.</summary>
    public static bool Duel { get; } = string.Equals(Environment.GetEnvironmentVariable("AMBERLINE_TD_MODE"), "duel", StringComparison.OrdinalIgnoreCase);

    private static readonly IReadOnlySet<string> Off = Read(Environment.GetEnvironmentVariable("AMBERLINE_TD_WITHOUT"));

    public static bool Has(string feature) => !Off.Contains(feature);

    public static IReadOnlySet<string> Read(string? setting) =>
        (setting ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet(StringComparer.OrdinalIgnoreCase);
}
