// NYX Wave Installer per iPod Classic - GNU GPL v2 o successiva.
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using NYXWave.Engine;

namespace NYXWave;

public partial class MainWindow : Window
{
    readonly byte[] _package = Load("pacchetto"), _install = Load("installa"), _remove = Load("togli");
    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };
    readonly DispatcherTimer _dfuTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    IpodInfo? _ipod;
    List<UsbDisk> _seen = [];
    bool _searching, _busy, _watch = true;
    Action? _main, _second, _third;
    Action? _page;      // la schermata da ridisegnare quando si cambia lingua; null se non si può

    // passaggio del bootloader
    enum Wait { Hold, Recovery, Driver, NoDriver }
    bool _removing, _canSkip;
    bool _mustLeave;            // dopo un invio fallito l'iPod deve prima uscire dalla modalità DFU
    Wait _wait;
    DateTime _driverSince;

    public MainWindow()
    {
        InitializeComponent();
        ApplyLanguage();
        ShowSearch();
        _timer.Tick += async (_, _) => await Look();
        _dfuTimer.Tick += async (_, _) => await LookDfu();
        Loaded += async (_, _) => { _timer.Start(); await Look(); };
        Closing += OnClosing;
    }

    void ApplyLanguage()
    {
        LangButton.Content = L.T("English", "Italiano");        // il nome della lingua a cui si passa
        TitleText.Text = L.T("NYX Wave per iPod Classic", "NYX Wave for iPod Classic");
        System.Windows.Automation.AutomationProperties.SetName(CloseButton, L.T("Chiudi", "Close"));
        System.Windows.Automation.AutomationProperties.SetName(MinimizeButton, L.T("Riduci a icona", "Minimize"));
    }

    void OnLanguage(object s, RoutedEventArgs e)
    {
        if (_busy || _page == null) return;
        L.Italian = !L.Italian;
        ApplyLanguage();
        _page();
    }

    static byte[] Load(string name)
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)!;
        using var m = new MemoryStream();
        s.CopyTo(m);
        return m.ToArray();
    }

    // ------------------------------------------------------------ ricerca

    /// <summary>Guarda se e' cambiato qualcosa; analizza l'iPod solo quando un disco compare o sparisce.</summary>
    async Task Look()
    {
        if (_searching || _busy || !_watch) return;
        _searching = true;
        try
        {
            var disks = await Task.Run(Disks.External);
            bool again = _ipod is { State: IpodState.Unsupported };     // Windows assegna la lettera qualche istante dopo
            if (disks.SequenceEqual(_seen) && !again) return;
            var found = await Task.Run(() => Classic.Find(disks));
            if (_busy || !_watch) return;
            bool same = disks.SequenceEqual(_seen) && found?.State == _ipod?.State && found?.Problem == _ipod?.Problem;
            _seen = disks;
            _ipod = found;
            if (!same) ShowIpod();
        }
        catch (Exception e) when (e is IOException or IpodException) { _seen = []; ShowError(e); }
        finally { _searching = false; }
    }

    void SearchAgain() { _dfuTimer.Stop(); _seen = []; _ipod = null; _watch = true; ShowSearch(); _ = Look(); }

    // ------------------------------------------------------------ schermate

    void Page(string heading, string body, string icon = "", string? main = null, Action? onMain = null,
              string? second = null, Action? onSecond = null, string? third = null, Action? onThird = null, bool keys = false)
    {
        Heading.Text = heading;
        Body.Text = body;
        PodIcon.Text = icon;
        PodLogo.Visibility = icon == "" ? Visibility.Visible : Visibility.Collapsed;
        PodProgress.Visibility = Visibility.Collapsed;
        Set(Main, main); Set(Second, second); Set(Third, third);
        (_main, _second, _third) = (onMain, onSecond, onThird);
        Main.IsEnabled = true;
        // si accendono i due tasti da tenere premuti
        var accent = (Brush)FindResource("Accent");
        MenuText.Foreground = keys ? accent : (Brush)FindResource("Muted");
        Center.Stroke = keys ? accent : Brushes.Transparent;
        CloseButton.IsEnabled = true;
        LangButton.Visibility = _page == null ? Visibility.Collapsed : Visibility.Visible;

        static void Set(Button b, string? text) { b.Content = text; b.Visibility = text == null ? Visibility.Collapsed : Visibility.Visible; }
    }

    void ShowSearch()
    {
        _page = ShowSearch;
        Page(L.T("Collega il tuo iPod", "Connect your iPod"), L.T("Usa il cavo USB e aspetta qualche secondo. Se iTunes si apre da solo, chiudilo.\nFunziona con gli iPod Classic di 6ª, 6,5 e 7ª generazione.", "Use the USB cable and wait a few seconds. If iTunes opens by itself, close it.\nWorks with the 6th, 6.5 and 7th generation iPod Classic."));
    }

    void ShowIpod()
    {
        // il motivo di un iPod non adatto nasce con la ricerca: per tradurlo si cerca di nuovo
        _page = _ipod is { State: IpodState.Unsupported } ? SearchAgain : ShowIpod;
        switch (_ipod)
        {
            case null: ShowSearch(); break;
            case { State: IpodState.Unsupported } i: Page(L.T("Così non posso installare", "I can't install on this"), i.Problem, "\uE783", L.T("Riprova", "Try again"), SearchAgain); break;
            case { Installed: Installed.NyxWave } i:
                Page(L.T("NYX Wave c'è già", "NYX Wave is already here"), L.T($"Sul tuo iPod da {i.Capacity} ci sono già i file di NYX Wave. Puoi aggiornarli: musica e impostazioni restano.\nSe all'accensione parte ancora il sistema Apple, installa il bootloader.", $"Your {i.Capacity} iPod already has NYX Wave's files. You can update them: music and settings stay.\nIf it still starts Apple's system, install the bootloader."),
                    "", L.T("Aggiorna NYX Wave", "Update NYX Wave"), () => Copy(ShowUpdated), L.T("Installa il bootloader", "Install the bootloader"), () => StartBoot(false, false), L.T("Rimuovi NYX Wave", "Remove NYX Wave"), ShowRemove);
                break;
            case { Installed: Installed.OtherRockbox } i:
                Page(L.T("iPod trovato", "iPod found"), L.T($"iPod Classic da {i.Capacity}, con un altro Rockbox. La musica resta dov'è; il Rockbox che c'è adesso viene messo da parte.", $"{i.Capacity} iPod Classic, with another Rockbox. Your music stays where it is; the Rockbox that is there now will be set aside."),
                    "", L.T("Installa NYX Wave", "Install NYX Wave"), () => Copy(() => StartBoot(false, true)));
                break;
            case var i:
                Page(L.T("iPod trovato", "iPod found"), L.T($"iPod Classic da {i.Capacity}, pronto. La musica resta dov'è e il sistema originale Apple rimane disponibile.\nPrima copio i file, poi installiamo insieme il bootloader.", $"{i.Capacity} iPod Classic, ready. Your music stays where it is and Apple's original system remains available.\nFirst the files are copied, then we install the bootloader together."),
                    "", L.T("Installa NYX Wave", "Install NYX Wave"), () => Copy(() => StartBoot(false, false)));
                break;
        }
    }

    void ShowRemove()
    {
        _page = ShowRemove;
        _watch = false;
        Page(L.T("Rimuovere NYX Wave?", "Remove NYX Wave?"), L.T("L'iPod tornerà ad avviare solo il sistema originale Apple. La musica resta, le impostazioni di NYX Wave vengono cancellate.", "The iPod will start only Apple's original system again. Music stays, NYX Wave's settings are deleted."),
            "\uE74D", L.T("Rimuovi", "Remove"), () => Run(p => Classic.RemoveFiles(_ipod!, p), () => StartBoot(true, false)), L.T("Annulla", "Cancel"), SearchAgain);
    }

    void ShowUpdated()
    {
        _page = ShowUpdated;
        Page(L.T("NYX Wave è aggiornato", "NYX Wave is up to date"), L.T("Manca solo il riavvio dell'iPod. Prima di staccare il cavo, premi Scollega.", "All that's left is restarting the iPod. Before you unplug the cable, press Eject."),
            "\uE73E", L.T("Scollega l'iPod", "Eject the iPod"), () => Eject(ShowRestart));
    }

    void ShowRestart()
    {
        _page = ShowRestart;
        Page(L.T("Riavvia l'iPod", "Restart the iPod"), L.T("Stacca il cavo, poi tieni premuti insieme Menu e il tasto centrale finché compare la mela, e lascia subito.", "Unplug the cable, then hold Menu and the centre button together until the apple appears, and let go right away."),
            "", L.T("Fine", "Done"), Close, L.T("Usa un altro iPod", "Use another iPod"), SearchAgain, keys: true);
    }

    // ------------------------------------------------------------ bootloader

    /// <summary>Il bootloader si scrive a iPod scollegato come disco e riavviato in modalità DFU.</summary>
    void StartBoot(bool removing, bool canSkip)
    {
        (_removing, _canSkip, _watch) = (removing, canSkip, false);
        if (AppleApps().Count > 0) ShowCloseApps(); else Eject(WaitDfu);
    }

    static List<Process> AppleApps() => [.. new[] { "iTunes", "iTunesHelper", "AppleDevices" }.SelectMany(Process.GetProcessesByName)];

    void ShowCloseApps()
    {
        _page = ShowCloseApps;
        Page(L.T("Chiudi iTunes", "Close iTunes"), L.T("iTunes o Dispositivi Apple è aperto, e nel prossimo passaggio occuperebbe l'iPod. Chiudilo prima di continuare.", "iTunes or Apple Devices is open, and in the next step it would take over the iPod. Close it before you continue."),
            "\uE7BA", L.T("Chiudi e continua", "Close and continue"), async () =>
            {
                Main.IsEnabled = false;
                await Task.Run(() =>
                {
                    foreach (var p in AppleApps())
                        try { if (!p.CloseMainWindow() || !p.WaitForExit(4000)) p.Kill(); } catch (Exception e) when (e is InvalidOperationException or Win32Exception) { }
                });
                Eject(WaitDfu);
            }, L.T("Continua senza chiudere", "Continue without closing"), () => Eject(WaitDfu));
    }

    void WaitDfu()
    {
        _wait = Wait.Hold;
        ShowWait();
        _dfuTimer.Start();
    }

    void ShowWait()
    {
        _page = ShowWait;
        string? skip = _canSkip ? L.T("Salta: il bootloader c'è già", "Skip: the bootloader is already there") : null;
        string hold = L.T("Lascia il cavo collegato. Tieni premuti insieme Menu e il tasto centrale per circa 12 secondi: compare la mela, tu continua a tenere finché lo schermo resta nero.\nPoi lascia: al resto penso io.",
                          "Leave the cable connected. Hold Menu and the centre button together for about 12 seconds: the apple appears, keep holding until the screen stays black.\nThen let go: the program does the rest.");
        switch (_wait)
        {
            case Wait.Hold:
                Page(_removing ? L.T("Ora togliamo il bootloader", "Now let's remove the bootloader") : L.T("Ora il bootloader", "Now the bootloader"), hold, "", second: skip, onSecond: ShowRestartSkip, keys: true);
                break;
            case Wait.Recovery:
                Page(L.T("Quasi: ripeti", "Almost: once more"), L.T("L'iPod è entrato in un'altra modalità. Tieni premuti di nuovo Menu e il tasto centrale per circa 12 secondi, finché lo schermo resta nero.", "The iPod went into another mode. Hold Menu and the centre button again for about 12 seconds, until the screen stays black."), "", second: skip, onSecond: ShowRestartSkip, keys: true);
                break;
            case Wait.Driver:
                Page(L.T("iPod trovato", "iPod found"), L.T("Windows sta preparando il collegamento. Aspetta qualche secondo e non staccare il cavo.", "Windows is getting the connection ready. Wait a few seconds and don't unplug the cable."), "\uE895");
                break;
            case Wait.NoDriver:
                Page(L.T("Manca il driver Apple", "Apple's driver is missing"), L.T("Installa Dispositivi Apple dal Microsoft Store, oppure iTunes, e poi chiudilo. Lascia l'iPod collegato: appena Windows lo riconosce continuo da solo.", "Install Apple Devices from the Microsoft Store, or iTunes, and then close it. Leave the iPod connected: as soon as Windows recognises it, this program continues by itself."),
                    "\uE7BA", L.T("Apri il Microsoft Store", "Open the Microsoft Store"), () => Open("ms-windows-store://search/?query=Apple%20Devices"));
                break;
        }
    }

    void ShowRestartSkip() { _dfuTimer.Stop(); ShowRestart(); }

    async Task LookDfu()
    {
        if (_searching || _busy) return;
        _searching = true;
        try
        {
            var (driver, recovery) = await Task.Run(() => (DfuDevice.Look(), AppleUsb.InRecovery));
            if (!_dfuTimer.IsEnabled) return;
            if (driver == null) { _mustLeave = false; _driverSince = default; }
            if (_mustLeave) return;
            if (driver == DfuDriver.Ready) { _dfuTimer.Stop(); SendBoot(); return; }
            if (driver == DfuDriver.None && _driverSince == default) _driverSince = DateTime.UtcNow;
            var now = driver == DfuDriver.None ? (DateTime.UtcNow - _driverSince > TimeSpan.FromSeconds(20) ? Wait.NoDriver : Wait.Driver)
                : recovery ? Wait.Recovery : _wait == Wait.Recovery ? Wait.Recovery : Wait.Hold;
            if (now != _wait) { _wait = now; ShowWait(); }
        }
        finally { _searching = false; }
    }

    void SendBoot() => Run(p => Classic.SendBoot(_removing ? _remove : _install, !_removing, p), ShowSounds, RetryBoot);

    void RetryBoot(Exception e)
    {
        _mustLeave = true;
        ShowError(e, WaitDfu);
    }

    /// <summary>L'iPod non risponde più al computer: com'è andata lo dicono solo i suoi suoni.</summary>
    void ShowSounds()
    {
        _page = ShowSounds;
        Page(L.T("Che suono hai sentito?", "Which sound did you hear?"), L.T("Dopo un primo bip, l'iPod dice com'è andata con i suoni:\ndue bip che salgono: tutto a posto\nun suono basso: non è riuscito, ma l'iPod è come prima\ntre suoni bassi: serve un ripristino", "After a first beep, the iPod tells how it went with sounds:\ntwo rising beeps: all good\none low tone: it didn't work, but the iPod is as before\nthree low tones: it needs a restore"),
            "\uE767", L.T("Due bip che salgono", "Two rising beeps"), _removing ? ShowRemoved : ShowInstalled,
            L.T("Un suono basso, o nessuno", "One low tone, or none"), ShowLow, L.T("Tre suoni bassi", "Three low tones"), ShowThreeLow);
    }

    void ShowInstalled()
    {
        _page = ShowInstalled;
        Page(L.T("NYX Wave è installato", "NYX Wave is installed"), L.T("L'iPod si riavvia da solo in NYX Wave; puoi staccare il cavo. Se non riparte, tieni premuti Menu e il tasto centrale finché compare la mela.\nPer aprire il sistema Apple: a iPod spento, accendilo tenendo premuto Menu.", "The iPod restarts into NYX Wave by itself; you can unplug the cable. If it doesn't, hold Menu and the centre button until the apple appears.\nTo open Apple's system: with the iPod off, turn it on while holding Menu."),
            "", L.T("Fine", "Done"), Close, L.T("Installa su un altro iPod", "Install on another iPod"), SearchAgain);
    }

    void ShowRemoved()
    {
        _page = ShowRemoved;
        Page(L.T("NYX Wave rimosso", "NYX Wave removed"), L.T("L'iPod avvia di nuovo solo il sistema Apple. Puoi staccare il cavo.", "The iPod starts only Apple's system again. You can unplug the cable."), "\uE73E", L.T("Fine", "Done"), Close);
    }

    void ShowLow()
    {
        _page = ShowLow;
        Page(L.T("Riproviamo", "Let's try again"), L.T("Il sistema di avvio dell'iPod è rimasto com'era, non hai perso niente. Carica un po' la batteria e riprova.\nSe succede sempre, aggiorna prima l'iPod con iTunes: serve un sistema Apple recente.", "The iPod's startup system is as it was, nothing is lost. Charge the battery for a while and try again.\nIf it keeps happening, update the iPod with iTunes first: it needs a recent Apple system."),
            "\uE72C", L.T("Riprova", "Try again"), WaitDfu, L.T("Chiudi", "Close"), Close);
    }

    void ShowThreeLow()
    {
        _page = ShowThreeLow;
        Page(L.T("Serve un ripristino", "It needs a restore"), L.T("La memoria di avvio dell'iPod non è stata scritta bene. Si sistema: collega l'iPod, apri iTunes e scegli Ripristina iPod. Cancella la musica, che poi andrà ricopiata.\nSe iTunes non lo vede, tieni premuti Menu e il tasto centrale per 12 secondi.", "The iPod's startup memory wasn't written correctly. It can be fixed: connect the iPod, open iTunes and choose Restore iPod. This erases the music, which you will have to copy again.\nIf iTunes doesn't see it, hold Menu and the centre button for 12 seconds."),
            "\uE783", L.T("Chiudi", "Close"), Close);
    }

    // ------------------------------------------------------------ azioni

    void ShowError(Exception e, Action? retry = null)
    {
        _page = null;
        string text = e is IpodException ? e.Message
            : L.T("Si è verificato un problema con l'iPod. Scollegalo, ricollegalo e riprova.\n(", "There was a problem with the iPod. Unplug it, plug it back in and try again.\n(") + (e.InnerException?.Message ?? e.Message) + ")";
        Page(L.T("Qualcosa non è andato", "Something went wrong"), text, "\uE783", L.T("Riprova", "Try again"), retry ?? SearchAgain);
    }

    void ShowProgress(Step s)
    {
        Heading.Text = s.Text;
        Percent.Text = $"{s.Fraction * 100:0}%";
        Bar.Width = 120 * Math.Clamp(s.Fraction, 0, 1);
    }

    void ShowWorking(Step s, string body)
    {
        _page = null;
        Page(s.Text, body);
        PodLogo.Visibility = Visibility.Collapsed;
        PodProgress.Visibility = Visibility.Visible;
        CloseButton.IsEnabled = false;
        ShowProgress(s);
    }

    void Copy(Action then) => Run(p => Classic.CopyFiles(_ipod!, _package, p), then);

    async void Run(Action<IProgress<Step>> work, Action then, Action<Exception>? failed = null)
    {
        _busy = true; _watch = false;
        ShowWorking(new(L.T("Comincio", "Starting"), 0), failed == null
            ? L.T("Non staccare il cavo e non spegnere il computer.", "Don't unplug the cable or turn off the computer.")
            : L.T("Non staccare il cavo e non toccare l'iPod. Ascolta i suoni che fa.", "Don't unplug the cable or touch the iPod. Listen to the sounds it makes."));
        var progress = new Progress<Step>(s => { if (_busy) ShowProgress(s); });
        try { await Task.Run(() => work(progress)); _busy = false; then(); }
        catch (Exception e) { _busy = false; if (failed != null) failed(e); else ShowError(e); }
    }

    async void Eject(Action then)
    {
        Main.IsEnabled = false;
        _page = null;
        LangButton.Visibility = Visibility.Collapsed;
        int n = _ipod!.Disk.Number;
        // se non c'è più come disco (per esempio è già in DFU) non c'è niente da scollegare
        bool ok = await Task.Run(() => !Disks.External().Contains(_ipod.Disk) || Volumes.Eject(n));
        if (ok) then();
        else Page(L.T("Windows sta ancora usando l'iPod", "Windows is still using the iPod"), L.T("Chiudi le finestre aperte sull'iPod e riprova. In alternativa usa \"Rimozione sicura dell'hardware\" accanto all'orologio, senza staccare il cavo.", "Close any window showing the iPod and try again. Or use \"Safely Remove Hardware\" next to the clock, without unplugging the cable."),
            "\uE783", L.T("Riprova", "Try again"), () => Eject(then), L.T("Ho già scollegato l'iPod", "I've already ejected it"), then);
    }

    static void Open(string what)
    {
        try { Process.Start(new ProcessStartInfo(what) { UseShellExecute = true }); } catch (Win32Exception) { }
    }

    void OnMain(object s, RoutedEventArgs e) => _main?.Invoke();
    void OnSecond(object s, RoutedEventArgs e) => _second?.Invoke();
    void OnThird(object s, RoutedEventArgs e) => _third?.Invoke();
    void OnClose(object s, RoutedEventArgs e) => Close();
    void OnMinimize(object s, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    void OnClosing(object? s, CancelEventArgs e) => e.Cancel = _busy;

#if DEBUG
    /// <summary>Salva un'immagine di ogni schermata con dati finti, senza toccare dischi.</summary>
    public void SaveScreens(string dir)
    {
        _watch = false;
        Directory.CreateDirectory(dir);
        IpodInfo I(IpodState s, Installed i = Installed.Nothing, string p = "") =>
            new() { Disk = new UsbDisk(9, "Apple", "iPod", "x", 160_000_000_000), State = s, Installed = i, Root = "E:\\", Problem = p };
        Show();
        int n = 0;
        void Shot(string name, Action show)
        {
            show();
            Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
            Root.UpdateLayout();
            var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap((int)Root.ActualWidth, (int)Root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(Root);
            var png = new System.Windows.Media.Imaging.PngBitmapEncoder();
            png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
            using var f = File.Create(Path.Combine(dir, $"{++n:00}-{name}.png"));
            png.Save(f);
        }
        void As(IpodInfo i) { _ipod = i; ShowIpod(); }
        void W(Wait w, bool skip = false) { _wait = w; _canSkip = skip; ShowWait(); }
        foreach (bool it in new[] { true, false })
        {
            L.Italian = it; ApplyLanguage();
            string l = it ? "it" : "en";
            Shot(l + "-collega", ShowSearch);
            Shot(l + "-trovato", () => As(I(IpodState.Ready)));
            Shot(l + "-altro-rockbox", () => As(I(IpodState.Ready, Installed.OtherRockbox)));
            Shot(l + "-aggiorna", () => As(I(IpodState.Ready, Installed.NyxWave)));
            Shot(l + "-mac", () => As(I(IpodState.Unsupported, p: L.T("Windows non riesce a leggere la memoria di questo iPod: forse è formattato per Mac. Ripristinalo con iTunes su Windows (cancella la musica), poi torna qui.", "Windows can't read this iPod's storage: it may be formatted for Mac. Restore it with iTunes on Windows (this erases the music), then come back here."))));
            Shot(l + "-itunes", ShowCloseApps);
            Shot(l + "-tieni", () => W(Wait.Hold, true));
            Shot(l + "-ripeti", () => W(Wait.Recovery));
            Shot(l + "-driver", () => W(Wait.Driver));
            Shot(l + "-manca-driver", () => W(Wait.NoDriver));
            Shot(l + "-lavoro", () => ShowWorking(new(L.T("Installo il bootloader", "Installing the bootloader"), 0.62), L.T("Non staccare il cavo e non toccare l'iPod. Ascolta i suoni che fa.", "Don't unplug the cable or touch the iPod. Listen to the sounds it makes.")));
            Shot(l + "-suoni", ShowSounds);
            Shot(l + "-installato", ShowInstalled);
            Shot(l + "-basso", ShowLow);
            Shot(l + "-tre-bassi", ShowThreeLow);
            Shot(l + "-togli", ShowRemove);
            Shot(l + "-tolto", ShowRemoved);
            Shot(l + "-aggiornato", ShowUpdated);
            Shot(l + "-riavvia", ShowRestart);
            Shot(l + "-errore", () => ShowError(new IOException("x")));
        }
        Application.Current.Shutdown();
    }
#endif
}
