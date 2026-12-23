namespace Amberline.Simulation.Maps.TowerDefense.Rules;

/// <summary>
/// A duel's shop of monsters for the other side, on the card panel: two at a time with a card for the others, or up to three. It stays open
/// after a purchase; the status line's button opens and closes it.
/// </summary>
internal sealed class TdSendMenu(ITowerDefenseGame game, TdMatch match, Func<int, string, bool> buy)
{
    // The panel draws an image at its own size, and none that has mipmaps: these are 64 x 64 without.
    private static readonly Dictionary<string, (string Icon, string Name)> Looks = new(StringComparer.Ordinal)
    {
        ["send_grunts"] = ("Spells/Icons2D/Summoner_rally.dds", "Soldats"),
        ["send_runners"] = ("Spells/Icons2D/Wolfman_Pounce.dds", "Rapides"),
        ["send_swarm"] = ("Spells/Icons2D/SpiderQueen_InjectSpiderlings.dds", "Essaim"),
        ["send_armored"] = ("Items/Icons2D/1031_Chain_Vest.dds", "En armure"),
        ["send_warded"] = ("Spells/Icons2D/Voidwalker_DampingVoid.dds", "Anti-magie"),
        ["send_phantoms"] = ("Spells/Icons2D/GSB_stealth.dds", "Invisibles"),
        ["send_flyers"] = ("Spells/Icons2D/Fiddlesticks_DarkWind.dds", "Volants"),
        ["send_carrier"] = ("Spells/Icons2D/Summoner_promote.dds", "Porteur"),
        ["send_boss"] = ("Spells/Icons2D/Sion_FuryOfTheAncients.dds", "Boss"),
    };

    // The first send shown to each player whose menu is open.
    private readonly Dictionary<int, int> _open = [];

    public bool Offers(int player) => TdSend.All.Any(send => match.SendsLeft(player, send) > 0);

    /// <summary>False when there is nothing to buy.</summary>
    public bool Toggle(TowerDefensePlayer player)
    {
        if (_open.Remove(player.Index))
        {
            game.Withdraw(player, this);
            return true;
        }

        return Show(player, 0);
    }

    /// <summary>A new wave has new prices and new monsters; the end of the match closes everything.</summary>
    public void Refresh()
    {
        foreach (var (player, first) in _open.ToArray())
            Show(game.Players[player], first);
    }

    private bool Show(TowerDefensePlayer player, int first, string title = "Envoyer chez l'adversaire")
    {
        // The newest first: they are the ones worth their price in lives.
        var sends = TdSend.All.Reverse().Where(send => match.SendsLeft(player.Index, send) > 0).ToArray();
        if (sends.Length == 0)
        {
            if (_open.Remove(player.Index))
                game.Withdraw(player, this);
            return false;
        }

        if (first >= sends.Length)
            first = 0;
        bool pages = sends.Length > 3;
        var shown = sends.Skip(first).Take(pages ? 2 : 3).ToArray();
        var cards = shown.Select(send => Card(player.Index, send)).ToList();
        if (pages)
            cards.Add(new PanelCard(0, "Items/Icons2D/1020_Glowing_Orb.dds", "Autres", "Voir les autres monstres."));
        _open[player.Index] = first;
        game.Ask(player, this, title, cards, slot =>
        {
            if (slot >= shown.Length)
                Show(player, first + 2);
            else if (buy(player.Index, shown[slot].Id))
                Show(player, first);
            else
                Show(player, first, "Pas assez d'or");
        });
        return true;
    }

    private PanelCard Card(int player, TdSend send)
    {
        int wave = Math.Max(1, match.Wave);
        var (icon, name) = Looks[send.Id];
        return new PanelCard(send.Kind == TdEnemyKinds.BossJuggernaut ? 2 : send.FromWave >= 14 ? 1 : 0, icon, $"{send.Count} x {name}",
            $"Prix : {send.Price(wave)} or. Revenu : +{send.Income(match.Wave)} or par vague. Encore {match.SendsLeft(player, send)} cette vague.");
    }
}
