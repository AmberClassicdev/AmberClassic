using System.Text;
using Amberline.Core;
using Amberline.Server;
using Amberline.Simulation.Maps.TowerDefense;
using Amberline.Simulation.Maps.TowerDefense.Hero;

namespace Amberline.Tests.TowerDefense;

/// <summary>Personal project, tower defense: the augments' catalogue and draws, and the players' unit.</summary>
public static class TdHeroChecks
{
    [Check("td.hero.augment-catalogue")]
    public static void Catalogue()
    {
        var all = AugmentCatalog.All;
        TestAssert.Equal(all.Count, all.Select(augment => augment.Id).Distinct().Count());
        foreach (var augment in all)
            foreach (var line in CardPanel.Open("Vague 100 terminée : choisis un augment", [augment.Card], "Nouveau tirage (1 par partie)"))
                TestAssert.True(Encoding.UTF8.GetByteCount(line) <= 128);
    }

    [Check("td.hero.augment-draws")]
    public static void Draws()
    {
        var random = new Random(1);
        TestAssert.True(AugmentDraft.TierAfter(0) is null && AugmentDraft.TierAfter(4) is null && AugmentDraft.TierAfter(5) == AugmentTier.Silver);
        for (var game = 0; game < 500; game++)
        {
            var mana = game % 2 == 0;
            var taken = new List<string>();
            for (var wave = 5; wave <= 100; wave += 5)
            {
                var tier = AugmentDraft.TierAfter(wave)!.Value;
                var cards = AugmentDraft.Draw(tier, taken, augment => mana || augment.For != AugmentFor.ManaUsers, random);
                TestAssert.Equal(cards.Count, cards.Select(card => card.Family).Distinct().Count());
                TestAssert.True(cards.All(card => !taken.Contains(card.Id) && (mana || card.For != AugmentFor.ManaUsers)));
                // The 8 choices of a 40 wave game always offer three cards, of the wave's own tier.
                if (wave <= 40) TestAssert.True(cards.Count == 3 && cards.All(card => card.Tier == tier));
                var again = AugmentDraft.Draw(tier, taken, augment => mana || augment.For != AugmentFor.ManaUsers, random, cards.Select(card => card.Id).ToList());
                if (wave == 5) TestAssert.True(again.Count == 3 && again.All(card => cards.All(old => old.Id != card.Id)));
                if (cards.Count > 0) taken.Add(cards[random.Next(cards.Count)].Id);
            }
        }
    }

    [Check("td.hero.hero-balance")]
    public static void Balance()
    {
        TestAssert.Equal(1.0, HeroBalance.AreaShare(4));
        TestAssert.Near(0.5, HeroBalance.AreaShare(8), 1e-9);
    }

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
