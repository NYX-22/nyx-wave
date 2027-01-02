// NYX Wave Installer per iPod Classic - GNU GPL v2 o successiva.
using System.Reflection;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using NYXWave.Engine;

namespace NYXWave;

static class Program
{
    static FileStream? _one;

    [STAThread]
    public static int Main(string[] args)
    {
        L.Italian = new[] { "LC_ALL", "LC_MESSAGES", "LANG" }.Select(Environment.GetEnvironmentVariable).FirstOrDefault(v => !string.IsNullOrEmpty(v))?.StartsWith("it") == true;
#if DEBUG
        if (int.TryParse(Environment.GetEnvironmentVariable("NYXWAVE_DISCO_DI_PROVA"), out int test)) Disks.TestDisk = test;
#endif
        if (args is [Service.Argument, ..]) return Service.Run(Load("pacchetto"), Load("installa"), Load("togli")).GetAwaiter().GetResult();

        string dir = Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR") is { Length: > 0 } d && Directory.Exists(d) ? d : Path.GetTempPath();
        try { _one = new FileStream(Path.Combine(dir, $"nyx-wave-installer-{Native.User()}.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
        catch (IOException) { Console.Error.WriteLine(L.T("NYX Wave Installer è già aperto.", "NYX Wave Installer is already open.")); return 1; }     // due copie insieme scriverebbero sullo stesso iPod

        return AppBuilder.Configure<App>().UseX11().UseSkia().WithInterFont().StartWithClassicDesktopLifetime(args);
    }

    static byte[] Load(string name)
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)!;
        using var m = new MemoryStream();
        s.CopyTo(m);
        return m.ToArray();
    }
}

public class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d)
        {
            var w = new MainWindow();
            d.MainWindow = w;
#if DEBUG
            if (d.Args is ["--schermate", var dir, var lang]) { L.Italian = lang == "it"; w.Opened += (_, _) => w.SaveScreens(dir, d); }
#endif
        }
        base.OnFrameworkInitializationCompleted();
    }
}
