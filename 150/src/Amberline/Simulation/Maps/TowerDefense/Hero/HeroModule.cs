using Amberline.Core;

namespace Amberline.Simulation.Maps.TowerDefense.Hero;

/// <summary>The player's champion: its augments, chosen in the card panel.</summary>
internal sealed class HeroModule : ITowerDefenseModule
{
    private ITowerDefenseGame _game = null!;

    public void Start(ITowerDefenseGame game)
    {
        _game = game;
        game.Engine.PanelHeard += Hear;
    }

    public void Tick(double now) { }

    private bool Hear(Entity champion, string line)
    {
        if (line.StartsWith("!td test ", StringComparison.Ordinal))
        {
            var ids = line[9..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var offered = AugmentCatalog.All.Where(a => ids.Contains(a.Id)).ToList();
            if (_game.PlayerOf(champion) is { } player && offered.Count is > 0 and <= 3)
                _game.Ask(player, this, "Vague 5 terminée : choisis un augment", offered.Select(a => a.Card).ToList(),
                    slot => _game.Engine.Log?.Write("GAMEPLAY", "INFO", "td.augment", new Dictionary<string, object?> { ["id"] = offered[slot].Id }));
            return true;
        }
        return false;
    }
}
