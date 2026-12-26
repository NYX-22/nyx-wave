// NYX Wave Installer - GNU GPL v2 o successiva.

using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

using System.IO;

namespace NYXWave.Engine;

public enum IpodState
{
    Ready,          // si può installare subito
    NeedsFormat,    // prima va formattato per Windows
    Unsupported     // si riconosce, ma NYX Wave non ci va
}

public enum Installed { Nothing, OtherRockbox, NyxWave }

public sealed class IpodInfo
{
    public required UsbDisk Disk { get; init; }
    public required IpodState State { get; init; }
    public DataFormat Format { get; init; }
    public Installed Installed { get; init; }
    public bool HasBootloader { get; init; }
    public string? Root { get; init; }
    public string Problem { get; init; } = "";
    public string Capacity => $"{Disk.Size / 1e9:0} GB";
}

public sealed record Step(string Text, double Fraction);

/// <summary>Tutte le operazioni sull'iPod, nell'ordine giusto.</summary>
public sealed class Installer(byte[] package, byte[] bootloaderFile, string backupFolder)
{
    const string Folder = ".rockbox";
    const long NeededBytes = 40L * 1024 * 1024;

    /// <summary>Cerca l'iPod tra i dischi esterni. Non scrive nulla.</summary>
    public static IpodInfo? Find(IReadOnlyList<UsbDisk> disks)
    {
        IpodInfo? fallback = null;
        foreach (var d in disks)
        {
            IpodInfo? info;
            try { info = Analyse(d); }
            catch (IOException) when (!d.LooksApple) { continue; }
            catch (IOException e) { info = Bad(d, "Non riesco a leggere l'iPod. Scollegalo, ricollegalo e riprova. (" + e.Message + ")"); }
            if (info is { State: not IpodState.Unsupported }) return info;
            fallback ??= info;
        }
        return fallback;
    }

    static IpodInfo Bad(UsbDisk d, string why) => new() { Disk = d, State = IpodState.Unsupported, Problem = why };

    static IpodInfo? Analyse(UsbDisk d)
    {
        using var disk = new PhysicalDisk(d.Number, write: false);
        var layout = IpodLayout.TryRead(disk);
        var fw = layout == null ? null : Firmware.Peek(disk, layout);
        if (layout == null || fw == null)
            return d.LooksApple ? Bad(d, "Su questo iPod manca il sistema originale Apple. Ripristinalo con iTunes su Windows, poi torna qui.") : null;
        if (fw.Value.Version != Firmware.VideoVersion)
            return Bad(d, "NYX Wave funziona solo sugli iPod Video di quinta generazione (30, 60 e 80 GB). Questo è un altro modello.");

        if (layout.Format != DataFormat.Fat32)
        {
            if (!Fat32.CanFormat(layout))
                return Bad(d, "Questo iPod non è formattato per Windows e il programma non può convertirlo. Ripristinalo con iTunes su Windows, poi torna qui.");
            return new IpodInfo { Disk = d, State = IpodState.NeedsFormat, Format = layout.Format, HasBootloader = fw.Value.HasBootloader };
        }
        var root = Volumes.OnDisk(d.Number).Select(v => v.Root).FirstOrDefault(r => r != null);
        return new IpodInfo
        {
            Disk = d, State = IpodState.Ready, Format = layout.Format, HasBootloader = fw.Value.HasBootloader, Root = root,
            Installed = root == null ? Installed.Nothing : WhatIsInstalled(root)
        };
    }

    public static Installed WhatIsInstalled(string root)
    {
        var dir = Path.Combine(root, Folder);
        if (!Directory.Exists(dir)) return Installed.Nothing;
        return File.Exists(Path.Combine(dir, "themes", "NYX-Scuro.cfg")) ? Installed.NyxWave : Installed.OtherRockbox;
    }

