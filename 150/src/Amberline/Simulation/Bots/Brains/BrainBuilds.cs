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

    /// <summary>The client's own recommended items for its champion and mode, final items it sells, cheapest first; empty for none.</summary>
    IReadOnlyList<int> Recommended { get; }

    /// <summary>The purchases of the 0.1.31 release (BotTuning.Gen1).</summary>
    bool Gen1 { get => false; set { } }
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
        // Amber Classic (owner, 18 December 2026: "91 champions in .132"): four of the 1.0.0.132 roster were missing here and fell to
        // Fighter; Veigar is a mage (he got a Black Cleaver and, in the jungle, a Wriggle's Lantern).
        ["Pantheon"] = ChampionClass.Fighter, ["Tryndamere"] = ChampionClass.Fighter, ["Veigar"] = ChampionClass.Mage,
        ["Volibear"] = ChampionClass.Fighter,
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

    /// <summary>
    /// The build: the client's recommended items for the champion when it ships them (the 1.0.0.132 shop's own), else the first
    /// six of its class's candidates the shop sells.
    /// </summary>
    public static IReadOnlyList<int> Build(ChampionClass c, IBrainShop shop, string? champion = null)
    {
        // An assassin's short list is not filled with a front liner's item (Talon's ended with a Spirit Visage).
        var assassin = !shop.Gen1 && champion is not null && Assassins.Contains(champion);
        // The places a short list leaves are filled with the list's own kind of damage, not the class's: Evelynn's list is attack
        // damage and was completed with Rabadon's Deathcap, Shaco's Twisted Treeline list is ability power and got a Black Cleaver.
        int ability = shop.Recommended.Count(AbilityItems.Contains), attack = shop.Recommended.Count(AttackItems.Contains);
        if (shop.Gen1) { }
        else if (c == ChampionClass.Mage && attack >= 2 && ability == 0) c = ChampionClass.Fighter;
        else if (c == ChampionClass.Fighter && ability >= 3 && attack == 0) c = ChampionClass.Mage;
        return
        // A short recommendation (the Crystal Scar's lists name four or five finished items) is filled up from its class's candidates.
        // One pair of boots: a class candidate's boots only when the list names none (Akali's Mercury's Treads and the mage list's
        // Sorcerer's Shoes took two of the six places, one of them dropped later, a bag of five).
        Cap(shop.Recommended.Concat(Candidates(c).Where(item => shop.Cost(item) is not null && !(assassin && FrontLinerItems.Contains(item)) &&
            !(IsBoots(item, shop) && shop.Recommended.Any(named => IsBoots(named, shop))))).Distinct(), shop);
    }

    // The finished items (and Doran's and Prospector's starters) that say which damage a list is for.
    private static readonly HashSet<int> AbilityItems = [3089, 3157, 3135, 3116, 3003, 3001, 3100, 3146, 3027, 3128, 3136, 3165, 3090, 3188,
        1056, 1063];
    private static readonly HashSet<int> AttackItems = [3071, 3072, 3031, 3142, 3134, 3181, 3156, 3004, 3035, 3044, 3022, 3078, 3026, 3046,
        3104, 3122, 3154, 1055, 1062];

    /// <summary>
    /// A starting item: a Doran's item, or a basic item (no recipe, not boots) of 500 gold or less, such as the Regrowth Pendant, the
    /// Sapphire Crystal or the Meki Pendant the client's lists open with. It is sold once the bag is full (UtilityBrain.Shop).
    /// </summary>
    public static bool IsStarter(int item, IBrainShop shop) =>
        Starters.Contains(item) || (item != BootsOfSpeed && shop.Components(item).Count == 0 && shop.Cost(item) is double cost && cost <= 500.0);

    /// <summary>
    /// Amber Classic (owner, 18 December 2026: "the bots equip themselves efficiently"): six finished items, its starting items aside
    /// (a list of six with a Doran's item in it left a bag of five finished items once the Doran's item was sold).
    /// </summary>
    public static List<int> Cap(IEnumerable<int> items, IBrainShop shop)
    {
        var list = new List<int>();
        // An item another one of the list is built from takes no place of its own: it goes into that item (a Heart of Gold into a
        // Randuin's Omen left five items and the gold unspent).
        int Finished()
        {
            var parts = shop.Gen1 ? [] : list.SelectMany(item => AllComponents(item, shop)).ToHashSet();
            return list.Count(item => !IsStarter(item, shop) && !parts.Contains(item));
        }
        foreach (var item in items.Distinct())
        {
            list.Add(item);
            if (!IsStarter(item, shop) && Finished() > 6) list.RemoveAt(list.Count - 1);
        }
        return list;
    }

    private const int BootsOfSpeed = 1001, NinjaTabi = 3047, MercurysTreads = 3111, RanduinsOmen = 3143, Thornmail = 3075,
        SunfireCape = 3068, BansheesVeil = 3102, SpiritVisage = 3065, ZhonyasHourglass = 3157, GuardianAngel = 3026;
    private static readonly int[] Starters = [1054, 1055, 1056];
    /// <summary>
    /// Amber Classic (owner, 18 December 2026: "replace Riot's lists where the 2012 guides say otherwise, with sources"): Summoner's Rift
    /// builds that replace the client's RecItemsCLASSIC list, only where the 2012 guides agree with each other and not with it.
    /// <list type="bullet">
    /// <item>Galio: the client lists Chalice, Mercury's, Aegis, Banshee's, Guardian Angel, no ability power. 2012 guides keep him tanky with
    /// ability power: Chalice, Mercury's, Spirit Visage, Aegis, Guardian Angel, then Banshee's, Abyssal Scepter (the Chalice sold for it)
    /// and Zhonya's (MOBAFire "Galio the AP tank and Junglio", March 2012); Mercury's, Banshee's, Rabadon's, Abyssal (MOBAFire "Galionson").
    /// Here: Chalice, Mercury's, Aegis, Abyssal, Banshee's, Zhonya's.</item>
    /// <item>Blitzcrank (a support then): the client lists Manamune, Trinity Force, Banshee's, Frozen Heart. 2012 support guides: Philosopher's
    /// Stone and Heart of Gold, then Aegis, Mercury's or Ionian boots, Shurelya's (MOBAFire "Definitely Not (that same ***) Blitzcrank",
    /// March 2012; "Blitzcrank Build for Advanced Users", January 2012: the stone first, Frozen Heart situational).</item>
    /// <item>Nasus: the client lists Chalice, Ninja Tabi, Aegis, Trinity, Guardian Angel. 2012 guides: Sheen then Trinity Force, Frozen Heart
    /// (MOBAFire "This Tank has Some Bite", March 2012, and its comments: Sheen before Frozen Heart; "Nasus solo lane": Shurelya's,
    /// Mercury's, Trinity, Frozen Heart, Force of Nature, Guardian Angel).</item>
    /// </list>
    /// Gragas is no longer replaced: the 1.0.0.150 client's own list is the AP build the 2012 guides gave (Doran's Ring, Rod of Ages, Rabadon's,
    /// Lich Bane, Abyssal Scepter), where 1.0.0.132's was a tank. Not replaced, the 2012 guides disagreeing among themselves: Teemo (on-hit AD as Riot lists, or AP), Mordekaiser, Ryze, Sion (AD or AP).
    /// The CLG guides of February 2012 (web.archive.org) could not be read from here.
    /// </summary>
    public static readonly Dictionary<string, int[]> Season2 = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Galio"] = [3028, 3111, 3105, 3001, 3102, 3157],
        ["Blitzcrank"] = [3132, 3096, 3111, 3105, 3069, 3110],
        ["Nasus"] = [1054, 3078, 3111, 3110, 3069, 3109, 3026],
        // Owner, 23 December 2026 (the clear cases, from Riot's replays): the client's list is the attack damage Evelynn of before her
        // rework. Her four players of 1.0.0.151 bought Sorcerer's Shoes, then Lich Bane, Deathfire Grasp or Rabadon's Deathcap; the
        // Abyssal Scepter is in the client's own Twisted Treeline list for her, the Void Staff fills the sixth place.
        ["Evelynn"] = [3020, 3100, 3128, 3089, 3001, 3135],
    };

    /// <summary>
    /// Owner, 23 December 2026 (the clear cases): the boots Riot's players bought on Summoner's Rift where the client's list names others
    /// (replays 1.0.0.144 to 1.0.0.151): Ashe 9 games of 10, Ezreal 14 of 15, Miss Fortune 7 of 7, Vayne 7 of 7, Diana 8 of 9, Olaf 5 of 5.
    /// </summary>
    public static readonly Dictionary<string, int> RiotBoots = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Ashe"] = 3006, ["Ezreal"] = 3006, ["MissFortune"] = 3006, ["Vayne"] = 3006, ["Diana"] = 3020, ["Olaf"] = 3047,
    };

    private const int VoidStaff = 3135, LastWhisper = 3035, ExecutionersCalling = 3123, QuicksilverSash = 3140;
    private static readonly HashSet<string> HeavyHealers = new(StringComparer.OrdinalIgnoreCase)
        { "Soraka", "DrMundo", "Vladimir", "Swain", "Warwick" };
    private static readonly HashSet<string> LightHealers = new(StringComparer.OrdinalIgnoreCase)
        { "Irelia", "Olaf", "Yorick", "Alistar", "Taric", "Sona", "Nidalee", "FiddleSticks", "Fiddlesticks", "Nunu", "Sion", "Kayle", "Janna" };
    private static readonly HashSet<string> Suppressors = new(StringComparer.OrdinalIgnoreCase) { "Malzahar", "Warwick", "Skarner", "Urgot" };

    /// <summary>
    /// The fighters whose players bought no front liner's item in the Summoner's Rift replays (1.0.0.144 to 1.0.0.151): Kha'Zix 0 games
    /// of 5, Shaco 0 of 4, Tryndamere 0 of 1. Talon and Master Yi are here by their role (one Talon game, with a Thornmail; no Master
    /// Yi game).
    /// </summary>
    private static readonly HashSet<string> Assassins = new(StringComparer.OrdinalIgnoreCase)
        { "Khazix", "Shaco", "Talon", "MasterYi", "Tryndamere" };
    private const int MawOfMalmortius = 3156;
    private static readonly HashSet<int> FrontLinerItems = [3065, 3143, 3102, 3083];
    /// <summary>The most items the enemy team adds to a build.</summary>
    private const int Answers = 2;

    /// <summary>Boots of Speed or an upgrade of them.</summary>
    public static bool IsBoots(int item, IBrainShop shop) => item == BootsOfSpeed || shop.Components(item).Contains(BootsOfSpeed);

    /// <summary>
    /// NOT SUNDIAL (Amber Classic, owner, 17 December 2026: "less about movement, boots first; more aggression, or tankier when the game
    /// calls for it"). The build the bot follows now, from its base build:
    /// - its boots come after its first core item (a Doran's item still comes first), not before it;
    /// - a front liner (tank, fighter, support) against a team that deals mostly physical damage takes Ninja Tabi and a Randuin's Omen
    ///   (a fighter: Thornmail if not sold), mostly magic damage Mercury's Treads and a Banshee's Veil (a fighter: Spirit Visage); a tank
    ///   or support right after its first core item, a fighter after its boots, earlier for either once it has died three times;
    /// - a mage or marksman that has died four times takes one defensive item next: Zhonya's Hourglass or Guardian Angel against
    ///   physical damage, Banshee's Veil against magic.
    /// Enemies are counted by class: mages and supports magic, the rest physical; "mostly" is two thirds.
    /// </summary>
    public static IReadOnlyList<int> Adapt(IReadOnlyList<int> build, ChampionClass c, IReadOnlyList<string> enemies, int deaths, IBrainShop shop,
        IReadOnlyList<int>? owned = null, string? champion = null)
    {
        // Owner, 23 December 2026 ("they must adapt, not ruin their build"): the champion's own items first, the answer to the enemy
        // after them and limited. An assassin is classed Fighter but takes no front liner's item: its answer is its boots, and after
        // four deaths Guardian Angel against physical damage or the Maw of Malmortius against magic.
        var assassin = !shop.Gen1 && c == ChampionClass.Fighter && champion is not null && Assassins.Contains(champion);
        var added = 0;
        var list = build.ToList();
        bool Sold(int item) => shop.Cost(item) is not null;
        // Owner, 17 December 2026: a component of the first core item, then the boots, then the rest of that item. Its boots follow
        // the first core item until a component of it is in the bag, and come before it from then on.
        var bootsAt = list.FindIndex(item => IsBoots(item, shop));
        var coreAt = list.FindIndex(item => !IsBoots(item, shop) && !Starters.Contains(item));
        if (bootsAt >= 0 && coreAt >= 0)
        {
            var core = list[coreAt];
            var started = owned is not null && !owned.Contains(core) && AllComponents(core, shop).Any(owned.Contains);
            var boots = list[bootsAt];
            list.RemoveAt(bootsAt);
            coreAt = list.IndexOf(core);
            list.Insert(started ? coreAt : coreAt + 1, boots);
        }
        var magic = enemies.Count(e => ClassOf(e) is ChampionClass.Mage or ChampionClass.Support);
        var physical = enemies.Count - magic;
        var mostlyPhysical = enemies.Count > 0 && physical * 3 >= enemies.Count * 2;
        var mostlyMagic = enemies.Count > 0 && magic * 3 >= enemies.Count * 2;
        void Put(int item, int index)
        {
            if (added >= Answers && !shop.Gen1 || !Sold(item) || list.Contains(item)) return;
            added++;
            list.Insert(Math.Clamp(index, 0, list.Count), item);
        }
        int After(Func<int, bool> what) { var i = list.FindIndex(item => what(item)); return i < 0 ? list.Count : i + 1; }
        if (c is ChampionClass.Tank or ChampionClass.Fighter or ChampionClass.Support && (mostlyPhysical || mostlyMagic))
        {
            var boots = list.FindIndex(item => IsBoots(item, shop));
            var wanted = mostlyPhysical ? NinjaTabi : MercurysTreads;
            if (boots >= 0 && Sold(wanted) && !list.Contains(wanted)) list[boots] = wanted;
            if (assassin)
            {
                if (deaths >= 4)
                {
                    var answer = mostlyPhysical ? GuardianAngel : MawOfMalmortius;
                    // Its own list may name the item late (Kha'Zix's Maw): it moves up, it is not an added item.
                    if (list.Remove(answer)) added--;
                    Put(answer, After(item => !IsBoots(item, shop) && !Starters.Contains(item)) + 1);
                }
            }
            else
            {
            var resist = mostlyPhysical
                ? (c == ChampionClass.Fighter && !Sold(RanduinsOmen) ? Thornmail : Sold(RanduinsOmen) ? RanduinsOmen : SunfireCape)
                : (c == ChampionClass.Fighter && Sold(SpiritVisage) ? SpiritVisage : BansheesVeil);
            var at = c == ChampionClass.Fighter && deaths < 3 ? After(item => IsBoots(item, shop)) : After(item => !IsBoots(item, shop) && !Starters.Contains(item));
            Put(resist, at);
            }
        }
        else if (c is ChampionClass.Mage or ChampionClass.Marksman && deaths >= 4)
        {
            var defensive = mostlyMagic ? BansheesVeil : c == ChampionClass.Mage ? ZhonyasHourglass : GuardianAngel;
            // Next: after what it already has started (the first two core items at most).
            Put(defensive, After(item => !IsBoots(item, shop) && !Starters.Contains(item)) + 1);
        }
        // Amber Classic (owner, 18 December 2026: "the bot adapts and equips itself efficiently"; choices: penetration, anti-heal, QSS),
        // after its first core item and its boots: two tanks or more against it, Void Staff for a mage, Last Whisper for a marksman or a fighter; a heavy
        // healer (or two light ones), Executioner's Calling for a marksman or a fighter (the only Grievous Wounds item of 1.0.0.132); a
        // suppression (Malzahar, Warwick, Skarner, Urgot), a Quicksilver Sash for a marksman or a mage, two items later.
        var first = Math.Max(After(item => !IsBoots(item, shop) && !IsStarter(item, shop)), After(item => IsBoots(item, shop)));
        var attack = c is ChampionClass.Marksman or ChampionClass.Fighter;
        if (enemies.Count(e => ClassOf(e) == ChampionClass.Tank) >= 2)
            Put(c == ChampionClass.Mage ? VoidStaff : attack ? LastWhisper : 0, first);
        if (attack && (enemies.Any(HeavyHealers.Contains) || enemies.Count(LightHealers.Contains) >= 2)) Put(ExecutionersCalling, first);
        if (c is ChampionClass.Marksman or ChampionClass.Mage && enemies.Any(Suppressors.Contains)) Put(QuicksilverSash, first + 2);
        // One pair of boots (owner, 17 December 2026: "Galio 2 boots?"): the pair it owns, else the first in the list.
        var ownedBoots = owned?.FirstOrDefault(item => item != BootsOfSpeed && IsBoots(item, shop)) ?? 0;
        var kept = false;
        list = list.Select(item => ownedBoots != 0 && IsBoots(item, shop) ? ownedBoots : item)
            .Where(item => !IsBoots(item, shop) || !kept && (kept = true)).ToList();
        return Cap(list, shop);
    }

    private static IEnumerable<int> AllComponents(int item, IBrainShop shop)
    {
        var stack = new Stack<int>(shop.Components(item));
        while (stack.Count > 0)
        {
            var part = stack.Pop();
            yield return part;
            foreach (var sub in shop.Components(part)) stack.Push(sub);
        }
    }

    /// <summary>
    /// The next purchase (Sundial's next_purchase): the first build item it does not own; whole if the gold covers it, else its
    /// costliest component (searched down the recipe) it does not own and can pay; 0 for none.
    /// </summary>
    public static int Next(IReadOnlyList<int> build, IReadOnlyList<int> owned, double gold, IBrainShop shop, bool makingRoom = false)
    {
        // With its six places taken, only what is built from something it holds can be bought (unless the caller is about to sell).
        var full = !makingRoom && !shop.Gen1 && owned.Count >= 6 && owned.Take(6).All(item => item != 0);
        bool Fits(int item) => !full || AllComponents(item, shop).Any(owned.Contains);
        // A second pair of boots never: with finished boots in the bag no other boots, nor a Boots of Speed, is bought.
        var hasBoots = owned.Any(item => item != BootsOfSpeed && IsBoots(item, shop));
        foreach (var item in build)
        {
            if (owned.Contains(item) || (hasBoots && IsBoots(item, shop))) continue;
            // Already built into something it owns (the Brutalizer of a Youmuu's Ghostblade): not bought again.
            if (!shop.Gen1 && owned.Any(held => held != 0 && AllComponents(held, shop).Contains(item)) && !IsStarter(item, shop)) continue;
            if (!Fits(item)) continue;
            if (shop.Cost(item) is double cost && cost <= gold) return item;
            var best = 0;
            var bestCost = 0.0;
            var stack = new Stack<int>(shop.Components(item));
            // Each owned item fills one place of the recipe: a Brutalizer is two Long Swords.
            var held = owned.ToList();
            while (stack.Count > 0)
            {
                var part = stack.Pop();
                if ((shop.Gen1 ? owned.Contains(part) : held.Remove(part)) || (hasBoots && part == BootsOfSpeed)) continue;
                if (Fits(part) && shop.Cost(part) is double partCost && partCost <= gold && partCost > bestCost)
                {
                    best = part;
                    bestCost = partCost;
                }
                foreach (var sub in shop.Components(part)) stack.Push(sub);
            }
            // Amber Classic: nothing of this item affordable yet, the gold goes to the next one (its boots, a cheaper item).
            if (best != 0) return best;
        }
        return 0;
    }
}

