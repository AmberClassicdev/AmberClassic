// How the program looks: dark navy, glossy blue buttons, an orange tab for the open page, after the 2012 client. The colours are drawn
// here; the pictures (portraits, splash arts) are read from the game client of this machine when it has them, and never shipped.
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;

namespace PartiesRobots;

public static class Ui
{
    public static readonly IBrush Words = Solid("#D3DCE6"), Soft = Solid("#90A3B7"), Title = Solid("#E9CD8A"), Edge = Solid("#27415C"), Bad = Solid("#F0907E"),
        Good = Solid("#7FCB86"), Blue = Solid("#5AA7EE"), Purple = Solid("#B48AE8"), First = Solid("#3F8FDB"), Second = Solid("#C9762F"),
        Panel = Solid("#E60B1726"), Dark = Solid("#07101B");
    public static readonly IBrush Back = Fade("#10233A", "#060C15");

    private static SolidColorBrush Solid(string colour) => new(Color.Parse(colour));
    public static LinearGradientBrush Fade(string top, string bottom, string? middleTop = null, string? middleBottom = null, bool across = false)
    {
        var brush = new LinearGradientBrush { StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(across ? 1 : 0, across ? 0 : 1, RelativeUnit.Relative) };
        brush.GradientStops.Add(new GradientStop(Color.Parse(top), 0));
        // A hard line in the middle gives the buttons the shine of that time.
        if (middleTop is not null) brush.GradientStops.Add(new GradientStop(Color.Parse(middleTop), 0.5));
        if (middleBottom is not null) brush.GradientStops.Add(new GradientStop(Color.Parse(middleBottom), 0.5));
        brush.GradientStops.Add(new GradientStop(Color.Parse(bottom), 1));
        return brush;
    }

    public static void Install(Application app)
    {
        var theme = new FluentTheme();
        theme.Palettes[ThemeVariant.Dark] = new ColorPaletteResources
        {
            Accent = Color.Parse("#2F7CC8"), RegionColor = Color.Parse("#07101B"), ErrorText = Color.Parse("#F0907E"),
            BaseHigh = Color.Parse("#D3DCE6"), BaseMediumHigh = Color.Parse("#B4C2D0"), BaseMedium = Color.Parse("#90A3B7"), BaseMediumLow = Color.Parse("#5B728A"), BaseLow = Color.Parse("#27415C"),
            AltHigh = Color.Parse("#07101B"), AltMediumHigh = Color.Parse("#0A1522"), AltMedium = Color.Parse("#0A1522"), AltMediumLow = Color.Parse("#0C1A2A"), AltLow = Color.Parse("#0C1A2A"),
            ChromeHigh = Color.Parse("#3A5877"), ChromeMedium = Color.Parse("#12243A"), ChromeMediumLow = Color.Parse("#0E1D2F"), ChromeLow = Color.Parse("#0B1726"), ChromeAltLow = Color.Parse("#D3DCE6"),
            ListLow = Color.Parse("#1A3350"), ListMedium = Color.Parse("#234567"),
        };
        app.Styles.Add(theme);
        app.RequestedThemeVariant = ThemeVariant.Dark;
        void Set(string kind, string part, object plain, object over, object pressed, object disabled)
        {
            app.Resources[kind + part] = plain;
            app.Resources[kind + part + "PointerOver"] = over;
            app.Resources[kind + part + "Pressed"] = pressed;
            app.Resources[kind + part + "Disabled"] = disabled;
        }
        var off = Fade("#1B2632", "#151E28");
        Set("Button", "Background", Fade("#23405E", "#10243A", "#1A3350", "#122840"), Fade("#2F5680", "#17365A", "#264A70", "#1B3D63"), Fade("#10243A", "#1A3350"), off);
        Set("Button", "BorderBrush", Solid("#3D5F82"), Solid("#6FA6DC"), Solid("#6FA6DC"), Solid("#26333F"));
        Set("Button", "Foreground", Words, Brushes.White, Brushes.White, Solid("#6C7D8E"));
        Set("AccentButton", "Background", Fade("#5FA9E8", "#174F92", "#2F7CC8", "#1F63AE"), Fade("#86C5F7", "#1F66B6", "#4797E2", "#2C7ACB"), Fade("#174F92", "#2F7CC8"), off);
        Set("AccentButton", "BorderBrush", Solid("#7DB9EC"), Solid("#B8DFFF"), Solid("#B8DFFF"), Solid("#26333F"));
        Set("AccentButton", "Foreground", Brushes.White, Brushes.White, Brushes.White, Solid("#6C7D8E"));

        foreach (var state in new[] { "", "PointerOver", "Focused" }) app.Resources["TextControlPlaceholderForeground" + state] = Soft;
        app.Styles.Add(new Style(x => x.OfType<Button>().Class("tab"))
        {
            Setters = { new Setter(Avalonia.Controls.Primitives.TemplatedControl.FontSizeProperty, 15.0), new Setter(Layoutable.MinHeightProperty, 42.0), new Setter(Avalonia.Controls.Primitives.TemplatedControl.CornerRadiusProperty, new CornerRadius(3, 3, 0, 0)) },
        });
        foreach (var state in new[] { "", ":pointerover", ":pressed" })
            app.Styles.Add(new Style(x => (state == "" ? x.OfType<Button>().Class("tab").Class("open") : x.OfType<Button>().Class("tab").Class("open").Class(state)).Template().OfType<Avalonia.Controls.Presenters.ContentPresenter>())
            {
                Setters =
                {
                    new Setter(Avalonia.Controls.Presenters.ContentPresenter.BackgroundProperty, Fade("#D9812F", "#7A3B0C", "#B45F18", "#94490F")),
                    new Setter(Avalonia.Controls.Presenters.ContentPresenter.BorderBrushProperty, Solid("#F0A860")),
                    new Setter(Avalonia.Controls.Presenters.ContentPresenter.ForegroundProperty, Brushes.White),
                },
            });
    }

