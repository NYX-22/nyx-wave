// NYX Wave Installer - GNU GPL v2 o successiva.
// La logica del firmware deriva da ipodpatcher, (C) 2006-2009 Dave Chapman, progetto Rockbox.

using System.IO;

namespace NYXWave.Engine;

/// <summary>Accesso a un disco a settori. Posizioni e lunghezze sono multipli di SectorSize.</summary>
public interface IDisk : IDisposable
{
    int SectorSize { get; }
    long Length { get; }
    void Read(long offset, byte[] buffer, int index, int count);
    void Write(long offset, byte[] buffer, int index, int count);
}

public static class DiskExtensions
{
    public static byte[] ReadBytes(this IDisk d, long offset, int count)
    {
        var b = new byte[count];
        d.Read(offset, b, 0, count);
        return b;
    }
}

/// <summary>Errore con un messaggio adatto a chi usa il programma.</summary>
public sealed class IpodException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>Disco dentro un file: serve solo alle prove.</summary>
public sealed class ImageDisk : IDisk
{
    readonly FileStream _f;
    /// <summary>Solo per le prove: la scrittura numero N fallisce, come se si staccasse il cavo.</summary>
    public int FailAtWrite { get; set; } = -1;
    public int Writes { get; private set; }

    public ImageDisk(string path, int sectorSize = 512)
    {
        _f = new FileStream(path, FileMode.Open, FileAccess.ReadWrite);
        SectorSize = sectorSize;
    }

    public int SectorSize { get; }
    public long Length => _f.Length;

    void Check(long offset, int count)
    {
        if (offset % SectorSize != 0 || count % SectorSize != 0) throw new ArgumentException("Accesso non allineato al settore");
        if (offset < 0 || offset + count > Length) throw new IOException("Accesso fuori dal disco");
    }

    public void Read(long offset, byte[] buffer, int index, int count)
    {
        Check(offset, count);
        _f.Position = offset;
        _f.ReadExactly(buffer, index, count);
    }

    public void Write(long offset, byte[] buffer, int index, int count)
    {
        Check(offset, count);
        if (Writes++ == FailAtWrite) throw new IOException("Scrittura interrotta (prova)");
        _f.Position = offset;
        _f.Write(buffer, index, count);
    }

    public void Dispose() => _f.Dispose();
}
