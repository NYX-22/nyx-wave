// NYX Wave Installer per iPod Classic - GNU GPL v2 o successiva.
// Le schermate sono quelle del programma per Windows; aspetto e servizio quelli dell'installatore Linux per iPod Video.
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using NYXWave.Engine;

namespace NYXWave;

public partial class MainWindow : Window
{
    readonly ServiceClient _service = new("");      // sul Classic non si fanno copie: il bootloader lo scrive l'iPod
    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };
    readonly DispatcherTimer _dfuTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    IpodInfo? _ipod;
    List<UsbDisk> _seen = [];
    bool _searching, _busy, _watch = true;
    Action? _main, _second, _third;
    Action? _page;      // la schermata da ridisegnare quando si cambia lingua; null se non si può

    // passaggio del bootloader
    bool _removing, _canSkip, _recovery;
    bool _mustLeave;            // dopo un invio fallito l'iPod deve prima uscire dalla modalità DFU

    public MainWindow()
    {
        InitializeComponent();
        ApplyLanguage();
        ShowSearch();
        _timer.Tick += async (_, _) => await Look();
        _dfuTimer.Tick += (_, _) => LookDfu();
        Opened += async (_, _) => { _timer.Start(); await Look(); };
        Closing += (_, e) => e.Cancel = _busy;
        Closed += (_, _) => _service.Dispose();
    }

    void ApplyLanguage()
    {
        LangButton.Content = L.T("English", "Italiano");        // il nome della lingua a cui si passa
    }

    void OnLanguage(object? s, RoutedEventArgs e)
    {
        if (_busy || _page == null) return;
        L.Italian = !L.Italian;
        ApplyLanguage();
        _page();
    }

    // ------------------------------------------------------------ ricerca

    /// <summary>Guarda se è comparso o sparito un iPod. Per questo non servono permessi; per leggerlo sì.</summary>
    async Task Look()
    {
        if (_searching || _busy || !_watch) return;
        _searching = true;
        try
        {
            var disks = (await Task.Run(Disks.External)).Where(d => d.LooksApple || d.Number == Disks.TestDisk).ToList();
            if (disks.SequenceEqual(_seen)) return;
            _seen = disks;
            _ipod = null;
            if (disks.Count == 0) ShowSearch();
            else if (_service.Running || Native.User() == 0) await Read();
            else ShowPassword();
        }
        catch (Exception e) when (e is IOException or IpodException) { ShowError(e); }
        finally { _searching = false; }
    }

    async Task Read()
    {
        _page = null;
        Page(L.T("Leggo l'iPod", "Reading the iPod"), L.T("Ci vuole qualche secondo.", "This takes a few seconds."));
        var found = (await _service.Ask(new("find", L.Italian))).Ipod;
        if (_busy || !_watch) return;
        _ipod = found;
        if (found == null) { _page = SearchAgain; Page(L.T("Non riconosco l'iPod", "The iPod isn't recognised"), L.T("Scollegalo, ricollegalo e riprova.", "Unplug it, plug it back in and try again."), Icons.Error, L.T("Riprova", "Try again"), SearchAgain); }
        else ShowIpod();
    }

    async void ReadNow() { _searching = true; try { await Read(); } catch (Exception e) { ShowError(e); } finally { _searching = false; } }

    void ShowPassword()
    {
        _page = ShowPassword;
        Page(L.T("iPod collegato", "iPod connected"), L.T("Per leggere e modificare l'iPod serve la password di amministratore. Te la chiede il sistema, non questo programma.", "Reading and changing the iPod needs the administrator password. Your system asks for it, not this program."), "", L.T("Continua", "Continue"), ReadNow);
    }

    void SearchAgain() { _dfuTimer.Stop(); _seen = []; _ipod = null; _watch = true; ShowSearch(); _ = Look(); }

    // ------------------------------------------------------------ schermate

    void Page(string heading, string body, string icon = "", string? main = null, Action? onMain = null,
              string? second = null, Action? onSecond = null, string? third = null, Action? onThird = null,
              bool accept = false, bool keys = false)
    {
        Heading.Text = heading;
        Body.Text = body;
        PodIcon.Data = icon == "" ? null : Geometry.Parse(icon);
        PodLogo.IsVisible = icon == "";
        PodProgress.IsVisible = false;
        Set(Main, main); Set(Second, second); Set(Third, third);
        (_main, _second, _third) = (onMain, onSecond, onThird);
        Accept.IsChecked = false;
        Accept.IsVisible = accept;
        Main.IsEnabled = !accept;
        // nella schermata finale si accendono i due tasti da tenere premuti
        var accent = this.FindResource("Accent") as IBrush;
        MenuText.Foreground = keys ? accent : this.FindResource("Muted") as IBrush;
        Center.Stroke = keys ? accent : Brushes.Transparent;
        LangButton.IsVisible = _page != null;

        static void Set(Button b, string? text) { b.Content = text; b.IsVisible = text != null; }
    }

    void ShowSearch()
    {
        _page = ShowSearch;
        Page(L.T("Collega il tuo iPod", "Connect your iPod"), L.T("Usa il cavo USB e aspetta qualche secondo.\nFunziona con gli iPod Classic di 6ª, 6,5 e 7ª generazione.", "Use the USB cable and wait a few seconds.\nWorks with the 6th, 6.5 and 7th generation iPod Classic."));
    }

    void ShowIpod()
    {
        // il motivo di un iPod non adatto nasce con la ricerca: per tradurlo si cerca di nuovo
        _page = _ipod is { State: IpodState.Unsupported } ? SearchAgain : ShowIpod;
        switch (_ipod)
        {
            case null: ShowSearch(); break;
            case { State: IpodState.Unsupported } i: Page(L.T("Così non posso installare", "I can't install on this"), i.Problem, Icons.Error, L.T("Riprova", "Try again"), SearchAgain); break;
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
            Icons.Trash, L.T("Rimuovi", "Remove"), () => Run(new("remove", L.Italian), () => StartBoot(true, false)), L.T("Annulla", "Cancel"), SearchAgain);
    }

    void ShowUpdated()
    {
        _page = ShowUpdated;
        Page(L.T("NYX Wave è aggiornato", "NYX Wave is up to date"), L.T("Manca solo il riavvio dell'iPod. Prima di staccare il cavo, premi Scollega.", "All that's left is restarting the iPod. Before you unplug the cable, press Eject."),
            Icons.Done, L.T("Scollega l'iPod", "Eject the iPod"), () => Eject(ShowRestart));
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
        Eject(WaitDfu);
    }

    void WaitDfu()
    {
        _recovery = false;
        ShowWait();
        _dfuTimer.Start();
    }

    void ShowWait()
    {
        _page = ShowWait;
        string? skip = _canSkip ? L.T("Salta: il bootloader c'è già", "Skip: the bootloader is already there") : null;
        if (_recovery)
            Page(L.T("Quasi: ripeti", "Almost: once more"), L.T("L'iPod è entrato in un'altra modalità. Tieni premuti di nuovo Menu e il tasto centrale per circa 12 secondi, finché lo schermo resta nero.", "The iPod went into another mode. Hold Menu and the centre button again for about 12 seconds, until the screen stays black."), "", second: skip, onSecond: ShowRestartSkip, keys: true);
        else
            Page(_removing ? L.T("Ora togliamo il bootloader", "Now let's remove the bootloader") : L.T("Ora il bootloader", "Now the bootloader"),
                L.T("Lascia il cavo collegato. Tieni premuti insieme Menu e il tasto centrale per circa 12 secondi: compare la mela, tu continua a tenere finché lo schermo resta nero.\nPoi lascia: al resto penso io.",
                    "Leave the cable connected. Hold Menu and the centre button together for about 12 seconds: the apple appears, keep holding until the screen stays black.\nThen let go: the program does the rest."),
                "", second: skip, onSecond: ShowRestartSkip, keys: true);
    }

    void ShowRestartSkip() { _dfuTimer.Stop(); ShowRestart(); }

    /// <summary>Aspetta l'iPod in modalità DFU. Per vederlo non servono permessi; per scrivergli ci pensa il servizio.</summary>
    void LookDfu()
    {
        if (_busy) return;
        if (!DfuDevice.Present) _mustLeave = false;
        else if (!_mustLeave) { _dfuTimer.Stop(); SendBoot(); return; }
        else return;
        bool recovery = _recovery || AppleUsb.InRecovery;
        if (recovery != _recovery) { _recovery = recovery; ShowWait(); }
    }

    void SendBoot() => Run(new(_removing ? "boot-remove" : "boot-install", L.Italian), ShowSounds, RetryBoot);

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
            Icons.Sound, L.T("Due bip che salgono", "Two rising beeps"), _removing ? ShowRemoved : ShowInstalled,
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
        Page(L.T("NYX Wave rimosso", "NYX Wave removed"), L.T("L'iPod avvia di nuovo solo il sistema Apple. Puoi staccare il cavo.", "The iPod starts only Apple's system again. You can unplug the cable."), Icons.Done, L.T("Fine", "Done"), Close);
    }

    void ShowLow()
    {
        _page = ShowLow;
        Page(L.T("Riproviamo", "Let's try again"), L.T("Il sistema di avvio dell'iPod è rimasto com'era, non hai perso niente. Carica un po' la batteria e riprova.\nSe succede sempre, aggiorna prima l'iPod con iTunes: serve un sistema Apple recente.", "The iPod's startup system is as it was, nothing is lost. Charge the battery for a while and try again.\nIf it keeps happening, update the iPod with iTunes first: it needs a recent Apple system."),
            Icons.Again, L.T("Riprova", "Try again"), WaitDfu, L.T("Chiudi", "Close"), Close);
    }

    void ShowThreeLow()
    {
        _page = ShowThreeLow;
        Page(L.T("Serve un ripristino", "It needs a restore"), L.T("La memoria di avvio dell'iPod non è stata scritta bene. Si sistema: collega l'iPod, apri iTunes e scegli Ripristina iPod. Cancella la musica, che poi andrà ricopiata.\nSe iTunes non lo vede, tieni premuti Menu e il tasto centrale per 12 secondi.", "The iPod's startup memory wasn't written correctly. It can be fixed: connect the iPod, open iTunes and choose Restore iPod. This erases the music, which you will have to copy again.\nIf iTunes doesn't see it, hold Menu and the centre button for 12 seconds."),
            Icons.Error, L.T("Chiudi", "Close"), Close);
    }

    // ------------------------------------------------------------ azioni

    void ShowError(Exception e, Action? retry = null)
    {
        _page = null;
        string text = e is IpodException ? e.Message
            : L.T("Si è verificato un problema con l'iPod. Scollegalo, ricollegalo e riprova.\n(", "There was a problem with the iPod. Unplug it, plug it back in and try again.\n(") + (e.InnerException?.Message ?? e.Message) + ")";
        Page(L.T("Qualcosa non è andato", "Something went wrong"), text, Icons.Error, L.T("Riprova", "Try again"), retry ?? SearchAgain);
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
        PodLogo.IsVisible = false;
        PodProgress.IsVisible = true;
        ShowProgress(s);
    }

    void Copy(Action then) => Run(new("install", L.Italian), then);

    async void Run(Request work, Action then, Action<Exception>? failed = null)
    {
        _busy = true; _watch = false;
        ShowWorking(new(L.T("Comincio", "Starting"), 0), failed == null
            ? L.T("Non staccare il cavo e non spegnere il computer.", "Don't unplug the cable or turn off the computer.")
            : L.T("Non staccare il cavo e non toccare l'iPod. Ascolta i suoni che fa.", "Don't unplug the cable or touch the iPod. Listen to the sounds it makes."));
        var progress = new Progress<Step>(s => { if (_busy) ShowProgress(s); });
        try { await _service.Ask(work, progress); _busy = false; then(); }
        catch (Exception e) { _busy = false; if (failed != null) failed(e); else ShowError(e); }
    }

    async void Eject(Action then)
    {
        Main.IsEnabled = false;
        _page = null;
        LangButton.IsVisible = false;
        bool ok;
        // se non c'è più come disco (per esempio è già in DFU) non c'è niente da scollegare
        try { ok = !Disks.External().Contains(_ipod!.Disk) || (await _service.Ask(new("eject", L.Italian))).Kind == "done"; }
        catch (Exception e) when (e is IOException or IpodException) { ok = false; }
        if (ok) then();
        else Page(L.T("L'iPod è ancora in uso", "The iPod is still in use"), L.T("Chiudi le finestre aperte sull'iPod e riprova. In alternativa espellilo dal gestore dei file, senza staccare il cavo.", "Close any window showing the iPod and try again. Or eject it from your file manager, without unplugging the cable."),
            Icons.Error, L.T("Riprova", "Try again"), () => Eject(then), L.T("Ho già scollegato l'iPod", "I've already ejected it"), then);
    }

    void OnMain(object? s, RoutedEventArgs e) => _main?.Invoke();
    void OnSecond(object? s, RoutedEventArgs e) => _second?.Invoke();
    void OnThird(object? s, RoutedEventArgs e) => _third?.Invoke();
    void OnAccept(object? s, RoutedEventArgs e) => Main.IsEnabled = Accept.IsChecked == true;

