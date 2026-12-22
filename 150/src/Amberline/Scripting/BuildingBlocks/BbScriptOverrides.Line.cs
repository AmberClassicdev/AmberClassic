namespace Amberline.Scripting.BuildingBlocks;

/// <summary>
/// The 1.0.0.150 line's script-value rows: the per-line half of <see cref="BbScriptOverrides"/> (the shared rows stay in host/). The 1.0.0.126
/// line keeps its own copy at this path, with no rows, so its scripts load as shipped.
/// <para>
/// NOT RETAIL, port 150: the old champions run their 1.0.0.132 scripts, so a number a 132 script writes itself (a table or a literal) keeps its
/// 132 value when a patch between 1.0.0.133 and 1.0.0.150 changed it. The rows of <c>BbScriptOverrides.Line150.*.cs</c> load the 150 value,
/// each with its patch note (owner decision 19 December 2026: "aussi fidèle que possible"). They are split by champion name so that
/// several people can add rows at once.
/// </para>
/// </summary>
internal static partial class BbScriptOverridesLine
{
    // The 132 line's one row (Phosphorus Bomb's reveal at the wiki's 6 s) is not kept: the shipped 4 s are what Riot's 1.0.0.150/151 servers ran.
    // The buff that holds the reveal and its effect ended 4.0 to 4.3 s after the bomb in 156 casts of 165 (150/replays), never later.

    // Properties, not fields: the parts live in other files of this partial class, whose static initializers have no set order.
    public static BbScriptOverrides.Row[] Rows => [.. ChampionsAtoI, .. ChampionsJtoR, .. ChampionsOtoR, .. ChampionsStoZ];
}
