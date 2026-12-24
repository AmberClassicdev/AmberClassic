using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;

namespace PartiesRobots;

public sealed class App : Application
{
    public override void Initialize() => Styles.Add(new FluentTheme());

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop) desktop.MainWindow = new MainWindow(Program.Folder, Program.Tab);
        base.OnFrameworkInitializationCompleted();
    }
}

public static class Program
{
    public static string Folder = AppContext.BaseDirectory;
    public static int Tab;

    /// <summary>Numbers on screen with a decimal comma. Files and the tool's arguments are read and written with InvariantCulture.</summary>
    public static readonly System.Globalization.CultureInfo French = Comma();
    private static System.Globalization.CultureInfo Comma()
    {
        var culture = (System.Globalization.CultureInfo)System.Globalization.CultureInfo.InvariantCulture.Clone();
        culture.NumberFormat.NumberDecimalSeparator = ",";
        return culture;
    }

    /// <summary>PartiesRobots [folder of reglages.json] [--onglet n]</summary>
    [STAThread]
    public static int Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = French;
        for (var i = 0; i < args.Length; i++)
            if (args[i] == "--onglet" && i + 1 < args.Length) Tab = int.Parse(args[++i]);
            // Asked of a downloaded version before it replaces this one: it must get this far and load its window's library.
            else if (args[i] == "--verifier") return typeof(Avalonia.Controls.Window).Assembly.GetTypes().Length > 0 ? 0 : 1;
            else Folder = Path.GetFullPath(args[i]);
        var code = AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont().LogToTrace().StartWithClassicDesktopLifetime(args);
        Update.ApplySoftware(Folder, Environment.ProcessPath);
        return code;
    }
}
