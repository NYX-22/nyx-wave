// NYX Wave Installer - GNU GPL v2 o successiva.
// La finestra gira come utente normale. Questo servizio, avviato con pkexec, è l'unica parte con i permessi
// di amministratore: riceve un comando per riga e risponde con righe JSON.

using System.Text.Json;
using NYXWave.Engine;

namespace NYXWave;

public static class Service
{
    public const string Argument = "--servizio";

    /// <summary>args: --servizio cartella-delle-copie</summary>
    public static async Task<int> Run(string backups, byte[] package, byte[] bootloader)
    {
        var output = Console.Out;
        // Se la finestra si chiude a metà lavoro la risposta si perde, ma il lavoro sull'iPod deve finire.
        void Send(Reply r) { try { lock (output) { output.WriteLine(JsonSerializer.Serialize(r)); output.Flush(); } } catch (IOException) { } }
        var installer = new Installer(package, bootloader, backups);
        var progress = new Direct(s => Send(new("progress", s.Text, s.Fraction)));
        IpodInfo? ipod = null;
        Send(new("ready"));
        while (await Console.In.ReadLineAsync() is { } line)
        {
            try
            {
                var q = JsonSerializer.Deserialize<Request>(line) ?? throw new IOException("Comando vuoto");
                L.Italian = q.Italian;
                IpodInfo Known() => ipod ?? throw new IpodException(L.T("L'iPod è stato scollegato. Ricollegalo e riprova.", "The iPod was unplugged. Plug it back in and try again."));
                switch (q.Command)
                {
                    case "find":
                        ipod = Installer.Find(Disks.External());
                        if (ipod is { State: IpodState.Ready, Root: null })     // serve vedere i file per sapere cosa è installato
                        {
                            await Volumes.WaitForRoot(ipod.Disk.Number);
                            ipod = Installer.Find(Disks.External());
                        }
                        Send(new("done", Ipod: ipod));
                        break;
                    case "install": await installer.Install(Known(), q.Erase, progress); Send(new("done")); break;
                    case "remove": await installer.Remove(Known(), progress); Send(new("done")); break;
                    case "restore": installer.Restore(Known(), q.File!, progress); Send(new("done")); break;
                    case "eject": Send(new(Volumes.Eject(Known().Disk.Number) ? "done" : "busy")); break;
                    default: throw new IOException("Comando sconosciuto");
                }
            }
            catch (Exception e) { Send(new("error", e is IpodException ? e.Message : e.InnerException?.Message ?? e.Message, Friendly: e is IpodException)); }
            finally { GiveBack(backups); }
        }
        Volumes.Release();
        return 0;
    }

    /// <summary>Le copie di sicurezza devono appartenere alla persona, non all'amministratore.</summary>
    static void GiveBack(string dir)
    {
        if (!uint.TryParse(Environment.GetEnvironmentVariable("PKEXEC_UID") ?? Environment.GetEnvironmentVariable("SUDO_UID"), out uint uid) || !Directory.Exists(dir)) return;
        try { foreach (var f in Directory.GetFiles(dir)) Native.Chown(f, uid, uint.MaxValue); Native.Chown(dir, uid, uint.MaxValue); Native.Chown(Path.GetDirectoryName(dir)!, uid, uint.MaxValue); }
        catch (IOException) { }
    }

    sealed class Direct(Action<Step> a) : IProgress<Step> { public void Report(Step s) => a(s); }
}
