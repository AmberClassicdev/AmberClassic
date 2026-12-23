namespace Amberline.Simulation.Maps.TowerDefense.Hero;

public static partial class HeroBalance
{
    /// <summary>Damage per second of the middle champion of the 106, at levels 6, 11 and 18.</summary>
    private static readonly (double Early, double Middle, double Late) Middle = (80, 160, 350);

    /// <summary>Written by 150/tools/towerdefense/champions/balance.py from the measures of "match td-champions".</summary>
    private static readonly Dictionary<string, (double Early, double Middle, double Late)> Table = new(StringComparer.OrdinalIgnoreCase)
    {
    };
}
