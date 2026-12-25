using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Sessions;

namespace Amberline.Tests.Core;

/// <summary>
/// The respawn time of a hero in a zombie life (Zyra's plant form). On the Crystal Scar it starts when that life ends
/// (DeathTimeSettings*StartDeathTimerForZombies off), so having none before is no lifecycle violation there. On Summoner's Rift the death
/// itself starts it, and one that is missing is still reported.
/// </summary>
public static class ZombieLifeRespawnChecks150
{
    [Check("core.zombie-life-respawn-time-by-map", Serial = true)]
    public static void TheRespawnTimeOfAZombieLifeFollowsTheMap()
    {
        foreach (var (map, atDeath) in new[] { (GameMaps.CrystalScar, false), (GameMaps.Normal, true) })
        {
            GameData.ConfigureDefault(GameDataPaths.Default.ForMap(map));
            try
            {
                var roster = new[]
                {
                    new SessionParticipantDefinition(1, 0, "Order", "Zyra", Team.Order),
                    new SessionParticipantDefinition(2, 1, "Chaos", "Annie", Team.Chaos),
                };
                using var runtime = MatchRuntime.CreateProduction(NavigationGrid.Load(GameDataPaths.Default.ForMap(map)), GameData.Default,
                    readySettleSeconds: 0.0, roster: roster, mapId: map);
                runtime.World.Clock.SetVirtual(0.0);
                runtime.Session.AfkTrackingDisabled = true;
                runtime.Session.CreateWorld();
                for (var id = 1; id <= roster.Length; id++)
                {
                    TestAssert.True(runtime.Session.Authenticate(id, runtime.Session.BuildKeyCheck((ulong)id)) is not null, "authenticate");
                    runtime.Session.Spawn(id);
                    TestAssert.True(runtime.Session.MarkReady(id), "ready");
                }
                TestAssert.True(runtime.Session.Start(), $"the map {map} match starts");
                var reports = new List<string>();
                runtime.World.StrictInvariants = false;
                runtime.Lifecycle.AttachReporter(violation => reports.Add(violation.Component));
                void Run(double seconds)
                {
                    for (var i = 0; i < seconds * 30; i++) runtime.Tick(1.0 / 30.0);
                }

                Run(0.2);
                var zyra = runtime.Session.Participants[0].Hero!;
                var annie = runtime.Session.Participants[1].Hero!;
                TestAssert.True(runtime.Combat.ApplyHit(annie.NetId, zyra.NetId, zyra.Health + 1000.0, DamageType.True), "the lethal hit");
                Run(1.0);
                TestAssert.True(zyra.Alive && zyra.YorickRevival is not null, $"map {map}: Zyra stands as a plant");
                TestAssert.Equal(atDeath, zyra.RespawnAt > 0.0, $"map {map}: her respawn time runs in that life");
                TestAssert.Equal("", string.Join(",", reports), $"map {map}: nothing is reported");

                if (atDeath)
                {
                    var due = zyra.RespawnAt;
                    zyra.RespawnAt = 0.0;
                    Run(0.5);
                    TestAssert.Equal("yorick_revival_respawn", string.Join(",", reports), $"map {map}: a missing one is reported");
                    zyra.RespawnAt = due;
                    reports.Clear();
                }

                Run(8.0);
                TestAssert.False(zyra.Alive, $"map {map}: the plant form ends");
                var left = zyra.RespawnAt - runtime.Combat.CurrentTime;
                TestAssert.True(left > 0.0, $"map {map}: her respawn time runs ({left:0.0} s left)");
                Run(left + 0.2);
                TestAssert.True(zyra.Alive && zyra.YorickRevival is null, $"map {map}: she respawns");
                TestAssert.Equal("", string.Join(",", reports), $"map {map}: nothing is reported to the end");
            }
            finally
            {
                GameData.ConfigureDefault(GameDataPaths.Default);
            }
        }
    }
}
