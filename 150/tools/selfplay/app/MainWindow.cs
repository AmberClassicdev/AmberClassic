// The window. It only shows and asks; Core.cs, Machine.cs and Watch.cs do the work, Theme.cs says how it looks.
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace PartiesRobots;

public sealed class MainWindow : Window
{
    private static readonly (string Label, string Mode, int Side)[] Maps =
        [("Faille (5 contre 5)", "rift", 5), ("TT (3 contre 3)", "treeline", 3), ("ARAM", "aram", 5), ("Dominion", "dominion", 5)];
    private static string MapName(string mode) => Maps.FirstOrDefault(m => m.Mode == mode).Label ?? Generations.MapNames.GetValueOrDefault(mode, mode);

    /// <summary>One series as the pages show it, whether the loop or this program plays it.</summary>
    private sealed record Series(string A, string B, string Mode, string When, Summary Score, int Planned, bool Mirror, bool Playing, bool AgainstOld);

    private readonly Settings _set = null!;
    private readonly Machine _machine = new();
    private readonly Watch _watch = new();
    /// <summary>The Linux package's own parts; null elsewhere.</summary>
    private readonly GameKit? _kit;
    private DateTime _learnedAt;
    private readonly Update _updates = null!;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(3) }, _updateTimer = new() { Interval = TimeSpan.FromHours(3) };
    private readonly Dictionary<string, Journal> _journals = new();
    private readonly Dictionary<Panel, string> _shown = new();
    private readonly FileStream? _lock;
    private Generations _generations = null!;
    private List<Version> _versions = new();
    private int _robots = -1;
    private Session? _session;
    private DateTime _checked, _resumeAsked;
    private (DateTime At, int Games)? _loopPace;
    private bool _closing, _watchCancelled;

    // Frame
    private readonly List<Button> _tabs = new();
    private readonly List<Control> _pages = new();
    private readonly ContentControl _page = new();
    private readonly TextBlock _load = Ui.Text("", Ui.Soft, 12), _update = Ui.Text("", Ui.Soft, 12), _said = Ui.Text();
    private readonly Border _notice = new() { IsVisible = false, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(14, 8), Margin = new Thickness(0, 0, 0, 12), Background = Ui.Panel };
    // Home
    private readonly TextBlock _state = Ui.Text("", Brushes.White, 22, true), _stateNote = Ui.Text();
    private readonly Image _splash = new() { Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Right };
    private readonly Button _stop, _resume, _resumeOwn, _new;
    private readonly StackPanel _now = new() { Spacing = 8 }, _versus = new() { Spacing = 16 }, _lastWatched = new() { Spacing = 10 };
    private readonly Border _nowBox, _versusBox, _learnBox, _jobsBox;
    private readonly StackPanel _learn = new() { Spacing = 6 };
    private readonly NumericUpDown _loopJobs = Number(0, Environment.ProcessorCount, 0, "0");
    private readonly Image _back = new() { Stretch = Stretch.Fill, Opacity = 0.7 };
    private readonly TextBlock _watchNote = Ui.Text("Deux équipes de robots s'affrontent dans le jeu, tu regardes.", Ui.Soft);
    // Watch
    private readonly ComboBox _watchMap = new(), _watchA = new(), _watchB = new(), _oldA = new(), _oldB = new();
    private readonly string?[] _picks = new string?[10];
    private readonly WrapPanel _blue = new() { ItemSpacing = 6, LineSpacing = 6 }, _purple = new() { ItemSpacing = 6, LineSpacing = 6 };
    private readonly TextBlock _version = Ui.Text("", Ui.Soft, 13), _watchProblem = Ui.Text(), _step = Ui.Text("", Brushes.White, 16, true), _changeA = Ui.Text("", Ui.Soft, 13), _changeB = Ui.Text("", Ui.Soft, 13);
    private readonly Button _watchStart, _homeRandom;
    private readonly StackPanel _preparing = new() { Spacing = 12 }, _past = new() { Spacing = 20 };
    private readonly Border _choices, _progress, _kitBox;
    private readonly Button _homeChoose, _homeInstall;
    private readonly StackPanel _kitState = new() { Spacing = 10 };
    // New series
    private readonly ComboBox _map = new(), _a = new(), _b = new();
    private readonly RadioButton _byTime = new() { Content = "Pendant un temps donné", IsChecked = true, GroupName = "length" }, _byCount = new() { Content = "Un nombre de parties", GroupName = "length" };
    private readonly NumericUpDown _hours = Number(0, 10000, 1, "0.#"), _count = Number(2, 1000000, 32, "0"), _jobs = Number(1, Environment.ProcessorCount, 1, "0");
    private readonly Button _start;
    private readonly TextBlock _startNote = Ui.Text("", Ui.Soft);
    // Results
    private readonly StackPanel _loopResults = new() { Spacing = 16 }, _ownResults = new() { Spacing = 16 }, _list = new() { Spacing = 8 };
    private readonly TextBlock _sent = Ui.Text();

    private static NumericUpDown Number(int min, int max, int value, string format) =>
        new() { Minimum = min, Maximum = max, Value = value, FormatString = format, Width = 150, HorizontalAlignment = HorizontalAlignment.Left, NumberFormat = Program.French.NumberFormat };
    private static Control Field(string label, Control control)
    {
        if (control is ComboBox) control.HorizontalAlignment = HorizontalAlignment.Stretch;
        return Ui.Column(4, Ui.Text(label, Ui.Soft, 13), control);
    }

    public MainWindow(string folder, int tab)
    {
        Title = "Parties de robots";
        (Width, Height, MinWidth, MinHeight) = (1080, 760, 800, 560);
        Background = Ui.Back;
        _stop = Ui.Press("Arrêter", () => Try(StopAny));
        _resume = Ui.Press("Reprendre", () => Try(ResumeAny), true);
        _resumeOwn = Ui.Press("Reprendre ta série", () => Try(() => { if (Session.Unfinished(_set) is { } old) Run(old); }));
        _new = Ui.Press("Lancer une série", () => Open(2));
        _homeRandom = Ui.Press("Partie au hasard", () => Try(RandomWatch), true);
        _watchStart = Ui.Press("Regarder la partie", () => Try(StartWatch), true);
        _start = Ui.Press("Lancer la série", () => Try(() => Run(null)), true);
        _homeChoose = Ui.Press("Choisir", () => Open(1));
        _homeInstall = Ui.Press("Installer le jeu", () => Open(1), true);
        _nowBox = _versusBox = _choices = _progress = _kitBox = _learnBox = _jobsBox = new Border();
        try
        {
            _set = Settings.Load(folder);
            try { _lock = new FileStream(Path.Combine(folder, "programme.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException) { throw new InvalidOperationException("Le programme est déjà ouvert."); }
        }
        catch (Exception e)
        {
            Content = new TextBlock { Text = e.Message, Margin = new Thickness(30), TextWrapping = TextWrapping.Wrap, FontSize = 18, Foreground = Ui.Words };
            return;
        }
        Champions.Find(_set);
        if (Package.At(_set.Work)) _watch.Kit = _kit = new GameKit(_set.Work);

        foreach (var box in new[] { _map, _watchMap }) { box.ItemsSource = Maps.Select(m => m.Label).ToList(); box.SelectedIndex = 0; }
        _jobs.Value = Machine.DefaultJobs(_set.Jobs);

        _nowBox = Ui.Box(Ui.Heading("Série en cours"), _now);
        _versusBox = Ui.Box(Ui.Heading("Nouveaux robots contre anciens"), _versus);
        _choices = Ui.Box(Ui.Heading("Choisir la partie"), Ui.Halves(Field("Carte", _watchMap), Ui.Text("Une case vide est tirée au hasard. Clique dessus pour choisir un champion.", Ui.Soft, 13), 2, 3),
            Ui.Halves(Team("Équipe bleue", Ui.Blue, _oldA, _watchA, _blue, _changeA), Team("Équipe violette", Ui.Purple, _oldB, _watchB, _purple, _changeB)),
            _version, Ui.Row(_watchStart, Ui.Press("Vider les cases", () => { Array.Clear(_picks); Slots(); })), _watchProblem);
        _learnBox = Ui.Box(Ui.Heading("Apprentissage"), _learn);
        _jobsBox = Ui.Box(Ui.Heading("Parties en même temps"), Ui.Row(_loopJobs, Ui.Press("Appliquer", () => _ = SetJobs())),
            Ui.Text($"Pour les séries prévues et l'apprentissage. 0 : choisi selon le PC ({Machine.DefaultJobs(0)} ici). Moins il y en a, moins le PC est chargé.", Ui.Soft, 13));
        _learnBox.IsVisible = _jobsBox.IsVisible = _kit is not null;
        if (_kit is not null) _loopJobs.Value = Package.Jobs(_set.Work);
        _kitBox = Ui.Box(Ui.Heading("Installer le jeu"), _kitState);
        _kitBox.IsVisible = false;
        _progress = Ui.Box(_step, _preparing);
        _progress.BorderBrush = Ui.Title;

        Page("Accueil", Hero(), Ui.Halves(Ui.Column(14, _nowBox, _learnBox, _versusBox),
            Ui.Column(14, Ui.Box(Ui.Heading("Regarder une partie"), _watchNote, Ui.Row(_homeRandom, _homeChoose, _homeInstall)),
                Ui.Box(Ui.Heading("Dernière partie regardée"), _lastWatched), _jobsBox), 3, 2));
        Page("Regarder", _kitBox, _progress, _choices, Ui.Box(Ui.Heading("Parties déjà regardées"), _past));
        Page("Nouvelle série", Ui.Box(Ui.Heading("Faire jouer deux versions l'une contre l'autre"),
                Ui.Text("Chaque tirage est joué deux fois, les côtés échangés, pour qu'aucune version n'ait l'avantage du côté ou des champions.", Ui.Soft),
                Field("Carte", _map), Ui.Halves(Field("Première version", _a), Field("Adversaire", _b))),
            Ui.Box(Ui.Heading("Durée"), Ui.Halves(Ui.Column(6, _byTime, _hours, Ui.Text("Heures. 0 : jusqu'à ce que tu arrêtes.", Ui.Soft, 13)), Ui.Column(6, _byCount, _count, Ui.Text($"Il en faut au moins {2 * Summary.EnoughPairs} pour une première conclusion.", Ui.Soft, 13))),
                Field("Parties en même temps", _jobs), Ui.Text("Plus il y en a, plus le PC est chargé.", Ui.Soft, 13)),
            Ui.Row(_start), _startNote);
        Page("Résultats", Ui.Box(Ui.Heading("Lire un score"), new ScoreBar(0.65, 0.07),
                Ui.Text("Bleu : la part des parties gagnées par la première version. Orange : par l'autre. Le trait blanc est à 50 %, l'égalité. La zone claire est la marge d'erreur : tant qu'elle touche le trait, rien n'est prouvé."),
                Ui.Text("Ces scores comparent des robots entre eux. Ils ne disent pas comment ils jouent contre des joueurs.", Ui.Soft)),
            Ui.Box(Ui.Heading("Les générations de robots"), _list), _loopResults, Ui.Box(Ui.Heading("Tes séries"), _ownResults),
            Ui.Row(Ui.Press("Préparer l'envoi des résultats", () => Try(Send))), _sent);
        if (!Loop.Exists(_set.Work)) _loopResults.IsVisible = false;

        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Bottom };
        bar.Children.AddRange(_tabs);
        var name = Ui.Text("Parties de robots", Ui.Title, 20, true);
        name.Margin = new Thickness(0, 0, 28, 0);
        var top = new Border { BorderBrush = Ui.Edge, BorderThickness = new Thickness(0, 0, 0, 1), Background = Ui.Panel, Padding = new Thickness(20, 10, 20, 0), Child = new DockPanel { Children = { name, bar } } };
        var foot = new DockPanel { Children = { Ui.Press("Chercher une mise à jour", () => _ = LookForUpdate()), _load, _update } };
        var look = (Button)foot.Children[0];
        look.IsVisible = _set.UpdateAddress.Length > 0;
        (look.Padding, look.MinHeight, look.FontSize) = (new Thickness(10, 3), 26, 12);
        DockPanel.SetDock(look, Dock.Right);
        _load.Margin = new Thickness(0, 0, 24, 0);
        var bottom = new Border { BorderBrush = Ui.Edge, BorderThickness = new Thickness(0, 1, 0, 0), Background = Ui.Panel, Padding = new Thickness(20, 6), Child = foot };
        DockPanel.SetDock(top, Dock.Top);
        DockPanel.SetDock(bottom, Dock.Bottom);
        var hide = Ui.Press("Fermer", () => _notice.IsVisible = false);
        DockPanel.SetDock(hide, Dock.Right);
        _notice.Child = new DockPanel { Children = { hide, _said } };
        _notice.Margin = new Thickness(20, 12, 20, 0);
        DockPanel.SetDock(_notice, Dock.Top);
        _back.Source = Champions.Backdrop();
        Content = new Panel
        {
            Children =
            {
                _back,
                new DockPanel { Children = { top, bottom, _notice, _page } },
            },
        };
        Open(Math.Clamp(tab, 0, _pages.Count - 1));

        _map.SelectionChanged += (_, _) => Opponents();
        _watchMap.SelectionChanged += (_, _) => { Array.Clear(_picks); Slots(); };
        foreach (var box in new[] { _oldA, _oldB }) box.SelectionChanged += (_, _) => Changes();
        LoadGenerations();
        Slots();
        if (_kit is not null) Opened += (_, _) =>
        {
            if ((Screens.Primary ?? Screens.All.FirstOrDefault()) is { } screen) _watch.Screen = $"{screen.Bounds.Width}x{screen.Bounds.Height}";
            _ = LookForGame();
        };
        _timer.Tick += (_, _) => Try(Tick);
        Closing += (_, e) =>
        {
            // The program's own series stops with it (the loop goes on by itself). A second click closes.
            if (_session is not null || _watch.Running)
            {
                if (!_closing) { _closing = true; e.Cancel = true; Say("Des parties lancées ici vont s'arrêter. Ferme une seconde fois pour confirmer."); return; }
                if (_session is not null) Finish("", false);
                _watch.Stop();
            }
            _kit?.Stop();
            Machine.KeepAwake(false);
            _lock?.Dispose();
        };
        _updates = new Update(_set);
        _updateTimer.Tick += async (_, _) => await LookForUpdate();
        _updateTimer.Start();
        Opened += async (_, _) => await LookForUpdate();
        Try(Refresh);
        _timer.Start();
    }

    // ---- Frame ----

    private void Page(string title, params Control[] content)
    {
        var index = _pages.Count;
        var tab = Ui.Press(title, () => Open(index));
        tab.Classes.Add("tab");
        _tabs.Add(tab);
        var column = Ui.Column(14, content);
        (column.Margin, column.MaxWidth) = (new Thickness(20, 16), 1240);
        _pages.Add(new ScrollViewer { Content = column });
    }

    private void Open(int index)
    {
        _page.Content = _pages[index];
        for (var i = 0; i < _tabs.Count; i++) _tabs[i].Classes.Set("open", i == index);
    }

    private void Say(string text, bool bad = false)
    {
        (_said.Text, _said.Foreground, _notice.BorderBrush, _notice.IsVisible) = (text, bad ? Ui.Bad : Ui.Words, bad ? Ui.Bad : Ui.Title, text.Length > 0);
    }

    /// <summary>A passing error (a file busy) must not end the night: it is shown and the program goes on.</summary>
    private void Try(Action action)
    {
        try { action(); }
        catch (InvalidOperationException e) { Say(e.Message, true); }
        catch (Exception e) { Say("Erreur : " + e.Message, true); }
    }

    /// <summary>The download runs beside the window; the series that runs keeps its own robots.</summary>
    private Task LookForUpdate() => Task.Run(() => _updates.Look(() => Session.Folders(_set).Where(f => !File.Exists(Path.Combine(f, "fini")))
        .Select(f => Session.ReadChoice(f)?.Robots ?? 0).ToList()));

    /// <summary>Lists are drawn again only when what they say has changed, so that a button under the mouse stays there.</summary>
    private void Fill(Panel panel, string key, Func<IEnumerable<Control>> content)
    {
        if (_shown.GetValueOrDefault(panel) == key) return;
        _shown[panel] = key;
        panel.Children.Clear();
        panel.Children.AddRange(content());
    }

    // ---- Pieces ----

    private Control Hero()
    {
        var words = Ui.Column(8, _state, _stateNote, Ui.Row(_stop, _resume, _resumeOwn, _new));
        words.Margin = new Thickness(20, 18);
        words.MaxWidth = 620;
        words.HorizontalAlignment = HorizontalAlignment.Left;
        return new Border
        {
            BorderBrush = Ui.Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), ClipToBounds = true, MinHeight = 150,
            Child = new Panel { Children = { new Canvas { ClipToBounds = true, Children = { _splash } }, new Border { Background = Ui.Fade("#FF0A1626", "#400A1626", "#F00A1626", "#F00A1626", true) }, words } },
        };
    }

    private Control Team(string title, IBrush colour, ComboBox kind, ComboBox level, WrapPanel slots, TextBlock change) => new Border
    {
        BorderBrush = colour, BorderThickness = new Thickness(0, 2, 0, 0), Background = Ui.Dark, Padding = new Thickness(12, 10),
        Child = Ui.Column(10, Ui.Text(title, colour, 15, true), Ui.Halves(Field("Robots", kind), Field("Niveau", level), 3, 2), change, slots),
    };

    /// <summary>The robots at hand, read again when an update has brought others.</summary>
    private void LoadGenerations()
    {
        // The learning of this machine may have found one more.
        var learned = _kit is null ? default : Learning.Folders.Max(f => File.GetLastWriteTime(Path.Combine(_set.Work, f.Name, "state.json")));
        if (_robots == Update.Robots(_set.Folder) && learned == _learnedAt) return;
        if (_robots >= 0 && _robots == Update.Robots(_set.Folder) && Generations.Of(_set, _robots).Count == _generations.Count) { _learnedAt = learned; return; }
        (_robots, _learnedAt) = (Update.Robots(_set.Folder), learned);
        _generations = Generations.Of(_set, _robots);
        // The versions of reglages.json that hold settings of their own come after the generations.
        _versions = [.. _generations.Versions, .. _set.Versions.Where(v => v.Changes is not null)];
        Opponents();
        Bots();
        _list.Children.Clear();
        foreach (var g in _generations.All.Where(g => g.Change.Length > 0).OrderByDescending(g => g.Number))
            _list.Children.Add(Ui.Column(2, Ui.Text(g.Name + (g.Number == _generations.Package && _generations.Playable[0] == g ? " (celle des nouvelles parties)" : ""), Brushes.White, 14, true), Ui.Text(g.Change, Ui.Soft, 13)));
        ((Control)_list.Parent!.Parent!).IsVisible = _list.Children.Count > 0;
        Changes();
    }

    /// <summary>The versions that the map of a new series can be played with.</summary>
    private List<Version> OnMap() => _versions.Where(v => v.Maps.Length == 0 || v.Maps.Contains(Maps[_map.SelectedIndex].Mode)).ToList();

    private void Opponents()
    {
        var names = OnMap().Select(v => v.Name).ToList();
        _a.ItemsSource = names;
        _b.ItemsSource = names.ToList();
        // The newest against the hardest of the one before it.
        var newest = _generations.On(Maps[_map.SelectedIndex].Mode)[0].Name + " (";
        (_a.SelectedIndex, _b.SelectedIndex) = (0, Math.Max(0, names.FindIndex(n => !n.StartsWith(newest, StringComparison.Ordinal))));
    }

    /// <summary>The bots that the map of a match to watch can be played with.</summary>
    private void Bots()
    {
        var names = _generations.On(Maps[_watchMap.SelectedIndex].Mode).Select(g => g.Name).ToList();
        foreach (var box in new[] { _oldA, _oldB })
        {
            if (box.ItemsSource is List<string> shown && shown.SequenceEqual(names)) continue;
            box.ItemsSource = names;
            box.SelectedIndex = 0;
        }
        _oldA.IsEnabled = _oldB.IsEnabled = names.Count > 1;
    }

    private Generation Team(ComboBox box) => _generations.On(Maps[_watchMap.SelectedIndex].Mode) is var own ? own[Math.Clamp(box.SelectedIndex, 0, own.Count - 1)] : null!;

    private void Changes()
    {
        foreach (var (box, level) in new[] { (_oldA, _watchA), (_oldB, _watchB) })
        {
            var names = _generations.LevelsOf(Team(box)).Select(i => char.ToUpperInvariant(Generations.LevelNames[i][0]) + Generations.LevelNames[i][1..]).ToList();
            if (level.ItemsSource is List<string> shown && shown.SequenceEqual(names)) continue;
            level.ItemsSource = names;
            level.SelectedIndex = 0;
        }
        (_changeA.Text, _changeB.Text) = (Team(_oldA).Change, Team(_oldB).Change);
        (_changeA.IsVisible, _changeB.IsVisible) = (_changeA.Text.Length > 0, _changeB.Text.Length > 0);
        (_changeA.MinHeight, _changeB.MinHeight) = (36, 36);
    }

    private string Profile(ComboBox generation, ComboBox level) =>
        _generations.Profile(Team(generation), _generations.LevelsOf(Team(generation))[Math.Max(0, level.SelectedIndex)]);

    /// <summary>The places of both teams; a click opens the champions.</summary>
    private void Slots()
    {
        var side = Maps[_watchMap.SelectedIndex].Side;
        Bots();
        Changes();
        foreach (var (panel, team, colour) in new[] { (_blue, 0, Ui.Blue), (_purple, 1, Ui.Purple) })
        {
            panel.Children.Clear();
            for (var i = 0; i < side; i++)
            {
                var place = team * side + i;
                var button = new Button { Padding = new Thickness(0), Content = Champions.Portrait(_picks[place], 60, _picks[place] is null ? Ui.Edge : colour) };
                var flyout = new Flyout { Placement = PlacementMode.BottomEdgeAlignedLeft };
                flyout.Opening += (_, _) => flyout.Content = Picker(place, flyout);
                button.Flyout = flyout;
                panel.Children.Add(button);
            }
        }
    }

    private Control Picker(int place, Flyout flyout)
    {
        var list = new WrapPanel { ItemSpacing = 3, LineSpacing = 3 };
        var search = new TextBox { Watermark = "Chercher un champion", Width = 240 };
        void Choose(string? name) { _picks[place] = name; flyout.Hide(); Slots(); }
        void Show()
        {
            static string Plain(string text) => text.Replace("'", "").Replace(".", "").Replace(" ", "").Replace("î", "i").ToLowerInvariant();
            list.Children.Clear();
            foreach (var (name, _) in Champions.All.OrderBy(c => Champions.Label(c.Name), StringComparer.Ordinal))
            {
                if (!Plain(Champions.Label(name)).Contains(Plain(search.Text ?? "")) && !Plain(name).Contains(Plain(search.Text ?? ""))) continue;
                var button = new Button { Padding = new Thickness(0), Content = Champions.Portrait(name, 48), IsEnabled = !_picks.Where((_, i) => i != place).Contains(name) };
                if (!button.IsEnabled) button.Opacity = 0.3;
                button.Click += (_, _) => Choose(name);
                list.Children.Add(button);
            }
        }
        search.TextChanged += (_, _) => Show();
        Show();
        search.AttachedToVisualTree += (_, _) => search.Focus();
        return Ui.Column(10, Ui.Row(search, Ui.Press("Au hasard", () => Choose(null))), new ScrollViewer { Width = 428, Height = 330, Content = list });
    }

    /// <summary>Two teams face to face, as on the loading screen.</summary>
    private Control Faces(Watched match, double size)
    {
        Control Side(IEnumerable<string> names, IBrush colour, string who)
        {
            var row = new WrapPanel { ItemSpacing = 4, LineSpacing = 4 };
            row.Children.AddRange(names.Select(n => Champions.Portrait(n, size, colour)));
            return Ui.Column(4, Ui.Text(who, colour, 13), row);
        }
        return Ui.Halves(Side(match.Blue, Ui.Blue, _generations.Who(match.Mode, match.A, match.Generation)), Side(match.Purple, Ui.Purple, _generations.Who(match.Mode, match.B, match.Generation)));
    }

    private Control PastMatch(Watched match, double size)
    {
        var result = Ui.Text();
        result.IsVisible = false;
        var tell = Ui.Press("Voir le résultat", () => (result.Text, result.IsVisible) = (match.Result(), true));
        var again = Ui.Press("Revoir", () => Try(() => Watching(() => _watch.Start(_set, null, null, null, null, match, _generations))));
        again.IsEnabled = !_watch.Running;
        return Ui.Column(8, Ui.Text($"{MapName(match.Mode)}, le {match.When:dd/MM à HH:mm}", Ui.Soft, 13), Faces(match, size), Ui.Row(again, tell, result));
    }

    private static IEnumerable<Control> Card(Series s)
    {
        yield return Ui.Text($"{(s.Mode == "rift" || s.A.Contains(Generations.MapNames.GetValueOrDefault(s.Mode, s.Mode)) ? "" : Generations.MapNames.GetValueOrDefault(s.Mode, s.Mode) + " : ")}{s.A} contre {(s.B.StartsWith("Gen ", StringComparison.Ordinal) ? s.B : char.ToLowerInvariant(s.B[0]) + s.B[1..])}", Brushes.White, 15, true);
        if (s.Score.Pairs >= Summary.EnoughPairs && !s.Mirror)
        {
            var (share, margin) = (s.Score.Share!.Value, s.Score.Margin!.Value);
            yield return Ui.Halves(Ui.Text($"{s.A} : {100 * share:0} %", Ui.Blue, 13), new TextBlock { Text = $"{s.B} : {100 - Math.Round(100 * share):0} %", FontSize = 13, Foreground = Ui.Title, TextAlignment = TextAlignment.Right, TextWrapping = TextWrapping.Wrap });
            yield return new ScoreBar(share, margin);
        }
        yield return Ui.Text(s.Mirror ? "La même version des deux côtés : ces parties servent à entraîner le juge, pas à comparer." : s.Score.Verdict(s.A, s.B));
        var games = s.Planned > 0 ? $"{s.Score.Played} parties sur {s.Planned}" : $"{s.Score.Played} parties";
        var share95 = s.Score.Pairs >= Summary.EnoughPairs && !s.Mirror ? $", marge ± {100 * s.Score.Margin!.Value:0} points" : "";
        yield return Ui.Text($"{MapName(s.Mode)}{(s.When.Length > 0 ? ", " + s.When : "")}. {games}{share95}." + (s.Mirror || s.Score.Played == 0 ? "" : $" Gagnées {s.Score.WonA}, perdues {s.Score.WonB}, sans vainqueur {s.Score.Unfinished}.")
            + (s.Score.Minutes is { } m ? $" Durée moyenne {m:0.0} min." : "") + (s.Score.Crashed > 0 ? $" {s.Score.Crashed} parties interrompues, non comptées." : ""), Ui.Soft, 13);
    }
    private static string Key(Series s) => $"{s.A}|{s.B}|{s.When}|{s.Playing}|{s.Planned}|{s.Score}";
    private void Cards(Panel panel, IReadOnlyList<Series> list, string none) => Fill(panel, none + string.Join('\n', list.Select(Key)), () =>
        list.Count == 0 ? [Ui.Text(none, Ui.Soft)] : list.Select(s => (Control)Ui.Column(6, Card(s).ToArray())));

    // ---- What runs ----

    private void Tick()
    {
        if (_session is { } s)
        {
            if (s.Process.HasExited)
            {
                if (s.Process.ExitCode == 0) Finish("La série est terminée.", true);
                else Finish($"La série s'est arrêtée sur une erreur (code {s.Process.ExitCode}). Les parties finies sont gardées. {LastLines(Path.Combine(s.Folder, "erreurs.txt"))}", false, true);
            }
            else if (s.TimeOver) Finish("Temps écoulé : la série est finie. Les parties non terminées ne sont pas comptées.", true);
            else if ((DateTime.Now - _checked).TotalSeconds >= 60)
            {
                _checked = DateTime.Now;
                s.Save(false);
                if (Files.SpaceProblem(_set) is { } problem) Finish($"La série est arrêtée : {problem}.", false, true);
            }
        }
        Refresh();
    }

    private static string LastLines(string file)
    {
        try
        {
            using var reader = new StreamReader(new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
            // What the tool says of its own usage comes after the reason.
            return string.Join(' ', reader.ReadToEnd().Split("\nusage:")[0].Split('\n', StringSplitOptions.RemoveEmptyEntries).TakeLast(3));
        }
        catch (IOException) { return ""; }
    }

    private IReadOnlyList<Game> Games(string journal)
    {
        if (!_journals.TryGetValue(journal, out var j)) _journals[journal] = j = new Journal(journal);
        return j.Read();
    }

    private bool LoopRunning => Loop.Exists(_set.Work) && Loop.Running(_set.Work);

    private void Refresh()
    {
        var (total, free) = Machine.Memory();
        var cpu = _machine.Processor();
        _load.Text = $"Processeur {(cpu is { } c ? $"{c:0} %" : "...")}   Mémoire libre {free:0.0} Go sur {total:0.0}   Disque libre {Files.FreeGB(_set.Work):0} Go";
        _update.Text = _updates.Said;
        LoadGenerations();
        _version.Text = Watch.Version(_set, _generations) + (Maps[_watchMap.SelectedIndex].Mode == "rift" ? "" : " Les générations sont celles de la Faille.");

        var running = LoopRunning;
        var loop = LoopSeries(running);
        var own = new List<Series>();
        foreach (var folder in Session.Folders(_set).Reverse().Take(30))
            if (Session.ReadChoice(folder) is { } choice)
                own.Add(new Series(Shown(choice.A, choice), Shown(choice.B, choice), choice.Mode, $"le {Path.GetFileName(folder)[8..10]}/{Path.GetFileName(folder)[5..7]} à {Path.GetFileName(folder)[11..16].Replace('-', ':')}",
                    Summary.Of(Games(Path.Combine(folder, "parties.jsonl"))), choice.Games, false, _session?.Folder == folder, Compared(choice)));

        // Home
        var unfinished = Session.Unfinished(_set);
        var playing = _session is not null ? own.FirstOrDefault(s => s.Playing) : loop.FirstOrDefault(s => s.Playing);
        var stuck = _session is null && running ? Loop.Stuck(_set.Work) : null;
        var waiting = _session is null && running && Loop.Waiting(_set.Work);
        _state.Text = stuck is not null ? "Les parties semblent bloquées" : waiting ? "Toutes les séries prévues sont finies" : _session is not null || running ? "Des parties tournent" : "Aucune partie ne tourne";
        _state.Foreground = stuck is not null ? Ui.Bad : Brushes.White;
        var paused = Loop.Exists(_set.Work);
        _stateNote.Text = _session is { } live ? Pace(live)
            : stuck is { } quiet && _kit is not null ? $"Rien de nouveau depuis {quiet:HH:mm}. Arrête puis reprends : les parties finies sont gardées."
            : stuck is { } since ? $"Rien de nouveau depuis {since:HH:mm}. Si une fenêtre « Parties de robots » est ouverte, clique sur sa barre de titre et appuie sur Échap. Sinon, arrête puis reprends."
            : waiting ? "Le PC attend une nouvelle série dans la file. Fermer ce logiciel ne change rien."
            : running ? LoopPace(loop) + " Fermer ce logiciel ne les arrête pas."
            : paused ? "Les séries prévues sur ce PC sont arrêtées. « Reprendre » les continue où elles en étaient."
            : unfinished is not null ? "Ta dernière série n'est pas finie. « Reprendre » la continue." : "Lance une série pour comparer deux versions des robots, ou regarde une partie.";
        _stop.IsVisible = _session is not null || running;
        _resume.IsVisible = !_stop.IsVisible && (paused || unfinished is not null);
        _resume.IsEnabled = (DateTime.Now - _resumeAsked).TotalSeconds > 30 && (!paused || _kit is not null || Loop.Command(_set.Work, Loop.ResumeName) is not null);
        // Where the PC has a loop, "Reprendre" is the loop's.
        _resumeOwn.IsVisible = _resume.IsVisible && paused && unfinished is not null;
        _new.IsVisible = !_stop.IsVisible;
        _nowBox.IsVisible = playing is not null;
        if (playing is not null) Cards(_now, [playing], "");
        ShowLearning(running);
        // The series being played is shown just above.
        var versus = own.Concat(loop).Where(s => s.AgainstOld && s.Score.Played > 0 && !s.Playing).Take(5).ToList();
        _versusBox.IsVisible = versus.Count > 0 || playing is not { AgainstOld: true };
        Cards(_versus, versus, "Aucune comparaison n'a encore de parties.");

        // Results
        if (paused) Fill(_loopResults, string.Join('\n', loop.Select(Key)), () => [Ui.Box([Ui.Heading("Séries de ce PC"), .. loop.Select(s => (Control)Ui.Column(6, Card(s).ToArray()))])]);
        Cards(_ownResults, own, "Tu n'as pas encore lancé de série.");
        _start.IsEnabled = _session is null && !running;
        _startNote.Text = _start.IsEnabled ? "" : "Des parties tournent déjà. Arrête-les depuis l'accueil pour lancer une autre série.";

        // Watch
        var problem = Watch.Problem(_set);
        _watchProblem.Text = problem ?? "";
        // What is missing on Linux is said by the box that installs it.
        _watchProblem.IsVisible = problem is not null && _kit is null;
        if (_kit is not null && !_kit.Ready) problem ??= "";
        _watchStart.IsEnabled = _homeRandom.IsEnabled = problem is null && !_watch.Running;
        var past = Watch.Past(_set);
        var key = $"{_watch.Running}|{string.Join('|', past.Select(p => p.Folder))}";
        Fill(_lastWatched, key, () => past.Count == 0 ? [Ui.Text("Aucune pour l'instant.", Ui.Soft)] : [PastMatch(past[0], 34)]);
        Fill(_past, key, () => past.Count == 0 ? [Ui.Text("Aucune pour l'instant.", Ui.Soft)] : past.Take(20).Select(p => PastMatch(p, 40)));
        if (past.Count > 0 || _splash.Source is null) _splash.Source = Champions.Splash(past.Count > 0 ? past[0].Roster[0] : "Ashe");
        _splash.Width = 620;
        Canvas.SetRight(_splash, 0);
        Canvas.SetTop(_splash, -20);
        ShowWatch();
        ShowKit();
    }

    private readonly Dictionary<int, Generations> _packages = new();
    private Generations PackageOf(int robots) => _packages.TryGetValue(robots, out var known) ? known : _packages[robots] = Generations.Of(_set, robots);
    /// <summary>The generation a series of this program plays as its package's own.</summary>
    private int? Playing(Choice c) => c.Robots > 0 ? PackageOf(c.Robots).Package : _generations.Build(Path.GetFileName(Path.GetDirectoryName(_set.Resolve(_set.Tool))) ?? "");
    /// <summary>A version of reglages.json in the program's words; a generation, or one with settings of its own, keeps its name.</summary>
    private string Shown(string version, Choice c) =>
        _set.Versions.FirstOrDefault(v => v.Name == version) is { Changes: null } known ? _generations.Who(c.Mode, known.Profile, Playing(c)) : version;
    /// <summary>Whether a newer generation is the first version and an older one the other.</summary>
    private bool Compared(Choice c)
    {
        int? Number(string version) => _set.Versions.FirstOrDefault(v => v.Name == version) is { Changes: null } known ? _generations.Older(known.Profile, null) ? -1 : Playing(c) ?? 0
            : _generations.All.FirstOrDefault(g => version.StartsWith(g.Name + " (", StringComparison.Ordinal))?.Number;
        // Elsewhere than on the Rift: the server's, then the new ones, then what was learned on this machine.
        static int? Rank(string version) => version.StartsWith("Robots en ligne (", StringComparison.Ordinal) ? 0 : version.StartsWith("Nouveaux robots (", StringComparison.Ordinal) ? 1
            : System.Text.RegularExpressions.Regex.Match(version, @"^Version (\d+) \(") is { Success: true } m ? 1 + int.Parse(m.Groups[1].Value) : null;
        return c.Mode == "rift" ? Number(c.A) > Number(c.B) : Rank(c.A) > Rank(c.B);
    }

    private List<Series> LoopSeries(bool running)
    {
        var list = new List<Series>();
        if (!Loop.Exists(_set.Work)) return list;
        var current = running ? Loop.Current(_set.Work) : null;
        var queue = Loop.Queue(_set.Work);
        foreach (var s in queue.Concat(Loop.Past(_set.Work, Path.Combine(_set.Folder, "series-de-la-file.txt"))))
        {
            var playing = current is not null && (current == s.Name || current.StartsWith(s.Name + "-", StringComparison.Ordinal));
            var number = _generations.Build(s.Build);
            var score = Summary.Of(Loop.Journals(_set.Work, s).SelectMany(Games).ToList());
            list.Add(new Series(_generations.Who(s.Mode, s.A, number), _generations.Who(s.Mode, s.B, number), s.Mode, s.Done ? "finie" : !queue.Contains(s) ? "retirée de la file" : playing ? "en cours" : score.Played > 0 ? "en pause" : s.Forever ? "à la suite, sans fin" : "à venir",
                score, s.Forever ? 0 : s.Pairs * 2, s.A == s.B, playing, _generations.Older(s.B, number) && !_generations.Older(s.A, number)));
        }
        return list;
    }

    /// <summary>Games per hour, measured since the window was opened or the games were taken up again.</summary>
    private string LoopPace(List<Series> loop)
    {
        var total = loop.Sum(s => s.Score.Played) + (_kit is null ? 0 : Learning.All(_set.Work).Sum(l => l.State.Total));
        if (_loopPace is null || total < _loopPace.Value.Games) _loopPace = (DateTime.Now, total);
        var (at, games) = _loopPace.Value;
        return total > games && (DateTime.Now - at).TotalMinutes >= 5 ? $"Environ {(total - games) / (DateTime.Now - at).TotalHours:0} parties par heure." : "La vitesse s'affiche après 5 minutes.";
    }

    private string Pace(Session s)
    {
        var summary = Summary.Of(Games(Path.Combine(s.Folder, "parties.jsonl")));
        static string Time(double minutes) => $"{(int)(minutes / 60)} h {(int)(minutes % 60):00}";
        var rate = s.PerHour(summary);
        var c = s.Choice;
        var left = c.Games > 0 ? rate is { } r ? $"Reste environ {Time(Math.Max(0, c.Games - summary.Played - summary.Crashed) / r * 60)}." : "Le temps restant s'affiche après la première partie."
            : c.Minutes >= 1e8 ? "Sans limite, jusqu'à ce que tu arrêtes." : $"Reste {Time(Math.Max(0, c.Minutes - s.SpentMinutes))}.";
        return $"Depuis {Time(s.SpentMinutes)}. {left}" + (rate is { } pace ? $" Environ {pace:0} parties par heure." : "") + " Fermer ce logiciel les arrête.";
    }

    private void Run((string Folder, Choice Choice)? old)
    {
        // A series taken up again keeps the robots it began with, and so their versions.
        var versions = old is { } own ? PackageOf(own.Choice.Robots).Versions.Concat(_set.Versions).ToList() : OnMap();
        var names = versions.Select(v => v.Name).ToList();
        var (a, b) = old is { } o ? (names.IndexOf(o.Choice.A), names.IndexOf(o.Choice.B)) : (_a.SelectedIndex, _b.SelectedIndex);
        if (a < 0 || b < 0) throw new InvalidOperationException("Les versions de cette série ne sont plus dans reglages.json.");
        if (a == b) throw new InvalidOperationException("Choisis deux versions différentes.");
        var mode = old?.Choice.Mode ?? Maps[_map.SelectedIndex].Mode;
        foreach (var version in new[] { versions[a], versions[b] })
            if (version.Maps.Length > 0 && !version.Maps.Contains(mode))
                throw new InvalidOperationException($"La version « {version.Name} » ne se joue pas sur cette carte. Choisis : {string.Join(", ", Maps.Where(m => version.Maps.Contains(m.Mode)).Select(m => m.Label))}.");
        if (LoopRunning) throw new InvalidOperationException("Des parties tournent déjà.");
        if (Files.SpaceProblem(_set) is { } problem) throw new InvalidOperationException($"Pas assez de place : {problem}.");
        var hours = (double)(_hours.Value ?? 1);
        var games = old?.Choice.Games ?? (_byCount.IsChecked == true ? (int)(_count.Value ?? 32) : 0);
        var minutes = old?.Choice.Minutes ?? (hours == 0 ? 1e9 : hours * 60);
        _session = Session.Start(_set, versions[a], versions[b], mode, games, minutes, old?.Choice.Jobs ?? (int)(_jobs.Value ?? 1), old?.Folder);
        _checked = DateTime.Now;
        _closing = false;
        Say("");
        Machine.KeepAwake(true);
        Refresh();
        Open(0);
    }

    private void Finish(string why, bool done, bool bad = false)
    {
        if (_session is not { } s) return;
        _session = null;
        s.Stop(done);
        Machine.KeepAwake(false);
        Say(why, bad);
        if (IsVisible) Refresh();
    }

    private void StopAny()
    {
        if (_session is not null) { Finish("Série arrêtée. Les parties finies sont gardées : « " + (Loop.Exists(_set.Work) ? "Reprendre ta série" : "Reprendre") + " » la continue.", false); return; }
        if (_kit is not null) { Say("Arrêt demandé : les parties s'arrêtent dans quelques secondes. Celles qui sont finies sont gardées."); _ = Asked("stop"); return; }
        // The stop file is what the loop watches: it ends its games within seconds. The same as the work folder's own double-click file.
        File.WriteAllText(Path.Combine(_set.Work, "stop"), "");
        Say("Arrêt demandé : les parties s'arrêtent dans quelques secondes. Celles qui sont finies sont gardées.");
    }

    private void ResumeAny()
    {
        if (!Loop.Exists(_set.Work)) { if (Session.Unfinished(_set) is { } old) Run(old); return; }
        if (LoopRunning) throw new InvalidOperationException("Les parties tournent déjà.");
        if (_kit is not null)
        {
            _resumeAsked = DateTime.Now;
            Say("Reprise demandée : les parties repartent dans quelques secondes.");
            _ = Asked("start");
            Refresh();
            return;
        }
        var command = Loop.Command(_set.Work, Loop.ResumeName) ?? throw new InvalidOperationException($"Le fichier « {Loop.ResumeName} » est introuvable.");
        Process.Start(new ProcessStartInfo(command) { UseShellExecute = true, WorkingDirectory = _set.Work, WindowStyle = ProcessWindowStyle.Hidden });
        _resumeAsked = DateTime.Now;
        Say("Reprise demandée : les parties repartent dans quelques secondes.");
        Refresh();
    }

    private void Send()
    {
        if (_kit is null) { Sent(Files.SendZip(_set)); return; }
        // The package makes one zip of everything: the series, the learning, the kept games and this program's own series.
        _sent.Text = "Préparation du fichier...";
        _ = Task.Run(async () =>
        {
            try { var path = (await Package.Ask(_set.Work, "send")).Split('\n').Last(); Dispatcher.UIThread.Post(() => Try(() => Sent(path))); }
            catch (Exception e) { Dispatcher.UIThread.Post(() => _sent.Text = "Le fichier n'a pas pu être préparé : " + e.Message); }
        });
    }

    private void Sent(string? zip)
    {
        if (zip is null) { _sent.Text = "Aucun nouveau résultat à envoyer."; return; }
        _sent.Text = $"Fichier prêt ({Math.Ceiling(new FileInfo(zip).Length / 1048576.0):0} Mo) : {zip}\nGlisse-le dans la page du projet. Rien ne part tout seul.";
        // On Linux the package has opened the folder itself; a computer without a file manager or a browser still has the path above.
        try
        {
            if (OperatingSystem.IsWindows()) Process.Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { $"/select,{zip}" } });
            if (_set.Page.StartsWith("https://")) Process.Start(new ProcessStartInfo(_set.Page) { UseShellExecute = true });
        }
        catch (System.ComponentModel.Win32Exception) { }
    }

    // ---- Watching ----

    private void Watching(Action start)
    {
        start();
        (_watchCancelled, _closing) = (false, false);
        Say("");
        Refresh();
        Open(1);
        ((ScrollViewer)_pages[1]).Offset = default;
    }

    private void StartWatch()
    {
        var map = Maps[_watchMap.SelectedIndex];
        // With no champion chosen the tool draws the teams itself.
        var chosen = _picks.Take(2 * map.Side).ToList();
        var roster = chosen.All(p => p is null) ? null : Champions.Complete(chosen, map.Side, Random.Shared);
        Watching(() => _watch.Start(_set, map.Mode, Profile(_oldA, _watchA), Profile(_oldB, _watchB), roster, null, _generations));
    }

    private void RandomWatch()
    {
        var mode = Maps[Random.Shared.Next(Maps.Length)].Mode;
        var profile = _generations.Profile(_generations.On(mode)[0], 0);
        Watching(() => _watch.Start(_set, mode, profile, profile, null, null, _generations));
    }

    // ---- The game on Linux ----

    private async Task LookForGame()
    {
        try { await _kit!.Look(); }
        catch (Exception e) { Say("Erreur : " + e.Message, true); return; }
        if (_kit.Air.Length > 0)
        {
            // Its pictures were not there when the window was drawn.
            Champions.Find(_kit.Air);
            _back.Source = Champions.Backdrop();
            _splash.Source = null;
            _shown.Clear();
            Slots();
        }
        Try(Refresh);
    }

    private void ShowKit()
    {
        if (_kit is null) return;
        if (_kit.Ended()) _ = LookForGame();
        var missing = _kit.Known && !_kit.Ready;
        _kitBox.IsVisible = missing;
        _homeInstall.IsVisible = missing;
        _homeRandom.IsVisible = _homeChoose.IsVisible = !missing;
        _watchNote.Text = !missing ? "Deux équipes de robots s'affrontent dans le jeu, tu regardes." : _kit.Installing ? $"Le jeu s'installe : {_kit.Percent} %."
            : "Il faut d'abord installer le jeu, une seule fois.";
        if (missing) Fill(_kitState, $"{_kit.Installing}|{_kit.Percent}|{_kit.Step}|{_kit.Failed}|{_kit.FromPlayer}", () =>
        {
            if (_kit.Installing)
                return [new ProgressBar { Minimum = 0, Maximum = 100, Value = _kit.Percent, Height = 6 }, Ui.Text(_kit.Step), Ui.Text("Tu peux continuer à te servir du logiciel. Si tu le fermes, l'installation s'arrête et reprendra où elle en était.", Ui.Soft, 13),
                    Ui.Row(Ui.Press("Arrêter l'installation", () => Try(() => { _kit.Stop(); Refresh(); })))];
            var parts = new List<Control>
            {
                Ui.Text("Pour regarder une partie, ce PC a besoin du jeu (patch 1.0.0.150) et de Proton, qui le fait tourner sous Linux."),
                Ui.Text((_kit.FromPlayer ? "Le jeu est repris du joueur 150 installé sur ce PC, sans rien y changer. Proton télécharge encore 1 Go au plus." : "Téléchargement : environ 4 Go. Une fois installé : environ 8 Go.") + " Il faut 20 Go libres au départ.", Ui.Soft, 13),
            };
            if (_kit.Failed.Length > 0) parts.Add(Ui.Text("L'installation s'est arrêtée : " + _kit.Failed, Ui.Bad));
            parts.Add(Ui.Row(Ui.Press(_kit.Failed.Length > 0 ? "Réessayer" : "Installer le jeu", () => Try(() => { _kit.Install(); Refresh(); }), true)));
            return parts;
        });
    }

    // ---- What the Linux package plays in the background ----

    /// <summary>Its answer comes after some seconds: the window goes on meanwhile.</summary>
    private async Task Asked(params string[] words)
    {
        try { Say(await Package.Ask(_set.Work, words)); }
        catch (Exception e) { Say(e.Message, true); }
        Try(Refresh);
    }

    private async Task SetJobs()
    {
        await Asked("jobs", $"{(int)(_loopJobs.Value ?? 0)}");
    }

    private void ShowLearning(bool running)
    {
        if (_kit is null) return;
        var all = Learning.All(_set.Work);
        if (all.Count == 0) return;
        var now = running ? Loop.Program(_set.Work) : null;
        var before = Loop.Queue(_set.Work).Any(q => !q.Done);
        // One map a round, in turn: the box tells each in a few lines.
        Fill(_learn, $"{now}|{before}|{string.Join('|', all.Select(l => $"{l.Mode}{l.State.Best}{l.State.Round}/{l.State.Games}/{l.State.Past.Count}/{l.State.Aim}/{string.Join(";", l.State.Trials)}"))}", () =>
        {
            var parts = new List<Control>();
            foreach (var (mode, line, learned) in all.OrderByDescending(l => l.Line == now)) parts.Add(Ui.Column(6, Learned(mode, learned, line == now, now is not null, before, all.Count > 1 ? 3 : 6).ToArray()));
            var aim = all.Max(l => l.State.Aim);
            parts.Add(Ui.Text((all.Count > 1 ? "Chaque carte apprend à son tour. " : "") + $"Toutes les {(aim > 0 ? aim : 150)} parties, une version d'essai affronte les meilleurs robots de sa carte. Elle ne les remplace que si elle gagne ce duel, puis tient contre les robots de départ.", Ui.Soft, 13));
            return parts;
        });
    }

    private static IEnumerable<Control> Learned(string mode, Learning learned, bool now, bool other, bool before, int most)
    {
        yield return Ui.Text($"{Generations.MapNames[mode]}, tour {learned.Round} : {(now ? "en cours" : before ? "après les séries prévues" : other ? "attend son tour" : "en pause")}", Brushes.White, 15, true);
        yield return Ui.Text($"Meilleurs robots pour l'instant : {(learned.Best.Length > 0 ? learned.Best : "ceux de départ")}.");
        var trial = learned.Trials.LastOrDefault(t => t.Playing);
        if (trial is { State: "duel" }) yield return Ui.Text($"Essai {trial.Number}, candidat à la {trial.For}, contre {trial.Against} : {trial.Duel}.");
        else if (trial is not null) yield return Ui.Text($"Essai {trial.Number}, candidat à la {trial.For} : duel gagné contre {trial.Against} ({trial.Duel}). Dernier contrôle contre les robots de départ : {trial.Control}.");
        else if (learned.Aim > 0) yield return Ui.Text($"Prochain essai : {Math.Min(learned.Games, learned.Aim)} parties jouées sur {learned.Aim}.");
        else if (learned.Games > 0) yield return Ui.Text($"{learned.Games} parties jouées pour apprendre dans ce tour.");
        var past = learned.Trials.Where(t => !t.Playing).Select(t => (t.Round, Words: $"Essai {t.Number} : {(t.State == "won" ? $"gagné, devenu {t.Generation}" : "écarté")}. Contre {t.Against} : {t.Duel}."
                + (t.State != "won" && t.Control is not null ? $" Battu par les robots de départ : {t.Control}." : "")))
            // The rounds from before there were trials.
            .Concat(learned.Past.Where(r => learned.Trials.All(t => t.Round != r.Number)).Select(r => (Round: r.Number, Words: $"Tour {r.Number} : {r.Games} parties, {(r.Kept ? $"{r.Name} gardée" : "pas de nouvelle génération")}.")));
        foreach (var (_, words) in past.OrderByDescending(p => p.Round).Take(most)) yield return Ui.Text(words, Ui.Soft, 13);
    }

    private void ShowWatch()
    {
        var failed = !_watchCancelled && _watch.ExitCode is not (null or 0);
        _progress.IsVisible = _watch.Running || failed;
        _choices.IsVisible = !_watch.Running;
        if (!_progress.IsVisible) return;
        _step.Text = failed ? "La partie n'a pas pu s'ouvrir" : _watch.Step;
        var match = _watch.Match;
        Fill(_preparing, $"{failed}|{_watch.Opened}|{_watch.Minutes}|{_watch.Computed}|{match?.When.Ticks}|{(failed ? _watch.Said : "")}", () =>
        {
            var parts = new List<Control>();
            if (match is not null) parts.AddRange([Ui.Text(MapName(match.Mode), Ui.Soft), Faces(match, 64)]);
            if (failed)
            {
                var said = _watch.Said;
                parts.Add(Ui.Text("Réessaie une fois. Si cela recommence, copie le détail et colle-le dans la discussion du projet."));
                parts.Add(Ui.Text(said, Ui.Soft, 12));
                parts.Add(Ui.Row(Ui.Press("Copier le détail", () => _ = Clipboard?.SetTextAsync(Files.Hide(said)))));
            }
            else
            {
                if (!_watch.Opened) parts.Add(new ProgressBar { IsIndeterminate = true, Height = 4 });
                var minutes = _watch.Minutes > 0 ? $" {_watch.Minutes} minutes de jeu calculées." : "";
                parts.Add(Ui.Text(!_watch.Opened ? "Le jeu s'ouvre tout seul dès que le début de la partie est calculé." + minutes
                    : _watch.Computed ? "Ferme le jeu quand tu as fini de regarder. La partie reste dans la liste ci-dessous."
                    : $"La suite se calcule pendant que tu regardes.{minutes} Si tu fermes le jeu avant la fin du calcul, tu ne pourras pas revoir cette partie.", Ui.Soft));
                parts.Add(Ui.Row(Ui.Press(_watch.Opened ? "Arrêter" : "Annuler", () => Try(() => { _watchCancelled = true; _watch.Stop(); Refresh(); }))));
            }
            return parts;
        });
    }
}
