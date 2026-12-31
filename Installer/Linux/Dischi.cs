// NYX Wave Installer - GNU GPL v2 o successiva.
// Le stesse classi di Engine/Windows.cs, scritte per Linux.

using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace NYXWave.Engine;

/// <summary>Chiamate a Linux per dischi e volumi.</summary>
static unsafe class Native
{
    public const int ReadOnly = 0, ReadWrite = 2, Exclusive = 0x80, NonBlock = 0x800, Sync = 0x101000, CloseOnExec = 0x80000;
    public static readonly int Direct = RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? 0x10000 : 0x4000;
    public const nuint RereadPartitions = 0x125F, FlushBuffers = 0x1261, ScsiIo = 0x2285;
    public const int Busy = 16, NoPermission = 13, NotPermitted = 1;

    [DllImport("libc", EntryPoint = "open", SetLastError = true)] public static extern int Open([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags);
    [DllImport("libc", EntryPoint = "close")] public static extern int Close(int fd);
    [DllImport("libc", EntryPoint = "pread64", SetLastError = true)] public static extern nint Read(int fd, void* buf, nint count, long offset);
    [DllImport("libc", EntryPoint = "pwrite64", SetLastError = true)] public static extern nint Write(int fd, void* buf, nint count, long offset);
    [DllImport("libc", EntryPoint = "ioctl", SetLastError = true)] public static extern int Control(int fd, nuint code, void* arg);
    public static bool Simple(int fd, nuint code) => Control(fd, code, null) == 0;
    [DllImport("libc", EntryPoint = "mount", SetLastError = true)]
    public static extern int Mount([MarshalAs(UnmanagedType.LPUTF8Str)] string dev, [MarshalAs(UnmanagedType.LPUTF8Str)] string dir, [MarshalAs(UnmanagedType.LPUTF8Str)] string type, nuint flags, [MarshalAs(UnmanagedType.LPUTF8Str)] string options);
    [DllImport("libc", EntryPoint = "umount2", SetLastError = true)] public static extern int Unmount([MarshalAs(UnmanagedType.LPUTF8Str)] string dir, int flags);
    [DllImport("libc", EntryPoint = "sync")] public static extern void SyncAll();
    [DllImport("libc", EntryPoint = "geteuid")] public static extern uint User();
    [DllImport("libc", EntryPoint = "chown", SetLastError = true)] public static extern int Chown([MarshalAs(UnmanagedType.LPUTF8Str)] string path, uint user, uint group);
}

/// <summary>Disco vero, aperto come /dev/sdX senza passare dalla memoria di Linux.</summary>
public sealed unsafe class PhysicalDisk : IDisk
{
    const int BufferSize = 1024 * 1024;
    readonly int _fd;
    void* _buf;

    public PhysicalDisk(int number, bool write)
    {
        string name = Disks.NameOf(number) ?? throw new IOException(L.T("Il disco non c'è più", "The disk is gone"));
        SectorSize = int.Parse(Disks.Sys($"/sys/block/{name}/queue/logical_block_size"));
        Length = long.Parse(Disks.Sys($"/sys/block/{name}/size")) * 512;
        _fd = Native.Open("/dev/" + name, (write ? Native.ReadWrite | Native.Sync : Native.ReadOnly) | Native.Direct | Native.CloseOnExec);
        if (_fd < 0)
        {
            int e = Marshal.GetLastPInvokeError();
            throw e is Native.NoPermission or Native.NotPermitted ? new IpodException(L.T("Servono i permessi di amministratore per accedere all'iPod.", "Administrator permission is needed to access the iPod."))
                         : new IOException(L.T($"Non riesco ad aprire il disco {name}", $"Can't open disk {name}"), new Win32Exception(e));
        }
        _buf = NativeMemory.AlignedAlloc(BufferSize, 4096);
    }

    public int SectorSize { get; }
    public long Length { get; }
    public int Heads => 255;
    public int SectorsPerTrack => 63;

    public void Read(long offset, byte[] buffer, int index, int count) => Transfer(offset, count, (done, n) =>
    {
        if (Native.Read(_fd, _buf, n, offset + done) != n) throw new IOException(L.T($"Lettura non riuscita a {offset + done:x}", $"Reading failed at {offset + done:x}"), new Win32Exception(Marshal.GetLastPInvokeError()));
        Marshal.Copy((IntPtr)_buf, buffer, index + done, n);
    });

