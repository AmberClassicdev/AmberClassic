using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

/// <summary>1.0.0.150 (owner, 25 December 2026: "the bots forget their items sometimes"): a bot asks only for what the shop would sell it.</summary>
public static class BrainShop150Checks
{
    private const int WrigglesLantern = 3154, Bloodthirster = 3072, Brutalizer = 3134, LongSword = 1036;

    private static (Entity Hero, CatalogShop Shop, ItemCatalog Catalog, MapItemRules Rules) At(int map, string mode, string champion)
    {
        var paths = GameDataPaths.Default.ForMap(map);
        var catalog = new ItemCatalog(paths);
        var rules = MapItemRules.Load(paths);
        var hero = new Entity(1, EntityKind.Hero, UnitType.Hero, Team.Order, new Position2(0.0, 0.0)) { ChampionName = champion };
        hero.Inventory = Inventory.Empty();
        return (hero, new CatalogShop(catalog, hero, paths, mode, map, rules), catalog, rules);
    }

    [Check("brain.shop150-map-rules")]
    public static void AnItemTheMapDoesNotSellIsNeverAskedFor()
    {
        var (_, shop, _, rules) = At(GameMaps.Tutorial, GameMaps.AramMode, "Riven");
        foreach (var item in new[] { WrigglesLantern, Bloodthirster })
        {
            TestAssert.False(rules.AllowsPurchase(item), $"the Proving Grounds do not sell {item}");
            TestAssert.True(shop.Cost(item) is null, $"no price for {item} there");
        }
        // The Summoner's Rift list names the lantern: left out on this map, kept on its own.
        TestAssert.False(At(GameMaps.Tutorial, GameMaps.ClassicMode, "Riven").Shop.Recommended.Contains(WrigglesLantern), "left out of the list");
        TestAssert.True(At(GameMaps.Normal, GameMaps.ClassicMode, "Riven").Shop.Recommended.Contains(WrigglesLantern), "kept on Summoner's Rift");
    }

    [Check("brain.shop150-builds-finish")]
    public static void NoPurchaseIsRefusedAndTheBuildIsFinished()
    {
        foreach (var (map, mode, champion) in new[]
        {
            (GameMaps.Tutorial, GameMaps.AramMode, "Riven"), (GameMaps.Tutorial, GameMaps.AramMode, "Khazix"), (GameMaps.Normal, GameMaps.ClassicMode, "Khazix"),
            (GameMaps.TwistedTreeline2012, GameMaps.ClassicMode, "MissFortune"), (GameMaps.CrystalScar, GameMaps.DominionMode, "Draven"),
        })
        {
            var (hero, shop, catalog, rules) = At(map, mode, champion);
            var build = BrainBuilds.Build(BrainBuilds.ClassOf(champion), shop);
            for (var visit = 0; visit < 30; visit++)
            {
                hero.Gold += 700.0;
                for (var i = 0; i < 20; i++)
                {
                    var owned = hero.Inventory.Select(slot => slot?.ItemId ?? 0).ToList();
                    var next = BrainBuilds.Next(build, owned, hero.Gold, shop);
                    if (next == 0) break;
                    var bought = Inventory.Buy(catalog, hero.Inventory, hero.Gold, next, rules);
                    TestAssert.True(bought.Ok, $"{champion} on map {map}: {next} refused, {bought.Reason}, bag {string.Join(",", owned)}");
                    (hero.Inventory, hero.Gold) = (bought.Slots, bought.Gold);
                }
            }
            var held = hero.Inventory.Select(slot => slot?.ItemId ?? 0).ToList();
            // The Doran's item keeps its place here (the brain sells it): five finished items beside it.
            TestAssert.True(build.Count(held.Contains) >= Inventory.SlotCount - 1, $"{champion} on map {map} ends with {string.Join(",", held)} of {string.Join(",", build)}");
        }
    }

    [Check("brain.shop150-second-component")]
    public static void TheSecondOfTwoSameComponentsIsBoughtAndAFullBagTakesOnlyUpgrades()
    {
        var (hero, shop, catalog, _) = At(GameMaps.Normal, GameMaps.ClassicMode, "Khazix");
        TestAssert.Equal(2, catalog.Get(Brutalizer)!.RecipeItems.Count(item => item == LongSword), "a Brutalizer takes two Long Swords");
        var price = shop.Cost(LongSword)!.Value;
        TestAssert.Equal(LongSword, BrainBuilds.Next([Brutalizer], [LongSword, 0, 0, 0, 0, 0], price, shop), "the second Long Sword");
        TestAssert.Equal(0, BrainBuilds.Next([Brutalizer], [LongSword, LongSword, 0, 0, 0, 0], price, shop), "not a third");
        int[] full = [LongSword, 1031, 1031, 1031, 1031, 1031];
        TestAssert.Equal(0, BrainBuilds.Next([Bloodthirster], full, 5000.0, shop), "no place for an item built from nothing it holds");
        TestAssert.Equal(Bloodthirster, BrainBuilds.Next([Bloodthirster], full, 5000.0, shop, makingRoom: true), "unless it sells one first");
        TestAssert.Equal(Brutalizer, BrainBuilds.Next([Bloodthirster, Brutalizer], full, 5000.0, shop), "the item its Long Sword goes into");
    }
}