    /// <summary>Installa o aggiorna. eraseMusic deve essere vero solo se la persona ha accettato di perdere la musica.</summary>
    public async Task Install(IpodInfo ipod, bool eraseMusic, IProgress<Step> progress)
    {
        var boot = Firmware.UnpackBootloader(bootloaderFile);
        if (ipod.State == IpodState.Unsupported) throw new IpodException(ipod.Problem);

        progress.Report(new("Controllo l'iPod", 0));
        IpodLayout layout;
        using (var disk = OpenSame(ipod, write: false))
        {
            layout = IpodLayout.TryRead(disk) ?? throw new IpodException("Non riconosco più l'iPod. Ricollegalo e riprova.");
            var fw = Firmware.Read(disk, layout, Part(progress, "Faccio una copia di sicurezza", 0, 0.25));
            fw.AddBootloader(boot);     // prova a vuoto: se non ci sta, ci si ferma prima di toccare l'iPod
            SaveBackup(ipod, fw.Original);
        }

        if (layout.Format != DataFormat.Fat32)
        {
            if (!eraseMusic) throw new IpodException("Per formattare l'iPod serve la tua conferma.");
            progress.Report(new("Formatto l'iPod per Windows", 0.25));
            using (Volumes.LockAll(ipod.Disk.Number))
            using (var disk = OpenSame(ipod, write: true))
            {
                Fat32.Format(disk, layout, (uint)Random.Shared.NextInt64(1, uint.MaxValue), Part(progress, "Formatto l'iPod per Windows", 0.25, 0.4), disk.SectorsPerTrack, disk.Heads);
                disk.Refresh();
            }
        }

        progress.Report(new("Aspetto che Windows mostri l'iPod", 0.4));
        var root = await Volumes.WaitForRoot(ipod.Disk.Number);
        if (layout.Format != DataFormat.Fat32) try { new DriveInfo(root).VolumeLabel = "IPOD"; } catch (IOException) { }

        progress.Report(new("Copio NYX Wave", 0.45));
        CopyFiles(package, root, Part(progress, "Copio NYX Wave", 0.45, 0.75));

        progress.Report(new("Installo il bootloader", 0.75));
        ChangeFirmware(ipod, fw => fw.AddBootloader(boot), Part(progress, "Installo il bootloader", 0.75, 1));
        progress.Report(new("Fatto", 1));
    }

    /// <summary>Toglie NYX Wave e lascia l'iPod com'era in origine. La musica resta.</summary>
    public async Task Remove(IpodInfo ipod, IProgress<Step> progress)
    {
        using (var disk = OpenSame(ipod, write: false))
        {
            var layout = IpodLayout.TryRead(disk) ?? throw new IpodException("Non riconosco più l'iPod. Ricollegalo e riprova.");
            SaveBackup(ipod, Firmware.Read(disk, layout, Part(progress, "Faccio una copia di sicurezza", 0, 0.4)).Original);
        }
        ChangeFirmware(ipod, fw => fw.RemoveBootloader(), Part(progress, "Rimetto l'avvio originale Apple", 0.4, 0.8));
        var root = await Volumes.WaitForRoot(ipod.Disk.Number);
        if (WhatIsInstalled(root) == Installed.NyxWave)
        {
            progress.Report(new("Tolgo i file di NYX Wave", 0.8));
            Directory.Delete(Path.Combine(root, Folder), true);
        }
        progress.Report(new("Fatto", 1));
    }

    /// <summary>Rimette sull'iPod una copia di sicurezza della partizione di sistema.</summary>
    public void Restore(IpodInfo ipod, string backupFile, IProgress<Step> progress)
    {
        progress.Report(new("Leggo la copia", 0));
        byte[] data;
        try
        {
            using var gz = new GZipStream(File.OpenRead(backupFile), CompressionMode.Decompress);
            using var ms = new MemoryStream();
            gz.CopyTo(ms);
            data = ms.ToArray();
        }
        catch (InvalidDataException e) { throw new IpodException("Questo file non è una copia fatta da NYX Wave.", e); }
        ChangeFirmware(ipod, fw => fw.Replace(data), Part(progress, "Ripristino la copia", 0.1, 1));
        progress.Report(new("Fatto", 1));
    }

    static void ChangeFirmware(IpodInfo ipod, Action<Firmware> change, IProgress<double> progress)
    {
        using var disk = OpenSame(ipod, write: true);
        var layout = IpodLayout.TryRead(disk) ?? throw new IpodException("Non riconosco più l'iPod. Ricollegalo e riprova.");
        var fw = Firmware.Read(disk, layout);
        change(fw);
        fw.Write(disk, layout, progress);
    }

