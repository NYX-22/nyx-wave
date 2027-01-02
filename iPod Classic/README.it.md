# NYX Wave per iPod Classic (beta)

[English](README.md) · [Pagina principale](../README.it.md)

Per **iPod Classic di sesta generazione, 6.5 e settima**.

> [!WARNING]
> **Questa versione non è mai stata provata su un iPod Classic vero.** Il firmware è stato avviato solo in un simulatore, l'installer e il DAC USB sono stati provati solo con un iPod simulato. Potrebbe avere dei problemi. Nel caso peggiore l'iPod va ripristinato con iTunes, che **cancella la musica**. La installi a tuo rischio: prima copia la musica sul computer.

## Cosa c'è

Le stesse schermate e funzioni della [versione per iPod Video](../README.it.md): album recenti, tema chiaro e scuro, equalizzatore a 15 bande, correzione cuffie, bit-perfect, scheda audio USB. Cambiano due cose:

- Il volume è ancora in dB, non da 0 a 100.
- Il bootloader è quello di Rockbox, quindi all'avvio compaiono delle scritte.

## Installazione

Servono Windows 10 o 11 oppure Linux, a 64 bit, e un iPod formattato per Windows. Se è formattato per Mac, prima ripristinalo con iTunes su Windows: questo cancella la musica.

1. Copia la musica sul computer e carica la batteria.
2. Scarica [NYX-Wave-iPod-Classic-1.4.1-beta-Windows.zip](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-Classic-1.4.1-beta-Windows.zip), estrailo e apri il programma. Su Linux scarica invece [NYX-Wave-iPod-Classic-1.4.1-beta-Linux.tar.gz](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-Classic-1.4.1-beta-Linux.tar.gz) e apri `nyx-wave-installer-classic`: ti chiede la password di amministratore.
3. Collega l'iPod e premi **Installa NYX Wave**. Prima vengono copiati i file.
4. Lascia il cavo collegato e, quando il programma lo chiede, tieni premuti **Menu** e il **tasto centrale** per circa 12 secondi, finché lo schermo resta nero.
5. Ascolta l'iPod. **Due bip che salgono**: fatto. **Un suono basso**: non è riuscito, e l'iPod è come prima. **Tre suoni bassi**: va ripristinato con iTunes.

Se su Windows manca il driver Apple, il programma ti chiede di installare Dispositivi Apple o iTunes. Su Linux non serve nessun driver.

## Da sapere

- **Sistema Apple:** a iPod spento, accendilo tenendo premuto **Menu**.
- **Modalità disco Apple:** a iPod spento, tieni premuti il **tasto centrale** e **Play**.
- **Se si blocca:** tieni premuti **Menu** e il **tasto centrale** per riavviarlo.
- **Per toglierlo:** riapri il programma e scegli **Rimuovi NYX Wave**.
- **Ripristino con iTunes:** collega l'iPod, apri iTunes e scegli **Ripristina iPod**. Se iTunes non lo vede, tieni premuti **Menu** e il **tasto centrale** per 12 secondi.

Se la provi, raccontaci com'è andata su [Discord](https://discord.gg/zj2XMYexh8), con il modello esatto e la capacità.

Per compilarla vedi il [README in inglese](README.md#build-it-yourself).
