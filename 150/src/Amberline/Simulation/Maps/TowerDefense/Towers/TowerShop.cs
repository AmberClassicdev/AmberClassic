using System.Globalization;
using Amberline.Core;

namespace Amberline.Simulation.Maps.TowerDefense.Towers;

/// <summary>
/// The bar of all the towers at the bottom of the screen, drawn by the client's movie: a click takes a tower, a second one on the ground builds
/// it. The champion's spells are not touched. The movie says where the mouse is, <see cref="TowerView"/> finds the ground under it.
/// </summary>
internal sealed class TowerShop
{
    /// <summary>How often the movie is told again that the bar is there, for a client that came back.</summary>
    private const double GreetBeat = 10.0;
    /// <summary>The client loses what comes over some eight chat lines at once: the movie asks for the list piece by piece.</summary>
    private const int ListPiece = 4;

    private sealed class Buyer(TowerDefensePlayer player)
    {
        public TowerDefensePlayer Player { get; } = player;
        public TowerView? View;
        public int Purse = -1;
        /// <summary>The marked place under the tower in hand: its bonus is told once, on arriving.</summary>
        public PowerSpot? Spot;
        public double NextGreeting;
    }

    private readonly ITowerDefenseGame _game;
    private readonly TowersModule _towers;
    private readonly List<Buyer> _buyers;

    public TowerShop(ITowerDefenseGame game, TowersModule towers)
    {
        (_game, _towers) = (game, towers);
        _buyers = game.Players.Select(player => new Buyer(player)).ToList();
        game.Engine.Input += Watch;
        game.Engine.PanelHeard += Hear;
    }

    private Buyer? Of(Entity champion) => _buyers.Find(buyer => ReferenceEquals(buyer.Player.Champion, champion));
    private void Send(Buyer buyer, string line) => _game.Engine.PanelLine?.Invoke(buyer.Player.Champion, line);

    private bool Watch(Entity champion, byte[] packet)
    {
        if (TowerView.Read(packet) is { } view && Of(champion) is { } buyer) buyer.View = view;
        return false;
    }

    public void Tick(double now)
    {
        foreach (var buyer in _buyers)
        {
            var purse = 0;
            for (var index = 0; index < TowerCatalog.All.Count; index++)
                if (TowerCatalog.All[index].Cost <= _game.Gold(buyer.Player)) purse |= 1 << index;
            if (purse == buyer.Purse && now < buyer.NextGreeting) continue;
            (buyer.Purse, buyer.NextGreeting) = (purse, now + GreetBeat);
            Send(buyer, CardPanel.ShopPurse(purse, TowerCatalog.All.Count));
        }
    }

    /// <summary>The menu key: hides the bar or brings it back.</summary>
    public void Flip(TowerDefensePlayer player) => Send(_buyers[player.Index], CardPanel.ShopFlip());

    private bool Hear(Entity champion, string line)
    {
        if (CardPanel.Shop(line) is not { } asked || Of(champion) is not { } buyer) return false;
        var kind = TowerCatalog.All.ElementAtOrDefault(asked.Tower);
        switch (asked.Verb)
        {
            case "list" when asked.Tower >= 0:
                for (var index = asked.Tower; index < Math.Min(TowerCatalog.All.Count, asked.Tower + ListPiece); index++)
                    Send(buyer, CardPanel.ShopTower(index, "Spells/Icons2D/TDTowerBuild" + TowerCatalog.All[index].Id + ".dds", TowerCatalog.All[index].Cost));
                break;
            case "about" when kind is not null:
                foreach (var tip in CardPanel.Tip((uint)asked.Tower + 1, kind.Title, $"{kind.Cost} or", TowerTipText.Offer(kind))) Send(buyer, tip);
                break;
            case "aim" when kind is not null && Ground(buyer, asked.Mouse) is { } at:
                var spot = _towers.SpotAt(buyer.Player, at);
                var (across, up, down) = Ring(buyer.View!.Value, at, kind.Mode == TowerMode.Global ? kind.Size : TowerRange(kind, spot));
                var (foot, _, _) = Ring(buyer.View!.Value, at, kind.Size);
                Send(buyer, CardPanel.ShopRing(Refusal(buyer, kind, at) is null, across, up, down, foot));
                if (buyer.Spot != spot && (buyer.Spot = spot) is { } under) Send(buyer, CardPanel.ShopPraise(TowerTipText.Spot(under)));
                break;
            case "put" when kind is not null && Ground(buyer, asked.Mouse) is { } at:
                Put(buyer, kind, at);
                break;
        }
        return true;
    }

    private static double TowerRange(TowerKind kind, PowerSpot? spot)
    {
        var stats = new TowerBuild(kind).Stats();
        spot?.Apply(stats);
        return stats[TowerStat.Range];
    }

    private Position2? Ground(Buyer buyer, (double Across, double Down, double Aspect)? mouse) =>
        buyer.View is { } view && mouse is { } at ? view.Ground(at.Across, at.Down, at.Aspect, _game.Engine.Height) : null;

    /// <summary>A circle of the ground as the screen shows it, in heights of the screen: half its width, then what it goes over and under its middle.</summary>
    private (double Across, double Up, double Down) Ring(TowerView view, Position2 at, double radius)
    {
        var ground = _game.Engine.Height(at);
        var middle = view.Project(at, ground);
        return (view.Project(new Position2(at.X + radius, at.Z), ground).Right - middle.Right,
            view.Project(new Position2(at.X, at.Z + radius), ground).Up - middle.Up, middle.Up - view.Project(new Position2(at.X, at.Z - radius), ground).Up);
    }

    private string? Refusal(Buyer buyer, TowerKind kind, Position2 at) => _towers.Refusal(buyer.Player, kind, at)
        ?? (_game.Gold(buyer.Player) < kind.Cost ? $"Il manque {Math.Ceiling(kind.Cost - _game.Gold(buyer.Player)).ToString(CultureInfo.InvariantCulture)} or" : null);

    private void Put(Buyer buyer, TowerKind kind, Position2 at)
    {
        if (Refusal(buyer, kind, at) is { } refusal) { Send(buyer, CardPanel.ShopSay(refusal)); return; }
        if (!_game.TrySpend(buyer.Player, kind.Cost)) return;
        if (_towers.Build(buyer.Player, kind, at) is null) { _game.Give(buyer.Player, kind.Cost); return; }
        Send(buyer, CardPanel.ShopDone());
    }
}
