using Amberline.Core;

namespace Amberline.Network.Sessions;

/// <summary>
/// NOT RETAIL (Amber Classic): a "!bug" line a player typed in the in-game chat. The chat service keeps it from the other players and
/// hands it to <see cref="DuelSession.BugReported"/>; the shipped server passes it to the platform, which appends it to its bug-report file.
/// </summary>
/// <param name="Text">What follows "!bug", trimmed: <see cref="MinimumLength"/> to <see cref="MaximumLength"/> characters.</param>
/// <param name="Account">The summoner name of the seat that sent it.</param>
/// <param name="GameSeconds">The in-game clock (whole seconds) when it was sent; null before the match starts.</param>
public sealed record BugReport(string Text, string Account, string Champion, string Map, string Mode, int? GameSeconds)
{
    /// <summary>The chat prefix, matched without regard to case.</summary>
    public const string Prefix = "!bug";

    /// <summary>The owner, 30 December 2026: at least 3 characters, and no wait between two reports.</summary>
    public const int MinimumLength = 3;

    public const int MaximumLength = 1000;

    /// <summary>The name a report gives the map.</summary>
    public static string MapName(int mapId, string mode) => mapId switch
    {
        _ when GameMaps.IsRift(mapId) => "Summoner's Rift",
        GameMaps.Tutorial => GameMaps.IsAram(mapId, mode) ? "The Proving Grounds" : "Tutorial",
        GameMaps.CrystalScar => "Crystal Scar",
        GameMaps.TwistedTreeline or GameMaps.TwistedTreeline2012 => "Twisted Treeline",
        _ => $"Map {mapId}",
    };
}
