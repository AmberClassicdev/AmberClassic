namespace Amberline.Simulation.BehaviorTrees;

/// <summary>
/// The opening ceremony's release time (the Dominion game start).
/// <para>
/// The shipped ceremony releases the champions when the game time passes <see cref="ShippedReleaseSeconds"/>
/// (<c>LEVELS/Map8/Scripts/OdinScriptBehaviorTrees.xml</c>, tree <c>OdinOpeningCeremony</c>, the <c>GreaterFloat</c> node on
/// <c>CurrentTime</c> with <c>RightHandSide</c> 45, line 4746). The 132 line moved it to 80 s (owner, 29 October 2026, NOT RETAIL); the 150 keeps
/// the shipped 45 (owner decision of 19 December 2026: everything that is not 150 goes), so <see cref="ReleaseOverride"/> changes nothing.
/// </para>
/// </summary>
public static class OpeningCeremonyTiming
{
    /// <summary>The shipped release, as the tree states it (OdinScriptBehaviorTrees.xml:4746).</summary>
    public const double ShippedReleaseSeconds = 45.0;

    /// <summary>The release (and the game start): the shipped 45 s.</summary>
    public const double ReleaseSeconds = ShippedReleaseSeconds;

    /// <summary>
    /// The 132 line sent the first start announcement (OnStartGameMessage1) from the quest host 30 s before its moved release (NOT
    /// RETAIL). In the 150 the shipped <c>Announcement_OnStartGame</c> node with <c>FirstMessage</c> true sends it when it runs
    /// (BehaviorLeaves.StartAnnouncement), so the quest host's own send never comes due.
    /// </summary>
    public const double FirstAnnouncementSeconds = double.PositiveInfinity;

    private const string ShippedFile = "OdinScriptBehaviorTrees.xml";
    private const string CeremonyTree = "OdinOpeningCeremony";

    /// <summary>
    /// Returns the literal a binding should carry. Only the one shipped threshold changes: a <c>GreaterFloat</c> right-hand side of 45
    /// in the opening ceremony tree of the Crystal Scar's behaviour-tree file. Every other binding is returned as read.
    /// </summary>
    public static string ReleaseOverride(string source, string tree, string nodeType, string parameterName, string value)
    {
        var shipped = nodeType == "GreaterFloat" && parameterName == "RightHandSide" && tree == CeremonyTree
            && value == "45" && source.EndsWith(ShippedFile, StringComparison.OrdinalIgnoreCase);
        return shipped ? ReleaseSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture) : value;
    }
}
