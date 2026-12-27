using System.Buffers.Binary;
using System.Globalization;
using Amberline.Core;
using Amberline.Network.Protocol;
using Amberline.Simulation.Spells;

namespace Amberline.Simulation.Maps.TowerDefense.Towers;

/// <summary>
/// The player's side of the towers. The recall key opens the build menu, a click on one's own tower opens its menu: both borrow the champion's
/// four spell slots in the client, which get their own spells back as soon as the menu closes. The server's own slots never change. The
/// menu's spells, icons and texts are added to our copy of the client by 150/tools/towerdefense/pack.py.
/// </summary>
internal sealed class TowerMenus
{
    private const byte CastOpcode = 0xA3, OrderOpcode = 0x76, SelectOpcode = 0xB8;
    private const int CastLength = 34, SelectLength = 13;
    private const int Buttons = 4;
    private const int LineKey = 10;
    /// <summary>
    /// A slot that gets its new spell and its rank or its cooldown in the same frame keeps the old state on the client's screen (not learned,
    /// still cooling down): ranks and cooldowns go first, the spells this long after.
    /// </summary>
    private const double NamesDelay = 0.25;
    /// <summary>The first time in a game the client is slower and the two still fall in one frame: grey buttons with empty tips.</summary>
    private const double FirstNamesDelay = 1.0;
    /// <summary>The floating text over the champion: the client's plain message.</summary>
    private const byte MessageText = 9;

    private enum Screen { Closed, Choice, Build, Branches, Orders }

    private sealed class Menu(TowerDefensePlayer player)
    {
        public TowerDefensePlayer Player { get; } = player;
        public Screen Screen;
        public int Page;
        public Tower? Tower;
        public string?[] Shown = new string?[Buttons];
        public double NextLine;
        /// <summary>When the opened menu's spells may go to the client; 0 once they are there.</summary>
        public double NamesAt;
        public bool OpenedBefore;
        /// <summary>The slots the client shows cooling down.</summary>
        public bool[] Cooling = new bool[Buttons];
        /// <summary>The towers behind the two fusion buttons.</summary>
        public Tower[] Partners = [];
        /// <summary>The client drops its selection when the two old towers die: until then that does not close the menu.</summary>
        public double KeepUntil;
        public List<TowerKind> Choice { get; } = [];
        public bool Chosen;
    }

    private readonly ITowerDefenseGame _game;
    private readonly TowersModule _towers;
    private readonly List<Menu> _menus;

    public TowerMenus(ITowerDefenseGame game, TowersModule towers)
    {
        (_game, _towers) = (game, towers);
        _menus = game.Players.Select(player => new Menu(player)).ToList();
        foreach (var menu in _menus) Invite(menu);
        game.Engine.Input += Read;
    }

    public void Tick(double now)
    {
        foreach (var menu in _menus)
        {
            if (menu.NamesAt > 0 && now >= menu.NamesAt)
            {
                menu.NamesAt = 0;
                if (menu.Screen != Screen.Closed) Show(menu);
            }
            if (menu.Tower is not { } tower) continue;
            if (_towers.TowerOf(tower.Unit) is null) { Close(menu); continue; }
            if (now < menu.NextLine) continue;
            menu.NextLine = now + 0.5;
            Describe(menu, tower);
            // A partner may have come, gone or reached the top meanwhile.
            if (menu.NamesAt == 0) ShowNames(menu);
        }
    }

    // ---------------------------------------------------------------- What the client sends

    /// <summary>A packet of the player's client, before the game reads it: true when it was for a menu.</summary>
    private bool Read(Entity champion, byte[] packet)
    {
        if (packet.Length == 0 || _menus.Find(menu => ReferenceEquals(menu.Player.Champion, champion)) is not { } menu) return false;
        switch (packet[0])
        {
            case CastOpcode when packet.Length >= CastLength && (packet[5] & 1) == 0:
                var slot = packet[5] >> 1;
                if (slot == SpellSystem.RecallSlot) { Turn(menu); return true; }
                if (menu.Screen == Screen.Closed || slot >= Buttons) return false;
                Press(menu, slot, new Position2(Single(packet, 6), Single(packet, 14)));
                return true;
            case OrderOpcode:
                // A right click is for the champion: its spells come back and the order goes on to the game.
                Close(menu);
                return false;
            case SelectOpcode when packet.Length >= SelectLength:
                Select(menu, _towers.TowerOf(BinaryPrimitives.ReadUInt32LittleEndian(packet.AsSpan(packet.Length - 4))));
                return false;
            default:
                return false;
        }
    }

