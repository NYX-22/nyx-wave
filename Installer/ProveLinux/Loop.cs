// Prova completa con Linux vero su dischi virtuali (loop). Serve essere root.
using System.Diagnostics;
using NYXWave.Engine;

static class Vhd
{
    static (int Code, string Text) Sh(string cmd, params string[] args)
    {
        var i = new ProcessStartInfo(cmd) { RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in args) i.ArgumentList.Add(a);
        using var p = Process.Start(i)!;
        var err = p.StandardError.ReadToEndAsync();
        string o = p.StandardOutput.ReadToEnd(); p.WaitForExit();
        return (p.ExitCode, (o + err.Result).Trim());
    }

    public static async Task<int> Run(string dir, byte[] boot, byte[] pkg)
    {
        int bad = 0;
        void Check(string w, bool ok) { Console.WriteLine($"{(ok ? "ok    " : "ERRORE")} {w}"); if (!ok) bad++; }
        foreach (var name in new[] { "mac", "exfat", "vuoto" })
        {
            string img = Path.Combine(dir, name + ".loop.img");
            File.Copy(Path.Combine(dir, name + ".img"), img, true);
            var (code, dev) = Sh("losetup", "-P", "-f", "--show", img);
            if (code != 0) { Check($"{name}: collego il disco virtuale ({dev})", false); continue; }
            try
            {
                var mm = File.ReadAllText($"/sys/block/{Path.GetFileName(dev)}/dev").Trim().Split(':');
                Disks.TestDisk = int.Parse(mm[0]) << 20 | int.Parse(mm[1]);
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
                Check($"{name}: nome della partizione", Sh("blkid", "-p", "-o", "value", "-s", "LABEL", dev + "p2").Text == "IPOD");

                Directory.CreateDirectory(i!.Root + "/Musica"); File.WriteAllText(i.Root + "/Musica/brano è.txt", "musica");
                File.WriteAllText(i.Root + "/.rockbox/config.cfg", "volume: -20");
                await inst.Install(i, false, p);
                Check($"{name}: aggiornato, musica e impostazioni restano", File.Exists(i.Root + "/Musica/brano è.txt") && File.ReadAllText(i.Root + "/.rockbox/config.cfg") == "volume: -20");

                await inst.Remove(Find()!, p);
                i = Find();
                Check($"{name}: rimosso, musica intatta", i is { State: IpodState.Ready, Installed: Installed.Nothing, HasBootloader: false } && File.Exists(i.Root + "/Musica/brano è.txt"));

                using (File.OpenRead(i!.Root + "/Musica/brano è.txt"))
                {
                    await inst.Install(i, false, p);
                    Check($"{name}: reinstallato con un file aperto", Find() is { Installed: Installed.NyxWave, HasBootloader: true });
                    Check($"{name}: con un file aperto non si scollega", !Volumes.Eject(Disks.TestDisk) && Find()?.Root != null);
                }

                var copy = new DirectoryInfo(Path.Combine(dir, "copie")).GetFiles("*.nyxbackup").OrderBy(f => f.LastWriteTimeUtc).Last();
                inst.Restore(Find()!, copy.FullName, p);
                Check($"{name}: copia di sicurezza ripristinata", Find() is { HasBootloader: false });
                Volumes.Eject(Disks.TestDisk);      // un disco virtuale non si espelle, ma si deve smontare
                Check($"{name}: smontato, nessuna cartella lasciata", Volumes.OnDisk(Disks.TestDisk).All(v => v.Root == null) && !Directory.GetDirectories("/tmp", "nyxwave-*").Any());
                var f = Sh("fsck.vfat", "-n", dev + "p2");
                Check($"{name}: controllo del disco (codice {f.Code}) {(f.Code == 0 ? "" : f.Text)}", f.Code == 0);

                // montato in un'altra cartella con uno spazio nel nome, come fa il desktop
                Directory.CreateDirectory("/tmp/prova ipod");
                Check($"{name}: montato dal sistema", Sh("mount", "-o", "ro", dev + "p2", "/tmp/prova ipod").Code == 0 && Find()?.Root == "/tmp/prova ipod");
                try { await inst.Install(Find()!, false, p); Check($"{name}: sola lettura rifiutata", false); } catch (IpodException) { Check($"{name}: sola lettura rifiutata", Find() is { HasBootloader: false }); }
                Sh("umount", "/tmp/prova ipod"); Directory.Delete("/tmp/prova ipod");
            }
            catch (Exception e) { Check($"{name}: {e}", false); }
            finally { Volumes.Release(); Sh("losetup", "-d", dev); File.Delete(img); }
        }
        Console.WriteLine(bad == 0 ? "TUTTO OK" : $"{bad} ERRORI");
        return bad;
    }
    sealed class P(Action<Step> a) : IProgress<Step> { public void Report(Step s) => a(s); }
}
