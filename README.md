<div align="center">

# NYX Wave

**A modern, music-only firmware for the iPod Video, iPod mini 1G and iPod Classic — each with its own installer.**

[Italiano](README.it.md) · [Discord](https://discord.gg/zj2XMYexh8) · Based on [Rockbox](https://www.rockbox.org) · GPL v2 or later

<img src="Immagini/nyx-wave-en.png" width="860" alt="NYX Wave in its light and dark themes (illustration with real screens)">

</div>

## Compatibility

Each model has **its own installer**. Pick the one for your iPod: they are not interchangeable.

| iPod | Download | Guide | Tried on a real iPod? |
|---|---|---|---|
| **iPod Video** 5th and 5.5th generation (30, 60, 80 GB) | [Windows](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-Video-1.4.1-Windows.zip) · [Linux](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-Video-1.4.1-Linux.tar.gz) | [Guide](#install) | ✅ Yes, on a 30 GB one |
| **iPod mini** 1st generation (4 GB) | [Windows](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-mini-1G-1.4.1-Windows.zip) · [Linux](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-mini-1G-1.4.1-Linux.tar.gz) | [Guide](iPod%20mini%201G/README.md) | ✅ Yes, by our tester [MiguelDevTester](https://github.com/MiguelDevTester) ([details](iPod%20mini%201G/README.md#tested)) |
| **iPod Classic** 6th, 6.5 and 7th generation | [Windows](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-Classic-1.4.1-beta-Windows.zip) · [Linux](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-Classic-1.4.1-beta-Linux.tar.gz) | [Guide](iPod%20Classic/README.md) | ⚠️ **No, never** |

> [!WARNING]
> **The iPod Classic version has never been tried on a real iPod**, only in a simulator. It may have problems, and in the worst case the iPod has to be restored with iTunes, which erases the music. Install it only if you accept this, and keep a copy of your music.

**Not supported:** iPod mini 2nd generation, every iPod nano, shuffle and touch, and the 1st to 4th generation iPod (including iPod photo).

The rest of this page describes the iPod Video version. The Classic has the same screens and features. The **iPod mini 1G** is different in two ways:

- **No equalizer, only presets:** there are 15 ready-made sound presets, and no bass and treble controls.
- **The USB DAC has two modes, PC and Android:** you choose what you connect to before turning it on. PC mode uses the faster USB speed, and in our tests an Android phone did not recognise the iPod that way, so phones have their own mode.

## What it is

NYX Wave turns your iPod into a music player that feels current, without giving up what makes Rockbox great: it plays FLAC, ALAC, Opus, Ogg, MP3, AAC and [more](#supported-audio-formats), and you copy music by drag and drop, no iTunes needed.

- **Home with recent albums** — pick up exactly where you left off
- **Light and dark themes**, one consistent design across the menus
- **15-band equalizer** with a live curve, plus 8 ready-made sound styles
- **Headphone correction**: load an [AutoEq](https://autoeq.app) profile for your headphones and switch it on or off at any time
- **Bit-perfect mode**: 16-bit files up to 48 kHz reach the audio chip without any processing
- **Shuffle by album**: random albums, each one whole and in order
- **USB sound card**: use the iPod as the headphone output of your computer, with [its own page](#usb-sound-card)
- **Library that builds and updates itself**, grouped by album artist
- **Volume from 0 to 100** instead of decibels (on the Classic it is still in dB)
- **Quick controls while playing**: shuffle, repeat, favourites, sound, queue
- **Menu twice** takes you Home from anywhere
- **Apple's original firmware stays** on the iPod: [how to open it](#open-apples-system)

Rockbox does much more. NYX Wave is for people who only want music, with a simpler interface: it does not play videos, and for those you can still open Apple's system. It was born on an iPod Video that is really used to listen to music, and it keeps getting fixes and improvements.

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

Files above 48 kHz or 16 bits are converted: the output is 16-bit, up to 48 kHz, because the iPod Video's audio chip (Wolfson WM8758) cannot go above 48 kHz. They use more battery and space with no gain in quality, and 96 and 192 kHz files have not been tested on a real iPod. The best choice is **16-bit FLAC at 44.1 or 48 kHz**, with bit-perfect mode on if you want no processing at all. DRM-protected files cannot be played.

## Add your music

Drag and drop your files onto the iPod, without iTunes. The library updates by itself. If the iPod does not show up as a disk, [turn off the USB DAC](#usb-sound-card).

- **Album art:** use JPEG images embedded in the files, or an image such as `cover.jpg` in the album folder. Embedded PNG images are not shown. Larger images are scaled down.
- **Very large libraries:** Apple's 50,000-song limit does not apply, and the FAT32 format goes up to 2 TB. The first scan takes long and the artist and album lists are slower, because the iPod has only 32 or 64 MB of RAM. Browsing by folder does not need the library. Libraries this big have not been tested.

## Headphone correction

1. On [autoeq.app](https://autoeq.app) pick your headphones and download a parametric profile in the EqualizerAPO format (a `.txt` file).
2. Copy it to `.rockbox/headphones` on the iPod. Create the folder if it is not there.
3. On the iPod open **Audio → Sound → Headphone EQ** and choose it.

It is separate from the equalizer, and it remembers your profile when you switch it off. Bit-perfect mode leaves out both.

## USB sound card

<div align="center">

<img src="Immagini/dac-usb-en.png" width="320" alt="The USB DAC page: volume, sample rate, battery and controls">

</div>

The computer's audio comes out of the iPod's headphone jack.

1. On the iPod open **Audio → USB DAC** and press the centre button to turn it on. The iPod switches to charging only by itself.
2. Connect the cable and choose **NYX Wave** as the audio output on the computer.
3. Set the volume with the wheel: 94 is the original level (0 dB), and above it loud music can distort. On the same page you also find bit-perfect mode and the volume limit. The equalizer and the other effects keep working unless bit-perfect is on.

> [!IMPORTANT]
> The USB DAC puts the iPod in charge-only mode by itself, so the computer does not see it as a disk. **Turn it off in Audio → USB DAC** before you copy music or use the installer.

It also turns off by itself when the iPod is switched off, or one minute after you unplug the cable. The sound is 16-bit, up to 48 kHz.

Tested with Windows. A user also reports that it works without interruptions with an Android phone. On the iPod mini 1G you first choose the **PC** or **Android** mode: see [its guide](iPod%20mini%201G/README.md#usb-sound-card).

## Tips

- **In the car:** connect the headphone jack to an AUX input. Some stereos may also recognise the iPod through its dock connector, but none has been tested.
- **Longer battery life:** set a short backlight time. A few seconds after the backlight goes off, NYX Wave also powers down the graphics chip.

## Screens

<div align="center">

<img src="Immagini/demo-en.gif" width="300" alt="Animation: recent albums, now playing, covers and equalizer">

<img src="Immagini/schermate-en.png" width="860" alt="Home, albums, settings, now playing, equalizer and covers">

### iPod mini (1st generation)

<img src="iPod%20mini%201G/schermate-en.png" width="700" alt="NYX Wave on the iPod mini: Home, files, now playing, music, sound and USB DAC">

The same style, redrawn for the mini's small black and white screen. [More about this version](iPod%20mini%201G/README.md)

</div>

Screens come from the Rockbox simulator, with invented artists and albums.

## Install

These steps are for the **iPod Video**. For the other models see the [iPod mini guide](iPod%20mini%201G/README.md) and the [iPod Classic guide](iPod%20Classic/README.md).

> [!WARNING]
> Tested on virtual disks and on one real iPod Video (30 GB). Other sizes have not been tried yet, so keep a copy of your music.

1. Download [NYX-Wave-iPod-Video-1.4.1-Windows.zip](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-Video-1.4.1-Windows.zip) (Windows 10 or 11, 64-bit) and extract it. On Linux, see [below](#linux).
2. Connect the iPod and open the installer. If you already have NYX Wave, make sure the [USB DAC](#usb-sound-card) is off, or the installer will not find the iPod.
3. Press **Install NYX Wave**.

Windows may show a warning, because the installer is not digitally signed. The source code is here, and each release has checksums so you can verify the download.

<img src="Immagini/installatore-en.png" width="860" alt="The installer's screens">

It recognises the iPod, saves a copy of its system partition on the PC, copies NYX Wave and installs the Rockbox 4.0 bootloader. It reads back what it writes, and undoes the change if something does not match. If the iPod is formatted for Mac it offers to convert it: **this erases the music**, so it asks first. NYX Wave can be removed from the same program.

The installer and the firmware are both in English and Italian. The installer follows the language of your system, and you can switch it at the top of the window.

**SD card or SSD instead of the original disk:** it should work, because NYX Wave is based on Rockbox, but it has only been tested with the original disk.

### Linux

For 64-bit PCs (x86-64). There is nothing else to install. Each iPod has its own installer:

| Your iPod | File to download | Program to open |
|---|---|---|
| iPod Video | [NYX-Wave-iPod-Video-1.4.1-Linux.tar.gz](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-Video-1.4.1-Linux.tar.gz) | `nyx-wave-installer` |
| iPod mini 1G | [NYX-Wave-iPod-mini-1G-1.4.1-Linux.tar.gz](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-mini-1G-1.4.1-Linux.tar.gz) | `nyx-wave-installer-mini1g` |
| iPod Classic (beta) | [NYX-Wave-iPod-Classic-1.4.1-beta-Linux.tar.gz](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-Classic-1.4.1-beta-Linux.tar.gz) | `nyx-wave-installer-classic` |

1. Download the file for your iPod and extract it.
2. Open the program. If a double click does nothing, open a terminal in that folder and type `./` followed by its name.
3. Connect the iPod, press **Continue** and enter your administrator password when your system asks for it.
4. Press **Install NYX Wave**. On the iPod Classic there is one more step for the bootloader: follow the [iPod Classic guide](iPod%20Classic/README.md#install).

The password is needed to write to the iPod. Only the part that works on the iPod runs with administrator rights, and it opens USB and FireWire disks only. If your system has no `pkexec`, start the program with `sudo`.

> [!NOTE]
> The iPod Video installer was tested on virtual disks and on one real 30 GB iPod. The ones for the iPod mini and the iPod Classic were tested on simulated iPods only. All of them were tested with Ubuntu running inside Windows (WSL). They have not been tried yet on a PC that runs Linux directly, where the password request and the automatic opening of the iPod are different. If you use one, tell us how it goes.

### Update

Download the latest installer for your iPod and install again.

### If you already have Rockbox

You do not lose it: the installer renames its folder to `.rockbox-prima`. To go back, delete the `.rockbox` folder and rename `.rockbox-prima` to `.rockbox`. Do not use **Remove NYX Wave** for this, because it also takes out the bootloader.

### Remove NYX Wave

Open the installer and choose **Remove NYX Wave**: it brings back Apple's original startup. Your music stays on the iPod, so you should not need to sync with iTunes again. Removal has only been tested on virtual disks, so keep a backup.

## Open Apple's system

On the iPod Video. On the iPod mini and Classic, hold **Menu** while the iPod starts up.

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
| `Installer/Codice/` | Windows installer (C#, .NET 8, WPF), with the engine shared with Linux |
| `Installer/Linux/` | Linux installer (C#, .NET 8, Avalonia) |
| `Installer/Prove/`, `Installer/ProveLinux/` | Tests on simulated iPods |
| `iPod mini 1G/` | iPod mini version: patch, package, installer, tests |
| `iPod Classic/` | iPod Classic version: patch, package, installer |

Firmware (Linux or WSL, with the Rockbox ARM toolchain in `PATH`):

```bash
Firmware/compila.sh ~/nyx-wave
```

Installers (.NET 8 SDK or later):

```powershell
dotnet build Installer/Codice -c Release     # Windows
dotnet publish Installer/Linux -c Release --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true     # Linux
```

## Credits

- **[NYX-22](https://github.com/NYX-22)** — idea, design direction, testing
- **Claude** (Anthropic) — AI co-author of the code
- **[MiguelDevTester](https://github.com/MiguelDevTester)** — tester, tried the iPod mini 1G version on a real iPod
- **The Rockbox contributors** — the firmware this is built on
- **Dave Chapman** — ipodpatcher, on which the installer's firmware logic is based
- **Rasmus Andersson** — the Inter typeface (SIL Open Font License)

## Licence

GNU GPL version 2 or later, see [LICENSE](LICENSE). It comes with no warranty.

NYX Wave is not affiliated with or endorsed by Apple Inc. or the Rockbox project. iPod and iTunes are trademarks of Apple Inc.
