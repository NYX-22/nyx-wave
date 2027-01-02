// NYX Wave Installer - GNU GPL v2 o successiva.
// Il protocollo deriva da mks5lboot, (C) 2015 Cástor Muñoz, progetto Rockbox.

using System.Buffers.Binary;
using System.IO;

namespace NYXWave.Engine;

/// <summary>Un iPod in modalità DFU, aperto. Una richiesta non riuscita lancia IOException.</summary>
public interface IDfuPipe : IDisposable
{
    void Out(byte request, ushort value, byte[] data);
    byte[] In(byte request, ushort value, int length);
}

/// <summary>Manda un programma all'iPod in modalità DFU, che lo esegue subito.</summary>
public static class Dfu
{
    const byte Download = 1, GetStatus = 3, GetState = 5;
    const int Idle = 2, Busy = 4, DownloadIdle = 5, ManifestSync = 6, Manifest = 7, ManifestWaitReset = 8;
    const int Packet = 2048, MaxSize = 128 * 1024;

    /// <summary>Controlla che sia un'immagine per il processore dell'iPod Classic.</summary>
    public static bool LooksValid(byte[] image) => image.Length is > 0x600 and <= MaxSize && image.AsSpan(0, 8).SequenceEqual("87021.0\x03"u8);

    /// <summary>L'immagine seguita dalla somma di controllo, com'è spedita.</summary>
    public static byte[] WithChecksum(byte[] image)
    {
        uint crc = 0xffffffff;
        foreach (byte b in image)
        {
            crc ^= b;
            for (int i = 0; i < 8; i++) crc = (crc >> 1) ^ ((crc & 1) != 0 ? 0xedb88320 : 0);
        }
        var all = new byte[image.Length + 4];
        image.CopyTo(all, 0);
        BinaryPrimitives.WriteUInt32LittleEndian(all.AsSpan(image.Length), crc);
        return all;
    }

    public static void Send(IDfuPipe pipe, byte[] image, IProgress<double>? progress = null)
    {
        if (!LooksValid(image)) throw new IpodException(L.T("Il file del bootloader non è valido.", "The bootloader file isn't valid."));
        var data = WithChecksum(image);
        if (pipe.In(GetState, 0, 1)[0] != Idle)
            throw new IpodException(L.T("L'iPod non è pronto. Tieni premuti di nuovo Menu e il tasto centrale e riprova.", "The iPod isn't ready. Hold Menu and the centre button again and retry."));

        ushort block = 0;
        for (int at = 0; at < data.Length; at += Packet, block++)
        {
            pipe.Out(Download, block, data[at..Math.Min(at + Packet, data.Length)]);
            if (Status(pipe).State != DownloadIdle) throw new IOException(L.T("invio interrotto dall'iPod", "transfer stopped by the iPod"));
            progress?.Report(Math.Min(1, (at + Packet) / (double)data.Length));
        }

        // il pacchetto vuoto dice che è finita: da qui l'iPod può eseguire il programma e sparire
        int before = -1;
        (int Status, int State, int Wait) s;
        try
        {
            pipe.Out(Download, block, []);
            s = Status(pipe, v => before = v);
        }
        catch (IOException) when (before == ManifestSync) { return; }
        if (s.State != Manifest)
            throw new IOException(s.Status == 10 ? L.T("l'iPod dice che il file è rovinato", "the iPod says the file is corrupt") : L.T("risposta inattesa dell'iPod", "unexpected answer from the iPod"));
        if (s.Wait > 0) Thread.Sleep(Math.Min(s.Wait, 5000));
        try { s = Read(pipe); }
        catch (IOException) { return; }     // il programma è partito: è il caso normale
        if (s.State != ManifestWaitReset) throw new IOException(L.T("l'iPod non ha accettato il programma", "the iPod didn't accept the program"));
    }

    static (int Status, int State, int Wait) Read(IDfuPipe pipe)
    {
        var b = pipe.In(GetStatus, 0, 6);
        return (b[0], b[4], b[1] | b[2] << 8 | b[3] << 16);
    }

    static (int Status, int State, int Wait) Status(IDfuPipe pipe, Action<int>? seen = null)
    {
        var s = Read(pipe);
        if (s.State != Busy) return s;
        if (s.Wait > 0) Thread.Sleep(Math.Min(s.Wait, 5000));
        seen?.Invoke(pipe.In(GetState, 0, 1)[0]);
        return Read(pipe);
    }
}
