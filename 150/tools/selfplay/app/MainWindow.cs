// The window. It only shows and asks; Core.cs, Machine.cs and Watch.cs do the work.
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;

namespace PartiesRobots;

public sealed class MainWindow : Window
{
    private static readonly (string Label, string Mode, int Side)[] Maps =
        [("Faille (5 contre 5)", "rift", 5), ("Forêt torturée (3 contre 3)", "treeline", 3), ("ARAM", "aram", 5), ("Dominion", "dominion", 5)];

    private static string Profile(string name) => name switch
    {
        "hard" => "difficile", "normal" => "normal", "easy" => "facile", "old" => "anciens", "fairold" => "anciens sans triche", "noaim" => "sans but tenu", _ => name,
    };

    private readonly Settings _set = null!;
    private readonly Machine _machine = new();
    private readonly Watch _watch = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(3) };
    private readonly Dictionary<string, Journal> _journals = new();
    private FileStream? _lock;
    private Session? _session;
    private DateTime _checked;
    private int _ticks;

    private readonly TextBlock _status = Text(), _load = Text(), _update = Text();
    private readonly Update _updates = null!;
    private readonly DispatcherTimer _updateTimer = new() { Interval = TimeSpan.FromHours(3) };
    // Loop
    private readonly TextBlock _loopState = Heading(), _loopNote = Text();
    private readonly StackPanel _loopRows = new() { Spacing = 4 };
    private readonly Button _loopStop = Big("Arrêter les parties"), _loopResume = Big("Reprendre les parties");
    private (DateTime At, int Games)? _loopPace;
    // Own series
    private readonly ComboBox _map = new(), _a = new(), _b = new();
    private readonly RadioButton _byTime = new() { Content = "Pendant (heures, 0 = sans limite)", IsChecked = true, GroupName = "length" }, _byCount = new() { Content = "Nombre de parties", GroupName = "length" };
    private readonly NumericUpDown _hours = Number(0, 10000, 1, "0.#"), _count = Number(2, 1000000, 32, "0"), _jobs = Number(1, Environment.ProcessorCount, 1, "0");
    private readonly Button _start = Big("Lancer"), _stop = Big("Arrêter"), _resume = Big("Reprendre la dernière série");
    private readonly TextBlock _state = Text();
    // Results
    private readonly StackPanel _results = new() { Spacing = 4 };
    private readonly Button _send = Big("Préparer l'envoi");
    private readonly TextBlock _sent = Text();
    // Watch
    private readonly ComboBox _watchMap = new(), _watchA = new(), _watchB = new(), _oldA = new(), _oldB = new();
    private readonly TextBlock _who = Text();
    private string _version = "";
    private readonly CheckBox _choose = new() { Content = "Choisir les champions" };
    private readonly Grid _picks = new() { ColumnDefinitions = new ColumnDefinitions("*,*"), IsVisible = false };
    private readonly List<ComboBox> _blue = new(), _purple = new();
    private readonly Button _watchStart = Big("Regarder"), _watchRandom = Big("Partie au hasard"), _watchAgain = Big("Revoir la dernière"), _watchStop = Big("Annuler");
    private readonly TextBlock _watchState = Text();

    private static TextBlock Text(string text = "") => new() { Text = text, TextWrapping = TextWrapping.Wrap };
    private static TextBlock Heading(string text = "") => new() { Text = text, FontSize = 18, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap };
    private static Button Big(string text) => new() { Content = text, Padding = new Thickness(18, 8), MinHeight = 38 };
    private static NumericUpDown Number(int min, int max, int value, string format) =>
        new() { Minimum = min, Maximum = max, Value = value, FormatString = format, Width = 160, NumberFormat = Program.French.NumberFormat };
    private static StackPanel Row(params Control[] controls)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        row.Children.AddRange(controls);
        return row;
    }
    private static StackPanel Column(params Control[] controls)
    {
        var column = new StackPanel { Spacing = 12, Margin = new Thickness(4, 14) };
        column.Children.AddRange(controls);
        return column;
    }
    private static Control Field(string label, Control control)
    {
        control.MinWidth = 320;
        return Row(new TextBlock { Text = label, Width = 200, VerticalAlignment = VerticalAlignment.Center }, control);
    }
    private static TabItem Tab(string title, Control content) =>
        new() { Header = title, Content = new ScrollViewer { Content = content }, FontSize = 16 };

    /// <summary>One line of a table: the first cell wide, the others narrower.</summary>
    private static Control Line(bool head, params string[] cells)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("2.4*,0.8*,1.6*,1.8*,0.9*") };
        for (var i = 0; i < cells.Length; i++)
        {
            var cell = new TextBlock { Text = cells[i], TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 8, 0), FontWeight = head ? FontWeight.SemiBold : FontWeight.Normal };
            Grid.SetColumn(cell, i);
            grid.Children.Add(cell);
        }
        return grid;
    }
    private static Control Head() => Line(true, "Série", "Parties", "Score de la première", "Conclusion", "Durée");
    private static Control SummaryLine(string name, Summary s, string a, string b, bool mirror, string extra = "") => Line(false,
        name, $"{s.Played}{extra}",
        mirror ? "même version" : s.Pairs >= 12 && s.Share is { } share ? string.Create(Program.French, $"{100 * share:0} % (± {100 * s.Margin!.Value:0})") : "",
        mirror || s.Played == 0 ? "" : s.Verdict(a, b),
        s.Minutes is { } m ? string.Create(Program.French, $"{m:0.0} min") : "");

    public MainWindow(string folder, int tab)
    {
        Title = "Parties de robots";
        Width = 920; Height = 680; MinWidth = 720; MinHeight = 500;
        RequestedThemeVariant = ThemeVariant.Light;
        try
        {
            _set = Settings.Load(folder);
            try { _lock = new FileStream(Path.Combine(folder, "programme.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException) { throw new InvalidOperationException("Le programme est déjà ouvert."); }
        }
        catch (Exception e)
        {
            Content = new TextBlock { Text = e.Message, Margin = new Thickness(30), TextWrapping = TextWrapping.Wrap, FontSize = 18 };
            return;
        }

        foreach (var box in new[] { _map, _watchMap }) { box.ItemsSource = Maps.Select(m => m.Label).ToList(); box.SelectedIndex = 0; }
        _a.ItemsSource = _set.Versions.Select(v => v.Name).ToList(); _a.SelectedIndex = 0;
        _b.ItemsSource = _set.Versions.Select(v => v.Name).ToList(); _b.SelectedIndex = 1;
        _jobs.Value = Machine.DefaultJobs(_set.Jobs);
        var levels = new[] { "difficile", "normal", "facile" };
        _watchA.ItemsSource = levels; _watchA.SelectedIndex = 0;
        _watchB.ItemsSource = levels; _watchB.SelectedIndex = 0;
        foreach (var box in new[] { _oldA, _oldB }) { box.ItemsSource = new[] { "nouveaux (refonte)", "anciens" }; box.SelectedIndex = 0; }

        var tabs = new TabControl { Margin = new Thickness(12, 6) };
        var work = _set.Work;
        if (Loop.Exists(work))
            tabs.Items.Add(Tab("Parties en cours", Column(_loopState, Row(_loopStop, _loopResume), _loopNote, Head(), _loopRows)));
        tabs.Items.Add(Tab("Nouvelle série", Column(Field("Carte", _map), Field("Version A", _a), Field("Version B (adversaire)", _b),
            Row(_byTime, _hours), Row(_byCount, _count), Field("Parties en même temps", _jobs), Row(_start, _stop, _resume), _state)));
        tabs.Items.Add(Tab("Résultats", Column(Text("Les séries lancées depuis « Nouvelle série »."), Head(), _results, Row(_send), _sent)));
        _picks.Children.Add(Team("Équipe bleue", _blue, 0));
        _picks.Children.Add(Team("Équipe violette", _purple, 1));
        tabs.Items.Add(Tab("Regarder", Column(Field("Carte", _watchMap), Field("Robots de l'équipe bleue", _oldA), Field("Niveau de l'équipe bleue", _watchA),
            Field("Robots de l'équipe violette", _oldB), Field("Niveau de l'équipe violette", _watchB), _who,
            _choose, _picks, Row(_watchStart, _watchRandom, _watchAgain, _watchStop), _watchState)));
        tabs.SelectedIndex = Math.Clamp(tab, 0, tabs.Items.Count - 1);

        var bottom = new StackPanel { Margin = new Thickness(18, 4, 18, 10), Spacing = 2, Children = { _load, _update, _status } };
        DockPanel.SetDock(bottom, Dock.Bottom);
        Content = new DockPanel { Children = { bottom, tabs } };

        _loopStop.Click += (_, _) => Try(StopLoop);
        _loopResume.Click += (_, _) => Try(ResumeLoop);
        _start.Click += (_, _) => Try(() => Run(null));
        _stop.Click += (_, _) => Try(() => Finish("Arrêté. Les parties finies sont gardées : « Reprendre » continue la série.", false));
        _resume.Click += (_, _) => Try(Resume);
        _send.Click += (_, _) => Try(Send);
        _choose.IsCheckedChanged += (_, _) => _picks.IsVisible = _choose.IsChecked == true;
        _watchMap.SelectionChanged += (_, _) => { TeamSizes(); Try(Announce); };
        foreach (var box in new[] { _oldA, _oldB, _watchA, _watchB }) box.SelectionChanged += (_, _) => Try(Announce);
        Try(Announce);
        _watchStart.Click += (_, _) => Try(() => StartWatch(false));
        _watchRandom.Click += (_, _) => Try(() => StartWatch(true));
        _watchAgain.Click += (_, _) => Try(() => { _watch.Start(_set, null, null, null, null, Watch.Last(_set)); _watchCancelled = false; Refresh(); });
        _watchStop.Click += (_, _) => Try(() => { _watch.Stop(); _watchCancelled = true; Refresh(); });
        _timer.Tick += (_, _) => Try(Tick);
        Closing += (_, e) =>
        {
            // The program's own series stops with it (the loop goes on by itself). A second click closes.
            if (_session is not null || _watch.Running)
            {
                if (!_closing) { _closing = true; e.Cancel = true; _status.Text = "Des parties lancées ici vont s'arrêter. Ferme une seconde fois pour confirmer."; return; }
                if (_session is not null) Finish("Arrêté.", false);
                _watch.Stop();
            }
            _lock?.Dispose();
        };
        _updates = new Update(_set);
        _updateTimer.Tick += async (_, _) => await LookForUpdate();
        _updateTimer.Start();
        Opened += async (_, _) => await LookForUpdate();
        Try(Refresh);
        _timer.Start();
    }

    private bool _closing, _watchCancelled;

    /// <summary>The download runs beside the window; the series that runs keeps its own robots.</summary>
    private Task LookForUpdate() => Task.Run(() => _updates.Look(() => Session.Folders(_set).Where(f => !File.Exists(Path.Combine(f, "fini")))
        .Select(f => Session.ReadChoice(f)?.Robots ?? 0).ToList()));
    private DateTime _resumeAsked;

    private Control Team(string title, List<ComboBox> boxes, int column)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("champions.txt")!;
        var names = new StreamReader(stream).ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var panel = new StackPanel { Spacing = 6 };
        panel.Children.Add(new TextBlock { Text = title, FontWeight = FontWeight.SemiBold });
        for (var i = 0; i < 5; i++)
        {
            var box = new ComboBox { ItemsSource = names, Width = 260, PlaceholderText = "Champion" };
            boxes.Add(box);
            panel.Children.Add(box);
        }
        Grid.SetColumn(panel, column);
        return panel;
    }

    /// <summary>Says which bots will play, before a match is asked for.</summary>
    private void Announce()
    {
        var mode = Maps[_watchMap.SelectedIndex].Mode;
        _oldA.IsEnabled = _oldB.IsEnabled = mode == "rift";
        string Team(string side, ComboBox old, ComboBox level) => $"Équipe {side} : {Watch.Who(mode, Watch.Profile(mode, old.SelectedIndex == 1, level.SelectedIndex))}.";
        _version = Watch.Version(_set);
        _who.Text = $"{Team("bleue", _oldA, _watchA)}\n{Team("violette", _oldB, _watchB)}\n{_version}"
            + (mode == "rift" ? "" : "\nLa refonte ne vaut que pour la Faille : sur cette carte il n'y a pas de choix entre nouveaux et anciens.");
    }

    private void TeamSizes()
    {
        var side = Maps[_watchMap.SelectedIndex].Side;
        for (var i = 0; i < 5; i++) _blue[i].IsVisible = _purple[i].IsVisible = i < side;
    }

    /// <summary>A passing error (a file busy) must not end the night: it is shown and the program goes on.</summary>
    private void Try(Action action)
    {
        try { action(); }
        catch (Exception e) { _status.Text = "Erreur : " + e.Message; }
    }

    private void Tick()
    {
        if (_session is { } s)
        {
            if (s.Process.HasExited)
            {
                if (s.Process.ExitCode == 0) Finish("Terminé.", true);
                else Finish($"L'outil s'est arrêté sur une erreur (code {s.Process.ExitCode}) : {LastLines(Path.Combine(s.Folder, "erreurs.txt"))}", false);
            }
            else if (s.TimeOver) Finish("Temps écoulé. Les parties non finies ne sont pas comptées.", true);
            else if ((DateTime.Now - _checked).TotalSeconds >= 60)
            {
                _checked = DateTime.Now;
                s.Save(false);
                if (Files.SpaceProblem(_set) is { } problem) Finish($"Arrêt : {problem}.", false);
            }
        }
        _ticks++;
        Refresh();
    }

    private static string LastLines(string file)
    {
        try
        {
            using var reader = new StreamReader(new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
            return string.Join(' ', reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries).TakeLast(3));
        }
        catch (IOException) { return ""; }
    }

    private Summary SummaryOf(string journal)
    {
        if (!_journals.TryGetValue(journal, out var j)) _journals[journal] = j = new Journal(journal);
        return Summary.Of(j.Read());
    }

    private void Refresh()
    {
        var (total, free) = Machine.Memory();
        var cpu = _machine.Processor();
        _load.Text = string.Create(Program.French,
            $"Processeur : {(cpu is { } c ? $"{c:0} %" : "...")}    Mémoire libre : {free:0.0} Go sur {total:0.0}    Disque libre : {Files.FreeGB(_set.Work):0.0} Go");

        _update.Text = _updates.Said;
        if (_version != Watch.Version(_set)) Announce();

        var loopRunning = RefreshLoop();

        _start.IsEnabled = _session is null && !loopRunning;
        _stop.IsEnabled = _session is not null;
        _resume.IsEnabled = _session is null && !loopRunning && Session.Unfinished(_set) is not null;
        if (_session is { } s) Show(s, $"En cours : {s.Choice.A} contre {s.Choice.B}");
        else if (loopRunning) _state.Text = "Des parties tournent déjà (onglet « Parties en cours »). Arrête-les pour lancer une série à toi.";
        else if (_state.Text is null or "" || _state.Text.StartsWith("Des parties tournent")) _state.Text = "Prêt.";

        // The results do not change unless games run: every few ticks is enough.
        if (_ticks % 5 == 0)
        {
            _results.Children.Clear();
            foreach (var folder in Session.Folders(_set).Reverse().Take(30))
                if (Session.ReadChoice(folder) is { } choice)
                    _results.Children.Add(SummaryLine($"{Path.GetFileName(folder)[..16].Replace('_', ' ')}  {choice.A} contre {choice.B}", SummaryOf(Path.Combine(folder, "parties.jsonl")), choice.A, choice.B, false));
        }

        var problem = Watch.Problem(_set);
        _watchStart.IsEnabled = _watchRandom.IsEnabled = problem is null && !_watch.Running;
        _watchAgain.IsEnabled = problem is null && !_watch.Running && Watch.Last(_set) is not null;
        _watchStop.IsEnabled = _watch.Running;
        _watchState.Text = problem ?? (_watchCancelled ? "Annulé." : _watch.Running
            ? "La partie est calculée en entier avant de s'ouvrir : quelques minutes (sur le PC Fixe, environ 4 min 30 pour une partie de 30 minutes). Le jeu s'ouvre ensuite tout seul.\n\n" + _watch.Status
            : _watch.ExitCode is { } code and not 0 ? $"Le mode spectateur s'est arrêté sur une erreur (code {code}) :\n{_watch.Said}" : _watch.Status);
    }

    private bool RefreshLoop()
    {
        var work = _set.Work;
        if (!Loop.Exists(work)) return false;
        var running = Loop.Running(work);
        var current = running ? Loop.Current(work) : null;
        _loopState.Text = running ? $"Les parties tournent{(current is null ? "" : $" : {current}")}" : "Les parties sont arrêtées";
        _loopStop.IsEnabled = running;
        _loopResume.IsEnabled = !running && _session is null && (DateTime.Now - _resumeAsked).TotalSeconds > 30 && Loop.Command(work, Loop.ResumeName) is not null;
        var rows = new List<Control>();
        var total = 0;
        foreach (var series in Loop.Queue(work))
        {
            var mirror = series.A == series.B;
            var games = new List<Game>();
            foreach (var file in Loop.Journals(work, series))
            {
                if (!_journals.TryGetValue(file, out var j)) _journals[file] = j = new Journal(file);
                games.AddRange(j.Read());
            }
            total += games.Count;
            // Rounds of an endless series draw alike seeds only by chance: the pairs stay whole.
            var summary = Summary.Of(games);
            var state = series.Done ? " (finie)" : current is not null && (current == series.Name || current.StartsWith(series.Name + "-", StringComparison.Ordinal)) ? " (en cours)" : series.Forever ? " (sans fin)" : "";
            rows.Add(SummaryLine($"{Profile(series.A)} contre {Profile(series.B)}{state}", summary, Profile(series.A), Profile(series.B), mirror,
                series.Forever ? "" : $" / {series.Pairs * 2}"));
        }
        _loopRows.Children.Clear();
        _loopRows.Children.AddRange(rows);
        // Games per hour, measured since the window was opened or the games were taken up again.
        if (!running) _loopPace = null;
        else if (_loopPace is null || total < _loopPace.Value.Games) _loopPace = (DateTime.Now, total);
        var pace = _loopPace is { } p && total > p.Games && (DateTime.Now - p.At).TotalMinutes >= 5
            ? $"Environ {(total - p.Games) / (DateTime.Now - p.At).TotalHours:0} parties par heure. " : running ? "Parties par heure : mesurées après 5 minutes. " : "";
        _loopNote.Text = $"{pace}{total} parties finies dans les séries ci-dessous. Fermer cette fenêtre n'arrête pas ces parties.";
        return running;
    }

    private void Show(Session s, string head)
    {
        var summary = SummaryOf(Path.Combine(s.Folder, "parties.jsonl"));
        var c = s.Choice;
        var lines = new List<string> { head, "", $"Parties jouées : {summary.Played}" + (summary.Crashed > 0 ? $"  (plantées, non comptées : {summary.Crashed})" : ""),
            $"Victoires : {c.A} {summary.WonA}, {c.B} {summary.WonB}, non finies {summary.Unfinished}" };
        if (summary.Pairs >= 12 && summary.Share is { } share) lines.Add($"Score de {c.A} : {100 * share:0} % (marge de {100 * summary.Margin!.Value:0} points, sur {summary.Pairs} paires)");
        lines.Add($"Conclusion : {summary.Verdict(c.A, c.B)}");
        if (summary.Minutes is { } m) lines.Add($"Durée moyenne d'une partie finie : {m:0.0} min de jeu");
        static string Time(double minutes) => $"{(int)(minutes / 60)} h {(int)(minutes % 60):00} min";
        lines.Add($"Temps écoulé : {Time(s.SpentMinutes)}");
        var rate = s.PerHour(summary);
        if (c.Games == 0) lines.Add(c.Minutes >= 1e8 ? "Sans limite : jusqu'à ce que tu arrêtes" : $"Temps restant : {Time(Math.Max(0, c.Minutes - s.SpentMinutes))}");
        else lines.Add($"Parties prévues : {c.Games}" + (rate is { } r ? $", reste environ {Time(Math.Max(0, c.Games - summary.Played - summary.Crashed) / r * 60)}" : ""));
        if (rate is { } pace) lines.Add($"Parties par heure : {pace:0}");
        _state.Text = string.Join('\n', lines);
    }

    private void Run((string Folder, Choice Choice)? old)
    {
        var names = _set.Versions.Select(v => v.Name).ToList();
        var (a, b) = old is { } o ? (names.IndexOf(o.Choice.A), names.IndexOf(o.Choice.B)) : (_a.SelectedIndex, _b.SelectedIndex);
        if (a < 0 || b < 0) throw new InvalidOperationException("les versions de cette série ne sont plus dans reglages.json.");
        if (a == b) throw new InvalidOperationException("choisis deux versions différentes.");
        var mode = old?.Choice.Mode ?? Maps[_map.SelectedIndex].Mode;
        foreach (var version in new[] { _set.Versions[a], _set.Versions[b] })
            if (version.Maps.Length > 0 && !version.Maps.Contains(mode))
                throw new InvalidOperationException($"la version « {version.Name} » ne change rien sur cette carte. Choisis : {string.Join(", ", Maps.Where(m => version.Maps.Contains(m.Mode)).Select(m => m.Label))}.");
        if (Loop.Exists(_set.Work) && Loop.Running(_set.Work)) throw new InvalidOperationException("des parties tournent déjà.");
        if (Files.SpaceProblem(_set) is { } problem) throw new InvalidOperationException(problem);
        var hours = (double)(_hours.Value ?? 1);
        var games = old?.Choice.Games ?? (_byCount.IsChecked == true ? (int)(_count.Value ?? 32) : 0);
        var minutes = old?.Choice.Minutes ?? (hours == 0 ? 1e9 : hours * 60);
        _session = Session.Start(_set, _set.Versions[a], _set.Versions[b], mode, games, minutes, old?.Choice.Jobs ?? (int)(_jobs.Value ?? 1), old?.Folder);
        _checked = DateTime.Now;
        _closing = false;
        _status.Text = "";
        Machine.KeepAwake(true);
        Refresh();
    }

    private void Resume()
    {
        if (Session.Unfinished(_set) is { } old) Run(old);
    }

    private void Finish(string why, bool done)
    {
        if (_session is not { } s) return;
        _session = null;
        s.Stop(done);
        Machine.KeepAwake(false);
        Show(s, why);
        _ticks = 0;
        if (IsVisible) Refresh();
    }

    private void StopLoop()
    {
        // The stop file is what the loop watches: it ends its games within seconds. The same as the work folder's own double-click file.
        File.WriteAllText(Path.Combine(_set.Work, "stop"), "");
        _status.Text = "Arrêt demandé. Les parties finies sont gardées.";
    }

    private void ResumeLoop()
    {
        if (Loop.Running(_set.Work)) throw new InvalidOperationException("les parties tournent déjà.");
        var command = Loop.Command(_set.Work, Loop.ResumeName) ?? throw new InvalidOperationException($"le fichier « {Loop.ResumeName} » est introuvable.");
        Process.Start(new ProcessStartInfo(command) { UseShellExecute = true, WorkingDirectory = _set.Work, WindowStyle = ProcessWindowStyle.Hidden });
        _resumeAsked = DateTime.Now;
        _loopResume.IsEnabled = false;
        _status.Text = "Reprise demandée. Les parties repartent dans quelques secondes.";
    }

    private void Send()
    {
        var zip = Files.SendZip(_set);
        if (zip is null) { _sent.Text = "Aucun nouveau résultat à envoyer."; return; }
        _sent.Text = $"Fichier prêt ({Math.Ceiling(new FileInfo(zip).Length / 1048576.0):0} Mo) :\n{zip}\n\nGlisse-le dans la page du projet. Rien ne part tout seul.";
        var opener = OperatingSystem.IsWindows() ? "explorer.exe" : "xdg-open";
        Process.Start(new ProcessStartInfo(opener) { ArgumentList = { OperatingSystem.IsWindows() ? $"/select,{zip}" : Path.GetDirectoryName(zip)! } });
        if (_set.Page.StartsWith("https://")) Process.Start(new ProcessStartInfo(_set.Page) { UseShellExecute = true });
    }

    private void StartWatch(bool random)
    {
        var old = _oldA.SelectedIndex == 1 || _oldB.SelectedIndex == 1;
        var mode = Maps[!random ? _watchMap.SelectedIndex : old ? 0 : Random.Shared.Next(Maps.Length)];
        if (random) _watchMap.SelectedIndex = Array.IndexOf(Maps, mode);
        List<string>? roster = null;
        if (!random && _choose.IsChecked == true)
        {
            roster = _blue.Take(mode.Side).Concat(_purple.Take(mode.Side)).Select(b => b.SelectedItem as string ?? "").ToList();
            if (roster.Contains("")) throw new InvalidOperationException("choisis tous les champions, ou décoche « Choisir les champions ».");
            if (roster.Distinct().Count() != roster.Count) throw new InvalidOperationException("un champion est choisi deux fois.");
        }
        _watch.Start(_set, mode.Mode, Watch.Profile(mode.Mode, _oldA.SelectedIndex == 1, _watchA.SelectedIndex),
            Watch.Profile(mode.Mode, _oldB.SelectedIndex == 1, _watchB.SelectedIndex), roster, null);
        _watchCancelled = false;
        Refresh();
    }
}
