namespace Amberline.Scripting.BuildingBlocks;

/// <summary>
/// NOT RETAIL, port 150: 1.0.0.133-1.0.0.150 values for the 1.0.0.132 scripts of the old champions O to R (see BbScriptOverridesLine), except
/// Olaf (J-N part). Each group has its own file so that several people can add rows at once: Orianna, Ryze and Rammus, and the rest
/// (Pantheon, Poppy, Renekton, Riven, Rumble).
/// </summary>
internal static partial class BbScriptOverridesLine
{
    private static BbScriptOverrides.Row[] ChampionsOtoR => [.. ChampionsOrianna, .. ChampionsRyzeRammus, .. ChampionsPtoR];
}