    private static double Single(byte[] packet, int at) =>
        BinaryPrimitives.ReadSingleLittleEndian(packet.AsSpan(at)) is var value && float.IsFinite(value) ? value : 0.0;

    /// <summary>The menu key: opens, turns the page, closes after the last one.</summary>
    private void Turn(Menu menu)
    {
        switch (menu.Screen)
        {
            case Screen.Closed: Open(menu, menu.Chosen ? Screen.Build : Screen.Choice); break;
            case Screen.Choice: menu.Page = (menu.Page + 1) % PagesOf(TowerCatalog.All.Count); Show(menu); break;
            case Screen.Build when menu.Page + 1 < PagesOf(menu.Choice.Count): menu.Page++; Show(menu); break;
            case Screen.Build: Close(menu); break;
            case Screen.Branches when menu.Tower!.Fusion is not null: Close(menu); break;
            case Screen.Branches: menu.Screen = Screen.Orders; Show(menu); break;
            case Screen.Orders: menu.Screen = Screen.Branches; Show(menu); break;
        }
    }

    private static int PagesOf(int towers) => (towers + Buttons - 1) / Buttons;

    private void Open(Menu menu, Screen screen, Tower? tower = null)
    {
        (menu.Screen, menu.Page, menu.Tower, menu.NextLine) = (screen, 0, tower, 0);
        var hero = menu.Player.Champion;
        if (!hero.SpellSlotsLent)
        {
            hero.SpellSlotsLent = true;
            _game.Engine.Spells.SendChampionStats(hero);
            for (byte slot = 0; slot < Buttons; slot++)
            {
                _game.Engine.SendTo(hero, SpellPackets.UpgradeSpellAnswer(hero.NetId, slot, 1, 0));
                _game.Engine.SendTo(hero, SpellPackets.SetCooldown(hero.NetId, slot, 0));
                menu.Cooling[slot] = false;
            }
            menu.NamesAt = _game.Now + (menu.OpenedBefore ? NamesDelay : FirstNamesDelay);
            menu.OpenedBefore = true;
        }
        Show(menu);
    }

    private void Select(Menu menu, Tower? tower)
    {
        tower = tower?.Parent ?? tower;
        if (tower is not null && tower.Owner == menu.Player)
        {
            if (menu.Tower != tower) Open(menu, Screen.Branches, tower);
        }
        else if (menu.Tower is not null && _game.Now >= menu.KeepUntil) Close(menu);
    }

    private void Press(Menu menu, int button, Position2 at)
    {
        switch (menu.Screen)
        {
            case Screen.Choice: Choose(menu, menu.Page * Buttons + button); break;
            case Screen.Build: if (menu.Choice.ElementAtOrDefault(menu.Page * Buttons + button) is { } kind) Build(menu, kind, at); break;
            case Screen.Branches when menu.Tower is { Twin: { } twin } fused:
                if (button < 2) Fire(menu, button == 0 ? fused : twin);
                else Order(menu, button - 2);
                break;
            case Screen.Branches when button < TowerCatalog.Branches: Upgrade(menu, menu.Tower!, button); break;
            case Screen.Branches: Fire(menu, menu.Tower!); break;
            case Screen.Orders when button < 2: Order(menu, button); break;
            case Screen.Orders: if (menu.Partners.ElementAtOrDefault(button - 2) is { } partner) Fuse(menu, menu.Tower!, partner); break;
        }
    }

    private void Fire(Menu menu, Tower half)
    {
        if (_towers.FireUltimate(half) is { } refusal) Say(menu, refusal);
        else ShowCooldown(menu);
    }

    /// <summary>0: aim at the next sort of enemy. 1: sell.</summary>
    private void Order(Menu menu, int order)
    {
        var tower = menu.Tower!;
        if (order == 1)
        {
            Close(menu);
            _towers.Sell(tower);
            return;
        }
        tower.Aim = (TowerAim)(((int)tower.Aim + 1) % Enum.GetValues<TowerAim>().Length);
        menu.NextLine = 0;
        Show(menu);
    }

    private void Fuse(Menu menu, Tower tower, Tower partner)
    {
        if (!_towers.Partners(tower).Contains(partner) || TowerCatalog.Fusion(tower.Kind, partner.Kind) is not { } fusion) { Show(menu); return; }
        if (!Pay(menu, fusion.Cost)) return;
        if (_towers.Fuse(tower, partner) is { } fused)
        {
            Open(menu, Screen.Branches, fused);
            menu.KeepUntil = _game.Now + 1.0;
        }
        else _game.Give(menu.Player, fusion.Cost);
    }

