using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Sessions;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL (1.0.0.150): a lane minion does not wait behind an allied champion that stands in its lane. The client's bend does not clear every
/// body, and the server left the march to it: the minion stood 3 to 5 s with its route in hand (bot matches, 22 December 2026). The wait only
/// shows with the client's movement code (AMBERLINE_EXEHOST): on the fallback engine this check passes without the fix too.
/// </summary>
public static class HeldMarchChecks150
{
    // Steps into the march at which the champion steps into the lane. On the first four the bend alone does not clear the champion; on the last
    // two a way round to the nearest lane point alone leads back behind the champion, again and again.
    private static readonly int[] BlockedAt = [133, 145, 337, 373, 225, 335];

    [Check("minions.150-a-march-goes-round-a-standing-ally", Serial = true, TimeoutSeconds = 300)] // Serial: it sets the process's map.
    public static void AMarchGoesRoundAStandingAlly()
    {
        const double step = 1.0 / 30.0;
        var map10 = GameDataPaths.Default.ForMap(GameMaps.TwistedTreeline2012);
        GameData.ConfigureDefault(map10);
        try
        {
            var failures = new List<string>();
            foreach (var blockedAt in BlockedAt)
            {
                using var runtime = MatchRuntime.CreateProduction(NavigationGrid.Load(map10), GameData.Default, readySettleSeconds: 0.0,
                    random: new SeededRandomSource(150), roster: [new(1, 0, "Ally", "Annie", Team.Order), new(2, 1, "Enemy", "Annie", Team.Chaos)],
                    mapId: GameMaps.TwistedTreeline2012);
                runtime.World.Clock.SetVirtual(0.0);
                runtime.Session.CreateWorld();
                for (var id = 1; id <= 2; id++)
                {
                    TestAssert.True(runtime.Session.Authenticate(id, runtime.Session.BuildKeyCheck((ulong)id)) is not null, "authenticate");
                    runtime.Session.Spawn(id);
                    TestAssert.True(runtime.Session.MarkReady(id), "ready");
                    runtime.Session.Participants[id - 1].Hero!.HeroAutoAcquire = false;
                }
                TestAssert.True(runtime.Session.Start(), "start");
                runtime.Waves!.AutomaticSpawningEnabled = false;
                var minion = runtime.Waves.SpawnFixture(Team.Order, MinionType.Caster, 0, "L", 0.0, 0.0);
                for (var i = 0; i < 3 + blockedAt; i++) runtime.Tick(step);
                TestAssert.True(minion.MinionState == MinionAiState.March && minion.Waypoints.Count > 2, $"step {blockedAt}: the minion marches");
                var laneEnd = minion.Waypoints[^1];
                var ally = runtime.Session.Participants[0].Hero!;
                // The champion steps in 130 ahead on the leg the minion walks (a leg shorter than that is walked out first).
                Position2 Ahead() => minion.Waypoints[0] - minion.Position;
                double Length() => Norm(Ahead());
                for (var i = 0; i < 60 && Length() <= 130.0; i++) runtime.Tick(step);
                var (ahead, length) = (Ahead(), Length());
                TestAssert.True(length > 130.0, $"step {blockedAt}: the minion walks a leg longer than 130");
                ally.Position = new Position2(minion.Position.X + ahead.X / length * 130.0, minion.Position.Z + ahead.Z / length * 130.0);
                double Left()
                {
                    var (sum, at) = (0.0, minion.Position);
                    foreach (var point in minion.Waypoints) (sum, at) = (sum + Norm(point - at), point);
                    return sum;
                }
                var (left, walkedInAll) = (Left(), 0.0);
                var from = minion.Position;
                var last = from;
                var (still, longest) = (0, 0);
                for (var i = 0; i < 180; i++)
                {
                    runtime.Tick(step);
                    still = minion.Position == last ? still + 1 : 0;
                    longest = Math.Max(longest, still);
                    walkedInAll += Norm(minion.Position - last);
                    last = minion.Position;
                }
                var walked = Math.Sqrt(Math.Pow(last.X - from.X, 2) + Math.Pow(last.Z - from.Z, 2));
                if (longest * step >= 1.0) failures.Add(FormattableString.Invariant($"step {blockedAt}: the minion stood {longest * step:0.0} s"));
                if (walked < 1000.0) failures.Add(FormattableString.Invariant($"step {blockedAt}: the minion is {walked:0} units on after 6 s"));
                var lost = walkedInAll - (left - Left());
                if (lost >= 450.0) failures.Add(FormattableString.Invariant($"step {blockedAt}: {lost:0} of the {walkedInAll:0} units walked did not bring the minion on"));
                if (minion.Waypoints.Count == 0 || minion.Waypoints[^1] != laneEnd) failures.Add($"step {blockedAt}: the minion lost the rest of its lane");
            }
            TestAssert.True(failures.Count == 0, string.Join("; ", failures));
        }
        finally { GameData.ConfigureDefault(GameDataPaths.Default); }
    }

    private static double Norm(Position2 leg) => Math.Sqrt(leg.X * leg.X + leg.Z * leg.Z);
}
