using System.Text.Json;
using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Sessions;
using Amberline.Simulation.Maps;

namespace Amberline.Tests.Bots;

/// <summary>
/// The bots' lanes on Summoner's Rift (owner, 22 December 2026) as the server seats them: through the production composition, read back in
/// the bots-report.json it writes at the first tick.
/// </summary>
public static class CompositionMatchChecks
{
    [Check("brain.composition-match", Serial = true, TimeoutSeconds = 300)] // Serial: the match reads the process's map.
    public static void TheServerSeatsEachBotOnItsPlace()
    {
        // The old rule sent Nasus top, but Soraka mid and Zyra bottom beside Graves.
        TestAssert.Equal("Graves=2 Nasus=0 Skarner=jungle Soraka=2 Zyra=1", Seated("Skarner", person: null, "Zyra", "Nasus", "Graves", "Soraka", "Skarner"),
            "a team of bots");
        // The people's places count: Lux is mid, so no bot is.
        TestAssert.Equal("Amumu=jungle Ashe=2 Garen=0 Sona=2", Seated("Amumu", person: "Lux", "Amumu", "Garen", "Ashe", "Sona"), "beside a person");
        // A person with Smite jungles: no bot does, and the four bots take the three lanes.
        TestAssert.Equal("Annie=1 Ashe=2 Jax=0 Sona=2", Seated(jungler: null, person: "Nocturne", "Jax", "Annie", "Ashe", "Sona"), "beside a person who jungles");
    }

    /// <summary>Chaos's bots and where the server sent each: "champion=lane" (0 top, 1 mid, 2 bottom) or "champion=jungle".</summary>
    private static string Seated(string? jungler, string? person, params string[] bots)
    {
        var folder = Directory.CreateTempSubdirectory("amberline-composition-");
        try
        {
            // Order's person is there because a match needs one.
            var roster = new List<SessionParticipantDefinition> { new(1, 0, "Person", "Ryze", Team.Order) };
            if (person is not null)
                roster.Add(new(2, 1, "Second", person, Team.Chaos, "SummonerFlash", jungler is null ? "SummonerSmite" : "SummonerDot"));
            foreach (var bot in bots)
                roster.Add(new((ulong)roster.Count + 1, (uint)roster.Count, bot + " Bot", bot, Team.Chaos,
                    "SummonerFlash", bot == jungler ? "SummonerSmite" : "SummonerDot", IsBot: true));
            var logs = Directory.CreateDirectory(Path.Combine(folder.FullName, "data", "logs"));
            using var runtime = MatchRuntime.CreateProduction(NavigationGrid.LoadDefault(), GameData.Default, readySettleSeconds: 0.0,
                sessionLog: new FolderLog(logs.FullName), roster: roster);
            runtime.World.Clock.SetVirtual(0.0);
            var session = runtime.Session;
            session.CreateWorld();
            foreach (var seat in roster.Where(seat => !seat.IsBot))
            {
                var connection = (long)seat.PlayerId;
                TestAssert.True(session.Authenticate(connection, session.BuildKeyCheck(seat.PlayerId)) is not null, "authenticate");
                session.Spawn(connection);
                TestAssert.True(session.MarkReady(connection), "ready");
            }
            session.RunSchedulers();
            TestAssert.True(session.Started, "the match starts");
            var path = Path.Combine(logs.FullName, "bots-report.json");
            for (var tick = 0; tick < 300 && !File.Exists(path); tick++) runtime.Tick(1.0 / 30.0);
            TestAssert.True(File.Exists(path), "the brains report");
            using var report = JsonDocument.Parse(File.ReadAllText(path));
            return string.Join(" ", report.RootElement.GetProperty("Seats").EnumerateArray()
                .Select(seat => seat.GetProperty("Champion").GetString() + "=" +
                    (seat.GetProperty("Jungler").GetBoolean() ? "jungle" : seat.GetProperty("Lane").GetInt32().ToString()))
                .Order(StringComparer.Ordinal));
        }
        finally { folder.Delete(recursive: true); }
    }

    private sealed class FolderLog(string folder) : ISessionLogSink
    {
        public string? Folder => folder;
        public void Write(string category, string level, string message, IReadOnlyDictionary<string, object?>? properties = null) { }
    }
}
