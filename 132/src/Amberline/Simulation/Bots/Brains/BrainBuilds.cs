// Champion classes ported from the Sundial server (src/core/brain_builds.cpp), https://git.riotzed.com/RiotZed/server-public.
// Copyright (c) 2026 the Sundial authors. MIT License: see Brains/LICENSE-Sundial.txt. The item lists are this port's, for 1.0.0.132.
namespace Amberline.Simulation.Bots.Brains;

public enum ChampionClass : byte { Mage, Marksman, Tank, Fighter, Support }

/// <summary>What the shop tells its client: an item's price with the components it holds counted, and its recipe.</summary>
public interface IBrainShop
{
    /// <summary>What the item costs it now (its owned components deducted); null for an item this shop does not sell.</summary>
    double? Cost(int item);

    /// <summary>The item's direct components (empty for a basic item).</summary>
    IReadOnlyList<int> Components(int item);
}

/// <summary>
/// NOT RETAIL (Sundial port, step 3). A champion's class (Sundial's table) and its class's build for the 1.0.0.132 shop. Sundial
/// buys six final items, boots first, each whole when the gold allows, else through its components; its lists are 4.17's, so
/// these are rebuilt from the early-2012 shop, each with fallbacks: an item the data's shop does not sell is skipped, and the
/// first six it sells make the build.
/// </summary>
public static class BrainBuilds
{
    private static readonly Dictionary<string, ChampionClass> Classes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Aatrox"] = ChampionClass.Fighter, ["Ahri"] = ChampionClass.Mage, ["Akali"] = ChampionClass.Mage,
        ["Alistar"] = ChampionClass.Tank, ["Amumu"] = ChampionClass.Tank, ["Anivia"] = ChampionClass.Mage,
        ["Annie"] = ChampionClass.Mage, ["Ashe"] = ChampionClass.Marksman, ["Azir"] = ChampionClass.Mage,
        ["Blitzcrank"] = ChampionClass.Support, ["Brand"] = ChampionClass.Mage, ["Braum"] = ChampionClass.Support,
        ["Caitlyn"] = ChampionClass.Marksman, ["Cassiopeia"] = ChampionClass.Mage, ["Chogath"] = ChampionClass.Tank,
        ["Corki"] = ChampionClass.Marksman, ["Darius"] = ChampionClass.Fighter, ["Diana"] = ChampionClass.Mage,
        ["DrMundo"] = ChampionClass.Tank, ["Draven"] = ChampionClass.Marksman, ["Elise"] = ChampionClass.Mage,
        ["Evelynn"] = ChampionClass.Mage, ["Ezreal"] = ChampionClass.Marksman, ["FiddleSticks"] = ChampionClass.Mage,
        ["Fiora"] = ChampionClass.Fighter, ["Fizz"] = ChampionClass.Mage, ["Galio"] = ChampionClass.Tank,
        ["Gangplank"] = ChampionClass.Fighter, ["Garen"] = ChampionClass.Fighter, ["Gnar"] = ChampionClass.Fighter,
        ["Gragas"] = ChampionClass.Mage, ["Graves"] = ChampionClass.Marksman, ["Hecarim"] = ChampionClass.Fighter,
        ["Heimerdinger"] = ChampionClass.Mage, ["Irelia"] = ChampionClass.Fighter, ["Janna"] = ChampionClass.Support,
        ["JarvanIV"] = ChampionClass.Fighter, ["Jax"] = ChampionClass.Fighter, ["Jayce"] = ChampionClass.Fighter,
        ["Jinx"] = ChampionClass.Marksman, ["Karma"] = ChampionClass.Support, ["Karthus"] = ChampionClass.Mage,
        ["Kassadin"] = ChampionClass.Mage, ["Katarina"] = ChampionClass.Mage, ["Kayle"] = ChampionClass.Mage,
        ["Kennen"] = ChampionClass.Mage, ["Khazix"] = ChampionClass.Fighter, ["KogMaw"] = ChampionClass.Marksman,
        ["Leblanc"] = ChampionClass.Mage, ["LeeSin"] = ChampionClass.Fighter, ["Leona"] = ChampionClass.Tank,
        ["Lissandra"] = ChampionClass.Mage, ["Lucian"] = ChampionClass.Marksman, ["Lulu"] = ChampionClass.Support,
        ["Lux"] = ChampionClass.Mage, ["Malphite"] = ChampionClass.Tank, ["Malzahar"] = ChampionClass.Mage,
        ["Maokai"] = ChampionClass.Tank, ["MasterYi"] = ChampionClass.Fighter, ["MissFortune"] = ChampionClass.Marksman,
        ["MonkeyKing"] = ChampionClass.Fighter, ["Mordekaiser"] = ChampionClass.Mage, ["Morgana"] = ChampionClass.Mage,
        ["Nami"] = ChampionClass.Support, ["Nasus"] = ChampionClass.Fighter, ["Nautilus"] = ChampionClass.Tank,
        ["Nidalee"] = ChampionClass.Mage, ["Nocturne"] = ChampionClass.Fighter, ["Nunu"] = ChampionClass.Tank,
        ["Olaf"] = ChampionClass.Fighter, ["Orianna"] = ChampionClass.Mage, ["Poppy"] = ChampionClass.Fighter,
        ["Quinn"] = ChampionClass.Marksman, ["Rammus"] = ChampionClass.Tank, ["Renekton"] = ChampionClass.Fighter,
        ["Rengar"] = ChampionClass.Fighter, ["Riven"] = ChampionClass.Fighter, ["Rumble"] = ChampionClass.Mage,
        ["Ryze"] = ChampionClass.Mage, ["Sejuani"] = ChampionClass.Tank, ["Shaco"] = ChampionClass.Fighter,
        ["Shen"] = ChampionClass.Tank, ["Shyvana"] = ChampionClass.Fighter, ["Singed"] = ChampionClass.Tank,
        ["Sion"] = ChampionClass.Tank, ["Sivir"] = ChampionClass.Marksman, ["Skarner"] = ChampionClass.Fighter,
        ["Sona"] = ChampionClass.Support, ["Soraka"] = ChampionClass.Support, ["Swain"] = ChampionClass.Mage,
        ["Syndra"] = ChampionClass.Mage, ["Talon"] = ChampionClass.Fighter, ["Taric"] = ChampionClass.Support,
        ["Teemo"] = ChampionClass.Mage, ["Thresh"] = ChampionClass.Support, ["Tristana"] = ChampionClass.Marksman,
        ["Trundle"] = ChampionClass.Fighter, ["TwistedFate"] = ChampionClass.Mage, ["Twitch"] = ChampionClass.Marksman,
        ["Udyr"] = ChampionClass.Fighter, ["Urgot"] = ChampionClass.Marksman, ["Varus"] = ChampionClass.Marksman,
        ["Vayne"] = ChampionClass.Marksman, ["Velkoz"] = ChampionClass.Mage, ["Vi"] = ChampionClass.Fighter,
        ["Viktor"] = ChampionClass.Mage, ["Vladimir"] = ChampionClass.Mage, ["Warwick"] = ChampionClass.Fighter,
        ["Xerath"] = ChampionClass.Mage, ["XinZhao"] = ChampionClass.Fighter, ["Yasuo"] = ChampionClass.Fighter,
        ["Yorick"] = ChampionClass.Fighter, ["Zac"] = ChampionClass.Tank, ["Zed"] = ChampionClass.Fighter,
        ["Ziggs"] = ChampionClass.Mage, ["Zilean"] = ChampionClass.Support, ["Zyra"] = ChampionClass.Mage,
    };

    // Boots first, then the core, then fallbacks for items an early-2012 shop may not sell.
    private static readonly int[] Mage = [3020, 3089, 3157, 3135, 3116, 3003, 3001, 3100, 3102];
    private static readonly int[] Marksman = [3006, 3031, 3046, 3072, 3035, 3026, 3022, 3102];
    private static readonly int[] Tank = [3047, 3068, 3143, 3065, 3110, 3102, 3083, 3105];
    private static readonly int[] Fighter = [3111, 3071, 3078, 3065, 3143, 3102, 3022, 3083];
    private static readonly int[] Support = [3158, 3105, 3069, 3110, 3102, 3174, 3065, 3009];

    public static ChampionClass ClassOf(string champion) =>
        Classes.TryGetValue(champion, out var found) ? found : ChampionClass.Fighter;

    public static IReadOnlyList<int> Candidates(ChampionClass c) => c switch
    {
        ChampionClass.Mage => Mage,
        ChampionClass.Marksman => Marksman,
        ChampionClass.Tank => Tank,
        ChampionClass.Support => Support,
        _ => Fighter,
    };

    /// <summary>The build: the first six candidates the shop sells.</summary>
    public static IReadOnlyList<int> Build(ChampionClass c, IBrainShop shop) =>
        Candidates(c).Where(item => shop.Cost(item) is not null).Take(6).ToList();

    /// <summary>
    /// The next purchase (Sundial's next_purchase): the first build item it does not own; whole if the gold covers it, else its
    /// costliest component (searched down the recipe) it does not own and can pay; 0 for none.
    /// </summary>
    public static int Next(IReadOnlyList<int> build, IReadOnlyList<int> owned, double gold, IBrainShop shop)
    {
        foreach (var item in build)
        {
            if (owned.Contains(item)) continue;
            if (shop.Cost(item) is double cost && cost <= gold) return item;
            var best = 0;
            var bestCost = 0.0;
            var stack = new Stack<int>(shop.Components(item));
            while (stack.Count > 0)
            {
                var part = stack.Pop();
                if (owned.Contains(part)) continue;
                if (shop.Cost(part) is double partCost && partCost <= gold && partCost > bestCost)
                {
                    best = part;
                    bestCost = partCost;
                }
                foreach (var sub in shop.Components(part)) stack.Push(sub);
            }
            return best;
        }
        return 0;
    }
}

/// <summary>The shop as the hero's client knows it: the item catalog's prices and recipes, its own inventory counted.</summary>
public sealed class CatalogShop(Data.ItemCatalog catalog, Core.Entity hero) : IBrainShop
{
    public double? Cost(int item)
    {
        if (catalog.Get(item) is not { } data || !data.InStore || !data.HasShippedStoreFlag) return null;
        try
        {
            var cost = Inventory.CurrentCost(catalog, item, hero.Inventory);
            return double.IsFinite(cost) ? cost : null;
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    public IReadOnlyList<int> Components(int item) => catalog.Get(item)?.RecipeItems ?? [];
}
