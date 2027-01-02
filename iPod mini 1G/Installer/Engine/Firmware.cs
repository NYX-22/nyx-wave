// NYX Wave Installer - GNU GPL v2 o successiva.
// La logica del firmware deriva da ipodpatcher, (C) 2006-2009 Dave Chapman, progetto Rockbox.

using System.Buffers.Binary;
using System.Text;

using System.IO;

namespace NYXWave.Engine;

/// <summary>
/// Partizione firmware dell'iPod tenuta in memoria: si modifica qui e si scrive solo quando tutto torna.
/// </summary>
public sealed class Firmware
{
    public const int MiniVersion = 0x40;    // iPod mini 1a generazione
    public const int Mini2Version = 0x70;   // iPod mini 2a generazione: un altro firmware
    const int MiniModelNumber = 9;
    const string MiniModelName = "mini";
    const int MaxPartition = 512 * 1024 * 1024;
    const int EntrySize = 40;

    static readonly byte[] StopSign = Encoding.ASCII.GetBytes(
        "{{~~  /-----\\   {{~~ /       \\  {{~~|         | {{~~| S T O P | {{~~|         | {{~~ \\       /  {{~~  \\-----/   Copyright(C) 2001 Apple Computer, Inc." + new string('-', 105) + "\0");

    public sealed record Image(string Type, uint DevOffset, uint Length, uint EntryOffset, uint Checksum, uint Version);

    readonly int _ss;
    readonly byte[] _original;
    byte[] _data;
    int _dir;           // posizione della directory nella partizione
    int _base;          // da dove si contano i DevOffset
    List<Image> _images = [];

    Firmware(byte[] data, int sectorSize)
    {
        _ss = sectorSize;
        _original = data;
        _data = (byte[])data.Clone();
        Parse();
    }

    public IReadOnlyList<Image> Images => _images;
    public byte[] Original => _original;
    public byte[] Current => _data;
    public bool HasBootloader => _images[0].EntryOffset != 0;
    public int ModelVersion => (int)(_images[0].Version >> 8);
    public bool IsMini => ModelVersion == MiniVersion;
    public bool ChecksumOk => _images[0] is var o && Sum(_data, _base + (int)o.DevOffset, (int)o.Length) == o.Checksum;

    public static Firmware Read(IDisk disk, IpodLayout layout, IProgress<double>? progress = null)
    {
        if (layout.FirmwareBytes > MaxPartition) throw new IpodException(L.T("La partizione di sistema dell'iPod ha una dimensione insolita.", "The iPod's system partition has an unusual size."));
        var data = new byte[(int)layout.FirmwareBytes];
        Chunks(data.Length, (pos, n) =>
        {
            disk.Read(layout.FirmwareOffset + pos, data, pos, n);
            progress?.Report((pos + n) / (double)data.Length);
        });
        return new Firmware(data, disk.SectorSize);
    }

    /// <summary>Legge solo l'inizio della partizione: basta per riconoscere il modello. Null se non è un iPod.</summary>
    public static (int Version, bool HasBootloader)? Peek(IDisk disk, IpodLayout layout)
    {
        int n = (int)Math.Min(layout.FirmwareBytes, 256 * 1024);
        var head = disk.ReadBytes(layout.FirmwareOffset, n);
        try
        {
            var (images, _, _) = ParseDirectory(head, disk.SectorSize);
            return ((int)(images[0].Version >> 8), images[0].EntryOffset != 0);
        }
        catch (IpodException) { return null; }
    }

    void Parse()
    {
        (_images, _dir, _base) = ParseDirectory(_data, _ss);
        // Il sistema Apple deve venire prima delle altre immagini e tutto deve stare dentro la partizione.
        long ososEnd = (long)_images[0].DevOffset + _images[0].Length;
        for (int i = 0; i < _images.Count; i++)
        {
            var m = _images[i];
            if (_base + (long)m.DevOffset + m.Length > _data.Length || m.EntryOffset > m.Length || (i > 0 && m.DevOffset < ososEnd))
                throw new IpodException(L.T("Il firmware Apple su questo iPod ha una struttura insolita: per sicurezza non lo modifico.", "The Apple firmware on this iPod has an unusual layout. To be safe, it won't be changed."));
        }
    }

