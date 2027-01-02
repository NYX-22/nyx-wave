// NYX Wave Installer - GNU GPL v2 o successiva.
// Il colloquio con il vecchio driver Apple deriva da mks5lboot, (C) 2015 Cástor Muñoz, progetto Rockbox.

using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace NYXWave.Engine;

/// <summary>I dispositivi USB Apple visti da Windows. Qui non si scrive nulla.</summary>
public static partial class AppleUsb
{
    public const int Classic = 0x1261, Dfu = 0x1223;
    /// <summary>Modalità di ripristino degli iPod Classic in cui il bootloader non si può scrivere.</summary>
    static readonly int[] Recovery = [0x1241, 0x1245, 0x1247, 0x1250];

    static readonly Guid DiskInterface = new("53f56307-b6bf-11d0-94f2-00a0c91efb8b");

    [LibraryImport("cfgmgr32", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int CM_Get_Device_ID_List_SizeW(out int len, string? filter, uint flags);
    [LibraryImport("cfgmgr32", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int CM_Get_Device_ID_ListW(string? filter, [Out] char[] buffer, int len, uint flags);
    [LibraryImport("cfgmgr32", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int CM_Get_Device_Interface_List_SizeW(out int len, in Guid cls, string? id, uint flags);
    [LibraryImport("cfgmgr32", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int CM_Get_Device_Interface_ListW(in Guid cls, string? id, [Out] char[] buffer, int len, uint flags);
    [LibraryImport("cfgmgr32", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int CM_Locate_DevNodeW(out uint node, string id, uint flags);
    [LibraryImport("cfgmgr32")] private static partial int CM_Get_Child(out uint child, uint node, uint flags);
    [LibraryImport("cfgmgr32")] private static partial int CM_Get_Sibling(out uint sibling, uint node, uint flags);
    [LibraryImport("cfgmgr32", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int CM_Get_Device_IDW(uint node, [Out] char[] buffer, int len, uint flags);

    static string[] Split(char[] b) => new string(b).Split('\0', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>Identificativi dei dispositivi collegati adesso con quel codice prodotto.</summary>
    public static List<string> Present(int pid)
    {
        const uint usbPresent = 0x101;
        for (int i = 0; i < 5; i++)
        {
            if (CM_Get_Device_ID_List_SizeW(out int len, "USB", usbPresent) != 0) return [];
            var b = new char[len + 256];
            if (CM_Get_Device_ID_ListW("USB", b, b.Length, usbPresent) != 0) continue;     // è cambiato qualcosa nel frattempo
            string start = $@"USB\VID_05AC&PID_{pid:X4}\";
            return [.. Split(b).Where(s => s.StartsWith(start, StringComparison.OrdinalIgnoreCase))];
        }
        return [];
    }

    public static bool InRecovery => Recovery.Any(p => Present(p).Count > 0);

    public static string[] Interfaces(Guid cls, string id)
    {
        if (CM_Get_Device_Interface_List_SizeW(out int len, cls, id, 0) != 0 || len <= 1) return [];
        var b = new char[len];
        return CM_Get_Device_Interface_ListW(cls, id, b, len, 0) == 0 ? Split(b) : [];
    }

    /// <summary>Numeri dei dischi che stanno dentro gli iPod Classic collegati.</summary>
    public static List<int> ClassicDisks()
    {
        var found = new List<int>();
        foreach (string id in Present(Classic))
            if (CM_Locate_DevNodeW(out uint node, id, 0) == 0) Walk(node, found, 0);
        return found;
    }

    static void Walk(uint node, List<int> found, int depth)
    {
        var b = new char[260];
        if (CM_Get_Device_IDW(node, b, b.Length, 0) == 0)
            foreach (string path in Interfaces(DiskInterface, Split(b)[0]))
            {
                using var h = Native.Open(path, 0);
                var n = new byte[12];
                if (!h.IsInvalid && Native.Control(h, Native.StorageGetDeviceNumber, null, n)) found.Add(BitConverter.ToInt32(n, 4));
            }
        if (depth > 4) return;
        for (int r = CM_Get_Child(out uint child, node, 0); r == 0; r = CM_Get_Sibling(out child, child, 0)) Walk(child, found, depth + 1);
    }

    /// <summary>Interfacce dichiarate dal driver del dispositivo: servono quando il driver non è quello di Apple.</summary>
    public static Guid[] DriverInterfaces(string id)
    {
        using var k = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Enum\{id}\Device Parameters");
        var all = new List<string>();
        foreach (string name in new[] { "DeviceInterfaceGUIDs", "DeviceInterfaceGUID" })
            if (k?.GetValue(name) is { } v) all.AddRange(v as string[] ?? [v.ToString()!]);
        return [.. all.Select(s => Guid.TryParse(s, out var g) ? g : Guid.Empty).Where(g => g != Guid.Empty)];
    }
}

public enum DfuDriver { None, Ready }

/// <summary>Apre l'iPod in modalità DFU con il driver che c'è: quello Apple nuovo, quello vecchio di iTunes o WinUSB.</summary>
public static partial class DfuDevice
{
    static readonly Guid AppleNew = new("664be590-54bd-4964-8a8c-6cd1314f6dc2"), AppleOld = new("b8085869-feb9-404b-8cb1-1e5c14fa8c54");

    /// <summary>null se l'iPod non è in modalità DFU.</summary>
    public static DfuDriver? Look()
    {
        var ids = AppleUsb.Present(AppleUsb.Dfu);
        if (ids.Count == 0) return null;
        return Paths(ids[0]).Any() ? DfuDriver.Ready : DfuDriver.None;
    }

    static IEnumerable<(bool Old, string Path)> Paths(string id)
    {
        foreach (var g in AppleUsb.DriverInterfaces(id).Append(AppleNew).Distinct())
            foreach (string p in AppleUsb.Interfaces(g, id)) yield return (false, p);
        foreach (string p in AppleUsb.Interfaces(AppleOld, id)) yield return (true, p);
    }

    public static IDfuPipe Open()
    {
        var ids = AppleUsb.Present(AppleUsb.Dfu);
        if (ids.Count == 0) throw new IpodException(L.T("L'iPod è uscito dalla modalità DFU. Riprova.", "The iPod left DFU mode. Try again."));
        if (ids.Count > 1) throw new IpodException(L.T("Ci sono più iPod in modalità DFU: lasciane collegato uno solo.", "More than one iPod is in DFU mode: leave only one connected."));
        Exception? last = null;
        foreach (var (old, path) in Paths(ids[0]))
            try { return old ? new ApplePipe(path) : new WinUsbPipe(path); }
            catch (IOException e) { last = e; }
        if (last == null) throw new IpodException(L.T("Windows non ha il driver per questo iPod.", "Windows has no driver for this iPod."));
        throw new IpodException(L.T("Un altro programma sta usando l'iPod. Chiudi iTunes o Dispositivi Apple e riprova.", "Another program is using the iPod. Close iTunes or Apple Devices and try again."), last);
    }

    static IOException Fail(string what) { var e = new Win32Exception(); return new IOException($"{what}: {e.Message}", e); }

    [LibraryImport("kernel32", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
    private static partial SafeFileHandle CreateFileW(string name, uint access, uint share, IntPtr sec, uint disposition, uint flags, IntPtr template);

    static SafeFileHandle OpenFile(string path, uint flags)
    {
        var h = CreateFileW(path, 0xC0000000, 3, 0, 3, flags, 0);
        if (!h.IsInvalid) return h;
        var e = Fail("CreateFile");
        h.Dispose();
        throw e;
    }

    sealed partial class WinUsbPipe : IDfuPipe
    {
        [LibraryImport("winusb", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)] private static partial bool WinUsb_Initialize(SafeFileHandle h, out IntPtr usb);
        [LibraryImport("winusb")]
        [return: MarshalAs(UnmanagedType.Bool)] private static partial bool WinUsb_Free(IntPtr usb);
        // i quattro campi del pacchetto di setup (8 byte) viaggiano in un solo valore, per copia
        [LibraryImport("winusb", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)] private static partial bool WinUsb_ControlTransfer(IntPtr usb, ulong setup, [In, Out] byte[] data, int len, out int done, IntPtr ov);

        readonly SafeFileHandle _file;
        IntPtr _usb;

        public WinUsbPipe(string path)
        {
            _file = OpenFile(path, 0x40000000);     // WinUSB vuole un accesso asincrono
            if (WinUsb_Initialize(_file, out _usb)) return;
            var e = Fail("WinUsb_Initialize");
            _file.Dispose();
            throw e;
        }

        int Transfer(byte type, byte request, ushort value, byte[] data)
        {
            if (!WinUsb_ControlTransfer(_usb, type | (ulong)request << 8 | (ulong)value << 16 | (ulong)data.Length << 48, data, data.Length, out int done, 0)) throw Fail("WinUsb_ControlTransfer");
            return done;
        }

        public void Out(byte request, ushort value, byte[] data) => Transfer(0x21, request, value, data);

        public byte[] In(byte request, ushort value, int length)
        {
            var b = new byte[length];
            if (Transfer(0xA1, request, value, b) != length) throw new IOException(L.T("risposta incompleta", "incomplete answer"));
            return b;
        }

        public void Dispose()
        {
            if (_usb != 0) { WinUsb_Free(_usb); _usb = 0; }
            _file.Dispose();
        }
    }

    /// <summary>Il driver dei vecchi iTunes: le richieste si scrivono e si leggono come in un file.</summary>
    sealed class ApplePipe : IDfuPipe
    {
        readonly SafeFileHandle _file, _pipe;

        public ApplePipe(string path)
        {
            _file = OpenFile(path, 0);
            try { _pipe = OpenFile(path + @"\PIPE0", 0); }
            catch { _file.Dispose(); throw; }
        }

        static byte[] Setup(byte type, byte request, ushort value, int length)
        {
            var b = new byte[8 + length];
            (b[0], b[1], b[2], b[3], b[6], b[7]) = (type, request, (byte)value, (byte)(value >> 8), (byte)length, (byte)(length >> 8));
            return b;
        }

        unsafe static void Do(Func<IntPtr, bool> call, byte[] b, string what) { fixed (byte* p = b) if (!call((IntPtr)p)) throw Fail(what); }

        public void Out(byte request, ushort value, byte[] data)
        {
            var b = Setup(0x21, request, value, data.Length);
            data.CopyTo(b, 8);
            Do(p => Native.WriteFile(_pipe, p, b.Length, out _, 0), b, "WriteFile");
        }

        public byte[] In(byte request, ushort value, int length)
        {
            var b = Setup(0xA1, request, value, length);
            Do(p => Native.ReadFile(_pipe, p, b.Length, out _, 0), b, "ReadFile");
            return b[8..];
        }

        public void Dispose() { _pipe.Dispose(); _file.Dispose(); }
    }
}
