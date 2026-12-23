namespace Amberline.Simulation.Maps.TowerDefense;

/// <summary>Builds the mode for a match. A new module is added to the list here, and nowhere else.</summary>
internal static class TowerDefenseSetup
{
    public static TowerDefenseMode Create(TowerDefenseEngine engine, string mapFolder)
    {
        List<ITowerDefenseModule> modules = [];
        // Rules, then towers, then the champion: the rules' events of a step reach the others in the same step.
        if (DemoModule.Enabled) modules.Add(new DemoModule());
        else modules.Add(new Rules.TowerDefenseRules());
        modules.Add(new Towers.TowersModule());
        modules.Add(new Hero.HeroModule());
        return new TowerDefenseMode(engine, TowerDefenseMap.Load(Path.Combine(mapFolder, "TowerDefense.txt")), modules);
    }
}