    static (List<Image>, int Dir, int Base) ParseDirectory(byte[] d, int ss)
    {
        if (d.Length < 0x200 || !d.AsSpan(0, StopSign.Length).SequenceEqual(StopSign) || !d.AsSpan(0x100, 4).SequenceEqual("]ih["u8))
            throw new IpodException(L.T("Non trovo il firmware Apple su questo iPod.", "Apple's firmware wasn't found on this iPod."));
        int version = BinaryPrimitives.ReadUInt16LittleEndian(d.AsSpan(0x10a));
        if (version is not (2 or 3)) throw new IpodException(L.T("Il firmware Apple su questo iPod ha una versione sconosciuta.", "The Apple firmware on this iPod is an unknown version."));

        long dir = BinaryPrimitives.ReadUInt32LittleEndian(d.AsSpan(0x104)) + 0x200L;
        var images = new List<Image>();
        for (long p = dir; images.Count < 10 && p + EntrySize <= d.Length; p += EntrySize)
        {
            var e = d.AsSpan((int)p, EntrySize);
            if (!e[..4].SequenceEqual("!ATA"u8)) break;
            uint U(int o) => BinaryPrimitives.ReadUInt32LittleEndian(d.AsSpan((int)p + o));
            var type = new string([.. Encoding.ASCII.GetString(e.Slice(4, 4)).Reverse()]);
            images.Add(new Image(type, U(12), U(16), U(24), U(28), U(32)));
        }
        if (images.Count == 0 || images[0].Type != "osos")
            throw new IpodException(L.T("Non trovo il sistema originale Apple su questo iPod.", "Apple's original system wasn't found on this iPod."));
        // La directory sta tutta in un settore, come si aspetta il bootloader Apple.
        if (dir / ss != (dir + images.Count * EntrySize - 1) / ss)
            throw new IpodException(L.T("Il firmware Apple su questo iPod ha una struttura insolita: per sicurezza non lo modifico.", "The Apple firmware on this iPod has an unusual layout. To be safe, it won't be changed."));
        return (images, (int)dir, version == 2 && images.Count > 1 ? 0 : ss);
    }

    /// <summary>Controlla un file .ipod per iPod mini 1G e ne restituisce il contenuto.</summary>
    public static byte[] UnpackBootloader(byte[] file)
    {
        if (file.Length <= 8 || Encoding.ASCII.GetString(file, 4, 4) != MiniModelName)
            throw new IpodException(L.T("Il bootloader non è quello per iPod mini di prima generazione.", "The bootloader isn't the one for the 1st generation iPod mini."));
        var body = file[8..];
        if (Sum(body, 0, body.Length) + MiniModelNumber != BinaryPrimitives.ReadUInt32BigEndian(file))
            throw new IpodException(L.T("Il bootloader dentro il programma è danneggiato.", "The bootloader inside this program is damaged."));
        return body;
    }

    /// <summary>Accoda il bootloader al sistema Apple, che resta intero e avviabile.</summary>
    public void AddBootloader(byte[] boot)
    {
        if (!IsMini) throw new IpodException(L.T("Questo iPod non è un iPod mini di prima generazione.", "This isn't a 1st generation iPod mini."));
        var osos = _images[0];
        int entry = osos.EntryOffset != 0 ? (int)osos.EntryOffset : Align((int)osos.Length);
        int padded = Align(boot.Length);
        long end = (long)osos.DevOffset + entry + padded;
        int delta = 0;

        long next = _images.Count > 1 ? _images.Skip(1).Min(i => (long)i.DevOffset) : long.MaxValue;
        if (end > next)
        {
            delta = (int)(end - next) + _ss;
            int from = (int)next + _base - _ss;
            int to = Align((int)_images.Skip(1).Max(i => (long)i.DevOffset + i.Length) + _base);
            if ((long)to + delta > _data.Length) throw new IpodException(L.T("Nella partizione di sistema dell'iPod non c'è abbastanza spazio.", "There isn't enough space in the iPod's system partition."));
            Buffer.BlockCopy(_data, from, _data, from + delta, to - from);
        }
        int pos = _base + (int)osos.DevOffset;
        if ((long)pos + entry + padded > _data.Length) throw new IpodException(L.T("Nella partizione di sistema dell'iPod non c'è abbastanza spazio.", "There isn't enough space in the iPod's system partition."));

        Array.Clear(_data, pos + entry, padded);
        boot.CopyTo(_data, pos + entry);

        Put(16, (uint)(entry + boot.Length));
        Put(24, (uint)entry);
        Put(28, Sum(_data, pos, entry + boot.Length));
        Put(36, 0xffffffff);
        for (int i = 1; delta > 0 && i < _images.Count; i++) Put(i * EntrySize + 12, _images[i].DevOffset + (uint)delta);
        Parse();
    }

