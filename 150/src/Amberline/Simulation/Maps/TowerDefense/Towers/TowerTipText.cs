using System.Globalization;

namespace Amberline.Simulation.Maps.TowerDefense.Towers;

/// <summary>What a tower's tip says: its numbers as they are now, with its upgrades and what the towers around give it.</summary>
internal static class TowerTipText
{
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    /// <summary>What a tower's hits and presence do, beside its damage. The words are those of the build menu (pack.py).</summary>
    private static readonly (string Stat, Func<TowerStats, string> Text)[] Effects =
    [
        (TowerStat.Targets, stats => $"Touche {Number(stats[TowerStat.Targets])} cible{(stats[TowerStat.Targets] > 1 ? "s" : "")} de plus"),
        (TowerStat.Splash, stats => $"Explosion : rayon de {Number(stats[TowerStat.Splash])}"),
        (TowerStat.Slow, stats => $"Ralentit de {Percent(stats[TowerStat.Slow])}"),
        (TowerStat.Stun, stats => stats[TowerStat.StunEvery] > 0 ? $"Étourdit {Number(stats[TowerStat.Stun])} s, une fois sur {Number(stats[TowerStat.StunEvery])}" : ""),
        (TowerStat.Push, stats => stats[TowerStat.PushEvery] > 0 ? $"Repousse, une fois sur {Number(stats[TowerStat.PushEvery])}" : ""),
        (TowerStat.Burn, stats => $"Brûle : {Percent(stats[TowerStat.Burn])} des dégâts par seconde"),
        (TowerStat.Scorch, stats => $"Brûle tout ce qui est à portée : {Percent(stats[TowerStat.Scorch])} des dégâts par seconde"),
        (TowerStat.Critical, stats => $"Coup critique : {Percent(Math.Min(1.0, stats[TowerStat.Critical]))}"),
        (TowerStat.Shred, stats => $"Retire {Percent(stats[TowerStat.Shred])} des résistances"),
        (TowerStat.Weaken, stats => $"La cible subit +{Percent(stats[TowerStat.Weaken])} de dégâts des tours"),
        (TowerStat.Percent, stats => $"+{Percent(stats[TowerStat.Percent])} de la vie maximale de la cible"),
        (TowerStat.Execute, stats => $"Achève sous {Percent(stats[TowerStat.Execute])} de vie, sauf les boss"),
        (TowerStat.KillBlast, _ => "Les ennemis tués explosent"),
        (TowerStat.TrapEvery, stats => $"Pose un piège toutes les {Number(stats[TowerStat.TrapEvery])} s"),
        (TowerStat.Pets, stats => $"{Number(stats[TowerStat.Pets])} petite{(stats[TowerStat.Pets] > 1 ? "s tourelles" : " tourelle")}"),
        (TowerStat.AuraDamage, stats => $"Tours proches : +{Percent(stats[TowerStat.AuraDamage])} de dégâts"),
        (TowerStat.AuraSpeed, stats => $"Tours proches : +{Percent(stats[TowerStat.AuraSpeed])} de cadence"),
        (TowerStat.Income, stats => $"+{Number(stats[TowerStat.Income])} or par vague"),
        (TowerStat.Bounty, stats => $"+{Number(stats[TowerStat.Bounty])} or par ennemi tué"),
        (TowerStat.Detect, _ => "Révèle les invisibles"),
    ];

    public static string Aim(TowerAim aim) => aim switch
    {
        TowerAim.Last => "le dernier", TowerAim.Strongest => "le plus résistant", TowerAim.Nearest => "le plus proche", _ => "le premier",
    };

    public static string Spot(PowerSpot spot) => $"Point de puissance : +{Percent(PowerSpot.Bonus)} " + spot.Kind switch
    {
        PowerKind.Damage => "de dégâts", PowerKind.Speed => "de cadence", _ => "de portée",
    };

    private static string Rank(Tower tower) => $"Grade {tower.Rank}/{TowerRanks.Waves.Count}" + (TowerRanks.Missing(tower.Root.Waves) is { } left
        ? $", le suivant dans {left} vague{(left > 1 ? "s" : "")}" : "");

