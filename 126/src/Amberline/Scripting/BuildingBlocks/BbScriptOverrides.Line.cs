namespace Amberline.Scripting.BuildingBlocks;

/// <summary>
/// The 1.0.0.126 line's script-value rows. This is the per-line half of <see cref="BbScriptOverrides"/>, whose shared rows stay in host/.
/// The Flash Frost row was shared until 20 December 2026; the 1.0.0.132 line dropped it when its recorded games showed the shipped
/// 0.75 s live there, and this line keeps it unchanged. The 1.0.0.132 line keeps its own copy at this path.
/// </summary>
internal static class BbScriptOverridesLine
{
    public static readonly BbScriptOverrides.Row[] Rows =
    [
        // Reconstruction (batch 350): a scalar row (one shipped value). The second press detonates the missile in OnBuffDeactivate with
        // BBApplyStun Duration 0.75; the flight's end stuns for 1, as the tooltip and inibin effect 4 say. The wiki dates the fix before 1.0.0.126.
        new("FlashFrost", "Duration", null,
            [0.75], [1.0],
            "Anivia/Patch_history V1.0.0.111: \"Fixed a bug where it stunned for 0.75 seconds instead of 1 second as the tooltip stated.\""),
    ];
}
