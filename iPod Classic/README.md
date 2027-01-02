# NYX Wave for the iPod Classic (beta)

[Italiano](README.it.md) · [Main page](../README.md)

For the **6th, 6.5 and 7th generation iPod Classic**.

> [!WARNING]
> **This version has never been tried on a real iPod Classic.** The firmware was only run in a simulator, and the installer and the USB DAC were only tested with a simulated iPod. It may have problems. In the worst case you have to restore the iPod with iTunes, which **erases the music**. You install it at your own risk: copy your music to the computer first.

## What it has

The same screens and features as the [iPod Video version](../README.md): recent albums, light and dark themes, 15-band equalizer, headphone correction, bit-perfect mode, USB sound card. Two things are different:

- The volume is still shown in dB, not from 0 to 100.
- Rockbox's own bootloader is used, so some text appears when the iPod starts.

## Install

You need Windows 10 or 11 or Linux (64-bit) and an iPod formatted for Windows. If it is formatted for Mac, restore it with iTunes on Windows first: this erases the music.

1. Copy your music to the computer and charge the battery.
2. Download [NYX-Wave-iPod-Classic-1.4.1-beta-Windows.zip](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-Classic-1.4.1-beta-Windows.zip), extract it and open the program. On Linux, download [NYX-Wave-iPod-Classic-1.4.1-beta-Linux.tar.gz](https://github.com/NYX-22/nyx-wave/releases/download/v1.4.1/NYX-Wave-iPod-Classic-1.4.1-beta-Linux.tar.gz) instead and open `nyx-wave-installer-classic`: it asks for your administrator password.
3. Connect the iPod and press **Install NYX Wave**. The files are copied first.
4. With the cable still connected, hold **Menu** and the **centre button** for about 12 seconds when the program asks, until the screen stays black.
5. Listen to the iPod. **Two rising beeps**: done. **One low tone**: it did not work, and the iPod is as before. **Three low tones**: it has to be restored with iTunes.

If Windows does not have Apple's driver, the program asks you to install Apple Devices or iTunes. Linux needs no driver.

## Good to know

- **Apple's system:** with the iPod off, turn it on while holding **Menu**.
- **Apple's disk mode:** with the iPod off, hold the **centre button** and **Play**.
- **If it freezes:** hold **Menu** and the **centre button** to restart.
- **Remove it:** open the program again and choose **Remove NYX Wave**.
- **Restore with iTunes:** connect the iPod, open iTunes and choose **Restore iPod**. If iTunes does not see it, hold **Menu** and the **centre button** for 12 seconds.

If you try it, tell us how it goes on [Discord](https://discord.gg/zj2XMYexh8), with the exact model and capacity.

## Build it yourself

| File | Contents |
|---|---|
| `nyx-wave-classic-modifiche.patch` | Changes to Rockbox |
| `compila.sh` | Build script (uses the theme generators in `../Firmware/Tema`) |
| `nyx-wave-ipodclassic.zip` | Ready package |
| `bootloader-ufficiale.ipod` | Rockbox's official bootloader, not modified |
| `bootloader-installa.dfu`, `bootloader-togli.dfu` | Put the bootloader on the iPod and take it off |
| `Installer/` | Windows installer, with the engine shared with `../Installer` |
| `Linux/` | Linux installer |
