// Prova completa con Windows vero su un disco virtuale (serve essere amministratori).
using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using NYXWave.Engine;

static class Vhd
{
    [StructLayout(LayoutKind.Sequential)] struct StorageType { public uint Id; public Guid Vendor; }
    [DllImport("virtdisk", CharSet = CharSet.Unicode)] static extern int OpenVirtualDisk(ref StorageType t, string path, uint access, uint flags, IntPtr p, out IntPtr h);
    [DllImport("virtdisk")] static extern int AttachVirtualDisk(IntPtr h, IntPtr sd, uint flags, uint prov, IntPtr p, IntPtr ov);
    [DllImport("virtdisk", CharSet = CharSet.Unicode)] static extern int GetVirtualDiskPhysicalPath(IntPtr h, ref int size, StringBuilder path);
    [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h);

    static string Wrap(string img)
    {
        string vhd = Path.ChangeExtension(img, ".vhd");
        File.Copy(img, vhd, true);
        long size = new FileInfo(vhd).Length;
        var f = new byte[512]; var s = f.AsSpan();
        "conectix"u8.CopyTo(s);
        BinaryPrimitives.WriteUInt32BigEndian(s[8..], 2); BinaryPrimitives.WriteUInt32BigEndian(s[12..], 0x10000);
        BinaryPrimitives.WriteUInt64BigEndian(s[16..], ulong.MaxValue);
        "nyx "u8.CopyTo(s[28..]); "Wi2k"u8.CopyTo(s[36..]);
        BinaryPrimitives.WriteInt64BigEndian(s[40..], size); BinaryPrimitives.WriteInt64BigEndian(s[48..], size);
        BinaryPrimitives.WriteUInt16BigEndian(s[56..], (ushort)(size / 512 / 16 / 63)); f[58] = 16; f[59] = 63;
        BinaryPrimitives.WriteUInt32BigEndian(s[60..], 2);
        Guid.NewGuid().TryWriteBytes(s[68..]);
        uint sum = 0; foreach (var b in f) sum += b;
        BinaryPrimitives.WriteUInt32BigEndian(s[64..], ~sum);
        using var o = new FileStream(vhd, FileMode.Append); o.Write(f);
        return vhd;
    }

    public static async Task<int> Run(string dir, byte[] boot, byte[] pkg)
    {
        int bad = 0;
        void Check(string w, bool ok) { Console.WriteLine($"{(ok ? "ok    " : "ERRORE")} {w}"); if (!ok) bad++; }
        foreach (var name in new[] { "mac", "exfat", "vuoto" })
        {
            string vhd = Wrap(Path.Combine(dir, name + ".img"));
            var t = new StorageType { Id = 2, Vendor = new Guid("EC984AEC-A0F9-47e9-901F-71415A66345B") };
            int r = OpenVirtualDisk(ref t, vhd, 0x003f0000, 0, IntPtr.Zero, out var h);
            if (r == 0) r = AttachVirtualDisk(h, IntPtr.Zero, 0, 0, IntPtr.Zero, IntPtr.Zero);   // si stacca da solo alla chiusura
            if (r != 0) { Check($"{name}: collego il disco virtuale (errore {r})", false); continue; }
            try
            {
                var sb = new StringBuilder(260); int n = 520;
                GetVirtualDiskPhysicalPath(h, ref n, sb);
                Disks.TestDisk = int.Parse(sb.ToString().Replace(@"\\.\PhysicalDrive", ""));
                await Task.Delay(2500);
                UsbDisk? Me() => Disks.External().FirstOrDefault(d => d.Number == Disks.TestDisk);
                IpodInfo? Find() => Installer.Find(Me() is { } m ? [m] : []);
                var inst = new Installer(pkg, boot, Path.Combine(dir, "copie"));
                string last = ""; var p = new P(s => { if (s.Text != last) Console.WriteLine($"         {s.Fraction * 100,3:0}% {last = s.Text}"); });

                var i = Find();
                Check($"{name}: trovato, va formattato ({i?.Format})", i?.State == IpodState.NeedsFormat);
                try { await inst.Install(i!, false, p); Check($"{name}: senza conferma si ferma", false); }
                catch (IpodException e) { Check($"{name}: senza conferma si ferma ({e.Message})", Find()?.State == IpodState.NeedsFormat); }
                var sw = Stopwatch.StartNew();
                await inst.Install(i!, true, p);
                i = Find();
                Check($"{name}: installato in {sw.Elapsed.TotalSeconds:0} s su {i?.Root}", i is { State: IpodState.Ready, Installed: Installed.NyxWave, HasBootloader: true, Root: not null });
                var di = new DriveInfo(i!.Root!);
                Check($"{name}: Windows vede {di.DriveFormat} \"{di.VolumeLabel}\" {di.TotalSize / 1000000} MB", di.DriveFormat == "FAT32" && di.VolumeLabel == "IPOD");

                var psi = new ProcessStartInfo("chkdsk.exe", i.Root![..2]) { RedirectStandardOutput = true };
                using (var c = Process.Start(psi)!) { await c.StandardOutput.ReadToEndAsync(); await c.WaitForExitAsync(); Check($"{name}: controllo del disco di Windows (codice {c.ExitCode})", c.ExitCode == 0); }

                Directory.CreateDirectory(i.Root + @"Musica"); File.WriteAllText(i.Root + @"Musica\brano.txt", "musica");
                File.WriteAllText(i.Root + @".rockbox\config.cfg", "volume: -20");
                await inst.Install(i, false, p);
                Check($"{name}: aggiornato, musica e impostazioni restano", File.Exists(i.Root + @"Musica\brano.txt") && File.ReadAllText(i.Root + @".rockbox\config.cfg") == "volume: -20");

                await inst.Remove(Find()!, p);
                i = Find();
                Check($"{name}: rimosso, musica intatta", i is { State: IpodState.Ready, Installed: Installed.Nothing, HasBootloader: false } && File.Exists(i.Root + @"Musica\brano.txt"));

                // finestra aperta sull'iPod: l'installazione normale deve riuscire lo stesso
                using (File.OpenRead(i!.Root + @"Musica\brano.txt")) await inst.Install(i, false, p);
                Check($"{name}: reinstallato con un file aperto", Find() is { Installed: Installed.NyxWave, HasBootloader: true });

                var copy = new DirectoryInfo(Path.Combine(dir, "copie")).GetFiles("*.nyxbackup").OrderBy(f => f.LastWriteTimeUtc).Last();
                inst.Restore(Find()!, copy.FullName, p);
                Check($"{name}: copia di sicurezza ripristinata", Find() is { HasBootloader: false });
                Console.WriteLine($"         rimozione sicura: {Volumes.Eject(Disks.TestDisk)} (un disco virtuale puo' non supportarla)");
            }
            catch (Exception e) { Check($"{name}: {e}", false); }
            finally { CloseHandle(h); await Task.Delay(1000); File.Delete(vhd); }
        }
        Console.WriteLine(bad == 0 ? "TUTTO OK" : $"{bad} ERRORI");
        return bad;
    }
    sealed class P(Action<Step> a) : IProgress<Step> { public void Report(Step s) => a(s); }
}
