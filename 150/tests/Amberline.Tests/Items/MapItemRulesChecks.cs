using Amberline.Data;

namespace Amberline.Tests;

public static class MapItemRulesChecks
{
    [Check("data.map1-item-rules")]
    public static void Map1RulesMatchShippedIndexedLists()
    {
        var rules = MapItemRules.LoadMap1();

        TestAssert.False(rules.UseExplicitItemInclusion,
            "Map1 leaves explicit item inclusion disabled");
        TestAssert.Equal(21, rules.IncludedItemIds.Count,
            "Map1 indexed inclusion list preserves its unique IDs");
        // 1.0.0.132 LEVELS/Map1/Items.inibin: 16 entries (126: 17). 1.0.0.150: 21, it drops 3175, 3176, 3177
        // and 3179 and adds the Twisted Treeline items (3084, 3090, 3104, 3122, 3153, 3159, 3188 and the ichors 2040, 2048).
        TestAssert.Equal(21, rules.UnpurchasableItemIds.Count,
            "Map1 indexed unpurchasable list preserves all entries");
        foreach (var itemId in new[] { 2047, 3180, 3184 })
            TestAssert.False(rules.AllowsPurchase(itemId),
                $"Map1 denies shipped unpurchasable item {itemId}");
        // 1.0.0.132 drops 3178 from Map1's unpurchasable list (126 held it).
        TestAssert.False(rules.UnpurchasableItemIds.Contains(3178), "132 Map1 no longer lists 3178 as unpurchasable");
        TestAssert.True(rules.AllowsPurchase(3010),
            "Map1 ignores its retained inclusion list while the switch is zero");
        TestAssert.True(rules.AllowsPurchase(3006),
            "Map1 allows an ordinary item absent from the deny list");
    }

    /// <summary>
    /// Batch 550: the Crystal Scar shop is its own shipped files. LEVELS/Map8/Constants.var sets it_UseExplicitItemInclusion 0 and
    /// LEVELS/Map8/Items.inibin holds only an UnpurchasableItemList of 16 ids (no inclusion list), so the shop sells every store record
    /// (InStore key, Purchasable) but those: 110 items, the Dominion ones (3178, 3180, 3181, 3183 to 3187) among them.
    /// Batch 772 restates it to the 1.0.0.132 files (wiki 129.31): the list holds 17 ids, Warmog's Armor (3083) added, and Priscilla's
    /// Blessing (3183) is no store record any more (InStore 0), so neither is sold on the Crystal Scar.
    /// </summary>
    [Check("items.map8-shop-is-its-items-inibin")]
    public static void Map8ShopMatchesItsShippedLists()
    {
        var paths = GameDataPaths.Default.ForMap(8);
        var rules = MapItemRules.Load(paths);
        TestAssert.False(rules.UseExplicitItemInclusion, "Map8 leaves explicit item inclusion disabled");
        TestAssert.Equal(0, rules.IncludedItemIds.Count, "Map8 ships no inclusion list");
        // 1.0.0.150 adds the Twisted Treeline items (ichors 2040 and 2048, 3084, 3090, 3104, 3122, 3153, 3159, 3188).
        TestAssert.Equal("1055,1056,2037,2038,2039,2040,2042,2043,2044,2048,3041,3072,3083,3084,3090,3102,3104,3106,3122,3126,3138,3141,3153,3154,3159,3188",
            string.Join(",", rules.UnpurchasableItemIds.Order()), "Map8 UnpurchasableItemList");
        var catalog = new ItemCatalog(paths);
        var empty = new Amberline.Simulation.InventorySlot?[Amberline.Simulation.Inventory.SlotCount];
        var sold = Directory.EnumerateFiles(paths.Data("Items"), "*.inibin")
            .Select(file => int.TryParse(Path.GetFileNameWithoutExtension(file), out var id) ? id : 0)
            .Where(id => id > 0 && Amberline.Simulation.Inventory.Buy(catalog, empty, 1e9, id, rules).Reason != "unavailable_item")
            .ToHashSet();
        // 1.0.0.150: 114, the four new item files the list does not deny (3156, 3166, 3174, 3190) added to the 110 of 1.0.0.132.
        TestAssert.Equal(114, sold.Count, "the map 8 shop sells 114 items");
        foreach (var itemId in new[] { 3156, 3166, 3174, 3190 })
            TestAssert.True(sold.Contains(itemId), $"map 8 sells the 1.0.0.150 item {itemId}");
        foreach (var itemId in new[] { 3178, 3180, 3181, 3184, 3185, 3186, 3187 })
            TestAssert.True(sold.Contains(itemId), $"map 8 sells Dominion item {itemId}");
        foreach (var itemId in new[] { 3083, 3183 })
            TestAssert.False(sold.Contains(itemId), $"map 8 no longer sells {itemId} (129.31)");
        foreach (var itemId in rules.UnpurchasableItemIds)
            TestAssert.False(sold.Contains(itemId), $"map 8 refuses {itemId}");
    }

    /// <summary>The old Twisted Treeline (Map4) sells none of the nine items 1.0.0.150 made for the new one, and still sells Rabadon's Deathcap.</summary>
    [Check("items.map4-shop-without-the-new-treeline-items")]
    public static void Map4ShopLeavesOutTheNewTreelineItems()
    {
        var map4 = MapItemRules.Load(GameDataPaths.Default.ForMap(4));
        TestAssert.False(map4.UseExplicitItemInclusion, "Map4 sells by exclusion");
        TestAssert.Equal("1060,1061,1062,1063,2040,2047,2048,3084,3090,3104,3122,3153,3159,3180,3181,3182,3184,3185,3186,3187,3188",
            string.Join(",", map4.UnpurchasableItemIds.Order()), "Map4's twelve denied items and the new Twisted Treeline's nine");
        TestAssert.True(map4.AllowsPurchase(3089) && map4.AllowsPurchase(3072), "Map4 keeps what the new map's own list takes away");
        var map10 = MapItemRules.Load(GameDataPaths.Default.ForMap(10));
        foreach (var itemId in new[] { 2040, 2048, 3084, 3090, 3104, 3122, 3153, 3159, 3188 })
            TestAssert.True(map10.AllowsPurchase(itemId), $"the new map still sells {itemId}");
        TestAssert.False(map10.AllowsPurchase(3089), "and not Rabadon's Deathcap");
    }
}
