namespace Amberline.Simulation.Maps.TowerDefense.Hero;

public enum AugmentTier { Silver, Gold, Violet }

/// <summary>Which champions an augment is offered to.</summary>
public enum AugmentFor { All, ManaUsers, LongUltimate }

/// <param name="Id">The key its effect is written under.</param>
/// <param name="Family">Two cards of one draw are never of the same family.</param>
public sealed record Augment(string Id, AugmentTier Tier, string Family, string Icon, string Name, string Text, AugmentFor For = AugmentFor.All)
{
    public PanelCard Card => new((int)Tier, Icon, Name, Text);
}

/// <summary>The augments a player may be offered. Texts are the player's; numbers here and in the effects must agree.</summary>
public static class AugmentCatalog
{
    private const string Items = "Items/Icons2D/", Spells = "Spells/Icons2D/";

    public static IReadOnlyList<Augment> All { get; } =
    [
        // Mana.
        new("mana-spring", AugmentTier.Silver, "mana", Items + "1004_Faerie_Charm.dds", "Source de mana",
            "Ton mana se régénère deux fois plus vite.", AugmentFor.ManaUsers),
        new("mana-harvest", AugmentTier.Silver, "mana", Items + "3070_Tear_of_the_Goddess.dds", "Moisson",
            "Chaque ennemi que tu tues te rend 3 % de ton mana maximum.", AugmentFor.ManaUsers),
        new("clear-mind", AugmentTier.Gold, "mana", Spells + "SummonerMana.dds", "Esprit clair",
            "Tes sorts coûtent 40 % de mana en moins.", AugmentFor.ManaUsers),
        new("bottomless", AugmentTier.Violet, "mana", Items + "3003_Archangels_Staff_of_Apocalypse.dds", "Puits sans fond",
            "Ton mana est rempli au début de chaque vague. +40 % de mana maximum.", AugmentFor.ManaUsers),
        // Items.
        new("supply", AugmentTier.Silver, "items", Items + "1036_Long_Sword.dds", "Ravitaillement",
            "Reçois un composant d'objet adapté à ton champion."),
        new("old-chest", AugmentTier.Gold, "items", Items + "3028_Harmony_Ring.dds", "Coffre ancien",
            "Reçois un objet complet au hasard, adapté à ton champion."),
        new("master-smith", AugmentTier.Violet, "items", Items + "3078_Trinity_Force.dds", "Maître forgeron",
            "Choisis un objet complet parmi trois."),
        // Statistics.
        new("sharp", AugmentTier.Silver, "power", Items + "2030_Sharpening_Stone.dds", "Affûtage",
            "+15 % de dégâts avec tes attaques et tes sorts."),
        new("quick-hands", AugmentTier.Silver, "speed", Items + "1042_Dagger.dds", "Mains agiles",
            "+20 % de vitesse d'attaque et 10 % de recharge en moins."),
        new("long-sight", AugmentTier.Silver, "reach", Items + "3033_Kardels_Aim.dds", "Longue portée",
            "+125 de portée d'attaque."),
        new("light-feet", AugmentTier.Silver, "move", Items + "1001_Boots_of_Speed.dds", "Pieds légers",
            "+60 de vitesse de déplacement."),
        new("precision", AugmentTier.Gold, "power", Items + "3031_Infinity_Edge.dds", "Précision",
            "+25 % de chances de coup critique. Tes sorts peuvent aussi être critiques."),
        new("frenzy", AugmentTier.Gold, "speed", Items + "3046_Phantom_Dancer.dds", "Frénésie",
            "Chaque ennemi tué donne 3 % de vitesse d'attaque jusqu'à la fin de la vague, 60 % au plus."),
        new("overload", AugmentTier.Violet, "power", Items + "3089_Zhonyas_Ring_of_the_Mindreamer.dds", "Surpuissance",
            "+40 % de dégâts avec tes attaques et tes sorts."),
        // Ways to fight.
        new("spellblade", AugmentTier.Silver, "style", Items + "3057_Sheen.dds", "Lame enchantée",
            "Après un sort, ta prochaine attaque inflige le double de dégâts."),
        new("splash", AugmentTier.Gold, "style", Items + "3077_Tiamat.dds", "Éclaboussure",
            "Tes attaques touchent aussi les ennemis proches de la cible, pour 40 % des dégâts."),
        new("executioner", AugmentTier.Gold, "finish", Items + "3071_The_Black_Cleaver.dds", "Bourreau",
            "Tes coups achèvent les ennemis sous 10 % de vie, sauf les boss."),
        new("giant-slayer", AugmentTier.Gold, "finish", Items + "3153_Blade_of_the_Ruined_King.dds", "Tueur de géants",
            "+35 % de dégâts contre les boss et les gros ennemis."),
        new("grand-finale", AugmentTier.Violet, "ultimate", Items + "3056_Shadows_Ire.dds", "Grand final",
            "La recharge de ton ultime est réduite de moitié.", AugmentFor.LongUltimate),
        // With the towers.
        new("marked", AugmentTier.Silver, "towers", Spells + "Bowmaster_ArchersMark.dds", "Cible désignée",
            "Les ennemis que tu touches subissent 10 % de dégâts en plus des tours pendant 3 s."),
        new("commander", AugmentTier.Gold, "towers", Items + "3050_Rallying_Banner.dds", "Commandant",
            "Les tours proches de ton champion infligent 20 % de dégâts en plus."),
        new("one-army", AugmentTier.Violet, "towers", Spells + "Summoner_rally.dds", "Un seul front",
            "+2 % de dégâts pour toi par tour posée (40 % au plus). +5 % pour tes tours par augment que tu as."),
        // Gold.
        new("bounty", AugmentTier.Silver, "gold", Items + "3093_Avarice_Blade.dds", "Chasseur de primes",
            "+20 % d'or sur les ennemis que ton champion tue."),
        new("friendly-shop", AugmentTier.Gold, "gold", Items + "3069_Shurelyas_Firecrest.dds", "Prix d'ami",
            "20 % de l'or dépensé à la boutique t'est rendu."),
    ];
}
