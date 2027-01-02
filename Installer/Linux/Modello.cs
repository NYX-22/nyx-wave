// NYX Wave Installer - GNU GPL v2 o successiva.
using NYXWave.Engine;

namespace NYXWave;

/// <summary>Quello che cambia da un modello di iPod all'altro. Il resto della finestra è in comune.</summary>
static class Model
{
    public const string Name = "iPod Video", BackupFolder = "iPod backups";
    public static string WorksWith => L.T("Funziona con gli iPod Video di quinta generazione.", "Works with the 5th generation iPod Video.");
    public static string OpenApple => L.T("Per aprire il sistema Apple: a iPod spento, tieni premuto il tasto centrale e sposta Hold. Poi rimetti Hold a posto.", "To open Apple's system: with the iPod off, hold the centre button and slide Hold. Then slide Hold back.");
}