    /// <param name="own">The reader's own tower: what it sells for is shown too.</param>
    public static IEnumerable<string> Lines(Tower tower, double now, bool own)
    {
        if (tower.Twin is { } twin)
        {
            yield return $"Fusion de {tower.Kind.Title} et {twin.Kind.Title}";
            foreach (var half in new[] { tower, twin })
            {
                yield return "";
                yield return half.Kind.Title;
                foreach (var line in Half(half, now)) yield return line;
            }
        }
        else
        {
            yield return tower.Kind.Text;
            yield return "";
            foreach (var line in Half(tower, now)) yield return line;
        }
        yield return "";
        if (tower.Root.Spot is { } spot) yield return Spot(spot);
        if (TdFeatures.Has(TdFeatures.Ranks)) yield return Rank(tower.Root);
        if (tower.Root.Shocks > 0) yield return $"Chocs thermiques : {tower.Root.Shocks}";
        yield return (tower.Kind.Mode == TowerMode.Attack || tower.Twin?.Kind.Mode == TowerMode.Attack ? $"Vise {Aim(tower.Aim)}, " : "")
            + $"{tower.Kills} tué{(tower.Kills > 1 ? "s" : "")}" + (own ? $", vente {tower.SellPrice} or" : "");
    }

    /// <summary>A tower of the bar, before it is built.</summary>
    public static IEnumerable<string> Offer(TowerKind kind)
    {
        var stats = new TowerBuild(kind).Stats();
        yield return kind.Text;
        yield return "";
        yield return Numbers(kind, stats, stats[TowerStat.Damage], stats[TowerStat.Speed]);
        foreach (var (stat, text) in Effects)
            if (stats[stat] > 0 && text(stats) is { Length: > 0 } line) yield return line;
        if (TdFeatures.Has(TdFeatures.Reactions))
        {
            if (Has(kind, TowerStat.Burn) || Has(kind, TowerStat.Scorch)) yield return "Choc thermique sur un ennemi ralenti par une autre tour";
            if (!kind.Magic) yield return $"+{Percent(Reactions.ShatterBonus)} de dégâts sur un ennemi étourdi par une autre tour";
        }
        if (kind.GroundOnly) yield return "Ne touche pas les ennemis volants";
        yield return "";
        yield return "Branches : " + string.Join(", ", kind.Branches.Select(branch => branch.Name));
        yield return "Ultime : " + kind.Ultimate.Name;
    }

    /// <summary>Whether the tower has this from the start or from one of its branches.</summary>
    private static bool Has(TowerKind kind, string stat) =>
        kind.Stats.ContainsKey(stat) || kind.Branches.Any(branch => branch.Levels.Any(level => level.Changes.ContainsKey(stat)));

    private static string Numbers(TowerKind kind, TowerStats stats, double damage, double speed)
    {
        var reach = stats[TowerStat.WholeMap] > 0 || kind.Mode == TowerMode.Global ? "toute la carte" : Number(stats[TowerStat.Range]);
        // A field does not strike: its damage only feeds its burn.
        return kind.Mode == TowerMode.Field ? $"Portée : {reach}" : $"Dégâts : {damage.ToString("0", French)}, cadence : {Number(speed)}/s, portée : {reach}";
    }

    private static IEnumerable<string> Half(Tower tower, double now)
    {
        var stats = tower.Stats;
        yield return Numbers(tower.Kind, stats, tower.Damage, tower.Speed(now));
        foreach (var (stat, text) in Effects)
            if (stats[stat] > 0 && text(stats) is { Length: > 0 } line) yield return line;
        if (tower.AuraDamage > 0 || tower.AuraSpeed > 0)
            yield return "Renfort reçu : " + string.Join(", ", new[] { (tower.AuraDamage, "de dégâts"), (tower.AuraSpeed, "de cadence") }
                .Where(gift => gift.Item1 > 0).Select(gift => $"+{Percent(gift.Item1)} {gift.Item2}"));
        for (var branch = 0; branch < TowerCatalog.Branches; branch++)
            if (tower.Build.Levels[branch] is > 0 and var level)
                yield return $"{tower.Kind.Branches[branch].Name} {level}/{TowerCatalog.Levels} : {tower.Kind.Branches[branch].Levels[level - 1].Name}";
        if (tower.Build.AtTop)
            yield return $"Ultime : {tower.Kind.Ultimate.Name}, " + (now < tower.UltimateReady ? $"dans {Math.Ceiling(tower.UltimateReady - now)} s" : "prêt");
    }

    private static string Number(double value) => value.ToString("0.##", French);
    private static string Percent(double share) => (share * 100.0).ToString("0.#", French) + " %";
}
