using System.Text.Json;
using Amberline.Network.Sessions;
using RtmpSharp.IO;
using RtmpSharp.IO.AMF3;
using static Amberline.Platform.AirWire;

namespace Amberline.Platform;

/// <summary>
/// 1.0.0.150 line: the two Ranked Teams statistics calls AIR 1.70 added to playerStatsService (1.52 has neither). The team profile's Stats tab
/// asks <c>getTeamAggregatedStats(teamId)</c> (TeamStatsProxy.retrieveStats) and reads an ArrayCollection of TeamAggregatedStatsDTO
/// (onGotStats; anything else is read as no stats); its match history asks <c>getTeamEndOfGameStats(teamId, gameId)</c> for one game
/// (HistoryProxy.loadMatchDetails) and shows the EndOfGameStats it gets (onGetDetailsSuccess). A refusal of either shows the RT module's
/// service error, which is what this platform answered before.
/// </summary>
public static partial class AirGameDtos
{
    /// <summary>
    /// One TeamAggregatedStatsDTO per Ranked Teams queue the team has played, each listing a TeamPlayerAggregatedStatsDTO for every summoner
    /// who played for the team in that queue (playerId the summoner id, as in the roster) with that summoner's AggregatedStats over those
    /// games only (the profile's own aggregation, <see cref="AirProfileDtos.AggregatedStats"/>). A summoner whose login the host deleted is
    /// left out. Reconstruction: retail's choice of players (past members or not) and its handling of a queue with no games are not recorded.
    /// </summary>
    public static ArrayCollection TeamAggregatedStats(PlatformAccounts accounts, PlatformTeam team)
    {
        ArgumentNullException.ThrowIfNull(accounts);
        ArgumentNullException.ThrowIfNull(team);
        var games = accounts.TeamGames(team.Id);
        var rows = new List<object>();
        foreach (var queue in AirLine.RankedTeamQueues)
        {
            var played = games.Where(game => game.QueueType == queue.Type).ToArray();
            if (played.Length == 0) continue;
            var side = played.Select(game => game.Result.Players.Where(player => !player.IsBot && SideOf(game) == player.Team)).SelectMany(p => p)
                .Select(player => (long)player.PlayerId).Distinct().ToArray();
            var players = new List<object>();
            foreach (var summonerId in side)
            {
                if (accounts.FindSummoner(summonerId) is not { } account) continue;
                var receipts = played.Where(game => game.Result.Players.Any(p => (long)p.PlayerId == summonerId && p.Team == SideOf(game)))
                    .Select(game => game.Receipt);
                players.Add(Object(AirProtocolNames.TeamPlayerAggregatedStatsDTO, ("playerId", (double)summonerId),
                    ("aggregatedStats", AirProfileDtos.AggregatedStats(account, "CLASSIC", receipts))));
            }
            rows.Add(Object(AirProtocolNames.TeamAggregatedStatsDTO, ("teamId", AirTeamDtos.TeamId(team.Id)), ("queueType", queue.Type),
                ("playerAggregatedStatsList", List(players))));
        }
        return List(rows);
    }

    /// <summary>
    /// One of the team's games as the match details view shows it: the stored result seen from the team's side (its players first), with
    /// both teams as named when they played (myTeamInfo, otherTeamInfo) and the team's rating change. Nobody earns anything from a past
    /// game, so every reward is 0 and the practice panel stays hidden (both counts -1). Null when the team did not play that game.
    /// Reconstruction: which viewer fields (userId, skin, the totals) retail filled for a past game is not recorded; userId is the
    /// asking summoner, skinName and skinIndex are empty.
    /// </summary>
    public static AsObject? TeamEndOfGameStats(PlatformAccounts accounts, PlatformTeam team, long gameId, PlatformAccount viewer)
    {
        ArgumentNullException.ThrowIfNull(accounts);
        ArgumentNullException.ThrowIfNull(team);
        ArgumentNullException.ThrowIfNull(viewer);
        if (accounts.TeamGames(team.Id).FirstOrDefault(game => game.Receipt.GameId == gameId) is not { } game) return null;
        var result = game.Result;
        var queue = PlatformGames.QueueOf(game.Receipt.QueueId);
        var mine = SideOf(game);
        AsObject Row(PlayerMatchResult player)
        {
            var account = player.IsBot ? null : accounts.FindSummoner((long)player.PlayerId);
            return PlayerResult((int)gameId, result, player, account?.ProfileIconId ?? 0, account?.Loadout.SummonerLevel ?? player.Level);
        }
        var dto = Object(AirProtocolNames.EndOfGameStats, ("gameId", (double)gameId), ("userId", (double)viewer.SummonerId),
            ("gameLength", AirWhole(result.DurationSeconds)), ("gameType", GameTypeOf(result.Mode, queue?.GameType ?? "RANKED_TEAM_GAME")),
            ("gameMode", result.Mode), ("queueType", game.QueueType), ("ranked", true), ("invalid", false),
            ("skinName", ""), ("skinIndex", 0d), ("leveledUp", false), ("newSpells", List([])), ("pointsPenalties", List([])),
            ("difficulty", ""), ("elo", game.Side.Rating?.After ?? 0),
            ("eloChange", game.Side.Rating is { } change ? change.After - change.Before : 0),
            ("myTeamInfo", AirTeamDtos.TeamInfo(game.Side)), ("otherTeamInfo", AirTeamDtos.TeamInfo(game.Opponent)),
            ("myTeamStatus", accounts.IsProvisional(team) ? "PROVISIONAL" : "RANKED"),
            ("customMinutesLeftToday", -1d), ("coOpVsAiMinutesLeftToday", -1d),
            ("teamPlayerParticipantStats", List(result.Players.Where(p => p.Team == mine).Select(Row))),
            ("otherTeamPlayerParticipantStats", List(result.Players.Where(p => p.Team != mine).Select(Row))));
        foreach (var field in new[] { "basePoints", "boostIpEarned", "boostXpEarned", "completionBonusPoints", "experienceEarned", "experienceTotal",
                     "expPointsToNextLevel", "firstWinBonus", "ipEarned", "ipTotal", "locationBoostIpEarned", "locationBoostXpEarned",
                     "loyaltyBoostIpEarned", "loyaltyBoostXpEarned", "odinBonusIp", "practiceMinutesPlayedToday", "customMsecsUntilReset",
                     "coOpVsAiMsecsUntilReset", "queueBonusEarned", "talentPointsGained", "timeUntilNextFirstWinBonus" })
            dto[field] = 0d;
        return dto;
    }

    // The side ("Order" or "Chaos") the team played on in that game.
    private static string SideOf(PlatformTeamGame game) =>
        game.Receipt.Teams!.First(side => side.Value.TeamId == game.Side.TeamId).Key;
}
