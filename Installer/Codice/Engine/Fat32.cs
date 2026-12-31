// NYX Wave Installer - GNU GPL v2 o successiva.
// La logica del firmware deriva da ipodpatcher, (C) 2006-2009 Dave Chapman, progetto Rockbox.

using System.Buffers.Binary;
using System.Text;

using System.IO;

namespace NYXWave.Engine;

/// <summary>Prepara la partizione dati in FAT32, con gli stessi valori usati da Rockbox. Cancella la musica.</summary>
public static class Fat32
{
    const uint Reserved = 32, Fats = 2, BackupSector = 6;

    /// <summary>La formattazione è possibile solo sui dischi con settori da 512 byte, come nell'originale.</summary>
    public static bool CanFormat(IpodLayout l) => l.SectorSize == 512;

    /// <summary>Partizione dati da creare: quella esistente, oppure tutto lo spazio dopo il firmware se manca.</summary>
    public static Partition Target(IDisk disk, IpodLayout l)
    {
        if (l.Format != DataFormat.Missing) return l.Data;
        long start = l.Firmware.Start + l.Firmware.Size;
        return new Partition(start, disk.Length / l.SectorSize - start, 0x0b);
    }

    public static void Format(IDisk disk, IpodLayout l, uint volumeId, IProgress<double>? progress = null, int sectorsPerTrack = 63, int heads = 255, string? label = null)
    {
        if (!CanFormat(l)) throw new IpodException(L.T("Questo iPod usa settori da 2048 byte: va ripristinato da iTunes per Windows, poi si può installare NYX Wave.", "This iPod uses 2048-byte sectors. Restore it with iTunes on Windows first, then install NYX Wave."));
        var p = Target(disk, l);
        if (p.Size < 1024 * 1024) throw new IpodException(L.T("La memoria dell'iPod è troppo piccola.", "The iPod's storage is too small."));
        if (p.Size > uint.MaxValue || p.Start > uint.MaxValue) throw new IpodException(L.T("La memoria dell'iPod supera i 2 TB: FAT32 non basta.", "The iPod's storage is over 2 TB, more than FAT32 can handle."));

        const int bps = 512;
        uint total = (uint)p.Size;
        long mb = p.Size * bps / (1024 * 1024);
        uint spc = mb > 32768 ? 64u : mb > 16384 ? 32u : mb > 8192 ? 16u : mb > 512 ? 8u : 1u;
        uint fat = (uint)(4UL * (total - Reserved) / (spc * bps + 4UL * Fats)) + 1;
        uint user = total - Reserved - Fats * fat;
        long system = Reserved + (long)Fats * fat + spc;

        var zero = new byte[1024 * 1024];
        long basePos = p.Start * bps;
        for (long done = 0, bytes = system * bps; done < bytes; done += zero.Length)
        {
            int n = (int)Math.Min(zero.Length, bytes - done);
            disk.Write(basePos + done, zero, 0, n);
            progress?.Report((done + n) / (double)bytes);
        }

        var b = new byte[2 * bps];
        var s = b.AsSpan();
        new byte[] { 0xEB, 0x5A, 0x90 }.CopyTo(b, 0);
        Encoding.ASCII.GetBytes("MSWIN4.1").CopyTo(b, 3);
        BinaryPrimitives.WriteUInt16LittleEndian(s[11..], bps);
        b[13] = (byte)spc;
        BinaryPrimitives.WriteUInt16LittleEndian(s[14..], (ushort)Reserved);
        b[16] = (byte)Fats;
        b[21] = 0xF8;
        BinaryPrimitives.WriteUInt16LittleEndian(s[24..], (ushort)sectorsPerTrack);
        BinaryPrimitives.WriteUInt16LittleEndian(s[26..], (ushort)heads);
        BinaryPrimitives.WriteUInt32LittleEndian(s[28..], (uint)p.Start);   // l'originale lo troncava a 16 bit
        BinaryPrimitives.WriteUInt32LittleEndian(s[32..], total);
        BinaryPrimitives.WriteUInt32LittleEndian(s[36..], fat);
        BinaryPrimitives.WriteUInt32LittleEndian(s[44..], 2);
        BinaryPrimitives.WriteUInt16LittleEndian(s[48..], 1);
        BinaryPrimitives.WriteUInt16LittleEndian(s[50..], (ushort)BackupSector);
        b[64] = 0x80;
        b[66] = 0x29;
        BinaryPrimitives.WriteUInt32LittleEndian(s[67..], volumeId);
        Encoding.ASCII.GetBytes((label ?? "NO NAME").PadRight(11) + "FAT32   ").CopyTo(b, 71);
        b[510] = 0x55; b[511] = 0xaa;
        BinaryPrimitives.WriteUInt32LittleEndian(s[bps..], 0x41615252);
        BinaryPrimitives.WriteUInt32LittleEndian(s[(bps + 484)..], 0x61417272);
        BinaryPrimitives.WriteUInt32LittleEndian(s[(bps + 488)..], user / spc - 1);
        BinaryPrimitives.WriteUInt32LittleEndian(s[(bps + 492)..], 3);
        BinaryPrimitives.WriteUInt32LittleEndian(s[(bps + 508)..], 0xaa550000);

        var f = new byte[bps];
        BinaryPrimitives.WriteUInt32LittleEndian(f, 0x0ffffff8);
        BinaryPrimitives.WriteUInt32LittleEndian(f.AsSpan(4), 0x0fffffff);
        BinaryPrimitives.WriteUInt32LittleEndian(f.AsSpan(8), 0x0fffffff);
        for (uint i = 0; i < Fats; i++) disk.Write(basePos + (Reserved + i * (long)fat) * bps, f, 0, bps);
        if (label != null)      // il nome vero sta nella cartella principale, che comincia subito dopo le tabelle
        {
            var root = new byte[bps];
            Encoding.ASCII.GetBytes(label.PadRight(11)).CopyTo(root, 0);
            root[11] = 0x08;
            disk.Write(basePos + (Reserved + (long)Fats * fat) * bps, root, 0, bps);
        }
        disk.Write(basePos + BackupSector * bps, b, 0, b.Length);
        disk.Write(basePos, b, 0, b.Length);

        // La tabella delle partizioni per ultima: se ci si ferma prima, l'iPod è ancora riconoscibile e si riprova.
        var mbr = new byte[bps];
        PutPart(mbr, 0, 0, l.Firmware);
        PutPart(mbr, 1, 0x0b, p);
        mbr[510] = 0x55; mbr[511] = 0xaa;
        disk.Write(0, mbr, 0, bps);
        if (!disk.ReadBytes(0, bps).AsSpan().SequenceEqual(mbr) || !disk.ReadBytes(basePos, 2 * bps).AsSpan().SequenceEqual(b))
            throw new IpodException(L.T("La formattazione non è riuscita: quello che rileggo non è quello che ho scritto.", "Formatting failed: the data read back doesn't match what was written."));
    }

    static void PutPart(byte[] mbr, int i, byte type, Partition p)
    {
        var e = mbr.AsSpan(0x1be + 16 * i);
        e[4] = type;
        BinaryPrimitives.WriteUInt32LittleEndian(e[8..], (uint)p.Start);
        BinaryPrimitives.WriteUInt32LittleEndian(e[12..], (uint)p.Size);
    }
}
