# NYX Wave

**Un firmware moderno, solo per la musica, per iPod Video, con un installatore per Windows a un clic.**

[English](README.md) · [Discord](https://discord.gg/zj2XMYexh8) · Basato su [Rockbox](https://www.rockbox.org) · GPL v2 o successiva

![NYX Wave con tema chiaro e scuro](Immagini/nyx-wave-it.png)

- **Home con gli album recenti**: riprendi da dove eri rimasto
- **Tema chiaro e scuro**, con lo stesso stile in tutti i menu
- **Equalizzatore a 15 bande** con curva dal vivo e 8 stili sonori pronti
- **Correzione cuffie**: carica un profilo [AutoEq](https://autoeq.app) per le tue cuffie e attivalo o disattivalo quando vuoi
- **Modalità bit-perfect**: i file a 16 bit fino a 48 kHz arrivano al chip audio senza alcuna elaborazione
- **Album in ordine casuale**: album a caso, ognuno intero e in ordine
- **Libreria che si crea e si aggiorna da sola**, raggruppata per artista dell'album
- **Comandi rapidi durante l'ascolto**: casuale, ripeti, preferiti, suono, coda
- **Menu due volte** per tornare alla Home da qualsiasi punto
- **Il sistema originale Apple resta** sull'iPod: [come aprirlo](#aprire-il-sistema-apple)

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

I file oltre 48 kHz o 16 bit si ascoltano, ma vengono convertiti: l'uscita dell'iPod Video arriva a 48 kHz e 16 bit. I file protetti da DRM non si possono riprodurre.

## Correzione cuffie

1. Su [autoeq.app](https://autoeq.app) scegli le tue cuffie e scarica un profilo parametrico nel formato EqualizerAPO (un file `.txt`).
2. Copialo in `.rockbox/headphones` sull'iPod. Se la cartella non c'è, creala.
3. Sull'iPod apri **Audio → Suono → Corr. cuffie** e sceglilo.

È separata dall'equalizzatore e ricorda il profilo anche da spenta. La modalità bit-perfect esclude entrambi.

## Schermate

<div align="center">

<img src="Immagini/demo-it.gif" width="300" alt="Animazione: album recenti, riproduzione, copertine ed equalizzatore">

<img src="Immagini/schermate-it.png" width="860" alt="Home, album, impostazioni, riproduzione, equalizzatore e copertine">

</div>

Le schermate vengono dal simulatore di Rockbox, con artisti e album inventati.

## Installazione

1. Scarica **NYX Wave Installer** dalla pagina [Release](https://github.com/NYX-22/nyx-wave/releases) (Windows 10 o 11 a 64 bit).
2. Collega l'iPod e apri il programma.
3. Premi **Installa NYX Wave**.

<img src="Immagini/installatore-it.png" width="860" alt="Le schermate dell'installatore">

Prima di ogni modifica il programma salva sul PC una copia del sistema dell'iPod. Se l'iPod è formattato per Mac propone di convertirlo: **questa operazione cancella la musica** e parte solo dopo la conferma.

L'installatore è stato provato su dischi virtuali e su un iPod Video vero da 30 GB. Gli altri tagli non sono ancora stati provati: tieni una copia della tua musica.

L'installatore e il firmware sono in italiano e in inglese. L'installatore segue la lingua di Windows e si può cambiare in alto nella finestra.

**Modelli supportati:** iPod Video di quinta generazione e 5.5 (30, 60 e 80 GB).

## Aprire il sistema Apple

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
