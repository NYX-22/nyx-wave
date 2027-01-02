// NYX Wave Installer - GNU GPL v2 o successiva.
using NYXWave.Engine;

namespace NYXWave;

/// <summary>Quello che cambia da un modello di iPod all'altro. Il resto della finestra è in comune.</summary>
static class Model
{
    public const string Name = "iPod mini", BackupFolder = "iPod mini backups";
    public static string WorksWith => L.T("Per iPod mini di prima generazione (4 GB).", "For the 1st generation iPod mini (4 GB).");
    public static string OpenApple => L.T("Per aprire il sistema Apple: tieni premuto Menu mentre l'iPod si accende.", "To open Apple's system: hold Menu while the iPod starts up.");
}
