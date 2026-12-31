<div align="center">

# NYX Wave

**A modern, music-only firmware for the iPod Video — with a one-click Windows installer.**

[Italiano](README.it.md) · [Discord](https://discord.gg/zj2XMYexh8) · Based on [Rockbox](https://www.rockbox.org) · GPL v2 or later

<img src="Immagini/nyx-wave-en.png" width="860" alt="NYX Wave in its light and dark themes (illustration with real screens)">

</div>

## What it is

NYX Wave turns a 5th or 5.5th generation iPod Video into a music player that feels current, without giving up what makes Rockbox great: it plays FLAC, ALAC, Opus, Ogg, MP3, AAC and [more](#supported-audio-formats), and you copy music by drag and drop, no iTunes needed.

- **Home with recent albums** — pick up exactly where you left off
- **Light and dark themes**, one consistent design across the menus
- **15-band equalizer** with a live curve, plus 8 ready-made sound styles
- **Headphone correction**: load an [AutoEq](https://autoeq.app) profile for your headphones and switch it on or off at any time
- **Bit-perfect mode**: 16-bit files up to 48 kHz reach the audio chip without any processing
- **Shuffle by album**: random albums, each one whole and in order
- **Library that builds and updates itself**, grouped by album artist
- **Quick controls while playing**: shuffle, repeat, favourites, sound, queue
- **Menu twice** takes you Home from anywhere
- **Apple's original firmware stays** on the iPod: [how to open it](#open-apples-system)

## Supported audio formats

| Type | Format | Extensions |
|---|---|---|
| Lossless | FLAC | `.flac` |
|  | ALAC (Apple Lossless) | `.m4a` |
|  | APE (Monkey's Audio) | `.ape` `.mac` |
|  | WavPack | `.wv` |
| Uncompressed | WAV | `.wav` |
|  | AIFF | `.aiff` `.aif` |
|  | Wave64 | `.w64` |
| Lossy | MP3 | `.mp3` |
|  | MP1 and MP2 | `.mp1` `.mp2` `.mpa` |
|  | AAC and HE-AAC | `.m4a` `.m4b` `.mp4` `.aac` |
|  | Ogg Vorbis | `.ogg` `.oga` |
|  | Opus | `.opus` |
|  | WMA and WMA Pro | `.wma` `.asf` |

Files above 48 kHz or 16 bits do play, but they are converted: the output goes up to 48 kHz and 16 bits. DRM-protected files cannot be played.

## Headphone correction

1. On [autoeq.app](https://autoeq.app) pick your headphones and download a parametric profile in the EqualizerAPO format (a `.txt` file).
2. Copy it to `.rockbox/headphones` on the iPod. Create the folder if it is not there.
3. On the iPod open **Audio → Sound → Headphone EQ** and choose it.

It is separate from the equalizer, and it remembers your profile when you switch it off. Bit-perfect mode leaves out both.

## Screens

<div align="center">

<img src="Immagini/demo-en.gif" width="300" alt="Animation: recent albums, now playing, covers and equalizer">

<img src="Immagini/schermate-en.png" width="860" alt="Home, albums, settings, now playing, equalizer and covers">

</div>

Screens come from the Rockbox simulator, with invented artists and albums.

## Install

> [!WARNING]
> Tested on virtual disks and on one real iPod Video (30 GB). Other sizes have not been tried yet, so keep a copy of your music.

1. Download **NYX Wave Installer** from the [Releases page](https://github.com/NYX-22/nyx-wave/releases) (Windows 10 or 11, 64-bit).
2. Connect the iPod and open the installer.
3. Press **Install NYX Wave**.

<img src="Immagini/installatore-en.png" width="860" alt="The installer's screens">

It recognises the iPod, saves a copy of its system partition on the PC, copies NYX Wave and installs the Rockbox 4.0 bootloader. It reads back what it writes, and undoes the change if something does not match. If the iPod is formatted for Mac it offers to convert it: **this erases the music**, so it asks first. NYX Wave can be removed from the same program.

The installer and the firmware are both in English and Italian. The installer follows the language of Windows, and you can switch it at the top of the window.

**Supported:** iPod Video 5th and 5.5th generation (30, 60 and 80 GB). Other iPods are not supported.

## Open Apple's system

<div align="center">

<img src="Immagini/sistema-apple-en.gif" width="300" alt="Animation: turn the iPod off, hold the centre button and slide the Hold switch, then slide it back">

</div>

1. Unplug the cable, then hold **Menu** and **Play/Pause** together until the iPod turns off.
2. Hold the **centre button** and slide the **Hold** switch so that the red shows. Apple's system starts.
3. Once you are in, slide **Hold** back to its normal position.

To return to NYX Wave, restart the iPod with **Menu** and the **centre button**, with Hold off: NYX Wave starts by itself.

The Apple menu in the animation is a drawing, not a real screen.

## Community and support

Join the [NYX HUB Discord server](https://discord.gg/zj2XMYexh8) to talk with other NYX Wave users, get help, and share opinions and ideas for new features. When you join, accept the rules (in Italian) to unlock the channels.

## Build it yourself

| Folder | Contents |
|---|---|
| `Firmware/` | Changes to Rockbox as a patch, build script, ready package, bootloader |
| `Firmware/Tema/` | Python generators for themes, icons and fonts |
| `Firmware/Grafica/` | Boot logo |
| `Installer/Codice/` | Windows installer (C#, .NET 8, WPF) |
| `Installer/Prove/` | Tests on simulated iPods |

Firmware (Linux or WSL, with the Rockbox ARM toolchain in `PATH`):

```bash
Firmware/compila.sh ~/nyx-wave
```

Installer (Windows, .NET 8 SDK or later):

```powershell
dotnet build Installer/Codice -c Release
```

## Credits

- **[NYX-22](https://github.com/NYX-22)** — idea, design direction, testing
- **Claude** (Anthropic) — co-author of the code
- **The Rockbox contributors** — the firmware this is built on
- **Dave Chapman** — ipodpatcher, on which the installer's firmware logic is based
- **Rasmus Andersson** — the Inter typeface (SIL Open Font License)

## Licence

GNU GPL version 2 or later, see [LICENSE](LICENSE). It comes with no warranty.

NYX Wave is not affiliated with or endorsed by Apple Inc. or the Rockbox project. iPod and iTunes are trademarks of Apple Inc.
