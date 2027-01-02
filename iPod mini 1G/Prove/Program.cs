// Prove del motore su iPod finti dentro file, mai su dischi veri.
using System.Buffers.Binary;
using System.Text;
using NYXWave.Engine;

string cmd = args[0], dir = args[1];
Directory.CreateDirectory(dir);
byte[] bootFile = File.ReadAllBytes(args[2]);

if (cmd is "windows" or "linux")
{
    using var log = new StreamWriter(args[4]) { AutoFlush = true };
    Console.SetOut(log);
    return await Vhd.Run(dir, bootFile, File.ReadAllBytes(args[3]));
}
if (cmd == "crea") { foreach (var c in Fake.All) Fake.Create(Path.Combine(dir, c.Name + ".img"), c); return 0; }

int bad = 0;
void Check(string what, bool ok) { Console.WriteLine($"{(ok ? "ok    " : "ERRORE")} {what}"); if (!ok) Interlocked.Increment(ref bad); }
bool Throws(Action a, out string msg) { try { a(); msg = ""; return false; } catch (IpodException e) { msg = e.Message; return true; } }

var boot = Firmware.UnpackBootloader(bootFile);
var broken = (byte[])bootFile.Clone(); broken[500] ^= 1;
Check("bootloader rovinato rifiutato", Throws(() => Firmware.UnpackBootloader(broken), out _));

Parallel.ForEach(Fake.All, new ParallelOptions { MaxDegreeOfParallelism = 4 }, c =>
{
    string src = Path.Combine(dir, c.Name + ".img"), dst = Path.Combine(dir, c.Name + ".nostro.img");
    File.Copy(src, dst, true);
    using var d = new ImageDisk(dst, c.Sector);
    var l = IpodLayout.TryRead(d);
    Check($"{c.Name}: riconosciuto come {c.Expect}", l?.Format == c.Expect && Firmware.Peek(d, l!)?.Version == c.Version);
    if (l == null) return;
    var before = Firmware.Read(d, l);
    if (c.Version != 0x40) { Check($"{c.Name}: modello rifiutato", Throws(() => before.AddBootloader(boot), out _)); return; }
    if (c.Full) { Check($"{c.Name}: senza spazio rifiutato", Throws(() => before.AddBootloader(boot), out var m)); Console.WriteLine("       " + m); return; }
    Check($"{c.Name}: somma di controllo Apple", before.ChecksumOk);

    if (c.Expect != DataFormat.Fat32)
    {
        if (c.Sector == 512) { Fat32.Format(d, l, 0, null, 0, 0); l = IpodLayout.TryRead(d)!; Check($"{c.Name}: ora e' FAT32", l.Format == DataFormat.Fat32 && !l.IsMac); }
        else { Check($"{c.Name}: formattazione rifiutata", Throws(() => Fat32.Format(d, l, 0), out _)); return; }
        Check($"{c.Name}: firmware intatto dopo la formattazione", Firmware.Read(d, l).Current.AsSpan().SequenceEqual(before.Original));
    }
    var images = Fake.Contents(before);
    before.AddBootloader(boot);
    before.Write(d, l);
    var after = Firmware.Read(d, l);
    Check($"{c.Name}: bootloader presente e somma giusta", after.HasBootloader && after.ChecksumOk);
    Check($"{c.Name}: immagini Apple identiche", Fake.Contents(after).Skip(1).SequenceEqual(images.Skip(1)) && after.Images.Count == before.Images.Count);

    // interruzioni in ogni punto della scrittura: deve tornare tutto com'era
    int good = 0, tried = 0;
    string t = Path.Combine(dir, c.Name + ".interrotto.img");
    File.Copy(src, t, true);
    for (int k = 0; k < 40; k += 3)
    {
        using var x = new ImageDisk(t, c.Sector);
        var xl = IpodLayout.TryRead(x)!;
        var fw = Firmware.Read(x, xl); fw.AddBootloader(boot);
        x.FailAtWrite = k;
        try { fw.Write(x, xl); x.FailAtWrite = -1; fw.Replace(before.Original); fw.Write(x, xl); break; }
        catch (IpodException) { tried++; x.FailAtWrite = -1; if (Firmware.Read(x, xl).Current.AsSpan().SequenceEqual(fw.Original)) good++; }
    }
    Check($"{c.Name}: {good}/{tried} interruzioni recuperate", good == tried);

    // togliere il bootloader
    string rm = Path.Combine(dir, c.Name + ".tolto.img");
    d.Dispose(); File.Copy(dst, rm, true);
    using var r = new ImageDisk(rm, c.Sector);
    var rf = Firmware.Read(r, l); rf.RemoveBootloader(); rf.Write(r, l);
    var rb = Firmware.Read(r, l);
    Check($"{c.Name}: tolto, il sistema Apple e' quello di prima", !rb.HasBootloader && rb.ChecksumOk && Fake.Contents(rb)[0].StartsWith(images[0].TrimEnd('0')) );
    // rimettere la copia
    rb.Replace(before.Original); rb.Write(r, l);
    Check($"{c.Name}: copia ripristinata identica", Firmware.Read(r, l).Current.AsSpan().SequenceEqual(before.Original));
});