/// <summary>The shop as the hero's client knows it: the item catalog's prices and recipes, its own inventory counted.</summary>
public sealed class CatalogShop(Data.ItemCatalog catalog, Core.Entity hero, Data.GameDataPaths? paths = null, string mode = "CLASSIC", int mapId = 0) : IBrainShop
{
    private static readonly Dictionary<string, IReadOnlyList<int>> Cache = new(StringComparer.OrdinalIgnoreCase);

    public bool Gen1 { get; set; }

    public IReadOnlyList<int> Recommended
    {
        get
        {
            if (paths is null) return [];
            // 1.0.0.150: the new Twisted Treeline has its own lists (RecItemsCLASSICMap10), none of them the Summoner's Rift list.
            var suffix = mode == "CLASSIC" && mapId == Core.GameMaps.TwistedTreeline2012 ? "Map10" : "";
            var key = $"{hero.ChampionName}/{mode}{suffix}{(Gen1 ? "/gen1" : "")}";
            lock (Cache)
            {
                if (!Cache.TryGetValue(key, out var list))
                {
                        Cache[key] = list = mode == "CLASSIC" && suffix.Length == 0 && BrainBuilds.Season2.TryGetValue(hero.ChampionName, out var season2) && !(Gen1 && hero.ChampionName == "Evelynn")
                            ? season2.Where(item => catalog.Get(item) is { InStore: true } data && data.HasShippedStoreFlag).ToList()
                            : RecommendedItems.Read(paths, catalog, hero.ChampionName, mode + suffix);
                    if (!Gen1 && mode == "CLASSIC" && suffix.Length == 0 && BrainBuilds.RiotBoots.TryGetValue(hero.ChampionName, out var riotBoots) &&
                        list.Any(item => BrainBuilds.IsBoots(item, this)))
                        Cache[key] = list = list.Select(item => BrainBuilds.IsBoots(item, this) ? riotBoots : item).ToList();
                }
                // The client's lists name items their own map does not sell.
                return list.Where(SoldOnMap).ToList();
            }
        }
    }

