namespace Amberline.Simulation.Maps.TowerDefense;

/// <summary>Builds the mode for a match. A new module is added to the list here, and nowhere else.</summary>
internal static class TowerDefenseSetup
{
    public static TowerDefenseMode Create(TowerDefenseEngine engine, string mapFolder)
    {
        List<ITowerDefenseModule> modules = [];
        // Rules, then towers: the rules' events of a step reach the others in the same step.
        var rules = !DemoModule.Enabled ? new Rules.TowerDefenseRules() : null;
        if (rules is not null) modules.Add(rules);
        else modules.Add(new DemoModule());
        modules.Add(new Towers.TowersModule());
        return new TowerDefenseMode(engine, TowerDefenseMap.Load(Path.Combine(mapFolder, "TowerDefense.txt")), modules);
    }
}
