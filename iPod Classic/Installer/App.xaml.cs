using System.Windows;

namespace NYXWave;

public partial class App : Application
{
    Mutex? _one;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _one = new Mutex(true, "NYXWaveInstallerClassic", out bool first);
        if (!first) { Shutdown(); return; }     // due copie insieme scriverebbero sullo stesso iPod
#if DEBUG
        if (e.Args.Length == 3) Engine.L.Italian = e.Args[2] == "it";
#endif
        var w = new MainWindow();
#if DEBUG
        if (e.Args is ["--schermate", var dir, _]) { w.SaveScreens(dir); return; }
#endif
        w.Show();
    }
}
