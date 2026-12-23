namespace Amberline.Simulation.Maps.TowerDefense;

/// <summary>Builds the mode for a match. A new module is added to the list here, and nowhere else.</summary>
internal static class TowerDefenseSetup
{
    /// <summary>A measuring tool's own module (Amberline.Tools "match td-champions"), run after the others.</summary>
    internal static Func<ITowerDefenseModule>? Extra { get; set; }

    public static TowerDefenseMode Create(TowerDefenseEngine engine, string mapFolder)
    {
        List<ITowerDefenseModule> modules = [];
        // Rules, then towers, then the champion: the rules' events of a step reach the others in the same step.
        if (DemoModule.Enabled) modules.Add(new DemoModule());
        else modules.Add(new Rules.TowerDefenseRules());
        modules.Add(new Hero.HeroModule());
        if (Extra is { } extra) modules.Add(extra());
        return new TowerDefenseMode(engine, TowerDefenseMap.Load(Path.Combine(mapFolder, "TowerDefense.txt")), modules);
    }
}
