// NYX Wave Installer - GNU GPL v2 o successiva.
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using NYXWave.Engine;

namespace NYXWave;

public partial class MainWindow : Window
{
    static readonly string Backups = BackupFolder();

    readonly ServiceClient _service = new(Backups);
    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };
    IpodInfo? _ipod;
    List<UsbDisk> _seen = [];
    bool _searching, _busy, _watch = true;
    Action? _main, _second, _third;
    Action? _page;      // la schermata da ridisegnare quando si cambia lingua; null se non si può

    public MainWindow()
    {
        InitializeComponent();
        ApplyLanguage();
        ShowSearch();
        _timer.Tick += async (_, _) => await Look();
        Opened += async (_, _) => { _timer.Start(); await Look(); };
        Closing += (_, e) => e.Cancel = _busy;
        Closed += (_, _) => _service.Dispose();
    }

    static string BackupFolder()
    {
        string dir = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        return Path.Combine(dir == "" ? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) : dir, "NYX Wave", "iPod backups");
    }

    void ApplyLanguage()
    {
        LangButton.Content = L.T("English", "Italiano");        // il nome della lingua a cui si passa
        Accept.Content = L.T("Ho capito: la musica sull'iPod verrà cancellata", "I understand: the music on the iPod will be erased");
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

    void SearchAgain() { _seen = []; _ipod = null; _watch = true; ShowSearch(); _ = Look(); }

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
        Page(L.T("Collega il tuo iPod", "Connect your iPod"), L.T("Usa il cavo USB e aspetta qualche secondo. \nFunziona con gli iPod Video di quinta generazione.", "Use the USB cable and wait a few seconds. \nWorks with the 5th generation iPod Video."));
    }

    void ShowIpod()
    {
        // il motivo di un iPod non adatto nasce con la ricerca: per tradurlo si cerca di nuovo
        _page = _ipod is { State: IpodState.Unsupported } ? SearchAgain : ShowIpod;
        switch (_ipod)
        {
            case null: ShowSearch(); break;
            case { State: IpodState.Unsupported } i: Page(L.T("Questo iPod non va bene", "This iPod isn't supported"), i.Problem, Icons.Error, L.T("Riprova", "Try again"), SearchAgain); break;
            case { State: IpodState.NeedsFormat } i:
                Page(L.T("Va prima formattato", "It needs formatting first"), i.Format == DataFormat.Mac
                        ? L.T($"Il tuo iPod da {i.Capacity} è formattato per Mac. NYX Wave ha bisogno del formato FAT32: lo converto io.\nSe la musica ti serve, copiala prima sul computer.", $"Your {i.Capacity} iPod is formatted for Mac. NYX Wave needs the FAT32 format, and this program can convert it.\nIf you need the music, copy it to your computer first.")
                        : L.T($"La memoria del tuo iPod da {i.Capacity} non è nel formato giusto: la formatto io.\nSe ci sono file che ti servono, copiali prima sul computer.", $"The storage of your {i.Capacity} iPod isn't in the right format, and this program can format it.\nIf you need any files on it, copy them to your computer first."),
                    Icons.Warning, L.T("Formatta e installa", "Format and install"), () => Install(true), L.T("Altre opzioni", "More options"), ShowOptions, accept: true);
                break;
            case { Installed: Installed.NyxWave, HasBootloader: true } i:
                Page(L.T("NYX Wave c'è già", "NYX Wave is already here"), L.T($"Sul tuo iPod da {i.Capacity} NYX Wave è già installato. Puoi aggiornarlo: musica e impostazioni restano.", $"NYX Wave is already installed on your {i.Capacity} iPod. You can update it: music and settings stay."),
                    "", L.T("Aggiorna NYX Wave", "Update NYX Wave"), () => Install(false), L.T("Altre opzioni", "More options"), ShowOptions);
                break;
            case var i:
                Page(L.T("iPod trovato", "iPod found"), L.T($"iPod Video da {i.Capacity}, pronto. La musica resta dov'è e il sistema originale Apple rimane disponibile.", $"{i.Capacity} iPod Video, ready. Your music stays where it is and Apple's original system remains available.")
                        + (i.Installed == Installed.OtherRockbox ? L.T("\nIl Rockbox che c'è adesso viene messo da parte.", "\nThe Rockbox that is there now will be set aside.") : ""),
                    "", L.T("Installa NYX Wave", "Install NYX Wave"), () => Install(false), L.T("Altre opzioni", "More options"), ShowOptions);
                break;
        }
    }

    void ShowOptions()
    {
        _page = ShowOptions;
        _watch = false;
        bool removable = _ipod is { HasBootloader: true, State: IpodState.Ready, Installed: Installed.NyxWave };
        Page(L.T("Altre opzioni", "More options"), removable
                ? L.T("Puoi togliere NYX Wave e tornare al solo sistema Apple, oppure rimettere una copia di sicurezza se qualcosa è andato storto.", "You can remove NYX Wave and go back to Apple's system only, or restore a backup if something went wrong.")
                : L.T("Se qualcosa è andato storto puoi rimettere la copia di sicurezza del sistema dell'iPod.", "If something went wrong, you can restore the backup of the iPod's system."),
            Icons.Options, removable ? L.T("Rimuovi NYX Wave", "Remove NYX Wave") : L.T("Ripristina una copia", "Restore a backup"), removable ? ShowRemove : Restore,
            removable ? L.T("Ripristina una copia", "Restore a backup") : L.T("Indietro", "Back"), removable ? Restore : SearchAgain,
            removable ? L.T("Indietro", "Back") : null, SearchAgain);
    }

    void ShowRemove()
    {
        _page = ShowRemove;
        Page(L.T("Rimuovere NYX Wave?", "Remove NYX Wave?"), L.T("L'iPod tornerà ad avviare solo il sistema originale Apple. La musica resta, le impostazioni di NYX Wave vengono cancellate.", "The iPod will start only Apple's original system again. Music stays, NYX Wave's settings are deleted."),
        Icons.Trash, L.T("Rimuovi", "Remove"), () => Run(new("remove", L.Italian), ShowRemoved), L.T("Annulla", "Cancel"), SearchAgain);
    }

    void ShowRemoved()
    {
        _page = ShowRemoved;
        Page(L.T("NYX Wave rimosso", "NYX Wave removed"), L.T("L'iPod avvia di nuovo solo il sistema Apple. Prima di staccare il cavo, premi Scollega.", "The iPod starts only Apple's system again. Before you unplug the cable, press Eject."),
        Icons.Done, L.T("Scollega l'iPod", "Eject the iPod"), () => Eject(false), L.T("Chiudi", "Close"), Close);
    }

    void ShowDone()
    {
        _page = ShowDone;
        Page(L.T("NYX Wave è installato", "NYX Wave is installed"), L.T("Manca solo il riavvio dell'iPod. Prima di staccare il cavo, premi Scollega.", "All that's left is restarting the iPod. Before you unplug the cable, press Eject."),
        Icons.Done, L.T("Scollega l'iPod", "Eject the iPod"), () => Eject(true));
    }

    void ShowRestart()
    {
        _page = ShowRestart;
        Page(L.T("Riavvia l'iPod", "Restart the iPod"), L.T("Stacca il cavo, poi tieni premuti insieme Menu e il tasto centrale finché compare la mela.\nPer aprire il sistema Apple: a iPod spento, tieni premuto il tasto centrale e sposta Hold. Poi rimetti Hold a posto.", "Unplug the cable, then hold Menu and the centre button together until the apple appears.\nTo open Apple's system: with the iPod off, hold the centre button and slide Hold. Then slide Hold back."),
        "", L.T("Fine", "Done"), Close, L.T("Installa su un altro iPod", "Install on another iPod"), SearchAgain, keys: true);
    }

    void ShowError(Exception e)
    {
        _page = null;
        string text = e is IpodException ? e.Message
            : L.T("Si è verificato un problema con l'iPod. Scollegalo, ricollegalo e riprova.\n(", "There was a problem with the iPod. Unplug it, plug it back in and try again.\n(") + (e.InnerException?.Message ?? e.Message) + ")";
        Page(L.T("Qualcosa non è andato", "Something went wrong"), text, Icons.Error, L.T("Riprova", "Try again"), SearchAgain, L.T("Apri le copie di sicurezza", "Open the backups folder"), OpenBackups);
    }

    void ShowProgress(Step s)
    {
        Heading.Text = s.Text;
        Percent.Text = $"{s.Fraction * 100:0}%";
        Bar.Width = 120 * Math.Clamp(s.Fraction, 0, 1);
    }

    void ShowWorking(Step s)
    {
        _page = null;
        Page(s.Text, L.T("Non staccare il cavo e non spegnere il computer.", "Don't unplug the cable or turn off the computer."));
        PodLogo.IsVisible = false;
        PodProgress.IsVisible = true;
        ShowProgress(s);
    }

    // ------------------------------------------------------------ azioni

    void Install(bool erase) => Run(new("install", L.Italian, erase), ShowDone);

    async void Restore()
    {
        if (_ipod == null) return;
        Directory.CreateDirectory(Backups);
        var files = await StorageProvider.OpenFilePickerAsync(new()
        {
            Title = L.T("Scegli la copia di sicurezza di questo iPod", "Choose this iPod's backup"),
            FileTypeFilter = [new(L.T("Copia NYX Wave", "NYX Wave backup")) { Patterns = ["*.nyxbackup"] }],
            SuggestedStartLocation = await StorageProvider.TryGetFolderFromPathAsync(Backups)
        });
        if (files.Count == 0 || files[0].TryGetLocalPath() is not { } file) return;
        Run(new("restore", L.Italian, File: file), () =>
            Page(L.T("Copia ripristinata", "Backup restored"), L.T("Il sistema dell'iPod è tornato come in quella copia. Prima di staccare il cavo, premi Scollega.", "The iPod's system is back as it was in that backup. Before you unplug the cable, press Eject."), Icons.Done, L.T("Scollega l'iPod", "Eject the iPod"), () => Eject(false), L.T("Chiudi", "Close"), Close));
    }

    async void Run(Request work, Action then)
    {
        _busy = true; _watch = false;
        ShowWorking(new(L.T("Comincio", "Starting"), 0));
        var progress = new Progress<Step>(s => { if (_busy) ShowProgress(s); });
        try { await _service.Ask(work, progress); _busy = false; then(); }
        catch (Exception e) { _busy = false; ShowError(e); }
    }

    async void Eject(bool installed)
    {
        Main.IsEnabled = false;
        _page = null;
        LangButton.IsVisible = false;
        bool ok;
        try { ok = (await _service.Ask(new("eject", L.Italian))).Kind == "done"; }
        catch (Exception e) when (e is IOException or IpodException) { ok = false; }
        if (!ok) Page(L.T("L'iPod è ancora in uso", "The iPod is still in use"), L.T("Chiudi le finestre aperte sull'iPod e riprova. In alternativa espellilo dal gestore dei file.", "Close any window showing the iPod and try again. Or eject it from your file manager."),
            Icons.Error, L.T("Riprova", "Try again"), () => Eject(installed), L.T("Ho già scollegato l'iPod", "I've already ejected it"), () => { if (installed) ShowRestart(); else Close(); });
        else if (installed) ShowRestart();
        else Page(L.T("Puoi staccare il cavo", "You can unplug the cable"), L.T("Se l'iPod non riparte da solo, tieni premuti insieme Menu e il tasto centrale finché compare la mela.", "If the iPod doesn't restart by itself, hold Menu and the centre button together until the apple appears."), "", L.T("Fine", "Done"), Close, keys: true);
    }

    static void OpenBackups()
    {
        Directory.CreateDirectory(Backups);
        try { System.Diagnostics.Process.Start("xdg-open", [Backups]); } catch (System.ComponentModel.Win32Exception) { }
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
        var usb = new UsbDisk(9, "Apple", "iPod", "x", 30_000_000_000);
        IpodInfo I(IpodState s, DataFormat f = DataFormat.Fat32, Installed i = Installed.Nothing, bool b = false, string p = "") =>
            new() { Disk = usb, State = s, Format = f, Installed = i, HasBootloader = b, Root = "E:\\", Problem = p };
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
        void As(IpodInfo i, Action a) { _ipod = i; a(); }
        Shot("collega", ShowSearch);
        Shot("password", ShowPassword);
        Shot("trovato", () => As(I(IpodState.Ready, i: Installed.OtherRockbox), ShowIpod));
        Shot("formatta", () => As(I(IpodState.NeedsFormat, DataFormat.Mac), ShowIpod));
        Shot("aggiorna", () => As(I(IpodState.Ready, i: Installed.NyxWave, b: true), ShowIpod));
        Shot("lavoro", () => ShowWorking(new(L.T("Installo il bootloader", "Installing the bootloader"), 0.62)));
        Shot("riavvia", ShowRestart);
        Shot("opzioni", ShowOptions);
        Shot("non-adatto", () => As(I(IpodState.Unsupported, p: L.T("NYX Wave funziona solo sugli iPod Video di quinta generazione (30, 60 e 80 GB). Questo è un altro modello.", "NYX Wave only works on the 5th generation iPod Video (30, 60 and 80 GB). This is a different model.")), ShowIpod));
        Shot("togli", ShowRemove);
        Shot("tolto", ShowRemoved);
        Shot("fatto", ShowDone);
        Shot("errore", () => ShowError(new IOException("x")));
        Shot("memoria", () => As(I(IpodState.NeedsFormat, DataFormat.NotFat32), ShowIpod));
        Shot("trovato2", () => As(I(IpodState.Ready), ShowIpod));
        Shot("cambio-lingua", () => OnLanguage(this, new RoutedEventArgs()));
        app.Shutdown();
    }
#endif
}

/// <summary>Icone disegnate in un quadrato di 44: su Linux non c'è un carattere di icone garantito.</summary>
static class Icons
{
    public const string Error = "M22,3 A19,19 0 1 1 21.99,3 Z M22,12 L22,25 M22,32 L22,32.1";
    public const string Warning = "M22,5 L41,38 L3,38 Z M22,17 L22,27 M22,32 L22,32.1";
    public const string Done = "M7,23 L18,34 L38,11";
    public const string Options = "M4,11 L22,11 M32,11 L40,11 M22,11 A5,5 0 1 0 32,11 A5,5 0 1 0 22,11 M4,31 L10,31 M20,31 L40,31 M10,31 A5,5 0 1 0 20,31 A5,5 0 1 0 10,31";
    public const string Trash = "M6,11 L38,11 M16,11 L16,5 L28,5 L28,11 M10,11 L12,39 L32,39 L34,11 M18,18 L18,31 M26,18 L26,31";
}
