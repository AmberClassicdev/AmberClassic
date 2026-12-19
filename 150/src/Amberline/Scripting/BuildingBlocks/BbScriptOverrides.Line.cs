namespace Amberline.Scripting.BuildingBlocks;

/// <summary>
/// The 1.0.0.132 line's script-value rows: the per-line half of <see cref="BbScriptOverrides"/> (the shared rows stay in host/). The 1.0.0.126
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
    /// <summary>
    /// NOT RETAIL: owner decision 17 November 2026: the wiki's 6 s over the shipped script's 4 s. Phosphorus Bomb's reveal is the caster's self buff
    /// (SelfExecute, BBSpellBuffAdd Duration 4); its OnBuffDeactivate removes the perception bubble, which the script adds for 6 s, so the shipped
    /// reveal ends at 4 s. The row loads 6 into that literal (the bubble stays 6). The wiki's patch notes for 1.0.0.129 (change list 129.09) say the reveal
    /// lasts 6 s.
    /// </summary>
    private static BbScriptOverrides.Row[] Line132Rows =>
    [
        new("PhosphorusBomb", "Duration", null, [4.0], [6.0],
            "NOT RETAIL: owner decision 17 November 2026: the wiki's 6 s over the shipped script's 4 s (V1.0.0.129 patch notes, change list 129.09)."),
    ];

    // Properties, not fields: the parts live in other files of this partial class, whose static initializers have no set order.
    public static BbScriptOverrides.Row[] Rows => [.. Line132Rows, .. ChampionsAtoI, .. ChampionsJtoR, .. ChampionsOtoR, .. ChampionsStoZ];
}