    public static TextBlock Text(string text = "", IBrush? colour = null, double size = 14, bool bold = false) =>
        new() { Text = text, TextWrapping = TextWrapping.Wrap, FontSize = size, Foreground = colour ?? Words, FontWeight = bold ? FontWeight.SemiBold : FontWeight.Normal, VerticalAlignment = VerticalAlignment.Center };
    public static TextBlock Heading(string text = "") => Text(text, Title, 17, true);
    public static Button Press(string text, Action action, bool main = false)
    {
        var button = new Button { Content = text, Padding = new Thickness(18, 8), MinHeight = 38, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(3) };
        if (main) { button.Classes.Add("accent"); button.FontWeight = FontWeight.SemiBold; }
        button.Click += (_, _) => action();
        return button;
    }
    public static WrapPanel Row(params Control[] controls)
    {
        var row = new WrapPanel { ItemSpacing = 10, LineSpacing = 8 };
        row.Children.AddRange(controls);
        return row;
    }
    public static StackPanel Column(double spacing, params Control[] controls)
    {
        var column = new StackPanel { Spacing = spacing };
        column.Children.AddRange(controls);
        return column;
    }
    public static Border Box(params Control[] controls) => new()
    {
        Background = Panel, BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(18, 14), Child = Column(10, controls),
    };
    /// <summary>Two columns that stretch, "left" and "right" in shares of the width.</summary>
    public static Grid Halves(Control left, Control right, double leftShare = 1, double rightShare = 1)
    {
        var grid = new Grid { ColumnDefinitions = [new ColumnDefinition(leftShare, GridUnitType.Star), new ColumnDefinition(14, GridUnitType.Pixel), new ColumnDefinition(rightShare, GridUnitType.Star)] };
        Grid.SetColumn(right, 2);
        grid.Children.Add(left);
        grid.Children.Add(right);
        return grid;
    }
}

/// <summary>The score of the first version: its share in blue, the other's in orange, the half marked, the margin of error in light.</summary>
public sealed class ScoreBar : Control
{
    public double Share, Margin95;
    public ScoreBar(double share, double margin) { (Share, Margin95, Height) = (share, margin, 16); }

    public override void Render(DrawingContext context)
    {
        var (w, h) = (Bounds.Width, Bounds.Height);
        context.FillRectangle(Ui.Second, new Rect(0, 3, w, h - 6));
        context.FillRectangle(Ui.First, new Rect(0, 3, w * Share, h - 6));
        var (low, high) = (Math.Max(0, Share - Margin95) * w, Math.Min(1, Share + Margin95) * w);
        context.FillRectangle(new SolidColorBrush(Colors.White, 0.35), new Rect(low, 3, high - low, h - 6));
        context.FillRectangle(Brushes.White, new Rect(w / 2 - 1, 0, 2, h));
    }
}

