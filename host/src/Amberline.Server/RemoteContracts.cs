namespace Amberline.Server;

// Batch 825: RemoteCatalog and GuestInvitation went with the Host executable's HTTPS API; the Platform's GameManager uses these.
/// <summary>MapId is the server's <c>--map-id</c>: 1 (Summoner's Rift), 2 (the Harrowing rift, Autumn), 3 (the Basic Tutorial), 4 (Twisted Treeline) or 8 (The Crystal Scar); the Platform picks it.
/// Mode is the server's <c>--game-mode</c>; null plays the map's own (<c>GameMaps.ModeOf</c>). Batch 669: Battle Training is map 1 in TUTORIAL.</summary>
public sealed record CreateGameRequest(Guid RequestId, MatchPlayer[] Players, int MapId = 1, string? Mode = null);
public sealed record RemoteSeat(int Id, MatchPlayer Player, bool Claimed, bool Yours, bool Connected, bool Loaded);
public sealed record RemoteGame(Guid Id, string Owner, string State, int Port, RemoteSeat[] Seats,
    bool CanStop, string? Error);
public sealed record JoinGameReply(int Port, int PlayerId, string Key);
public sealed record ManagedMatchStatus(bool Started, bool Finished, int[] Connected, int[] Loaded);
/// <summary>
/// NOT RETAIL (Amber Classic): a player's "!bug" chat line, as a managed game server prints it on its output after <see cref="Prefix"/>
/// (one line of JSON, non-ASCII characters escaped). The platform's GameManager adds the report id, the time, the game id and the host
/// version, and appends it to the bug-report file.
/// </summary>
public sealed record ManagedBugReport(string Text, string? Account, string? Champion, string? Map, string? Mode, int? GameSeconds)
{
    public const string Prefix = "host.bug ";
}
