# NYX Wave per iPod mini (prima generazione)

[English](README.md) · [Pagina principale](../README.it.md)

<img src="schermate-en.png" width="860" alt="NYX Wave sull'iPod mini: Home, file, riproduzione, suono e DAC USB">

Solo per **iPod mini di prima generazione** (4 GB, 2004). La seconda generazione ha bisogno di un altro firmware: il programma la riconosce e si ferma.

## Cosa cambia dalla versione per iPod Video

- Niente equalizzatore, bassi e alti: ci sono **15 preset pronti**
- Le **cartelle** sono nella barra della Home
- Volume **da 0 a 100**
- Quattro grigi e schermo 138×110, quindi il tema è disegnato apposta
- Il DAC USB ha **due modalità, PC e Android**, invece di una sola

## Installazione

Scarica [NYX-Wave-iPod-mini-1G-1.4.1-Windows.zip](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-mini-1G-1.4.1-Windows.zip) (Windows 10 o 11 a 64 bit; per Linux vedi [qui](../README.it.md#linux)), collega l'iPod e premi il pulsante per installare. Se l'iPod è formattato per Mac va convertito: **la musica viene cancellata**, quindi il programma lo chiede prima.

Per aprire il sistema Apple tieni premuto **Menu** mentre l'iPod si accende.

## Scheda audio USB

Le modalità sono due perché quella PC usa la velocità USB più alta, e nelle prove un telefono Android così non riconosceva l'iPod. La modalità Android usa quella più bassa; la qualità del suono è la stessa.

1. Apri **Audio → DAC USB** e in **Collega a** scegli **PC** o **Android**.
2. Accendi il DAC USB e collega il cavo. Con un telefono serve un adattatore USB OTG.
3. Regola il volume con la ghiera. Attiva **Bit-perfect** se non vuoi nessuna elaborazione.

Spegnilo prima di copiare la musica: finché è acceso, il computer non vede l'iPod come disco.

## Prove fatte

Su un iPod mini di prima generazione vero, dal nostro tester [MiguelDevTester](https://github.com/MiguelDevTester): riproduzione e DAC USB, con un PC Windows e un telefono Android. Il pacchetto finale 1.4.1, con le ultime piccole modifiche, è stato controllato su iPod simulati, e così l'installatore per Linux. La durata della batteria non è stata misurata.

## Compilarlo da soli

| File | Contenuto |
|---|---|
| `nyx-wave-mini-modifiche.patch` | Modifiche a Rockbox |
| `compila.sh`, `Tema/` | Script di compilazione e generatori del tema |
| `nyx-wave-ipodmini1g.zip` | Pacchetto pronto |
| `bootloader-ufficiale.ipod` | Bootloader di Rockbox 4.0, non modificato |
| `Installer/` | Installer per Windows, con il motore condiviso con `../Installer` |
| `Linux/` | Installatore per Linux |
| `Prove/`, `ProveLinux/` | Prove su iPod simulati |