    public void Write(long offset, byte[] buffer, int index, int count) => Transfer(offset, count, (done, n) =>
    {
        Marshal.Copy(buffer, index + done, (IntPtr)_buf, n);
        if (Native.Write(_fd, _buf, n, offset + done) != n) throw new IOException(L.T($"Scrittura non riuscita a {offset + done:x}", $"Writing failed at {offset + done:x}"), new Win32Exception(Marshal.GetLastPInvokeError()));
    });

    void Transfer(long offset, int count, Action<int, int> chunk)
    {
        if (offset % SectorSize != 0 || count % SectorSize != 0) throw new ArgumentException("Accesso non allineato al settore");
        if (offset < 0 || offset + count > Length) throw new IOException("Accesso fuori dal disco");
        for (int done = 0; done < count; done += BufferSize) chunk(done, Math.Min(BufferSize, count - done));
    }

    /// <summary>Butta via quello che Linux ricorda del disco. Le partizioni si rileggono quando si toglie il blocco.</summary>
    public void Refresh() => Native.Control(_fd, Native.FlushBuffers, null);

    public void Dispose()
    {
        if (_buf == null) return;
        Native.Close(_fd);
        NativeMemory.AlignedFree(_buf);
        _buf = null;
    }
}

/// <summary>Number contiene il numero del dispositivo (major e minor): cambia se si ricollega un altro disco.</summary>
public sealed record UsbDisk(int Number, string Vendor, string Product, string Serial, long Size)
{
    public bool LooksApple => (Vendor + Product).Contains("apple", StringComparison.OrdinalIgnoreCase)
                           || Product.Contains("ipod", StringComparison.OrdinalIgnoreCase);
}

public static class Disks
{
    /// <summary>Solo per le prove su un disco virtuale: numero del disco da accettare anche se non è USB.</summary>
    public static int TestDisk { get; set; } = -1;

    internal static string Sys(string file) { try { return File.ReadAllText(file).Trim(); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return ""; } }

    internal static int Number(string dev)      // "8:16"
    {
        var p = dev.Split(':');
        return p.Length == 2 && int.TryParse(p[0], out int major) && int.TryParse(p[1], out int minor) ? major << 20 | minor : -1;
    }

    /// <summary>Nome del disco intero, es. "sdb"; null se non c'è più.</summary>
    internal static string? NameOf(int number)
    {
        if (!Directory.Exists("/sys/block")) return null;
        return Directory.GetDirectories("/sys/block").Select(d => Path.GetFileName(d)!).FirstOrDefault(n => Number(Sys($"/sys/block/{n}/dev")) == number);
    }

    /// <summary>Elenca solo i dischi USB o FireWire: quelli interni del PC non vengono mai aperti. Non servono permessi.</summary>
    public static List<UsbDisk> External()
    {
        var list = new List<UsbDisk>();
        if (!Directory.Exists("/sys/block")) return list;
        foreach (var dir in Directory.GetDirectories("/sys/block").Order(StringComparer.Ordinal))
        {
            int n = Number(Sys(dir + "/dev"));
            string real = new DirectoryInfo(dir).ResolveLinkTarget(true)?.FullName ?? dir;
            if (n < 0 || !(real.Contains("/usb") || real.Contains("/fw")) && n != TestDisk) continue;
            if (!long.TryParse(Sys(dir + "/size"), out long size) || size == 0) continue;     // lettore vuoto o iPod già espulso
            string serial = "", vendor = Sys(dir + "/device/vendor");
            for (var d = new DirectoryInfo(real).Parent; d != null && d.FullName.Length > 5; d = d.Parent)
                if (File.Exists(d.FullName + "/idVendor")) 
                {
                    serial = Sys(d.FullName + "/serial");
                    if (Sys(d.FullName + "/idVendor") == "05ac") vendor = "Apple";      // con Rockbox il disco mostra la sua marca, non "Apple iPod"
                    break;
                }
            list.Add(new UsbDisk(n, vendor, Sys(dir + "/device/model"), serial, size * 512));
        }
        return list;
    }
}

public sealed record Volume(string Name, string? Root, bool ReadOnly = false);

public static class Volumes
{
    /// <summary>Nome dato alla partizione dati quando la si formatta: su Linux non si può cambiare dopo.</summary>
    public const string? FormatLabel = "IPOD";
    public static void SetLabel(string root) { }

