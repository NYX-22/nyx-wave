// NYX Wave Installer - GNU GPL v2 o successiva.

using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

using System.IO;

namespace NYXWave.Engine;

/// <summary>Chiamate a Windows per dischi e volumi.</summary>
static class Native
{
    public const uint GenericRead = 0x80000000, GenericWrite = 0x40000000;
    const uint ShareReadWrite = 3, OpenExisting = 3, NoBuffering = 0x20000000, WriteThrough = 0x80000000;

    public const uint StorageQueryProperty = 0x002D1400, StorageGetDeviceNumber = 0x002D1080, StorageEjectMedia = 0x002D4808;
    public const uint DiskGetGeometryEx = 0x000700A0, DiskUpdateProperties = 0x00070140;
    public const uint LockVolume = 0x00090018, UnlockVolume = 0x0009001C, DismountVolume = 0x00090020;

    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFileW(string name, uint access, uint share, IntPtr sec, uint disposition, uint flags, IntPtr template);
    [DllImport("kernel32", SetLastError = true)]
    static extern bool DeviceIoControl(SafeFileHandle h, uint code, byte[]? inBuf, int inSize, byte[]? outBuf, int outSize, out int returned, IntPtr ov);
    [DllImport("kernel32", SetLastError = true)]
    public static extern bool SetFilePointerEx(SafeFileHandle h, long distance, out long newPos, uint method);
    [DllImport("kernel32", SetLastError = true)]
    public static extern bool ReadFile(SafeFileHandle h, IntPtr buf, int count, out int done, IntPtr ov);
    [DllImport("kernel32", SetLastError = true)]
    public static extern bool WriteFile(SafeFileHandle h, IntPtr buf, int count, out int done, IntPtr ov);
    [DllImport("kernel32", SetLastError = true)]
    public static extern IntPtr VirtualAlloc(IntPtr addr, nint size, uint type, uint protect);
    [DllImport("kernel32")]
    public static extern bool VirtualFree(IntPtr addr, nint size, uint type);
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr FindFirstVolumeW(StringBuilder name, int size);
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool FindNextVolumeW(IntPtr h, StringBuilder name, int size);
    [DllImport("kernel32")]
    static extern bool FindVolumeClose(IntPtr h);
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool GetVolumePathNamesForVolumeNameW(string volume, char[] names, int size, out int needed);
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern bool SetVolumeMountPointW(string mountPoint, string volume);

    public static SafeFileHandle Open(string path, uint access, bool raw = false) =>
        CreateFileW(path, access, ShareReadWrite, IntPtr.Zero, OpenExisting, raw ? NoBuffering | WriteThrough : 0, IntPtr.Zero);

    public static bool Control(SafeFileHandle h, uint code, byte[]? input = null, byte[]? output = null) =>
        DeviceIoControl(h, code, input, input?.Length ?? 0, output, output?.Length ?? 0, out _, IntPtr.Zero);

    public static List<string> VolumeNames()
    {
        var list = new List<string>();
        var sb = new StringBuilder(260);
        var h = FindFirstVolumeW(sb, sb.Capacity);
        if (h == new IntPtr(-1)) return list;
        do { list.Add(sb.ToString()); sb.Clear(); sb.EnsureCapacity(260); } while (FindNextVolumeW(h, sb, sb.Capacity));
        FindVolumeClose(h);
        return list;
    }

    /// <summary>Prima cartella radice (es. "E:\") del volume, oppure null.</summary>
    public static string? VolumeRoot(string volume)
    {
        var buf = new char[2048];
        if (!GetVolumePathNamesForVolumeNameW(volume, buf, buf.Length, out _)) return null;
        return new string(buf).Split('\0').FirstOrDefault(s => s.Length == 3);
    }
}

/// <summary>Disco vero, aperto come \\.\PhysicalDriveN.</summary>
public sealed class PhysicalDisk : IDisk
{
    const int BufferSize = 1024 * 1024;
    readonly SafeFileHandle _h;
    IntPtr _buf;

