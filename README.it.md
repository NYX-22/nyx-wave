# NYX Wave

**Un firmware moderno, solo per la musica, per iPod Video, iPod mini 1G e iPod Classic, ognuno con il suo installer.**

[English](README.md) · [Discord](https://discord.gg/zj2XMYexh8) · Basato su [Rockbox](https://www.rockbox.org) · GPL v2 o successiva

![NYX Wave con tema chiaro e scuro](Immagini/nyx-wave-it.png)

## Compatibilità

Ogni modello ha **il suo installer**. Scegli quello del tuo iPod: non sono intercambiabili.

| iPod | Download | Guida | Provato su un iPod vero? |
|---|---|---|---|
| **iPod Video** di quinta generazione e 5.5 (30, 60, 80 GB) | [Windows](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-Video-1.4.1-Windows.zip) · [Linux](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-Video-1.4.1-Linux.tar.gz) | [Guida](#installazione) | ✅ Sì, su uno da 30 GB |
| **iPod mini** di prima generazione (4 GB) | [Windows](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-mini-1G-1.4.1-Windows.zip) · [Linux](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-mini-1G-1.4.1-Linux.tar.gz) | [Guida](iPod%20mini%201G/README.it.md) | ✅ Sì, dal nostro tester [MiguelDevTester](https://github.com/MiguelDevTester) ([dettagli](iPod%20mini%201G/README.it.md#prove-fatte)) |
| **iPod Classic** di sesta generazione, 6.5 e settima | [Windows](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-Classic-1.4.1-beta-Windows.zip) · [Linux](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-Classic-1.4.1-beta-Linux.tar.gz) | [Guida](iPod%20Classic/README.it.md) | ⚠️ **No, mai** |

> [!WARNING]
> **La versione per iPod Classic non è mai stata provata su un iPod vero**, solo in un simulatore. Potrebbe avere dei problemi, e nel caso peggiore l'iPod va ripristinato con iTunes, che cancella la musica. Installala solo se lo accetti, e tieni una copia della tua musica.

**Non supportati:** iPod mini di seconda generazione, tutti gli iPod nano, shuffle e touch, e gli iPod dalla prima alla quarta generazione (compreso iPod photo).

Il resto di questa pagina descrive la versione per iPod Video. Il Classic ha le stesse schermate e funzioni. L'**iPod mini 1G** è diverso in due cose:

- **Niente equalizzatore, solo preset:** ci sono 15 preset sonori pronti, senza regolazione di bassi e alti.
- **Il DAC USB ha due modalità, PC e Android:** scegli a cosa ti colleghi prima di accenderlo. La modalità PC usa la velocità USB più alta, e nelle prove un telefono Android così non riconosceva l'iPod: per questo i telefoni hanno una modalità loro.

## Cosa offre

- **Home con gli album recenti**: riprendi da dove eri rimasto
- **Tema chiaro e scuro**, con lo stesso stile in tutti i menu
- **Equalizzatore a 15 bande** con curva dal vivo e 8 stili sonori pronti
- **Correzione cuffie**: carica un profilo [AutoEq](https://autoeq.app) per le tue cuffie e attivalo o disattivalo quando vuoi
- **Modalità bit-perfect**: i file a 16 bit fino a 48 kHz arrivano al chip audio senza alcuna elaborazione
- **Album in ordine casuale**: album a caso, ognuno intero e in ordine
- **Scheda audio USB**: usa l'iPod come uscita cuffie del computer, con [una pagina dedicata](#scheda-audio-usb)
- **Libreria che si crea e si aggiorna da sola**, raggruppata per artista dell'album
- **Volume da 0 a 100** invece dei decibel (sul Classic è ancora in dB)
- **Comandi rapidi durante l'ascolto**: casuale, ripeti, preferiti, suono, coda
- **Menu due volte** per tornare alla Home da qualsiasi punto
- **Il sistema originale Apple resta** sull'iPod: [come aprirlo](#aprire-il-sistema-apple)

Rockbox fa molto di più. NYX Wave è per chi vuole solo la musica, con un'interfaccia più semplice: non riproduce i video, e per quelli puoi sempre aprire il sistema Apple. È nato per un iPod Video usato davvero per ascoltare musica, e continua a ricevere correzioni e miglioramenti.

## Formati audio supportati

| Tipo | Formato | Estensioni |
|---|---|---|
| Senza perdita | FLAC | `.flac` |
|  | ALAC (Apple Lossless) | `.m4a` |
|  | APE (Monkey's Audio) | `.ape` `.mac` |
|  | WavPack | `.wv` |
| Non compressi | WAV | `.wav` |
|  | AIFF | `.aiff` `.aif` |
|  | Wave64 | `.w64` |
| Compressi | MP3 | `.mp3` |
|  | MP1 e MP2 | `.mp1` `.mp2` `.mpa` |
|  | AAC e HE-AAC | `.m4a` `.m4b` `.mp4` `.aac` |
|  | Ogg Vorbis | `.ogg` `.oga` |
|  | Opus | `.opus` |
|  | WMA e WMA Pro | `.wma` `.asf` |

I file oltre 48 kHz o 16 bit vengono convertiti: l'uscita è a 16 bit e fino a 48 kHz, perché il chip audio dell'iPod Video (Wolfson WM8758) non va oltre i 48 kHz. Consumano più batteria e spazio senza migliorare la qualità, e quelli a 96 e 192 kHz non sono stati provati su un iPod vero. La scelta migliore sono i **FLAC a 16 bit, 44,1 o 48 kHz**, con la modalità bit-perfect attiva se non vuoi alcuna elaborazione. I file protetti da DRM non si possono riprodurre.

## Aggiungere la musica

Trascina i file sull'iPod, senza iTunes. La libreria si aggiorna da sola. Se l'iPod non compare come disco, [spegni il DAC USB](#scheda-audio-usb).

- **Copertine:** usa immagini JPEG dentro i file, oppure un'immagine come `cover.jpg` nella cartella dell'album. Le PNG dentro i file non si vedono. Le immagini più grandi vengono ridotte.
- **Librerie molto grandi:** il limite di 50.000 brani di Apple non vale, e il formato FAT32 arriva a 2 TB. La prima scansione è lunga e gli elenchi di artisti e album sono più lenti, perché l'iPod ha solo 32 o 64 MB di RAM. Per sfogliare le cartelle la libreria non serve. Librerie così grandi non sono state provate.

## Correzione cuffie

1. Su [autoeq.app](https://autoeq.app) scegli le tue cuffie e scarica un profilo parametrico nel formato EqualizerAPO (un file `.txt`).
2. Copialo in `.rockbox/headphones` sull'iPod. Se la cartella non c'è, creala.
3. Sull'iPod apri **Audio → Suono → Corr. cuffie** e sceglilo.

È separata dall'equalizzatore e ricorda il profilo anche da spenta. La modalità bit-perfect esclude entrambi.

## Scheda audio USB

<div align="center">

<img src="Immagini/dac-usb-it.png" width="320" alt="La pagina DAC USB: volume, frequenza, batteria e comandi">

</div>

Il suono del computer esce dalle cuffie collegate all'iPod.

1. Sull'iPod apri **Audio → DAC USB** e premi il tasto centrale per accenderlo. L'iPod passa da solo in sola ricarica.
2. Collega il cavo e scegli **NYX Wave** come uscita audio del computer.
3. Regola il volume con la ghiera: 94 è il livello originale (0 dB), e sopra la musica forte può distorcere. Nella stessa pagina trovi anche bit-perfect e il limite del volume. L'equalizzatore e gli altri effetti restano attivi, a meno che non accendi bit-perfect.

> [!IMPORTANT]
> Il DAC USB mette da solo l'iPod in sola ricarica, quindi il computer non lo vede come disco. **Spegnilo in Audio → DAC USB** prima di copiare musica o usare l'installer.

Si spegne da solo anche quando spegni l'iPod, o un minuto dopo aver staccato il cavo. L'audio è a 16 bit, fino a 48 kHz.

Provato con Windows. Un utente segnala che funziona senza interruzioni anche con un telefono Android. Sull'iPod mini 1G prima scegli la modalità **PC** o **Android**: vedi la [sua guida](iPod%20mini%201G/README.it.md#scheda-audio-usb).

## Consigli

- **In auto:** collega l'uscita cuffie all'ingresso AUX. Alcune autoradio potrebbero riconoscere l'iPod anche dal connettore dock, ma non ne è stata provata nessuna.
- **Più batteria:** imposta un tempo breve per la retroilluminazione. Pochi secondi dopo che si spegne, NYX Wave spegne anche il chip grafico.

## Schermate

<div align="center">

<img src="Immagini/demo-it.gif" width="300" alt="Animazione: album recenti, riproduzione, copertine ed equalizzatore">

<img src="Immagini/schermate-it.png" width="860" alt="Home, album, impostazioni, riproduzione, equalizzatore e copertine">

### iPod mini (1ª generazione)

<img src="iPod%20mini%201G/schermate-en.png" width="700" alt="NYX Wave su iPod mini: Home, file, in riproduzione, musica, audio e DAC USB">

Lo stesso stile, ridisegnato per il piccolo schermo in bianco e nero del mini. [Altro su questa versione](iPod%20mini%201G/README.it.md)

</div>

Le schermate vengono dal simulatore di Rockbox, con artisti e album inventati.

## Installazione

Questi passi sono per **iPod Video**. Per gli altri modelli ci sono la [guida per iPod mini](iPod%20mini%201G/README.it.md) e la [guida per iPod Classic](iPod%20Classic/README.it.md).

1. Scarica [NYX-Wave-iPod-Video-1.4.1-Windows.zip](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-Video-1.4.1-Windows.zip) (Windows 10 o 11 a 64 bit) ed estrailo. Per Linux vedi [sotto](#linux).
2. Collega l'iPod e apri il programma. Se hai già NYX Wave, controlla che il [DAC USB](#scheda-audio-usb) sia spento, altrimenti l'installer non trova l'iPod.
3. Premi **Installa NYX Wave**.

Windows potrebbe mostrare un avviso, perché l'installatore non ha una firma digitale. Il codice sorgente è qui e ogni versione ha i codici di controllo per verificare il file scaricato.

<img src="Immagini/installatore-it.png" width="860" alt="Le schermate dell'installatore">

Prima di ogni modifica il programma salva sul PC una copia del sistema dell'iPod. Se l'iPod è formattato per Mac propone di convertirlo: **questa operazione cancella la musica** e parte solo dopo la conferma.

L'installatore è stato provato su dischi virtuali e su un iPod Video vero da 30 GB. Gli altri tagli non sono ancora stati provati: tieni una copia della tua musica.

L'installatore e il firmware sono in italiano e in inglese. L'installatore segue la lingua del sistema e si può cambiare in alto nella finestra.

**Scheda SD o SSD al posto del disco originale:** dovrebbe funzionare, perché NYX Wave è basato su Rockbox, ma è stato provato solo con il disco originale.

### Linux

Per PC a 64 bit (x86-64). Non serve installare altro. Ogni iPod ha il suo installatore:

| Il tuo iPod | File da scaricare | Programma da aprire |
|---|---|---|
| iPod Video | [NYX-Wave-iPod-Video-1.4.1-Linux.tar.gz](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-Video-1.4.1-Linux.tar.gz) | `nyx-wave-installer` |
| iPod mini 1G | [NYX-Wave-iPod-mini-1G-1.4.1-Linux.tar.gz](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-mini-1G-1.4.1-Linux.tar.gz) | `nyx-wave-installer-mini1g` |
| iPod Classic (beta) | [NYX-Wave-iPod-Classic-1.4.1-beta-Linux.tar.gz](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-Classic-1.4.1-beta-Linux.tar.gz) | `nyx-wave-installer-classic` |

1. Scarica il file per il tuo iPod ed estrailo.
2. Apri il programma. Se il doppio clic non fa niente, apri un terminale in quella cartella e scrivi `./` seguito dal suo nome.
3. Collega l'iPod, premi **Continua** e inserisci la password di amministratore quando il sistema la chiede.
4. Premi **Installa NYX Wave**. Sull'iPod Classic c'è un passaggio in più per il bootloader: segui la [guida per iPod Classic](iPod%20Classic/README.it.md#installazione).

La password serve per scrivere sull'iPod. Solo la parte che lavora sull'iPod ha i permessi di amministratore, e apre soltanto dischi USB e FireWire. Se sul tuo sistema manca `pkexec`, avvia il programma con `sudo`.

> [!NOTE]
> L'installatore per iPod Video è stato provato su dischi virtuali e su un iPod vero da 30 GB. Quelli per iPod mini e iPod Classic solo su iPod simulati. Tutti sono stati provati con Ubuntu dentro Windows (WSL). Non sono ancora stati provati su un PC con Linux installato, dove la richiesta della password e l'apertura automatica dell'iPod sono diverse. Se ne usi uno, facci sapere come va.

### Aggiornare

Scarica l'ultimo installatore per il tuo iPod e installa di nuovo.

### Se hai già Rockbox

Non lo perdi: l'installatore rinomina la sua cartella in `.rockbox-prima`. Per tornare indietro cancella la cartella `.rockbox` e rinomina `.rockbox-prima` in `.rockbox`. Non usare **Rimuovi NYX Wave** per questo, perché toglie anche il bootloader.

### Rimuovere NYX Wave

Apri l'installatore e scegli **Rimuovi NYX Wave**: ripristina l'avvio originale Apple. La musica resta sull'iPod, quindi non dovrebbe servire sincronizzare di nuovo con iTunes. La rimozione è stata provata solo su dischi virtuali: tieni una copia.

## Aprire il sistema Apple

Su iPod Video. Su iPod mini e Classic tieni premuto **Menu** mentre l'iPod si accende.

<div align="center">

<img src="Immagini/sistema-apple-it.gif" width="300" alt="Animazione: spegni l'iPod, tieni premuto il tasto centrale e sposta Hold, poi rimettilo a posto">

</div>

1. Scollega il cavo, poi tieni premuti insieme **Menu** e **Play/Pausa** finché l'iPod si spegne.
2. Tieni premuto il **tasto centrale** e sposta l'interruttore **Hold** in modo che si veda il rosso. Parte il sistema Apple.
3. Quando sei dentro, rimetti **Hold** nella posizione normale.

Per tornare a NYX Wave riavvia l'iPod con **Menu** e il **tasto centrale**, con Hold disinserito: NYX Wave parte da solo.

Il menu Apple nell'animazione è un disegno, non una schermata vera.

## Community e supporto

Entra nel [server Discord NYX HUB](https://discord.gg/zj2XMYexh8) per parlare con chi usa NYX Wave, chiedere aiuto, dare opinioni e proporre funzioni nuove. Quando entri, accetta il regolamento per sbloccare i canali.

---

Per compilare, i crediti e la licenza vedi il [README in inglese](README.md).
