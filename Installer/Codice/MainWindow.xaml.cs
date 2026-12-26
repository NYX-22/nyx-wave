// NYX Wave Installer - GNU GPL v2 o successiva.
using System.ComponentModel;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using NYXWave.Engine;
using DataFormat = NYXWave.Engine.DataFormat;

namespace NYXWave;

public partial class MainWindow : Window
{
    static readonly string Backups = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "NYX Wave", "Copie iPod");

    readonly Installer _installer = new(Load("pacchetto"), Load("bootloader"), Backups);
    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };
    IpodInfo? _ipod;
    List<UsbDisk> _seen = [];
    bool _searching, _busy, _watch = true;
    Action? _main, _second, _third;

    public MainWindow()
    {
        InitializeComponent();
        ShowSearch();
        _timer.Tick += async (_, _) => await Look();
        Loaded += async (_, _) => { _timer.Start(); await Look(); };
        Closing += OnClosing;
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
            bool lateLetter = _ipod is { State: IpodState.Ready, Root: null };     // Windows assegna la lettera qualche istante dopo
            if (disks.SequenceEqual(_seen) && !lateLetter) return;
            var found = await Task.Run(() => Installer.Find(disks));
            if (_busy || !_watch) return;
            _seen = disks;
            _ipod = found;
            ShowIpod();
        }
        catch (Exception e) when (e is IOException or IpodException) { _seen = []; ShowError(e); }
        finally { _searching = false; }
    }

    void SearchAgain() { _seen = []; _ipod = null; _watch = true; ShowSearch(); _ = Look(); }

    // ------------------------------------------------------------ schermate

    void Page(string heading, string body, string icon = "", string? main = null, Action? onMain = null,
              string? second = null, Action? onSecond = null, string? third = null, Action? onThird = null,
              bool accept = false, bool keys = false)
    {
        Heading.Text = heading;
        Body.Text = body;
        PodIcon.Text = icon;
        PodLogo.Visibility = icon == "" ? Visibility.Visible : Visibility.Collapsed;
        PodProgress.Visibility = Visibility.Collapsed;
        Set(Main, main); Set(Second, second); Set(Third, third);
        (_main, _second, _third) = (onMain, onSecond, onThird);
        Accept.IsChecked = false;
        Accept.Visibility = accept ? Visibility.Visible : Visibility.Collapsed;
        Main.IsEnabled = !accept;
        // nella schermata finale si accendono i due tasti da tenere premuti
        var accent = (Brush)FindResource("Accent");
        MenuText.Foreground = keys ? accent : (Brush)FindResource("Muted");
        Center.Stroke = keys ? accent : Brushes.Transparent;
        CloseButton.IsEnabled = true;

        static void Set(Button b, string? text) { b.Content = text; b.Visibility = text == null ? Visibility.Collapsed : Visibility.Visible; }
    }

    void ShowSearch() => Page("Collega il tuo iPod", "Usa il cavo USB e aspetta qualche secondo. Se iTunes si apre da solo, chiudilo.\nFunziona con gli iPod Video di quinta generazione.");

    void ShowIpod()
    {
        switch (_ipod)
        {
            case null: ShowSearch(); break;
            case { State: IpodState.Unsupported } i: Page("Questo iPod non va bene", i.Problem, "\uE783", "Riprova", SearchAgain); break;
            case { State: IpodState.NeedsFormat } i:
                Page("Va prima formattato", i.Format == DataFormat.Mac
                        ? $"Il tuo iPod da {i.Capacity} è formattato per Mac. NYX Wave ha bisogno del formato Windows: lo converto io.\nSe la musica ti serve, copiala prima sul computer."
                        : $"La memoria del tuo iPod da {i.Capacity} non è nel formato giusto: la formatto io.\nSe ci sono file che ti servono, copiali prima sul computer.",
                    "\uE7BA", "Formatta e installa", () => Install(true), "Altre opzioni", ShowOptions, accept: true);
                break;
            case { Installed: Installed.NyxWave, HasBootloader: true } i:
                Page("NYX Wave c'è già", $"Sul tuo iPod da {i.Capacity} NYX Wave è già installato. Puoi aggiornarlo: musica e impostazioni restano.",
                    "", "Aggiorna NYX Wave", () => Install(false), "Altre opzioni", ShowOptions);
                break;
            case var i:
                Page("iPod trovato", $"iPod Video da {i.Capacity}, pronto. La musica resta dov'è e il sistema originale Apple rimane disponibile."
                        + (i.Installed == Installed.OtherRockbox ? "\nIl Rockbox che c'è adesso viene messo da parte." : ""),
                    "", "Installa NYX Wave", () => Install(false), "Altre opzioni", ShowOptions);
                break;
        }
    }

    void ShowOptions()
    {
        _watch = false;
        bool removable = _ipod is { HasBootloader: true, State: IpodState.Ready, Installed: Installed.NyxWave };
        Page("Altre opzioni", removable
                ? "Puoi togliere NYX Wave e tornare al solo sistema Apple, oppure rimettere una copia di sicurezza se qualcosa è andato storto."
                : "Se qualcosa è andato storto puoi rimettere la copia di sicurezza del sistema dell'iPod.",
            "\uE713", removable ? "Rimuovi NYX Wave" : "Ripristina una copia", removable ? ShowRemove : Restore,
            removable ? "Ripristina una copia" : "Indietro", removable ? Restore : SearchAgain,
            removable ? "Indietro" : null, SearchAgain);
    }

    void ShowRemove() => Page("Rimuovere NYX Wave?", "L'iPod tornerà ad avviare solo il sistema originale Apple. La musica resta, le impostazioni di NYX Wave vengono cancellate.",
        "\uE74D", "Rimuovi", () => Run(p => _installer.Remove(_ipod!, p), ShowRemoved), "Annulla", SearchAgain);

    void ShowRemoved() => Page("NYX Wave rimosso", "L'iPod avvia di nuovo solo il sistema Apple. Prima di staccare il cavo, premi Scollega.",
        "\uE73E", "Scollega l'iPod", () => Eject(false), "Chiudi", Close);

    void ShowDone() => Page("NYX Wave è installato", "Manca solo il riavvio dell'iPod. Prima di staccare il cavo, premi Scollega.",
        "\uE73E", "Scollega l'iPod", () => Eject(true));

    void ShowRestart() => Page("Riavvia l'iPod", "Stacca il cavo, poi tieni premuti insieme Menu e il tasto centrale finché compare la mela.\nPer aprire il sistema Apple, tieni premuto Menu mentre l'iPod si accende.",
        "", "Fine", Close, "Installa su un altro iPod", SearchAgain, keys: true);

    void ShowError(Exception e)
    {
        string text = e is IpodException ? e.Message
            : "Si è verificato un problema con l'iPod. Scollegalo, ricollegalo e riprova.\n(" + (e.InnerException?.Message ?? e.Message) + ")";
        Page("Qualcosa non è andato", text, "\uE783", "Riprova", SearchAgain, "Apri le copie di sicurezza", OpenBackups);
    }

    void ShowProgress(Step s)
    {
        Heading.Text = s.Text;
        Percent.Text = $"{s.Fraction * 100:0}%";
        Bar.Width = 120 * Math.Clamp(s.Fraction, 0, 1);
    }

    void ShowWorking(Step s)
    {
        Page(s.Text, "Non staccare il cavo e non spegnere il computer.");
        PodLogo.Visibility = Visibility.Collapsed;
        PodProgress.Visibility = Visibility.Visible;
        CloseButton.IsEnabled = false;
        ShowProgress(s);
    }

    // ------------------------------------------------------------ azioni

    void Install(bool erase) => Run(p => _installer.Install(_ipod!, erase, p), ShowDone);

    void Restore()
    {
        if (_ipod == null) return;
        var d = new OpenFileDialog { Title = "Scegli la copia di sicurezza di questo iPod", Filter = "Copia NYX Wave|*.nyxbackup" };
        if (Directory.Exists(Backups)) d.InitialDirectory = Backups;
        if (d.ShowDialog(this) != true) return;
        Run(p => { _installer.Restore(_ipod, d.FileName, p); return Task.CompletedTask; }, () =>
            Page("Copia ripristinata", "Il sistema dell'iPod è tornato come in quella copia. Prima di staccare il cavo, premi Scollega.", "\uE73E", "Scollega l'iPod", () => Eject(false), "Chiudi", Close));
    }

    async void Run(Func<IProgress<Step>, Task> work, Action then)
    {
        _busy = true; _watch = false;
        ShowWorking(new("Comincio", 0));
        var progress = new Progress<Step>(s => { if (_busy) ShowProgress(s); });
        try { await Task.Run(() => work(progress)); _busy = false; then(); }
        catch (Exception e) { _busy = false; ShowError(e); }
    }

    async void Eject(bool installed)
    {
        Main.IsEnabled = false;
        int n = _ipod!.Disk.Number;
        bool ok = await Task.Run(() => Volumes.Eject(n));
        if (!ok) Page("Windows sta ancora usando l'iPod", "Chiudi le finestre aperte sull'iPod e riprova. In alternativa usa \"Rimozione sicura dell'hardware\" accanto all'orologio.",
            "\uE783", "Riprova", () => Eject(installed), "Ho già scollegato l'iPod", () => { if (installed) ShowRestart(); else Close(); });
        else if (installed) ShowRestart();
        else Page("Puoi staccare il cavo", "Se l'iPod non riparte da solo, tieni premuti insieme Menu e il tasto centrale finché compare la mela.", "", "Fine", Close, keys: true);
    }

    static void OpenBackups()
    {
        Directory.CreateDirectory(Backups);
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", $"\"{Backups}\"") { UseShellExecute = true });
    }

    void OnMain(object s, RoutedEventArgs e) => _main?.Invoke();
    void OnSecond(object s, RoutedEventArgs e) => _second?.Invoke();
    void OnThird(object s, RoutedEventArgs e) => _third?.Invoke();
    void OnAccept(object s, RoutedEventArgs e) => Main.IsEnabled = Accept.IsChecked == true;
    void OnClose(object s, RoutedEventArgs e) => Close();
    void OnMinimize(object s, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    void OnClosing(object? s, CancelEventArgs e) => e.Cancel = _busy;

#if DEBUG
    /// <summary>Salva un'immagine di ogni schermata con dati finti, senza toccare dischi.</summary>
    public void SaveScreens(string dir)
    {
        _watch = false;
        Directory.CreateDirectory(dir);
        var usb = new UsbDisk(9, "Apple", "iPod", "x", 30_000_000_000);
        IpodInfo I(IpodState s, DataFormat f = DataFormat.Fat32, Installed i = Installed.Nothing, bool b = false, string p = "") =>
            new() { Disk = usb, State = s, Format = f, Installed = i, HasBootloader = b, Root = "E:\\", Problem = p };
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
        void As(IpodInfo i, Action a) { _ipod = i; a(); }
        Shot("collega", ShowSearch);
        Shot("trovato", () => As(I(IpodState.Ready, i: Installed.OtherRockbox), ShowIpod));
        Shot("formatta", () => As(I(IpodState.NeedsFormat, DataFormat.Mac), ShowIpod));
        Shot("aggiorna", () => As(I(IpodState.Ready, i: Installed.NyxWave, b: true), ShowIpod));
        Shot("lavoro", () => ShowWorking(new("Installo il bootloader", 0.62)));
        Shot("riavvia", ShowRestart);
        Shot("opzioni", ShowOptions);
        Shot("non-adatto", () => As(I(IpodState.Unsupported, p: "NYX Wave funziona solo sugli iPod Video di quinta generazione (30, 60 e 80 GB). Questo è un altro modello."), ShowIpod));
        Application.Current.Shutdown();
    }
#endif
}
