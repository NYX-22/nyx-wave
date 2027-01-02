// NYX Wave Installer per iPod Classic - GNU GPL v2 o successiva.
// L'unica parte con i permessi di amministratore: riceve un comando per riga e risponde con righe JSON.

using System.Text.Json;
using NYXWave.Engine;

namespace NYXWave;

public static class Service
{
    public const string Argument = "--servizio";

    public static async Task<int> Run(byte[] package, byte[] install, byte[] remove)
    {
        var output = Console.Out;
        // Se la finestra si chiude a metà lavoro la risposta si perde, ma il lavoro sull'iPod deve finire.
        void Send(Reply r) { try { lock (output) { output.WriteLine(JsonSerializer.Serialize(r)); output.Flush(); } } catch (IOException) { } }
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
                    case "find": ipod = await Find(); Send(new("done", Ipod: ipod)); break;
                    case "install": Classic.CopyFiles(Known(), package, progress); Native.SyncAll(); Send(new("done")); break;
                    case "remove": Classic.RemoveFiles(Known(), progress); Native.SyncAll(); Send(new("done")); break;
                    case "eject": Send(new(Volumes.Eject(Known().Disk.Number) ? "done" : "busy")); break;
                    case "boot-install": Classic.SendBoot(install, true, progress); Send(new("done")); break;
                    case "boot-remove": Classic.SendBoot(remove, false, progress); Send(new("done")); break;
                    default: throw new IOException("Comando sconosciuto");
                }
            }
            catch (Exception e) { Send(new("error", e is IpodException ? e.Message : e.InnerException?.Message ?? e.Message, Friendly: e is IpodException)); }
        }
        Volumes.Release();
        return 0;
    }

    static async Task<IpodInfo?> Find()
    {
        var disks = Disks.External();
        var ipods = AppleUsb.ClassicDisks();
        if (disks.FirstOrDefault(d => ipods.Contains(d.Number) || d.Number == Disks.TestDisk) is { } disk)
        {
            // serve vedere i file: se il computer non ha montato l'iPod, lo monta questo programma
            var volumes = Volumes.OnDisk(disk.Number);
            if (volumes.All(v => v.Root == null) || volumes.Any(v => v is { ReadOnly: true, Root: { } r } && new DriveInfo(r).DriveFormat is "vfat" or "msdos"))
                try { using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10)); await Volumes.WaitForRoot(disk.Number, limit.Token); }
                catch (OperationCanceledException) { }      // non è FAT32: lo dice Classic.Find
        }
        return Classic.Find(disks);
    }

    sealed class Direct(Action<Step> a) : IProgress<Step> { public void Report(Step s) => a(s); }
}