// copia dei file: nuova, sopra un altro Rockbox, aggiornamento
var pkg = File.ReadAllBytes(args[3]);
string root = Path.Combine(dir, "radice"); if (Directory.Exists(root)) Directory.Delete(root, true);
Directory.CreateDirectory(Path.Combine(root, ".rockbox")); File.WriteAllText(Path.Combine(root, ".rockbox", "mio.txt"), "x");
Installer.CopyFiles(pkg, root);
Check("altro Rockbox messo da parte", File.Exists(Path.Combine(root, ".rockbox-prima", "mio.txt")) && Installer.WhatIsInstalled(root) == Installed.NyxWave);
File.WriteAllText(Path.Combine(root, ".rockbox", "config.cfg"), "volume: -20");
File.Delete(Path.Combine(root, ".rockbox", "rockbox.ipod"));
Installer.CopyFiles(pkg, root);
Check("aggiornamento: impostazioni tenute, programma rimesso", File.ReadAllText(Path.Combine(root, ".rockbox", "config.cfg")) == "volume: -20"
    && File.Exists(Path.Combine(root, ".rockbox", "rockbox.ipod")) && !Directory.Exists(Path.Combine(root, ".rockbox-prima-2")));
Console.WriteLine(bad == 0 ? "TUTTO OK" : $"{bad} ERRORI");
return bad;

record Case(string Name, DataFormat Expect, int Sector = 512, int Version = 0x40, int Gap = 0, bool Full = false, int Dir = 3);

static class Fake
{
    public static readonly Case[] All =
    [
        new("win", DataFormat.Fat32, Gap: 0x200),
        new("win-largo", DataFormat.Fat32, Gap: 0x100000),
        new("win2048", DataFormat.Fat32, Sector: 2048, Gap: 0x800),
        new("mac", DataFormat.Mac, Gap: 0x200),
        new("mac2048", DataFormat.Mac, Sector: 2048),
        new("exfat", DataFormat.NotFat32, Gap: 0x200),
        new("vuoto", DataFormat.Missing, Gap: 0x200),
        new("mini2g", DataFormat.Fat32, Version: 0x70),
        new("video", DataFormat.Fat32, Version: 0xb0),
        new("win-v2", DataFormat.Fat32, Gap: 0x200, Dir: 2),
        new("pieno", DataFormat.Fat32, Gap: 0x200, Full: true),
    ];

    public static List<string> Contents(Firmware f) => [.. f.Images.Select(i =>
    {
        int n = (int)(i.EntryOffset != 0 ? i.EntryOffset : i.Length);
        int ss = f.Current.Length % 2048 == 0 && BinaryPrimitives.ReadUInt32LittleEndian(f.Current.AsSpan(0x1f0)) == 2048 ? 2048 : 512;
        return Convert.ToHexString(f.Current, (f.Current[0x10a] == 2 ? 0 : ss) + (int)i.DevOffset, n);
    })];

