using Amberline.Core;

namespace Amberline.Simulation.Maps.TowerDefense.Towers;

/// <summary>
/// The tip a player reads by resting the mouse on a tower of the map. The client's movie says where the mouse is ("!td at x y aspect", in
/// thousandths; "!td at" alone when it is on nothing), the client itself says where its camera is, and the tower between the two is found here.
/// </summary>
internal sealed class TowerTips
{
    /// <summary>How often an open tip is looked at again: the camera, the tower or its numbers may have changed.</summary>
    private const double Beat = 0.1, NumbersBeat = 1.0;
    /// <summary>How often the movie is told again that it may ask, for a client that came back.</summary>
    private const double GreetBeat = 10.0;
    /// <summary>What the mouse may miss the body by, on each side.</summary>
    private const double Slack = 15.0;

    private sealed class Pointer(TowerDefensePlayer player)
    {
        public TowerDefensePlayer Player { get; } = player;
        public TowerView? View;
        public (double Across, double Down, double Aspect)? Mouse;
        public Tower? Tower;
        public string[] Shown = [];
        public double NextLook, NextNumbers, NextGreeting;
    }

    private readonly ITowerDefenseGame _game;
    private readonly TowersModule _towers;
    private readonly List<Pointer> _pointers;

    public TowerTips(ITowerDefenseGame game, TowersModule towers)
    {
        (_game, _towers) = (game, towers);
        _pointers = game.Players.Select(player => new Pointer(player)).ToList();
        game.Engine.Input += Watch;
        game.Engine.PanelHeard += Hear;
    }

    private Pointer? Of(Entity champion) => _pointers.Find(pointer => ReferenceEquals(pointer.Player.Champion, champion));

    /// <summary>The camera's reports are only read: the game keeps them.</summary>
    private bool Watch(Entity champion, byte[] packet)
    {
        if (TowerView.Read(packet) is { } view && Of(champion) is { } pointer) pointer.View = view;
        return false;
    }

    private bool Hear(Entity champion, string line)
    {
        if (!CardPanel.IsMouse(line) || Of(champion) is not { } pointer) return false;
        pointer.Mouse = CardPanel.Mouse(line);
        pointer.NextLook = 0;
        return true;
    }

    public void Tick(double now)
    {
        foreach (var pointer in _pointers)
        {
            if (now >= pointer.NextGreeting)
            {
                pointer.NextGreeting = now + GreetBeat;
                Send(pointer, CardPanel.TipsOn());
            }
            if (now < pointer.NextLook) continue;
            pointer.NextLook = now + Beat;
            var tower = Under(pointer);
            if (tower is null)
            {
                if (pointer.Tower is not null) Send(pointer, CardPanel.CloseTip());
                (pointer.Tower, pointer.Shown) = (null, []);
                continue;
            }
            if (tower == pointer.Tower && now < pointer.NextNumbers) continue;
            pointer.NextNumbers = now + NumbersBeat;
            pointer.Tower = tower;
            var owner = tower.Owner == pointer.Player ? "" : $"Joueur {tower.Owner.Index + 1}";
            var lines = CardPanel.Tip(tower.Title, owner, TowerTipText.Lines(tower, now, owner.Length == 0)).ToArray();
            if (lines.AsSpan().SequenceEqual(pointer.Shown)) continue;
            pointer.Shown = lines;
            foreach (var line in lines) Send(pointer, line);
        }
    }

    private void Send(Pointer pointer, string line) => _game.Engine.PanelLine?.Invoke(pointer.Player.Champion, line);

    /// <summary>The tower the mouse is on; of two, the one it is nearer to the middle of. A small turret stands for the tower that built it.</summary>
    private Tower? Under(Pointer pointer)
    {
        if (pointer is not { View: { } view, Mouse: { } mouse }) return null;
        Tower? best = null;
        var nearest = 1.0;
        foreach (var tower in _towers.Towers)
        {
            if (tower.IsTwin || !tower.Unit.Alive) continue;
            var (height, width) = Body(tower);
            var at = tower.Unit.Position;
            var miss = view.Miss(mouse.Across, mouse.Down, mouse.Aspect, at, _game.Engine.Height(at), height) / (width + Slack);
            if (miss >= nearest) continue;
            (best, nearest) = (tower.Root, miss);
        }
        return best;
    }

    /// <summary>How tall and how wide (from its middle) a tower stands on the screen, by eye on the real client.</summary>
    private static (double Height, double Width) Body(Tower tower)
    {
        if (tower.IsPet) return (70.0, 35.0);
        var (height, width) = tower.Kind.Skin.StartsWith("Order", StringComparison.Ordinal) ? (260.0, 90.0) : (130.0, 50.0);
        return tower.Fusion is null ? (height, width) : (height * TowersModule.FusionScale, width * TowersModule.FusionScale);
    }
}