    public PhysicalDisk(int number, bool write)
    {
        _h = Native.Open($@"\\.\PhysicalDrive{number}", Native.GenericRead | (write ? Native.GenericWrite : 0), raw: true);
        if (_h.IsInvalid)
        {
            int e = Marshal.GetLastWin32Error();
            throw e == 5 ? new IpodException(L.T("Windows non mi lascia accedere all'iPod: avvia il programma come amministratore.", "Windows won't allow access to the iPod: run this program as administrator."))
                         : new IOException(L.T($"Non riesco ad aprire il disco {number}", $"Can't open disk {number}"), new Win32Exception(e));
        }
        var g = new byte[256];
        if (!Native.Control(_h, Native.DiskGetGeometryEx, null, g)) { var e = new Win32Exception(); _h.Dispose(); throw new IOException(L.T("Non riesco a leggere la dimensione del disco", "Can't read the disk size"), e); }
        SectorSize = BitConverter.ToInt32(g, 20);
        Heads = BitConverter.ToInt32(g, 12);
        SectorsPerTrack = BitConverter.ToInt32(g, 16);
        Length = BitConverter.ToInt64(g, 24);
        _buf = Native.VirtualAlloc(IntPtr.Zero, BufferSize, 0x3000, 4);
        if (_buf == IntPtr.Zero) { _h.Dispose(); throw new OutOfMemoryException(); }
    }

    public int SectorSize { get; }
    public long Length { get; }
    public int Heads { get; }
    public int SectorsPerTrack { get; }

    public void Read(long offset, byte[] buffer, int index, int count) => Transfer(offset, count, (done, n) =>
    {
        if (!Native.ReadFile(_h, _buf, n, out int got, IntPtr.Zero) || got != n) throw new IOException(L.T($"Lettura non riuscita a {offset + done:x}", $"Reading failed at {offset + done:x}"), new Win32Exception());
        Marshal.Copy(_buf, buffer, index + done, n);
    });

    public void Write(long offset, byte[] buffer, int index, int count) => Transfer(offset, count, (done, n) =>
    {
        Marshal.Copy(buffer, index + done, _buf, n);
        if (!Native.WriteFile(_h, _buf, n, out int put, IntPtr.Zero) || put != n) throw new IOException(L.T($"Scrittura non riuscita a {offset + done:x}", $"Writing failed at {offset + done:x}"), new Win32Exception());
    });

    void Transfer(long offset, int count, Action<int, int> chunk)
    {
        if (offset % SectorSize != 0 || count % SectorSize != 0) throw new ArgumentException("Accesso non allineato al settore");
        if (offset < 0 || offset + count > Length) throw new IOException("Accesso fuori dal disco");
        if (!Native.SetFilePointerEx(_h, offset, out _, 0)) throw new IOException(L.T("Spostamento non riuscito", "Seeking failed"), new Win32Exception());
        for (int done = 0; done < count; done += BufferSize) chunk(done, Math.Min(BufferSize, count - done));
    }

    /// <summary>Dice a Windows di rileggere le partizioni.</summary>
    public void Refresh() => Native.Control(_h, Native.DiskUpdateProperties);

    public void Dispose()
    {
        _h.Dispose();
        if (_buf != IntPtr.Zero) { Native.VirtualFree(_buf, 0, 0x8000); _buf = IntPtr.Zero; }
    }
}

public sealed record UsbDisk(int Number, string Vendor, string Product, string Serial, long Size)
{
    public bool LooksApple => (Vendor + Product).Contains("apple", StringComparison.OrdinalIgnoreCase)
                           || Product.Contains("ipod", StringComparison.OrdinalIgnoreCase);
}

public static class Disks
{
    /// <summary>Solo per le prove su un disco virtuale: numero del disco da accettare anche se non è USB.</summary>
    public static int TestDisk { get; set; } = -1;

    /// <summary>Elenca solo i dischi USB o FireWire: quelli interni del PC non vengono mai aperti.</summary>
    public static List<UsbDisk> External()
    {
        var list = new List<UsbDisk>();
        for (int n = 0; n < 32; n++)
        {
            using var h = Native.Open($@"\\.\PhysicalDrive{n}", 0);
            if (h.IsInvalid) continue;
            var d = new byte[1024];
            if (!Native.Control(h, Native.StorageQueryProperty, new byte[12], d)) continue;
            int bus = BitConverter.ToInt32(d, 28);
            if (bus is not (7 or 4) && n != TestDisk) continue;
            var g = new byte[256];
            long size = Native.Control(h, Native.DiskGetGeometryEx, null, g) ? BitConverter.ToInt64(g, 24) : 0;
            string S(int at) { int o = BitConverter.ToInt32(d, at); return o <= 0 || o >= d.Length ? "" : Encoding.ASCII.GetString(d, o, Math.Max(0, Array.IndexOf(d, (byte)0, o) - o)).Trim(); }
            if (size == 0) continue;     // appena scollegato con la rimozione sicura
            list.Add(new UsbDisk(n, S(12), S(16), S(24), size));
        }
        return list;
    }
}

