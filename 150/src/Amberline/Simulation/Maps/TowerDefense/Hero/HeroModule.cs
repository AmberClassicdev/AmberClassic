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
            foreach (var text in CardPanel.Open("Vague 5 terminée : choisis un augment", AugmentCatalog.All.Where(a => ids.Contains(a.Id)).Select(a => a.Card).ToList()))
                _game.Engine.PanelLine?.Invoke(champion, text);
            return true;
        }
        return CardPanel.Pick(line) is not null;
    }
}
