using Amberline.Data;
using Amberline.Simulation.Bots;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

/// <summary>The bots' team on Summoner's Rift (owner, 22 December 2026): places, draws, balance.</summary>
public static class TeamCompositionChecks
{
    private static readonly string[] Pool = ChampionCatalog.PlayableRoles.Select(row => row.Name).ToArray();
    private static TeamSeat Bot(string? name, bool drawn = false) => new(name, Person: false, Drawn: drawn);
    private static TeamSeat Person(string? name, bool smite = false) => new(name, Person: true, smite);
    private static string Places(params TeamSeat[] seats) => string.Join(",", TeamComposition.Assign(seats));

    [Check("brain.composition-places")]
    public static void EachSeatGetsThePlaceItsTeamLeavesIt()
    {
        TestAssert.Equal("", string.Join(",", Pool.Except(TeamComposition.Champions, StringComparer.OrdinalIgnoreCase)), "every playable champion has a place");
        TestAssert.Equal("", string.Join(",", TeamComposition.Champions.Except(Pool, StringComparer.OrdinalIgnoreCase)), "no other name");
        foreach (var role in Enum.GetValues<TeamRole>())
            TestAssert.True(Pool.Count(name => TeamComposition.Draws(name, role)) >= 10, $"at least ten champions are drawn for {role}");
        TestAssert.True(Pool.Where(name => TeamComposition.Draws(name, TeamRole.Jungle)).All(TeamComposition.CanJungle), "no marksman nor support jungles");
        TestAssert.Equal("Top,Jungle,Mid,Marksman,Support", Places(Bot("Jax"), Bot("Amumu"), Bot("Annie"), Bot("Ashe"), Bot("Sona")), "Jax goes top beside Amumu");
        TestAssert.Equal("Jungle,Top,Mid,Marksman,Support", Places(Bot("Jax"), Bot("Garen"), Bot("Annie"), Bot("Corki"), Bot("Janna")), "and jungles beside Garen");
        TestAssert.Equal("Jungle,Top,Mid,Marksman,Support", Places(Person("Veigar", smite: true), Bot("Malphite"), Bot("Lux"), Bot("Ashe"), Bot("Sona")), "a person with Smite jungles");
        TestAssert.Equal("Top,Jungle", string.Join(",", TeamComposition.Assign([Person("LeeSin"), Bot("Maokai"), Bot("Annie"), Bot("Ashe"), Bot("Sona")]).Take(2)), "a person without Smite does not");
        TestAssert.False(TeamComposition.Assign([Bot("Amumu"), Bot("Ashe"), Bot("Annie")]).Contains(TeamRole.Jungle), "a team of three has no jungler");
    }

    [Check("brain.composition-draws")]
    public static void DrawnTeamsAreViable()
    {
        var random = new Random(5);
        var seen = new HashSet<string>();
        for (var round = 0; round < 400; round++)
        {
            var people = Enumerable.Range(0, random.Next(5)).Select(i => Person(random.Next(4) == 0 ? null : Pool[random.Next(Pool.Length)], i == 0 && random.Next(3) == 0))
                .DistinctBy(seat => seat.Champion ?? Guid.NewGuid().ToString()).ToList();
            var size = round % 4 == 0 ? random.Next(people.Count + 1, 6) : 5;
            var seats = people.Concat(Enumerable.Range(0, size - people.Count).Select(_ => Bot(null, drawn: true))).ToArray();
            var free = Pool.Where(name => !people.Any(seat => seat.Champion == name)).ToArray();
            var team = TeamComposition.Draw(seats, free, [], random);
            TestAssert.Equal(size - people.Count(seat => seat.Champion is null), team.OfType<string>().Distinct().Count(), "every bot has a champion, none twice");
            var known = seats.Select((seat, i) => seat with { Champion = team[i] }).ToArray();
            if (people.All(seat => seat.Champion is not null))
            {
                var roles = TeamComposition.Assign(known);
                var line = string.Join(", ", team);
                for (var i = people.Count; i < size; i++)
                    TestAssert.True(TeamComposition.Draws(team[i]!, roles[i]), $"{team[i]} as {roles[i]} in {line}");
                if (size == 5) TestAssert.True(roles.Contains(TeamRole.Jungle), "a jungler");
                if (size == 5 && people.Count == 0) TestAssert.Equal(0.0, TeamComposition.Imbalance(team), "one or two mages, a tank or a fighter: " + line);
                // A team that is already whole is left as it is.
                TestAssert.Equal(line, string.Join(", ", TeamComposition.Draw(known, free.Except(team!).ToArray()!, [], random)), "a whole team does not change");
            }
            foreach (var name in team.Skip(people.Count)) seen.Add(name!);
        }
        TestAssert.True(seen.Count >= 95, $"the draws keep their variety: {seen.Count} of {Pool.Length}");
        // The host turned most champions off: the bots are still seated.
        TestAssert.Equal(5, TeamComposition.Draw(Enumerable.Repeat(Bot(null, drawn: true), 5).ToArray(), ["Ashe", "Annie", "Ryze"], ["Brand", "Lux"], random)
            .OfType<string>().Distinct().Count(), "a pool without every place");
        TestAssert.Equal(5, TeamComposition.Draw(Enumerable.Repeat(Bot(null, drawn: true), 5).ToArray(), ["Olaf", "Ashe", "Annie", "Sona", "Ryze"], [], random)
            .OfType<string>().Distinct().Count(), "one champion for two places: the other seat takes another");
        // After the picks: only the bot whose place the person took changes.
        var after = TeamComposition.Draw([Person("Ezreal"), Bot("Amumu", true), Bot("Annie", true), Bot("Ashe", true), Bot("Sona", true)],
            Pool.Except(["Ezreal", "Amumu", "Annie", "Ashe", "Sona"]).ToArray(), [], random);
        TestAssert.Equal("Ezreal,Amumu,Annie,Sona", string.Join(",", after.Where((_, i) => i != 3)), "the others keep their champion");
        TestAssert.True(TeamComposition.Draws(after[3]!, TeamRole.Top), $"Ashe becomes a top laner: {after[3]}");
    }
}
