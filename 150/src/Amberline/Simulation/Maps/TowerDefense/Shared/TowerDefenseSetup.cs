namespace Amberline.Simulation.Maps.TowerDefense;

/// <summary>Builds the mode for a match. A new module is added to the list here, and nowhere else.</summary>
internal static class TowerDefenseSetup
{
    /// <summary>A measuring tool's own module (Amberline.Tools "match td-champions"), run after the others and in the rules' place.</summary>
    internal static Func<ITowerDefenseModule>? Extra { get; set; }

    public static TowerDefenseMode Create(TowerDefenseEngine engine, string mapFolder)
    {
        List<ITowerDefenseModule> modules = [];
        // Rules, then towers, then the champion: the rules' events of a step reach the others in the same step.
        var rules = Extra is null && !DemoModule.Enabled ? new Rules.TowerDefenseRules() : null;
        if (rules is not null) modules.Add(rules);
        else if (Extra is null) modules.Add(new DemoModule());
        var towers = new Towers.TowersModule();
        modules.Add(towers);
        modules.Add(new Hero.HeroModule { Waves = () => rules?.Difficulty.Waves ?? 40, TowerOwner = towers.OwnerOf });
        if (Extra is { } extra) modules.Add(extra());
        return new TowerDefenseMode(engine, TowerDefenseMap.Load(Path.Combine(mapFolder, "TowerDefense.txt")), modules);
    }
}
