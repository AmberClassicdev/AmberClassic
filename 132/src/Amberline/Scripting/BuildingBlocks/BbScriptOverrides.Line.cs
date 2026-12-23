namespace Amberline.Scripting.BuildingBlocks;

/// <summary>
/// The 1.0.0.132 line's script-value rows: the per-line half of <see cref="BbScriptOverrides"/> (the shared rows stay in host/). The 1.0.0.126
/// line keeps its own copy at this path, with its own rows.
/// <para>
/// Recorded 1.0.0.132 games (archive.org lrpkts_420.7z, 264 games of our client build, 20 December 2026) show the shipped script values live
/// in 1.0.0.132, so this line adds no row and drops the shared Flash Frost row (now in the 1.0.0.126 line's copy): Flash Frost's detonation
/// stunned for 0.75 s (640 stuns), and Phosphorus Bomb's reveal ended after 4 s (516 of 540 bombs). The owner's 6 s row of 17 November 2026
/// ("NOT RETAIL") was dropped at the owner's request of 20 December 2026 ("Tout").
/// The shared Shield of Daybreak row (11 to 7 s) is in the 1.0.0.126 line's copy too: 265 recorded games (22 December 2026) announce the cast with
/// the inibin's 11/10/9/8/7 and then set the slot (0x8B, when the buff ends) to the script's 12/11/10/9/8, 33 of 33.
/// The shared Noxious Blast row (3.25 s to 3 s) stays: retail announced 3.25 s but ticked three times, at +0.25, +1.3 and +2.35 s, while this
/// engine runs the script's first tick at the add and so ticks four times in 3.25 s. The row keeps retail's three ticks and damage; the
/// announced duration stays 0.25 s short of retail's.
/// </para>
/// </summary>
internal static class BbScriptOverridesLine
{
    public static readonly BbScriptOverrides.Row[] Rows = [];
}
