using Amberline.Core;
using Amberline.Server;
using Amberline.Simulation.Maps.TowerDefense;
using Amberline.Simulation.Maps.TowerDefense.Hero;

namespace Amberline.Tests.TowerDefense;

/// <summary>Personal project, tower defense: the players' unit.</summary>
public static class TdHeroChecks
{
    [Check("td.hero.every-seat-plays-the-same-unit")]
    public static void SameForAll()
    {
        // What the Windows launcher writes: names and teams, no champion.
        var file = Path.GetTempFileName();
        File.WriteAllText(file, """[{"Name":"Joueur 1","Team":"Order"},{"Name":"Joueur 2","Team":"Order"}]""");
        MatchPlayer[] own = [new("Joueur 1", "Garen", Team.Order), new("Joueur 2", "Ashe", Team.Order, SkinId: 1)];
        var before = Environment.GetEnvironmentVariable("AMBERLINE_TD");
        try
        {
            Environment.SetEnvironmentVariable("AMBERLINE_TD", "1");
            foreach (var players in new[] { MatchRoster.Read(file), MatchRoster.Validate(own), ServerOptions.Parse(["--map-id", "3", "--roster", file]).Players! })
                TestAssert.True(players.Count == 2 && players.All(player => player is { Champion: PlayerUnit.Seat, SkinId: 0 }));
            TestAssert.Equal(2, MatchRoster.ToParticipants(own).Length);
            TestAssert.Equal(PlayerUnit.Seat, ServerOptions.Parse(["--map-id", "3", "--solo"]).OrderChampion);
            TestAssert.Equal(PlayerUnit.Seat, ServerOptions.Parse(["--map-id", "3", "--solo", "--order-champion", "Garen"]).OrderChampion);

            // Outside the mode nothing changes: own champions, and one of each at most in a team.
            Environment.SetEnvironmentVariable("AMBERLINE_TD", null);
            TestAssert.Equal("Ashe", MatchRoster.Validate(own)[1].Champion);
            TestAssert.Equal("Lux", ServerOptions.Parse(["--solo", "--order-champion", "Lux"]).OrderChampion);
            TestAssert.Throws<ArgumentException>(() => MatchRoster.Validate([own[0], own[1] with { Champion = "Garen", SkinId = 0 }]));
        }
        finally
        {
            Environment.SetEnvironmentVariable("AMBERLINE_TD", before);
            File.Delete(file);
        }
    }
}
