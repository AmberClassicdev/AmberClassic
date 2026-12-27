namespace Amberline.Simulation.Maps.TowerDefense;

/// <summary>Builds the mode for a match. A new module is added to the list here, and nowhere else.</summary>
internal static class TowerDefenseSetup
{
    public static TowerDefenseMode Create(TowerDefenseEngine engine, string mapFolder)
    {
        List<ITowerDefenseModule> modules = [];
        // Rules, then towers, then the players' units: the rules' events of a step reach the others in the same step.
        var rules = !DemoModule.Enabled ? new Rules.TowerDefenseRules() : null;
        if (rules is not null) modules.Add(rules);
        else modules.Add(new DemoModule());
        var towers = new Towers.TowersModule();
        modules.Add(towers);
        modules.Add(new Hero.HeroModule { TowerOwner = towers.OwnerOf });
        return new TowerDefenseMode(engine, TowerDefenseMap.Load(Path.Combine(mapFolder, "TowerDefense.txt")), modules);
    }
}