    public static void Create(string path, Case c)
    {
        int ss = c.Sector, fwStart = c.Expect == DataFormat.Mac ? 64 : 63;
        int fwSectors = 24 * 1024 * 1024 / ss;
        long dataStart = fwStart + fwSectors, dataSectors = 600L * 1024 * 1024 / ss, total = dataStart + dataSectors + 100;
        using var f = new FileStream(path, FileMode.Create);
        f.SetLength(total * ss);
        var rnd = new Random(42);

        var fw = new byte[fwSectors * ss];
        Encoding.ASCII.GetBytes("{{~~  /-----\\   {{~~ /       \\  {{~~|         | {{~~| S T O P | {{~~|         | {{~~ \\       /  {{~~  \\-----/   Copyright(C) 2001 Apple Computer, Inc." + new string('-', 105)).CopyTo(fw, 0);
        "]ih["u8.CopyTo(fw.AsSpan(0x100));
        BinaryPrimitives.WriteUInt32LittleEndian(fw.AsSpan(0x104), 0x4000);
        BinaryPrimitives.WriteUInt16LittleEndian(fw.AsSpan(0x10a), (ushort)c.Dir);
        BinaryPrimitives.WriteInt32LittleEndian(fw.AsSpan(0x1f0), ss);
        int[] len = [7_300_100, 5_000_000, c.Full ? 12_840_000 : 1_000_001];
        string[] names = ["soso", "crsr", "dpua"];
        int dev = 0x4800;
        for (int i = 0; i < 3; i++)
        {
            var body = new byte[len[i]]; rnd.NextBytes(body);
            body.CopyTo(fw, (c.Dir == 2 ? 0 : ss) + dev);
            var e = fw.AsSpan(0x4200 + 40 * i);
            "!ATA"u8.CopyTo(e); Encoding.ASCII.GetBytes(names[i]).CopyTo(e[4..]);
            BinaryPrimitives.WriteInt32LittleEndian(e[12..], dev);
            BinaryPrimitives.WriteInt32LittleEndian(e[16..], len[i]);
            BinaryPrimitives.WriteUInt32LittleEndian(e[20..], 0x10000000);
            BinaryPrimitives.WriteUInt32LittleEndian(e[28..], (uint)body.Sum(b => (long)b));
            BinaryPrimitives.WriteInt32LittleEndian(e[32..], c.Version << 8 | 0x11);
            BinaryPrimitives.WriteUInt32LittleEndian(e[36..], 0xffffffff);
            dev = ((dev + len[i] + ss - 1) & ~(ss - 1)) + (i == 0 ? c.Gap / ss * ss : 0);
        }
        f.Position = (long)fwStart * ss; f.Write(fw);

        var s = new byte[ss];
        if (c.Expect == DataFormat.Mac)
        {
            s[0] = (byte)'E'; s[1] = (byte)'R'; BinaryPrimitives.WriteUInt16BigEndian(s.AsSpan(2), (ushort)ss);
            f.Position = 0; f.Write(s);
            (string, long, long)[] pm = [("Apple_partition_map", 1, 63), ("Apple_MDFW", fwStart, fwSectors), ("Apple_HFS", dataStart, dataSectors)];
            for (int i = 0; i < pm.Length; i++)
            {
                var p = new byte[ss]; p[0] = (byte)'P'; p[1] = (byte)'M';
                BinaryPrimitives.WriteInt32BigEndian(p.AsSpan(4), pm.Length);
                BinaryPrimitives.WriteUInt32BigEndian(p.AsSpan(8), (uint)pm[i].Item2);
                BinaryPrimitives.WriteUInt32BigEndian(p.AsSpan(12), (uint)pm[i].Item3);
                Encoding.ASCII.GetBytes(pm[i].Item1).CopyTo(p, 48);
                f.Position = (i + 1L) * ss; f.Write(p);
            }
            return;
        }
        void Part(int i, byte type, long start, long size)
        {
            var e = s.AsSpan(0x1be + 16 * i); e[4] = type;
            BinaryPrimitives.WriteUInt32LittleEndian(e[8..], (uint)start); BinaryPrimitives.WriteUInt32LittleEndian(e[12..], (uint)size);
        }
        Part(0, 0, fwStart, fwSectors);
        if (c.Expect != DataFormat.Missing) Part(1, (byte)(c.Expect == DataFormat.Fat32 ? 0x0b : 7), dataStart, dataSectors);
        s[510] = 0x55; s[511] = 0xaa; f.Position = 0; f.Write(s);
        if (c.Expect == DataFormat.Fat32)
        {
            var b = new byte[ss];
            BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(11), (ushort)ss); b[36] = 1; b[510] = 0x55; b[511] = 0xaa;
            Encoding.ASCII.GetBytes("FAT32   ").CopyTo(b, 82);
            f.Position = dataStart * ss; f.Write(b);
        }
    }
}