    /// <summary>Riapre il disco solo se è ancora lo stesso di prima: il numero potrebbe essere passato a un altro.</summary>
    static PhysicalDisk OpenSame(IpodInfo ipod, bool write)
    {
        if (!Disks.External().Contains(ipod.Disk)) throw new IpodException("L'iPod è stato scollegato. Ricollegalo e riprova.");
        return new PhysicalDisk(ipod.Disk.Number, write);
    }

    void SaveBackup(IpodInfo ipod, byte[] data)
    {
        Directory.CreateDirectory(backupFolder);
        string name = Path.Combine(backupFolder, $"iPod {DateTime.Now:yyyy-MM-dd HH.mm.ss}");
        string tmp = name + ".tmp";
        using (var gz = new GZipStream(File.Create(tmp), CompressionLevel.Fastest)) gz.Write(data);
        using (var gz = new GZipStream(File.OpenRead(tmp), CompressionMode.Decompress))
            if (!SHA256.HashData(gz).AsSpan().SequenceEqual(SHA256.HashData(data))) throw new IpodException("La copia di sicurezza non è venuta bene: non tocco l'iPod.");
        File.Move(tmp, name + ".nyxbackup", true);
        File.WriteAllText(name + ".json", JsonSerializer.Serialize(new { ipod.Disk.Product, ipod.Disk.Serial, ipod.Disk.Size, Date = DateTime.Now }));
    }

    /// <summary>
    /// Copia i file. Un NYX Wave già presente viene aggiornato tenendo impostazioni e libreria;
    /// un altro Rockbox viene messo da parte con un nuovo nome.
    /// </summary>
    public static void CopyFiles(byte[] package, string root, IProgress<double>? progress = null)
    {
        string final = Path.Combine(root, Folder), fresh = Path.Combine(root, ".rockbox-nuovo");
        if (new DriveInfo(root).AvailableFreeSpace < NeededBytes) throw new IpodException("Sull'iPod non c'è abbastanza spazio: servono 40 MB liberi.");
        var installed = WhatIsInstalled(root);
        if (Directory.Exists(fresh)) Directory.Delete(fresh, true);
        string target = installed == Installed.NyxWave ? final : fresh;

        using (var zip = new ZipArchive(new MemoryStream(package), ZipArchiveMode.Read))
        {
            var files = zip.Entries.Where(e => !e.FullName.EndsWith('/')).ToList();
            for (int i = 0; i < files.Count; i++)
            {
                if (!files[i].FullName.StartsWith(Folder + "/", StringComparison.Ordinal)) throw new IpodException("Il pacchetto NYX Wave non è valido.");
                string path = Path.GetFullPath(Path.Combine(target, files[i].FullName[(Folder.Length + 1)..]));
                if (!path.StartsWith(Path.GetFullPath(target) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new IpodException("Il pacchetto NYX Wave non è valido.");
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                using var ms = new MemoryStream();
                using (var s = files[i].Open()) s.CopyTo(ms);
                var data = ms.ToArray();
                using (var f = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 65536, FileOptions.WriteThrough)) f.Write(data);
                if (!File.ReadAllBytes(path).AsSpan().SequenceEqual(data)) throw new IpodException("Un file non è stato copiato bene sull'iPod. Riprova.");
                progress?.Report((i + 1) / (double)files.Count);
            }
        }
        if (target == final) return;
        if (Directory.Exists(final))
        {
            string old = Path.Combine(root, ".rockbox-prima");
            for (int n = 2; Directory.Exists(old); n++) old = Path.Combine(root, $".rockbox-prima-{n}");
            Directory.Move(final, old);
        }
        Directory.Move(fresh, final);
    }

    static IProgress<double> Part(IProgress<Step> p, string text, double from, double to) => new Direct(f => p.Report(new(text, from + (to - from) * f)));

    sealed class Direct(Action<double> a) : IProgress<double> { public void Report(double v) => a(v); }
}