public sealed record Volume(string Name, string? Root);

public static class Volumes
{
    /// <summary>Su Windows il nome si dà dopo, con SetLabel.</summary>
    public const string? FormatLabel = null;
    public static void SetLabel(string root) { try { new DriveInfo(root).VolumeLabel = "IPOD"; } catch (IOException) { } }

    public static List<Volume> OnDisk(int disk)
    {
        var list = new List<Volume>();
        foreach (var name in Native.VolumeNames())
        {
            using var h = Native.Open(name.TrimEnd('\\'), 0);
            if (h.IsInvalid) continue;
            var b = new byte[12];
            if (Native.Control(h, Native.StorageGetDeviceNumber, null, b) && BitConverter.ToInt32(b, 0) == 7 && BitConverter.ToInt32(b, 4) == disk)
                list.Add(new Volume(name, Native.VolumeRoot(name)));
        }
        return list;
    }

    /// <summary>Blocca e smonta tutti i volumi del disco. Restano bloccati finché non si chiude il risultato.</summary>
    public static IDisposable LockAll(int disk)
    {
        var held = new Held();
        try
        {
            foreach (var v in OnDisk(disk))
            {
                var h = Native.Open(v.Name.TrimEnd('\\'), Native.GenericRead | Native.GenericWrite);
                if (h.IsInvalid) { h.Dispose(); throw new IpodException(L.T("Windows sta usando l'iPod. Chiudi iTunes e le finestre aperte sull'iPod, poi riprova.", "Windows is using the iPod. Close iTunes and any window showing the iPod, then try again.")); }
                held.Handles.Add(h);
                bool ok = false;
                for (int i = 0; i < 20 && !(ok = Native.Control(h, Native.LockVolume)); i++) Thread.Sleep(250);
                if (!ok) throw new IpodException(L.T("Un programma sta usando l'iPod. Chiudi iTunes e le finestre aperte sull'iPod, poi riprova.", "A program is using the iPod. Close iTunes and any window showing the iPod, then try again."));
                Native.Control(h, Native.DismountVolume);
            }
            return held;
        }
        catch { held.Dispose(); throw; }
    }

    sealed class Held : IDisposable
    {
        public readonly List<SafeFileHandle> Handles = [];
        public void Dispose() { foreach (var h in Handles) { Native.Control(h, Native.UnlockVolume); h.Dispose(); } }
    }

    /// <summary>Aspetta che Windows mostri la partizione dati e le dà una lettera se non ce l'ha.</summary>
    public static async Task<string> WaitForRoot(int disk, CancellationToken ct = default)
    {
        for (int i = 0; i < 60; i++)
        {
            foreach (var v in OnDisk(disk))
            {
                var root = v.Root;
                if (root == null && i > 6)
                {
                    var used = DriveInfo.GetDrives().Select(d => char.ToUpperInvariant(d.Name[0])).ToHashSet();
                    char free = Enumerable.Range('E', 22).Select(c => (char)c).FirstOrDefault(c => !used.Contains(c));
                    if (free != 0 && Native.SetVolumeMountPointW($@"{free}:\", v.Name)) root = $@"{free}:\";
                }
                if (root == null) continue;
                try { if (new DriveInfo(root) is { IsReady: true, DriveFormat: "FAT32" }) return root; }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            await Task.Delay(500, ct);
        }
        throw new IpodException(L.T("Windows non mostra la memoria dell'iPod. Scollegalo, ricollegalo e riprova.", "Windows isn't showing the iPod's storage. Unplug it, plug it back in and try again."));
    }

    /// <summary>Rimozione sicura. Restituisce false se un programma sta ancora usando l'iPod.</summary>
    public static bool Eject(int disk)
    {
        try
        {
            using (LockAll(disk)) { }
            bool done = false;
            foreach (var v in OnDisk(disk))
            {
                using var h = Native.Open(v.Name.TrimEnd('\\'), Native.GenericRead | Native.GenericWrite);
                if (h.IsInvalid || !Native.Control(h, Native.LockVolume)) return false;
                Native.Control(h, Native.DismountVolume);
                done |= Native.Control(h, Native.StorageEjectMedia);
            }
            return done;
        }
        catch (IpodException) { return false; }
    }
}
