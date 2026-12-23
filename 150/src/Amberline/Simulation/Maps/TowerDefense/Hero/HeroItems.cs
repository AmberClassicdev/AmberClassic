using Amberline.Core;
using Amberline.Data;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Simulation.Maps.TowerDefense.Hero;

/// <summary>The items the augments give: from the build the client recommends for the champion, completed by its class's.</summary>
internal sealed class HeroItems(TowerDefenseEngine engine)
{
    private readonly Dictionary<int, string> _names = [];

    /// <summary>Finished items that suit the champion and that it does not hold, boots left out.</summary>
    public IReadOnlyList<int> Finished(Entity hero)
    {
        var (shop, build) = Build(hero);
        var held = Held(hero);
        return build.Concat(BrainBuilds.Candidates(BrainBuilds.ClassOf(hero.ChampionName)))
            .Where(item => shop.Cost(item) is not null && !held.Contains(item) && !BrainBuilds.IsStarter(item, shop) && !BrainBuilds.IsBoots(item, shop))
            .Distinct().ToList();
    }

    /// <summary>The dearest basic part (no recipe of its own) missing for the next items of the build.</summary>
    public int? Component(Entity hero)
    {
        var (shop, build) = Build(hero);
        var held = Held(hero);
        foreach (var item in build.Where(item => !held.Contains(item)))
        {
            var part = Parts(item, shop).Where(part => !held.Contains(part) && shop.Components(part).Count == 0 && shop.Cost(part) is not null)
                .OrderByDescending(part => shop.Cost(part)).FirstOrDefault();
            if (part != 0) return part;
        }
        return null;
    }

    /// <summary>Puts the item in the bag, or its price in the purse when there is no room for it.</summary>
    public void Give(ITowerDefenseGame game, TowerDefensePlayer player, int item)
    {
        if (engine.Shop.Grant(player.Champion, item).Accepted) return;
        game.Give(player, Inventory.CurrentCost(engine.Items, item, new InventorySlot?[Inventory.SlotCount]));
    }

    public PanelCard Card(int item)
    {
        var icon = engine.Items.Get(item)!.Raw.Values.Select(value => value.Text)
            .FirstOrDefault(text => text?.EndsWith(".dds", StringComparison.OrdinalIgnoreCase) == true) ?? "";
        var price = Inventory.CurrentCost(engine.Items, item, new InventorySlot?[Inventory.SlotCount]);
        return new PanelCard((int)AugmentTier.Violet, "Items/Icons2D/" + icon, Name(item), $"Objet complet, vaut {price:0} or.");
    }

    private string Name(int item)
    {
        if (_names.Count == 0)
        {
            const string key = "tr \"game_item_displayname_";
            var file = Directory.EnumerateFiles(engine.Data.Paths.Root, "fontconfig_en_US.txt", SearchOption.AllDirectories).FirstOrDefault();
            foreach (var line in file is null ? [] : File.ReadLines(file))
                if (line.StartsWith(key, StringComparison.Ordinal) && line.Split('"') is { Length: >= 4 } parts && int.TryParse(parts[1].Split('_')[^1], out var id))
                    _names[id] = parts[3];
            _names.TryAdd(0, "");
        }
        return _names.GetValueOrDefault(item) ?? $"Objet {item}";
    }

    private (CatalogShop Shop, IReadOnlyList<int> Build) Build(Entity hero)
    {
        var shop = new CatalogShop(engine.Items, hero, engine.Data.Paths);
        return (shop, BrainBuilds.Build(BrainBuilds.ClassOf(hero.ChampionName), shop));
    }

    private static HashSet<int> Held(Entity hero) => hero.Inventory.Where(slot => slot is not null).Select(slot => slot!.ItemId).ToHashSet();

    private static IEnumerable<int> Parts(int item, IBrainShop shop) =>
        shop.Components(item).SelectMany(part => Parts(part, shop).Prepend(part));
}
