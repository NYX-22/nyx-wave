# NYX Wave for the iPod mini (1st generation)

[Italiano](README.it.md) · [Main page](../README.md)

<img src="schermate-en.png" width="860" alt="NYX Wave on the iPod mini: Home, files, now playing, sound and USB DAC">

Only for the **1st generation iPod mini** (4 GB, 2004). The 2nd generation needs different firmware: the installer recognises it and stops.

## What changes from the iPod Video version

- No equalizer, no bass and treble: **15 ready-made presets** instead
- **Folders** in the Home bar
- Volume **from 0 to 100**
- Four greys and a 138×110 screen, so the theme is drawn for it
- The USB DAC has **two modes, PC and Android**, instead of one

## Install

Download [NYX-Wave-iPod-mini-1G-1.4.1-Windows.zip](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-mini-1G-1.4.1-Windows.zip) (Windows 10 or 11, 64-bit; for Linux see [here](../README.md#linux)), connect the iPod and press the install button. If the iPod is formatted for Mac it has to be converted: **this erases the music**, so the program asks first.

To open Apple's system, hold **Menu** while the iPod starts up.

## USB sound card

There are two modes because PC mode uses the faster USB speed, and in our tests an Android phone did not recognise the iPod that way. Android mode uses the slower one; the sound quality is the same.

1. Open **Audio → USB DAC** and set **Use with** to **PC** or **Android**.
2. Turn the USB DAC on and connect the cable. A phone needs a USB OTG adapter.
3. Set the volume with the wheel. Turn on **Bit-perfect** if you want no processing at all.

Turn it off before copying music: while it is on, the computer does not see the iPod as a disk.

## Tested

On a real 1st generation iPod mini, by our tester [MiguelDevTester](https://github.com/MiguelDevTester): playback and the USB DAC, with a Windows PC and an Android phone. The final 1.4.1 package, with the last small changes, was checked on simulated iPods, and so was the Linux installer. Battery life has not been measured.

## Build it yourself

| File | Contents |
|---|---|
| `nyx-wave-mini-modifiche.patch` | Changes to Rockbox |
| `compila.sh`, `Tema/` | Build script and theme generators |
| `nyx-wave-ipodmini1g.zip` | Ready package |
| `bootloader-ufficiale.ipod` | Rockbox 4.0 bootloader, not modified |
| `Installer/` | Windows installer, with the engine shared with `../Installer` |
| `Linux/` | Linux installer |
| `Prove/`, `ProveLinux/` | Tests on simulated iPods |
