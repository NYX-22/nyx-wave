// NYX Wave Installer - GNU GPL v2 o successiva.
// La parte della finestra che avvia il servizio con i permessi di amministratore e gli parla.

using System.Diagnostics;
using System.Text.Json;
using NYXWave.Engine;

namespace NYXWave;

public sealed record Request(string Command, bool Italian, bool Erase = false, string? File = null);
public sealed record Reply(string Kind, string Text = "", double Fraction = 0, IpodInfo? Ipod = null, bool Friendly = false);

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
