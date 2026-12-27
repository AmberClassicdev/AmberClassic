using Amberline.Core;

namespace Amberline.Simulation.Maps.TowerDefense.Towers;

/// <summary>
/// The tip a player reads by resting the mouse on a tower of the map. The client's movie finds the tower: it gets the camera and the towers'
/// places from here, and asks for a text ("!td tip n") only when the mouse comes to a tower. A line sent while Enter is held closes the chat
/// the player is opening, so the movie says as little as it can.
/// </summary>
internal sealed class TowerTips
{
    private const double Beat = 0.1, NumbersBeat = 1.0;
    /// <summary>How often the movie is told everything again, for a client that came back.</summary>
    private const double GreetBeat = 15.0;
    /// <summary>The client reads one line per image: no more towers than this at each beat.</summary>
    private const int TowersPerBeat = 4;
    /// <summary>How long a text is kept up to date after it was asked for; the movie asks again before that while the mouse stays.</summary>
    private const double AskedTime = 10.0;

    private sealed class Reader(TowerDefensePlayer player)
    {
        public TowerDefensePlayer Player { get; } = player;
        public TowerView? View, SentView;
        /// <summary>The towers the movie knows.</summary>
        public HashSet<uint> Known { get; } = [];
        public Tower? Asked;
        public double AskedUntil, NextNumbers, NextGreeting;
        public string[] Shown = [];
    }

    private readonly ITowerDefenseGame _game;
    private readonly TowersModule _towers;
    private readonly List<Reader> _readers;
    private double _next;

    public TowerTips(ITowerDefenseGame game, TowersModule towers)
    {
        (_game, _towers) = (game, towers);
        _readers = game.Players.Select(player => new Reader(player)).ToList();
        game.Engine.Input += Watch;
        game.Engine.PanelHeard += Hear;
    }

    private Reader? Of(Entity champion) => _readers.Find(reader => ReferenceEquals(reader.Player.Champion, champion));

    /// <summary>The camera's reports are only read: the game keeps them.</summary>
    private bool Watch(Entity champion, byte[] packet)
    {
        if (TowerView.Read(packet) is { } view && Of(champion) is { } reader) reader.View = view;
        return false;
    }

    private bool Hear(Entity champion, string line)
    {
        if (CardPanel.TipAsked(line) is not { } id || Of(champion) is not { } reader) return false;
        // Asked again: the movie has thrown the text away, all of it goes once more.
        (reader.Asked, reader.AskedUntil, reader.NextNumbers, reader.Shown) = (_towers.TowerOf(id)?.Root, _game.Now + AskedTime, 0, []);
        _next = 0;
        return true;
    }

    public void Tick(double now)
    {
        if (now < _next) return;
        _next = now + Beat;
        foreach (var reader in _readers)
        {
            if (now >= reader.NextGreeting)
            {
                reader.NextGreeting = now + GreetBeat;
                reader.SentView = null;
                reader.Known.RemoveWhere(id => _towers.TowerOf(id) is not null);
            }
            if (reader.View is { } view && reader.SentView != view)
            {
                reader.SentView = view;
                Send(reader, CardPanel.TipCamera(view.X, view.Y, view.Z, view.DirX, view.DirY, view.DirZ));
            }
            foreach (var gone in reader.Known.Where(id => _towers.TowerOf(id) is null).ToArray())
            {
                reader.Known.Remove(gone);
                Send(reader, CardPanel.TipGone(gone));
            }
            foreach (var tower in _towers.Towers.Where(tower => !tower.IsTwin && !reader.Known.Contains(tower.Unit.NetId)).Take(TowersPerBeat).ToArray())
            {
                reader.Known.Add(tower.Unit.NetId);
                var (height, width) = Body(tower);
                var at = tower.Unit.Position;
                Send(reader, CardPanel.TipTower(tower.Unit.NetId, tower.Root.Unit.NetId, at.X, _game.Engine.Height(at), at.Z, height, width));
            }
            Tell(reader, now);
        }
    }

    private void Tell(Reader reader, double now)
    {
        if (reader.Asked is not { } tower || now < reader.NextNumbers) return;
        if (now >= reader.AskedUntil || _towers.TowerOf(tower.Unit) is null) { reader.Asked = null; return; }
        reader.NextNumbers = now + NumbersBeat;
        var owner = tower.Owner == reader.Player ? "" : $"Joueur {tower.Owner.Index + 1}";
        var lines = CardPanel.Tip(tower.Unit.NetId, tower.Title, owner, TowerTipText.Lines(tower, now, owner.Length == 0)).ToArray();
        if (lines.AsSpan().SequenceEqual(reader.Shown)) return;
        reader.Shown = lines;
        foreach (var line in lines) Send(reader, line);
    }

    private void Send(Reader reader, string line) => _game.Engine.PanelLine?.Invoke(reader.Player.Champion, line);

    /// <summary>How tall a tower stands and how far from its middle the mouse still finds it, by eye on the real client.</summary>
    private static (double Height, double Width) Body(Tower tower)
    {
        if (tower.IsPet) return (70.0, 50.0);
        var (height, width) = tower.Kind.Skin.StartsWith("Order", StringComparison.Ordinal) ? (260.0, 105.0) : (130.0, 65.0);
        return tower.Fusion is null ? (height, width) : (height * TowersModule.FusionScale, width * TowersModule.FusionScale);
    }
}