    private void Choose(Menu menu, int index)
    {
        if (TowerCatalog.All.ElementAtOrDefault(index) is not { } kind) return;
        if (!menu.Choice.Remove(kind)) menu.Choice.Add(kind);
        menu.Chosen = menu.Choice.Count == TowerCatalog.PerGame;
        Invite(menu);
        if (menu.Chosen) Open(menu, Screen.Build);
        else Show(menu);
    }

    private void Build(Menu menu, TowerKind kind, Position2 at)
    {
        if (_towers.Refusal(kind, at) is { } refusal) { Say(menu, refusal); return; }
        if (!Pay(menu, kind.Cost)) return;
        if (_towers.Build(menu.Player, kind, at) is null) { _game.Give(menu.Player, kind.Cost); return; }
        Close(menu);
    }

    private void Upgrade(Menu menu, Tower tower, int branch)
    {
        if (tower.Build.Next(branch) is not { } next) { Say(menu, "Branche au maximum"); return; }
        if (!tower.Build.IsOpen(branch)) { Say(menu, "Branche fermée"); return; }
        if (!Pay(menu, next.Cost)) return;
        _towers.Upgrade(tower, branch);
        menu.NextLine = 0;
        Show(menu);
    }

    private bool Pay(Menu menu, int price)
    {
        if (_game.TrySpend(menu.Player, price)) return true;
        Say(menu, $"Il manque {Math.Ceiling(price - _game.Gold(menu.Player))} or");
        return false;
    }

    // ---------------------------------------------------------------- What the client shows

    /// <summary>Over the selected tower, where the player looks. Without one, over the champion and, as it may be out of sight, on the menu's line too.</summary>
    private void Say(Menu menu, string text)
    {
        _game.Engine.SendTo(menu.Player.Champion, DominionPackets.FloatingText((menu.Tower?.Unit ?? menu.Player.Champion).NetId, MessageText, 0, text));
        if (menu.Tower is null) _game.ShowLine(LineKey + menu.Player.Index, text, only: menu.Player);
    }

    private void Invite(Menu menu) => _game.ShowLine(LineKey + menu.Player.Index,
        menu.Chosen ? "" : $"B : choisis tes tours ({menu.Choice.Count} sur {TowerCatalog.PerGame})", only: menu.Player);

    private void Describe(Menu menu, Tower tower)
    {
        // The client cuts the line at a comma: the numbers take a point.
        _game.ShowLine(LineKey + menu.Player.Index, string.Create(CultureInfo.InvariantCulture,
            $"{tower.Title}{(tower.Fusion is null ? " " + string.Join("-", tower.Build.Levels) : "")} | {tower.Damage:0}{(tower.Twin is { } twin ? $" et {twin.Damage:0}" : "")} dégâts | {tower.Speed(_game.Now):0.0#}/s | vise {TowerTipText.Aim(tower.Aim)} | {tower.Kills} tués | vente {tower.SellPrice}"), only: menu.Player);
    }

    private void Show(Menu menu)
    {
        if (menu.NamesAt > 0) return;
        ShowNames(menu);
        ShowCooldown(menu);
    }

    private void ShowNames(Menu menu)
    {
        if (menu.Screen == Screen.Orders) menu.Partners = _towers.Partners(menu.Tower!).Take(2).ToArray();
        var hero = menu.Player.Champion;
        for (byte slot = 0; slot < Buttons; slot++)
        {
            if (!menu.Cooling[slot] || menu.Shown[slot] == Name(menu, slot)) continue;
            menu.Cooling[slot] = false;
            _game.Engine.SendTo(hero, SpellPackets.SetCooldown(hero.NetId, slot, 0));
            menu.NamesAt = _game.Now + NamesDelay;
        }
        if (menu.NamesAt > 0) return;
        for (byte slot = 0; slot < Buttons; slot++)
        {
            var name = Name(menu, slot);
            if (menu.Shown[slot] == name) continue;
            menu.Shown[slot] = name;
            _game.Engine.SendTo(hero, SpellPackets.ChangeSlotSpellName(hero.NetId, slot, name, isSummoner: false));
            if (hero.SpellSlotIcons.GetValueOrDefault(slot) != 0) _game.Engine.SendTo(hero, SpellPackets.ChangeSlotSpellIcon(hero.NetId, slot, 0, false));
        }
    }