    /// <summary>Toglie il bootloader: l'iPod torna ad avviare solo il sistema Apple.</summary>
    public void RemoveBootloader()
    {
        if (!HasBootloader) return;
        int length = (int)_images[0].EntryOffset;
        Put(16, (uint)length);
        Put(24, 0);
        Put(28, Sum(_data, _base + (int)_images[0].DevOffset, length));
        Parse();
    }

    /// <summary>Riporta in memoria una copia di sicurezza fatta su questo stesso iPod.</summary>
    public void Replace(byte[] backup)
    {
        if (backup.Length != _original.Length) throw new IpodException(L.T("Questa copia appartiene a un altro iPod: la dimensione non corrisponde.", "This backup belongs to another iPod: the size doesn't match."));
        if (!new Firmware(backup, _ss).IsMini) throw new IpodException(L.T("Questa copia non viene da un iPod mini di prima generazione.", "This backup doesn't come from a 1st generation iPod mini."));
        _data = (byte[])backup.Clone();
        Parse();
    }

    /// <summary>
    /// Scrive solo le parti cambiate, dalla fine verso l'inizio: la directory, che le rende attive, è l'ultima.
    /// Poi rilegge tutto. Se qualcosa non torna rimette com'era prima.
    /// </summary>
    public void Write(IDisk disk, IpodLayout layout, IProgress<double>? progress = null)
    {
        try
        {
            WriteDifferences(disk, layout, _original, _data, progress);
            Verify(disk, layout, _data);
        }
        catch (Exception e)
        {
            try
            {
                WriteDifferences(disk, layout, null, _original, null);
                Verify(disk, layout, _original);
            }
            catch (Exception)
            {
                throw new IpodException(L.T("La scrittura si è interrotta e non sono riuscito a rimettere tutto com'era. ", "Writing was interrupted and the previous state couldn't be put back. ")
                    + L.T("Ricollega l'iPod e usa \"Ripristina una copia\": la copia di sicurezza è sul PC.", "Plug the iPod back in and use \"Restore a backup\": the backup is on your PC."), e);
            }
            throw new IpodException(L.T("La scrittura non è riuscita: ho rimesso il sistema dell'iPod com'era prima.", "Writing failed. The iPod's system has been put back as it was."), e);
        }
    }

    static void WriteDifferences(IDisk disk, IpodLayout l, byte[]? before, byte[] after, IProgress<double>? progress)
    {
        var todo = new List<(int Pos, int Count)>();
        Chunks(after.Length, (pos, n) =>
        {
            if (before == null || !before.AsSpan(pos, n).SequenceEqual(after.AsSpan(pos, n))) todo.Add((pos, n));
        }, 64 * 1024);
        for (int i = todo.Count - 1, done = 0; i >= 0; i--)
        {
            disk.Write(l.FirmwareOffset + todo[i].Pos, after, todo[i].Pos, todo[i].Count);
            progress?.Report(++done / (double)todo.Count);
        }
    }

    static void Verify(IDisk disk, IpodLayout l, byte[] expected)
    {
        var buf = new byte[1024 * 1024];
        Chunks(expected.Length, (pos, n) =>
        {
            disk.Read(l.FirmwareOffset + pos, buf, 0, n);
            if (!buf.AsSpan(0, n).SequenceEqual(expected.AsSpan(pos, n))) throw new IOException(L.T($"Verifica fallita a {pos:x}", $"Verification failed at {pos:x}"));
        });
    }

    static void Chunks(int total, Action<int, int> action, int size = 1024 * 1024)
    {
        for (int pos = 0; pos < total; pos += size) action(pos, Math.Min(size, total - pos));
    }

    int Align(int v) => (v + _ss - 1) & ~(_ss - 1);
    void Put(int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(_data.AsSpan(_dir + offset), value);

    static uint Sum(byte[] b, int start, int count)
    {
        uint s = 0;
        for (int i = start, e = start + count; i < e; i++) s += b[i];
        return s;
    }
}
