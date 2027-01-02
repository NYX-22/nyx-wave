// NYX Wave Installer per iPod Classic - GNU GPL v2 o successiva.
// Le stesse classi di Installer/Engine/Usb.cs, scritte per Linux. Non servono driver.

using System.ComponentModel;
using System.Runtime.InteropServices;

namespace NYXWave.Engine;

/// <summary>I dispositivi USB Apple visti da Linux. Qui non si scrive nulla e non servono permessi.</summary>
public static class AppleUsb
{
    const string Devices = "/sys/bus/usb/devices";
    public const int Classic = 0x1261, Dfu = 0x1223;
    /// <summary>Modalità di ripristino degli iPod Classic in cui il bootloader non si può scrivere.</summary>
    static readonly int[] Recovery = [0x1241, 0x1245, 0x1247, 0x1250];

    /// <summary>Cartelle di /sys dei dispositivi collegati adesso con quel codice prodotto.</summary>
    public static List<string> Present(int pid)
    {
        if (!Directory.Exists(Devices)) return [];
        return [.. Directory.GetDirectories(Devices).Where(d => Disks.Sys(d + "/idVendor") == "05ac" && Disks.Sys(d + "/idProduct") == pid.ToString("x4"))];
    }

    public static bool InRecovery => Recovery.Any(p => Present(p).Count > 0);

    /// <summary>Numeri dei dischi che stanno dentro gli iPod Classic collegati.</summary>
    public static List<int> ClassicDisks()
    {
        static string Real(string link) => new DirectoryInfo(link).ResolveLinkTarget(true)?.FullName ?? link;
        var ipods = Present(Classic).Select(d => Real(d) + "/").ToList();
        if (ipods.Count == 0 || !Directory.Exists("/sys/block")) return [];
        return [.. Directory.GetDirectories("/sys/block").Where(b => ipods.Any(Real(b).StartsWith)).Select(b => Disks.Number(Disks.Sys(b + "/dev"))).Where(n => n >= 0)];
    }
}

public enum DfuDriver { None, Ready }

/// <summary>Apre l'iPod in modalità DFU passando da /dev/bus/usb: servono i permessi di amministratore.</summary>
public static class DfuDevice
{
    public static bool Present => AppleUsb.Present(AppleUsb.Dfu).Count > 0;

    /// <summary>null se l'iPod non è in modalità DFU.</summary>
    public static DfuDriver? Look() => Present ? DfuDriver.Ready : null;

    public static IDfuPipe Open()
    {
        var ids = AppleUsb.Present(AppleUsb.Dfu);
        if (ids.Count == 0) throw new IpodException(L.T("L'iPod è uscito dalla modalità DFU. Riprova.", "The iPod left DFU mode. Try again."));
        if (ids.Count > 1) throw new IpodException(L.T("Ci sono più iPod in modalità DFU: lasciane collegato uno solo.", "More than one iPod is in DFU mode: leave only one connected."));
        if (!int.TryParse(Disks.Sys(ids[0] + "/busnum"), out int bus) || !int.TryParse(Disks.Sys(ids[0] + "/devnum"), out int dev))
            throw new IpodException(L.T("L'iPod è uscito dalla modalità DFU. Riprova.", "The iPod left DFU mode. Try again."));
        return new Pipe($"/dev/bus/usb/{bus:000}/{dev:000}");
    }

    sealed unsafe class Pipe : IDfuPipe
    {
        // da linux/usbdevice_fs.h, per processori a 64 bit
        const nuint ControlTransfer = 0xC0185500, Claim = 0x8004550F, ReleaseInterface = 0x80045510;
        const uint Timeout = 5000;

        [StructLayout(LayoutKind.Sequential)]
        struct Transfer
        {
            public byte Type, Request;
            public ushort Value, Index, Length;
            public uint Timeout;
            public void* Data;
        }

        int _fd;

        public Pipe(string path)
        {
            // udev crea il file un attimo dopo che l'iPod è comparso
            for (int i = 0; (_fd = Native.Open(path, Native.ReadWrite | Native.CloseOnExec)) < 0 && i < 20; i++) Thread.Sleep(100);
            if (_fd < 0) throw Fail("open");
            uint zero = 0;
            if (Native.Control(_fd, Claim, &zero) == 0) return;
            bool busy = Marshal.GetLastPInvokeError() == Native.Busy;
            var e = Fail("claim");
            Dispose();
            throw busy ? new IpodException(L.T("Un altro programma sta usando l'iPod. Chiudilo e riprova.", "Another program is using the iPod. Close it and try again."), e) : e;
        }

        static IOException Fail(string what) { var e = new Win32Exception(Marshal.GetLastPInvokeError()); return new IOException($"{what}: {e.Message}", e); }

        int Do(byte type, byte request, ushort value, byte[] data)
        {
            fixed (byte* p = data)
            {
                var t = new Transfer { Type = type, Request = request, Value = value, Length = (ushort)data.Length, Timeout = Timeout, Data = p };
                int n = Native.Control(_fd, ControlTransfer, &t);
                return n >= 0 ? n : throw Fail("control");
            }
        }

        public void Out(byte request, ushort value, byte[] data) => Do(0x21, request, value, data);

        public byte[] In(byte request, ushort value, int length)
        {
            var b = new byte[length];
            if (Do(0xA1, request, value, b) != length) throw new IOException(L.T("risposta incompleta", "incomplete answer"));
            return b;
        }

        public void Dispose()
        {
            if (_fd < 0) return;
            uint zero = 0;
            Native.Control(_fd, ReleaseInterface, &zero);
            Native.Close(_fd);
            _fd = -1;
        }
    }
}