#if DEBUG
    /// <summary>Salva un'immagine di ogni schermata con dati finti, senza toccare dischi.</summary>
    public void SaveScreens(string dir, IClassicDesktopStyleApplicationLifetime app)
    {
        _watch = false;
        Directory.CreateDirectory(dir);
        IpodInfo I(IpodState s, Installed i = Installed.Nothing, string p = "") => new() { Disk = new UsbDisk(9, "Apple", "iPod", "x", 160_000_000_000), State = s, Installed = i, Root = "/", Problem = p };
        int n = 0;
        ApplyLanguage();
        void Shot(string name, Action show)
        {
            show();
            Dispatcher.UIThread.RunJobs();
            Root.UpdateLayout();
            using var bmp = new Avalonia.Media.Imaging.RenderTargetBitmap(new((int)Root.Bounds.Width, (int)Root.Bounds.Height));
            bmp.Render(Root);
            bmp.Save(Path.Combine(dir, $"{++n:00}-{name}.png"));
        }
        void As(IpodInfo i) { _ipod = i; ShowIpod(); }
        Shot("collega", ShowSearch);
        Shot("trovato", () => As(I(IpodState.Ready)));
        Shot("altro-rockbox", () => As(I(IpodState.Ready, Installed.OtherRockbox)));
        Shot("aggiorna", () => As(I(IpodState.Ready, Installed.NyxWave)));
        Shot("tieni", () => { _canSkip = true; ShowWait(); });
        Shot("ripeti", () => { _recovery = true; ShowWait(); });
        Shot("lavoro", () => ShowWorking(new(L.T("Installo il bootloader", "Installing the bootloader"), 0.62), L.T("Non staccare il cavo e non toccare l'iPod. Ascolta i suoni che fa.", "Don't unplug the cable or touch the iPod. Listen to the sounds it makes.")));
        Shot("suoni", ShowSounds);
        Shot("installato", ShowInstalled);
        Shot("basso", ShowLow);
        Shot("tre-bassi", ShowThreeLow);
        Shot("togli", ShowRemove);
        Shot("tolto", ShowRemoved);
        Shot("aggiornato", ShowUpdated);
        Shot("riavvia", ShowRestart);
        app.Shutdown();
    }
#endif
}
