// NYX Wave Installer - GNU GPL v2 o successiva.
// La finestra gira come utente normale. Questo servizio, avviato con pkexec, è l'unica parte con i permessi
// di amministratore: riceve un comando per riga e risponde con righe JSON.

using System.Diagnostics;
using System.Text.Json;
using NYXWave.Engine;

namespace NYXWave;

public sealed record Request(string Command, bool Italian, bool Erase = false, string? File = null);
public sealed record Reply(string Kind, string Text = "", double Fraction = 0, IpodInfo? Ipod = null, bool Friendly = false);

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

/// <summary>Il servizio visto dalla finestra.</summary>
public sealed class ServiceClient(string backups) : IDisposable
{
    Process? _p;

    public bool Running => _p is { HasExited: false };

    /// <summary>Chiede la password e avvia il servizio.</summary>
    public async Task Start()
    {
        if (Running) return;
        _p?.Dispose();
        string me = Environment.ProcessPath!;
        bool root = Native.User() == 0;
        var i = new ProcessStartInfo(root ? me : "pkexec") { RedirectStandardInput = true, RedirectStandardOutput = true };
        if (!root) i.ArgumentList.Add(me);
        i.ArgumentList.Add(Service.Argument);
        i.ArgumentList.Add(backups);
        try { _p = Process.Start(i)!; }
        catch (System.ComponentModel.Win32Exception) { throw new IpodException(L.T("Su questo computer manca \"pkexec\", che serve per chiedere la password. Apri il programma dal terminale con sudo.", "\"pkexec\", needed to ask for your password, is missing on this computer. Open the program from a terminal with sudo.")); }
        if (await _p.StandardOutput.ReadLineAsync() == null)
            throw new IpodException(L.T("Senza la password di amministratore non posso leggere l'iPod. Premi Riprova per inserirla.", "The iPod can't be read without the administrator password. Press Try again to enter it."));
    }

    /// <summary>Manda un comando e aspetta la fine. Restituisce la risposta "done" o "busy".</summary>
    public async Task<Reply> Ask(Request q, IProgress<Step>? progress = null)
    {
        await Start();
        await _p!.StandardInput.WriteLineAsync(JsonSerializer.Serialize(q));
        await _p.StandardInput.FlushAsync();
        while (await _p.StandardOutput.ReadLineAsync() is { } line)
        {
            var r = JsonSerializer.Deserialize<Reply>(line)!;
            if (r.Kind == "progress") progress?.Report(new(r.Text, r.Fraction));
            else if (r.Kind == "error") throw r.Friendly ? new IpodException(r.Text) : new IOException(r.Text);
            else return r;
        }
        throw new IOException(L.T("Il servizio si è chiuso all'improvviso", "The service closed unexpectedly"));
    }

    public void Dispose() { try { _p?.StandardInput.Close(); } catch (IOException) { } _p?.Dispose(); }
}