    /// <summary>Cartella montata da questo programma, da smontare alla fine.</summary>
    static string? _mine;

    static string Busy => L.T("Un programma sta usando l'iPod. Chiudi le finestre e i programmi aperti sull'iPod, poi riprova.", "A program is using the iPod. Close any window or program using the iPod, then try again.");

    public static List<Volume> OnDisk(int disk)
    {
        var list = new List<Volume>();
        if (Disks.NameOf(disk) is not { } name) return list;
        var mounts = Mounts();
        foreach (var part in Directory.GetDirectories("/sys/block/" + name).Where(d => File.Exists(d + "/partition")).Order(StringComparer.Ordinal))
        {
            string dev = Disks.Sys(part + "/dev");
            var mine = mounts.Where(m => m.Dev == dev).ToList();
            if (mine.Count == 0) list.Add(new Volume("/dev/" + Path.GetFileName(part), null));
            foreach (var m in mine) list.Add(new Volume("/dev/" + Path.GetFileName(part), m.Path, m.ReadOnly));
        }
        return list;
    }

    static List<(string Dev, string Path, bool ReadOnly)> Mounts()
    {
        var list = new List<(string, string, bool)>();
        foreach (var line in File.ReadLines("/proc/self/mountinfo"))
        {
            var f = line.Split(' ');
            int dash = Array.IndexOf(f, "-");
            if (f.Length < 6 || f[3] != "/") continue;      // solo la radice del volume
            bool ro = f[5].Split(',').Contains("ro") || dash > 0 && f.Length > dash + 3 && f[dash + 3].Split(',').Contains("ro");
            list.Add((f[2], Unescape(f[4]), ro));
        }
        return list;
    }

    /// <summary>Linux scrive gli spazi e pochi altri caratteri come \040.</summary>
    static string Unescape(string s)
    {
        var b = new List<byte>();
        var u = Encoding.UTF8.GetBytes(s);
        for (int i = 0; i < u.Length; i++)
        {
            if (u[i] == '\\' && i + 3 < u.Length) { b.Add(Convert.ToByte(Encoding.ASCII.GetString(u, i + 1, 3), 8)); i += 3; }
            else b.Add(u[i]);
        }
        return Encoding.UTF8.GetString([.. b]);
    }

    static void UnmountAll(int disk)
    {
        foreach (var v in OnDisk(disk).Where(v => v.Root != null).Reverse())
        {
            int e = 0;
            bool ok = false;
            for (int i = 0; i < 20 && !ok; i++)
            {
                ok = Native.Unmount(v.Root!, 0) == 0;
                if (!ok && (e = Marshal.GetLastPInvokeError()) == Native.Busy) Thread.Sleep(250); else break;
            }
            if (!ok) throw e == Native.Busy ? new IpodException(Busy) : new IOException(L.T($"Non riesco a smontare {v.Root}", $"Can't unmount {v.Root}"), new Win32Exception(e));
            if (v.Root == _mine) Forget();
        }
    }

    static void Forget() { try { if (_mine != null) Directory.Delete(_mine); } catch (IOException) { } _mine = null; }

    /// <summary>Smonta tutti i volumi e tiene il disco occupato, così nessuno li rimonta finché non si chiude il risultato.</summary>
    public static IDisposable LockAll(int disk)
    {
        Native.SyncAll();
        string dev = "/dev/" + (Disks.NameOf(disk) ?? throw new IpodException(L.T("L'iPod è stato scollegato. Ricollegalo e riprova.", "The iPod was unplugged. Plug it back in and try again.")));
        for (int i = 0; ; i++)
        {
            UnmountAll(disk);
            int fd = Native.Open(dev, Native.ReadOnly | Native.Exclusive | Native.CloseOnExec);
            if (fd >= 0) return new Held(fd);
            int e = Marshal.GetLastPInvokeError();
            if (e != Native.Busy) throw new IOException(L.T($"Non riesco ad aprire {dev}", $"Can't open {dev}"), new Win32Exception(e));
            if (i == 20) throw new IpodException(Busy);
            Thread.Sleep(250);
        }
    }

