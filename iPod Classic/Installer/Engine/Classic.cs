// NYX Wave Installer - GNU GPL v2 o successiva.

using System.IO;

namespace NYXWave.Engine;

/// <summary>Le operazioni sull'iPod Classic. I file si copiano in modalità disco, il bootloader si scrive in modalità DFU.</summary>
public static class Classic
{
    /// <summary>Cerca un iPod Classic che si presenta come disco. Non scrive nulla.</summary>
    public static IpodInfo? Find(IReadOnlyList<UsbDisk> disks)
    {
        var numbers = AppleUsb.ClassicDisks();
        if (Disks.TestDisk >= 0) numbers.Add(Disks.TestDisk);
        if (disks.FirstOrDefault(d => numbers.Contains(d.Number)) is { } disk) return Analyse(disk);
        // un altro iPod: meglio dirlo che restare in attesa
        return disks.FirstOrDefault(d => d.LooksApple) is { } other
            ? Bad(other, L.T("Questo installer è solo per l'iPod Classic (6ª, 6,5 e 7ª generazione: 80, 120 e 160 GB). Per l'iPod Video c'è l'altro installer.", "This installer is only for the iPod Classic (6th, 6.5 and 7th generation: 80, 120 and 160 GB). The iPod Video has its own installer.")) : null;
    }

    static IpodInfo Bad(UsbDisk d, string why) => new() { Disk = d, State = IpodState.Unsupported, Problem = why };

    static IpodInfo Analyse(UsbDisk d)
    {
        var volumes = Volumes.OnDisk(d.Number);
        bool other = false;
        foreach (string root in volumes.Select(v => v.Root).OfType<string>())
            try
            {
                var info = new DriveInfo(root);
                if (info is { IsReady: true, DriveFormat: "FAT32" or "vfat" or "msdos" })
                    return new IpodInfo { Disk = d, State = IpodState.Ready, Root = root, Installed = Installer.WhatIsInstalled(root) };
                other |= info.IsReady;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        if (!OperatingSystem.IsWindows())
            return Bad(d, L.T("Non riesco a leggere la memoria di questo iPod: forse è formattato per Mac. Ripristinalo con iTunes su Windows (cancella la musica), poi torna qui.", "This iPod's storage can't be read: it may be formatted for Mac. Restore it with iTunes on Windows (this erases the music), then come back here."));
        return Bad(d, other || volumes.Count == 0 || volumes.Any(v => v.Root != null)
            ? L.T("Windows non riesce a leggere la memoria di questo iPod: forse è formattato per Mac. Ripristinalo con iTunes su Windows (cancella la musica), poi torna qui.", "Windows can't read this iPod's storage: it may be formatted for Mac. Restore it with iTunes on Windows (this erases the music), then come back here.")
            : L.T("Windows non ha ancora dato una lettera alla memoria dell'iPod. Aspetta qualche secondo e riprova.", "Windows hasn't given the iPod's storage a drive letter yet. Wait a few seconds and try again."));
    }

    static string RootOf(IpodInfo ipod)
    {
        // il numero del disco potrebbe essere passato a un altro: si ricontrolla prima di scrivere
        var now = Disks.External();
        if (ipod.State != IpodState.Ready || !now.Contains(ipod.Disk) || Find(now) is not { State: IpodState.Ready } same || same.Disk != ipod.Disk)
            throw new IpodException(L.T("L'iPod è stato scollegato. Ricollegalo e riprova.", "The iPod was unplugged. Plug it back in and try again."));
        return same.Root!;
    }

    public static void CopyFiles(IpodInfo ipod, byte[] package, IProgress<Step> progress)
    {
        string text = L.T("Copio NYX Wave", "Copying NYX Wave"), root = RootOf(ipod);
        progress.Report(new(text, 0));
        Installer.CopyFiles(package, root, new Direct(f => progress.Report(new(text, f))));
    }

    public static void RemoveFiles(IpodInfo ipod, IProgress<Step> progress)
    {
        progress.Report(new(L.T("Tolgo i file di NYX Wave", "Removing NYX Wave's files"), 0.2));
        string root = RootOf(ipod);
        if (Installer.WhatIsInstalled(root) == Installed.NyxWave) Directory.Delete(Path.Combine(root, ".rockbox"), true);
        progress.Report(new(L.T("Fatto", "Done"), 1));
    }

    /// <summary>Manda all'iPod in DFU il programma che mette o toglie il bootloader. È l'iPod a scrivere e a dire com'è andata, con i suoni.</summary>
    public static void SendBoot(byte[] image, bool install, IProgress<Step> progress)
    {
        string text = install ? L.T("Installo il bootloader", "Installing the bootloader") : L.T("Rimetto l'avvio originale Apple", "Restoring Apple's startup");
        progress.Report(new(text, 0));
        try
        {
            using (var pipe = DfuDevice.Open()) Dfu.Send(pipe, image, new Direct(f => progress.Report(new(text, 0.7 * f))));
        }
        catch (IOException e) { throw new IpodException(L.T("Il collegamento con l'iPod si è interrotto prima della fine. Il bootloader non è stato toccato: riprova. (", "The connection with the iPod stopped before the end. The bootloader wasn't touched: try again. (") + e.Message + ")", e); }

        // l'iPod suona, scrive e si riavvia: almeno due secondi, di solito meno di dieci
        for (int i = 0; i < 50; i++)
        {
            progress.Report(new(text, 0.7 + 0.3 * Math.Min(1, i / 50.0)));
            Thread.Sleep(200);
            if (i > 20 && DfuDevice.Look() == null && AppleUsb.Present(AppleUsb.Classic).Count > 0) break;
        }
        progress.Report(new(text, 1));
    }

    sealed class Direct(Action<double> a) : IProgress<double> { public void Report(double v) => a(v); }
}