/// <summary>The 106 champions: the server's names, the role each is drawn for, the names shown, and their pictures.</summary>
public static class Champions
{
    public static readonly (string Name, string Role)[] All = Read();
    private static (string, string)[] Read()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("champions.txt")!;
        return new StreamReader(stream).ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(line => line.Split(' ')).Select(part => (part[0], part[1])).ToArray();
    }

    private static readonly Dictionary<string, string> Shown = new()
    {
        ["Chogath"] = "Cho'Gath", ["DrMundo"] = "Dr. Mundo", ["FiddleSticks"] = "Fiddlesticks", ["JarvanIV"] = "Jarvan IV", ["Khazix"] = "Kha'Zix", ["KogMaw"] = "Kog'Maw",
        ["Leblanc"] = "LeBlanc", ["LeeSin"] = "Lee Sin", ["MasterYi"] = "Maître Yi", ["MissFortune"] = "Miss Fortune", ["MonkeyKing"] = "Wukong", ["TwistedFate"] = "Twisted Fate", ["XinZhao"] = "Xin Zhao",
    };
    public static string Label(string name) => Shown.GetValueOrDefault(name, name);

    /// <summary>
    /// Fills the empty places of both teams as the tool draws a match: one champion of each role a side (three a side: top, jungle, and a mid or
    /// a marksman), nobody twice.
    /// </summary>
    public static List<string> Complete(IReadOnlyList<string?> picks, int side, Random random)
    {
        var used = picks.Where(p => p is not null).ToHashSet();
        var roster = new List<string>();
        for (var team = 0; team < 2; team++)
        {
            var own = picks.Skip(team * side).Take(side).ToList();
            var roles = side == 5 ? new List<string> { "top", "jungle", "mid", "adc", "support" } : ["top", "jungle", random.Next(2) == 0 ? "mid" : "adc"];
            foreach (var pick in own.Where(p => p is not null)) roles.Remove(All.First(c => c.Name == pick).Role);
            foreach (var pick in own)
            {
                var name = pick;
                if (name is null)
                {
                    var free = All.Where(c => c.Role == roles[0] && !used.Contains(c.Name)).ToList();
                    roles.RemoveAt(0);
                    name = free[random.Next(free.Count)].Name;
                    used.Add(name);
                }
                roster.Add(name);
            }
        }
        return roster;
    }

    private static readonly Dictionary<string, string> Files = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, Bitmap?> Loaded = new();
    private static string _layout = "";

    /// <summary>The pictures of the client beside the game folder that reglages.json names; without them the names alone are shown.</summary>
    public static void Find(Settings set)
    {
        if (set.WatchClient.Length > 0) Find(System.IO.Path.GetFullPath(System.IO.Path.Combine(set.Resolve(set.WatchClient), "..", "air")));
    }

    /// <summary>The same from an AIR client; what was looked for before and not found is looked for again.</summary>
    public static void Find(string air)
    {
        var assets = System.IO.Path.Combine(air, "assets");
        Files.Clear();
        Loaded.Clear();
        _layout = System.IO.Path.Combine(assets, "storeImages", "layout");
        var folder = System.IO.Path.Combine(assets, "images", "champions");
        if (!Directory.Exists(folder)) return;
        foreach (var file in Directory.EnumerateFiles(folder)) Files[System.IO.Path.GetFileName(file)] = file;
    }

    private static Bitmap? Load(string key, string? file, int width)
    {
        if (Loaded.TryGetValue(key, out var known)) return known;
        Bitmap? bitmap = null;
        try
        {
            if (file is not null && File.Exists(file)) { using var stream = File.OpenRead(file); bitmap = Bitmap.DecodeToWidth(stream, width); }
        }
        catch (Exception) { }   // a picture that cannot be read is a picture that is not there
        return Loaded[key] = bitmap;
    }
    private static Bitmap? Square(string name) => Load(name, Files.GetValueOrDefault(name + "_Square_0.png"), 120);
    public static Bitmap? Splash(string name) => Load(name + "*", Files.GetValueOrDefault(name + "_Splash_0.jpg"), 1215);
    public static Bitmap? Backdrop() => Load("*", System.IO.Path.Combine(_layout, "home_bg.jpg"), 1266);

    /// <summary>A framed portrait; null: a place left to chance.</summary>
    public static Control Portrait(string? name, double size, IBrush? edge = null)
    {
        Control inside = name is not null && Square(name) is { } picture
            ? new Image { Source = picture, Stretch = Stretch.UniformToFill }
            : new TextBlock { Text = name is null ? "?" : Label(name)[..Math.Min(2, Label(name).Length)], FontSize = size * 0.4, Foreground = Ui.Soft, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        RenderOptions.SetBitmapInterpolationMode(inside, BitmapInterpolationMode.HighQuality);
        var frame = new Border { Width = size, Height = size, Background = Ui.Dark, BorderBrush = edge ?? Ui.Edge, BorderThickness = new Thickness(size >= 40 ? 2 : 1), Child = inside };
        if (name is not null) ToolTip.SetTip(frame, Label(name));
        return frame;
    }
}