    sealed class Held(int fd) : IDisposable
    {
        int _fd = fd;
        public void Dispose()
        {
            if (_fd < 0) return;
            for (int i = 0; i < 20 && !Native.Simple(_fd, Native.RereadPartitions); i++) Thread.Sleep(250);
            Native.Close(_fd);
            _fd = -1;
        }
    }

    /// <summary>Aspetta che il computer monti la partizione dati; se non lo fa, la monta questo programma.</summary>
    public static async Task<string> WaitForRoot(int disk, CancellationToken ct = default)
    {
        for (int i = 0; i < 60; i++)
        {
            var all = OnDisk(disk);
            foreach (var v in all.Where(v => v.Root != null))
            {
                if (v.ReadOnly) throw new IpodException(L.T("L'iPod è in sola lettura, forse perché è stato staccato senza scollegarlo. Collegalo a un computer Windows per controllare il disco, poi riprova.", "The iPod is read-only, perhaps because it was unplugged without ejecting it. Connect it to a Windows computer to check the disk, then try again."));
                return v.Root!;
            }
            if (i > 6 && all.LastOrDefault() is { } data && Mount(data.Name) is { } mine) return mine;
            await Task.Delay(500, ct);
        }
        throw new IpodException(L.T("Il computer non mostra la memoria dell'iPod. Scollegalo, ricollegalo e riprova.", "The computer isn't showing the iPod's storage. Unplug it, plug it back in and try again."));
    }

    static string? Mount(string dev)
    {
        Release();
        string dir = Directory.CreateTempSubdirectory("nyxwave-").FullName;
        const nuint noSuidDevExec = 2 | 4 | 8;
        if (Native.Mount(dev, dir, "vfat", noSuidDevExec, "utf8=1,shortname=mixed") == 0 || Native.Mount(dev, dir, "vfat", noSuidDevExec, "") == 0) return _mine = dir;
        Directory.Delete(dir);
        return null;
    }

    /// <summary>Smonta la cartella montata da questo programma, se c'è.</summary>
    public static void Release()
    {
        if (_mine == null) return;
        Native.SyncAll();
        if (Native.Unmount(_mine, 0) == 0) Forget();
    }

    /// <summary>Rimozione sicura. Restituisce false se un programma sta ancora usando l'iPod.</summary>
    public static bool Eject(int disk)
    {
        try
        {
            string dev = "/dev/" + (Disks.NameOf(disk) ?? throw new IOException());
            using (LockAll(disk)) { }
            UnmountAll(disk);       // il desktop potrebbe averlo rimontato
            int fd = Native.Open(dev, Native.ReadOnly | Native.NonBlock | Native.CloseOnExec);
            if (fd < 0) return false;
            try
            {
                Scsi(fd, 0x1E, 0);          // permette la rimozione
                return Scsi(fd, 0x1B, 2);   // ferma ed espelle: l'iPod smette di mostrare "Non scollegare"
            }
            finally { Native.Close(fd); }
        }
        catch (Exception e) when (e is IpodException or IOException) { return false; }
    }

    [StructLayout(LayoutKind.Sequential)]
    unsafe struct SgIo
    {
        public int Interface, Direction;
        public byte CommandLength, SenseLength;
        public ushort VectorCount;
        public uint DataLength;
        public void* Data;
        public byte* Command, Sense;
        public uint Timeout, Flags;
        public int PackId;
        public void* User;
        public byte Status, MaskedStatus, MessageStatus, SenseWritten;
        public ushort HostStatus, DriverStatus;
        public int Residual;
        public uint Duration, Info;
    }

    static unsafe bool Scsi(int fd, byte op, byte arg)
    {
        byte* cmd = stackalloc byte[6] { op, 0, 0, 0, arg, 0 };
        byte* sense = stackalloc byte[32];
        var io = new SgIo { Interface = 'S', Direction = -1, CommandLength = 6, SenseLength = 32, Command = cmd, Sense = sense, Timeout = 20000 };
        return Native.Control(fd, Native.ScsiIo, &io) == 0 && io.Status == 0 && io.HostStatus == 0;
    }
}