    private void ShowCooldown(Menu menu)
    {
        if (menu is not { NamesAt: 0, Screen: Screen.Branches, Tower: { Build.AtTop: true } tower }) return;
        if (tower.Twin is { } twin)
        {
            ShowCooldown(menu, 0, tower);
            ShowCooldown(menu, 1, twin);
        }
        else ShowCooldown(menu, 3, tower);
    }

    private void ShowCooldown(Menu menu, byte slot, Tower half)
    {
        if (half.UltimateReady <= _game.Now) return;
        menu.Cooling[slot] = true;
        _game.Engine.SendTo(menu.Player.Champion, SpellPackets.SetCooldown(menu.Player.Champion.NetId, slot, (float)(half.UltimateReady - _game.Now)));
    }

    /// <summary>The spell of a button; pack.py makes the same names.</summary>
    private static string Name(Menu menu, int button)
    {
        var index = menu.Page * Buttons + button;
        switch (menu.Screen)
        {
            case Screen.Choice:
                return TowerCatalog.All.ElementAtOrDefault(index) is { } offered ? (menu.Choice.Contains(offered) ? "TDTowerTaken" : "TDTowerOffer") + offered.Id : "TDTowerNone";
            case Screen.Build:
                return menu.Choice.ElementAtOrDefault(index) is { } kind ? "TDTowerBuild" + kind.Id : "TDTowerNone";
            case Screen.Branches when menu.Tower is { Twin: { } twin } fused:
                return button switch { 0 => "TDTowerUlti" + fused.Kind.Id, 1 => "TDTowerUlti" + twin.Kind.Id, 2 => "TDTowerAim" + fused.Aim, _ => "TDTowerSell" };
            case Screen.Branches when button < TowerCatalog.Branches:
                var build = menu.Tower!.Build;
                return build.Next(button) is null ? "TDTowerFull" : build.IsOpen(button) ? $"TDTowerUp{build.Kind.Id}{button}{build.Levels[button]}" : "TDTowerClosed";
            case Screen.Branches:
                return (menu.Tower!.Build.AtTop ? "TDTowerUlti" : "TDTowerNoUlti") + menu.Tower.Kind.Id;
            default:
                if (button < 2) return button == 0 ? "TDTowerAim" + menu.Tower!.Aim : "TDTowerSell";
                return menu.Partners.ElementAtOrDefault(button - 2) is { } partner && TowerCatalog.Fusion(menu.Tower!.Kind, partner.Kind) is { } fusion
                    ? "TDTowerFuse" + fusion.Id : button == 2 ? "TDTowerNoFuse" : "TDTowerNone";
        }
    }

    /// <summary>Gives the slots their own spells, ranks and running cooldowns back.</summary>
    private void Close(Menu menu)
    {
        if (menu.Screen == Screen.Closed) return;
        (menu.Screen, menu.Tower, menu.NamesAt) = (Screen.Closed, null, 0);
        Array.Clear(menu.Shown);
        var hero = menu.Player.Champion;
        hero.SpellSlotsLent = false;
        _game.Engine.Spells.SendChampionStats(hero);
        for (byte slot = 0; slot < Buttons; slot++)
        {
            if (OwnSpell(hero, slot) is not { Length: > 0 } name) continue;
            _game.Engine.SendTo(hero, SpellPackets.ChangeSlotSpellName(hero.NetId, slot, name, isSummoner: false));
            if (hero.SpellSlotIcons.TryGetValue(slot, out var icon)) _game.Engine.SendTo(hero, SpellPackets.ChangeSlotSpellIcon(hero.NetId, slot, icon, false));
            if (hero.SpellTargetingOverrides.TryGetValue(slot, out var type))
                _game.Engine.SendTo(hero, SpellPackets.ChangeSlotSpellType(hero.NetId, slot, checked((byte)type)));
            _game.Engine.SendTo(hero, SpellPackets.UpgradeSpellAnswer(hero.NetId, slot, checked((byte)hero.SpellRanks.ElementAtOrDefault(slot)), checked((byte)hero.SkillPoints)));
            _game.Engine.SendTo(hero, SpellPackets.SetCooldown(hero.NetId, slot, (float)Math.Max(0.0, hero.SpellCooldowns.ElementAtOrDefault(slot))));
        }
        Invite(menu);
    }

    private string? OwnSpell(Entity hero, int slot) => hero.ActiveSpellNames.ElementAtOrDefault(slot) is { Length: > 0 } live
        ? live : _game.Engine.Spells.Data.Champion(hero.ChampionName).SpellNames.ElementAtOrDefault(slot);
}