    private static readonly Dictionary<(string Root, int Map), Data.MapItemRules?> Rules = new();

    /// <summary>Whether the match's map sells the item (its LEVELS item rules, the ones the server's shop judges a purchase by).</summary>
    private bool SoldOnMap(int item)
    {
        if (Gen1 || paths is null || mapId == 0) return true;
        Data.MapItemRules? rules;
        lock (Rules)
        {
            var key = (paths.Root, mapId);
            if (!Rules.TryGetValue(key, out rules))
                Rules[key] = rules = File.Exists(paths.ForMap(mapId).Under("LEVELS", Data.GameDataPaths.MapFolder(mapId), "Items.inibin"))
                    ? Data.MapItemRules.Load(paths.ForMap(mapId))
                    : null;
        }
        return rules is null || rules.AllowsPurchase(item);
    }

    public double? Cost(int item)
    {
        if (catalog.Get(item) is not { } data || !data.InStore || !data.HasShippedStoreFlag || !SoldOnMap(item)) return null;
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

/// <summary>
/// Reads <c>Characters/&lt;X&gt;/defaults/RecItems&lt;mode&gt;.inibin</c>, the champion's recommended items the client ships for a mode
/// (CLASSIC, ODIN, TUTORIAL). Reconstruction: the key names are not known here, so it tries the likely ones (RecItem1.., Item1..
/// in a few sections) and, failing them, takes every value of the file that names an item. It keeps the final items the shop
/// sells (in store, not consumed, not a component of another of them), cheapest first: boots and early items before the rest.
/// </summary>
public static class RecommendedItems
{
    // The 1.0.0.132 client's RecItems files: ItemSet1*RecItem1..6 is the champion's build in buying order (ItemSet2 a second, mostly
    // the generic Doran's Ring and boots); the other names stay as fallbacks.
    private static readonly string[] Sections = ["ItemSet1", "ItemSet2", "Data", "RecItems", "ItemData", "Items", "RecommendedItems", "ItemSet"];
    private static readonly string[] Keys = ["RecItem", "Item", "RecommendedItem", "ItemID"];

    public static IReadOnlyList<int> Read(Data.GameDataPaths paths, Data.ItemCatalog catalog, string champion, string mode)
    {
        try
        {
            // 1.0.0.150 keeps the files in Characters/<name>/defaults/, except for Ahri, Elise, Kha'Zix and Nidalee (no defaults folder:
            // the files sit beside the champion's inibin; with the 132 path alone these four had no recommended list).
            var path = paths.Data($"Characters/{champion}/defaults/RecItems{mode}.inibin");
            if (!File.Exists(path)) path = paths.Data($"Characters/{champion}/RecItems{mode}.inibin");
            if (!File.Exists(path)) return [];
            var data = Data.InibinReader.Load(path);
            var ids = new List<int>();
            // The likely key names, the best-matching pattern first.
            var best = new List<int>();
            foreach (var section in Sections)
                foreach (var key in Keys)
                {
                    var found = new List<int>();
                    for (var n = 1; n <= 12; n++)
                        if (data.TryGetValue(Data.InibinReader.KeyHash($"{section}*{key}{n}"), out var value) && AsInt(value) is int id)
                            found.Add(id);
                    if (found.Count > best.Count) best = found;
                }
            ids.AddRange(best.Count >= 3 ? best : data.Values.Select(AsInt).OfType<int>());
            var sold = ids.Distinct().Where(id => catalog.Get(id) is { InStore: true, Consumed: false } item && item.HasShippedStoreFlag).ToList();
            // Final items only: drop one that is a component of another recommended item.
            var parts = new HashSet<int>(sold.SelectMany(id => Components(catalog, id)));
            // In the file's order, the order the client recommends buying them in.
            return sold.Where(id => !parts.Contains(id)).ToList();
        }
        catch (Exception exception) when (exception is IOException or Data.InibinException or InvalidDataException)
        {
            return [];
        }
    }

    private static IEnumerable<int> Components(Data.ItemCatalog catalog, int item)
    {
        var stack = new Stack<int>(catalog.Get(item)?.RecipeItems ?? []);
        while (stack.Count > 0)
        {
            var part = stack.Pop();
            yield return part;
            foreach (var sub in catalog.Get(part)?.RecipeItems ?? []) stack.Push(sub);
        }
    }

    private static int? AsInt(Data.InibinValue value)
    {
        double? number = value.Kind switch
        {
            Data.InibinValueKind.UInt32 => value.UInt32,
            Data.InibinValueKind.UInt16 => value.UInt16,
            Data.InibinValueKind.Byte => value.Byte,
            Data.InibinValueKind.Integer => (double)value.Integer,
            Data.InibinValueKind.Float32 or Data.InibinValueKind.Double => value.Number,
            Data.InibinValueKind.String when int.TryParse(value.Text, System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture, out var parsed) => parsed,
            _ => null,
        };
        return number is double d && d >= 1000 && d < 10000 && d == Math.Floor(d) ? (int)d : null;
    }
}
