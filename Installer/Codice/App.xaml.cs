using System.Windows;

namespace NYXWave;

public partial class App : Application
{
    Mutex? _one;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _one = new Mutex(true, "NYXWaveInstaller", out bool first);
        if (!first) { Shutdown(); return; }     // due copie insieme scriverebbero sullo stesso iPod
        var w = new MainWindow();
#if DEBUG
        if (e.Args is ["--schermate", var dir]) { w.SaveScreens(dir); return; }
#endif
        w.Show();
    }
}
