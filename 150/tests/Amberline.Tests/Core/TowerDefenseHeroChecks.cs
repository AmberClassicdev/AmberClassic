using System.Text;
using Amberline.Simulation.Maps.TowerDefense;
using Amberline.Simulation.Maps.TowerDefense.Hero;

namespace Amberline.Tests.Core;

/// <summary>Personal project, tower defense: the augments' catalogue and draws, and the champions' balance table.</summary>
public static class TowerDefenseHeroChecks
{
    [Check("tower-defense.augment-catalogue")]
    public static void Catalogue()
    {
        var all = AugmentCatalog.All;
        TestAssert.Equal(all.Count, all.Select(augment => augment.Id).Distinct().Count());
        foreach (var augment in all)
            foreach (var line in CardPanel.Open("Vague 100 terminée : choisis un augment", [augment.Card], "Nouveau tirage (1 par partie)"))
                TestAssert.True(Encoding.UTF8.GetByteCount(line) <= 128);
    }

    [Check("tower-defense.augment-draws")]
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

    [Check("tower-defense.hero-balance")]
    public static void Balance()
    {
        TestAssert.Equal(1.0, HeroBalance.Coefficient("nobody", 9));
        TestAssert.Equal(HeroBalance.Coefficient("Lux", 6), HeroBalance.Coefficient("Lux", 1));
        TestAssert.Equal(1.0, HeroBalance.AreaShare(4));
        TestAssert.Near(0.5, HeroBalance.AreaShare(8), 1e-9);
        TestAssert.Equal(3, HeroBalance.LevelAfter(0));
        TestAssert.Equal(18, HeroBalance.LevelAfter(30));
        TestAssert.Equal(18, HeroBalance.LevelAfter(15, 20));
        for (var wave = 1; wave < 60; wave++) TestAssert.True(HeroBalance.LevelAfter(wave) >= HeroBalance.LevelAfter(wave - 1));
    }
}
