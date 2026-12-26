// NYX Wave Installer - GNU GPL v2 o successiva.
// La logica del firmware deriva da ipodpatcher, (C) 2006-2009 Dave Chapman, progetto Rockbox.

using System.Buffers.Binary;
using System.Text;

using System.IO;

namespace NYXWave.Engine;

public enum DataFormat
{
    Fat32,       // pronto per NYX Wave
    Mac,         // mappa partizioni Apple + HFS+
    NotFat32,    // partizione dati presente, ma con un altro formato o rovinata
    Missing      // partizione dati assente
}

public readonly record struct Partition(long Start, long Size, int Type);

/// <summary>Legge le partizioni di un iPod e dice com'è formattato.</summary>
public sealed class IpodLayout
{
    const int HfsType = 0xffff;

    public required int SectorSize { get; init; }
    public required bool IsMac { get; init; }
    public required Partition Firmware { get; init; }
    public required Partition Data { get; init; }
    public required DataFormat Format { get; init; }

    public long FirmwareOffset => Firmware.Start * SectorSize;
    public long FirmwareBytes => Firmware.Size * SectorSize;

    /// <summary>Restituisce null se il disco non ha la struttura di un iPod.</summary>
    public static IpodLayout? TryRead(IDisk disk)
    {
        int ss = disk.SectorSize;
        var s0 = disk.ReadBytes(0, ss);
        var parts = new Partition[4];
        bool mac;

        if (s0[510] == 0x55 && s0[511] == 0xaa)
        {
            mac = false;
            for (int i = 0; i < 4; i++)
            {
                var e = s0.AsSpan(0x1be + 16 * i, 16);
                parts[i] = new Partition(BinaryPrimitives.ReadUInt32LittleEndian(e[8..]),
                                         BinaryPrimitives.ReadUInt32LittleEndian(e[12..]), e[4]);
            }
        }
        else if (s0[0] == 'E' && s0[1] == 'R')
        {
            mac = true;
            int mul = s0[2] / 2, n = 0;
            long entries = 1;
            for (long blk = 1; blk <= entries && blk < 256 && n < 4; blk++)
            {
                long pos = blk * mul * 512;
                var sec = disk.ReadBytes(pos / ss * ss, ss).AsSpan((int)(pos % ss));
                if (sec.Length < 512 || sec[0] != 'P' || sec[1] != 'M') break;
                entries = BinaryPrimitives.ReadUInt32BigEndian(sec[4..]);
                long start = BinaryPrimitives.ReadUInt32BigEndian(sec[8..]);
                long size = BinaryPrimitives.ReadUInt32BigEndian(sec[12..]);
                string type = Encoding.ASCII.GetString(sec.Slice(48, 32)).TrimEnd('\0');
                if (type == "Apple_MDFW") parts[n++] = new Partition(start, size, 0);
                else if (type == "Apple_HFS") parts[n++] = new Partition(start, size, HfsType);
            }
        }
        else return null;

        var fw = parts[0];
        long total = disk.Length / ss;
        if (fw.Type != 0 || fw.Start == 0 || fw.Size == 0 || fw.Start + fw.Size > total) return null;

        var data = parts[1];
        DataFormat format;
        if (data.Size == 0 || data.Start < fw.Start + fw.Size || data.Start + data.Size > total) format = DataFormat.Missing;
        else if (mac || data.Type == HfsType) format = DataFormat.Mac;
        else format = data.Type is 0x0b or 0x0c && LooksFat32(disk, data) ? DataFormat.Fat32 : DataFormat.NotFat32;

        return new IpodLayout { SectorSize = ss, IsMac = mac, Firmware = fw, Data = data, Format = format };
    }

    static bool LooksFat32(IDisk disk, Partition p)
    {
        var b = disk.ReadBytes(p.Start * disk.SectorSize, disk.SectorSize);
        return b[510] == 0x55 && b[511] == 0xaa
            && BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(11)) == disk.SectorSize
            && BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(22)) == 0       // FAT12/16 avrebbero un valore qui
            && BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(36)) != 0
            && Encoding.ASCII.GetString(b, 82, 5) == "FAT32";
    }
}
