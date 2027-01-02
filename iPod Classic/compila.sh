#!/bin/bash
# Compila NYX Wave per iPod Classic 6-7 partendo dai sorgenti di Rockbox.
# Uso: compila.sh CARTELLA_DI_LAVORO [CLONE_DI_ROCKBOX]
# Servono: git, python3 con Pillow e fonttools, zip, il carattere Inter (pacchetto fonts-inter)
# e il compilatore arm-elf-eabi di Rockbox (tools/rockboxdev.sh) nel PATH.
set -e
CLASSIC=$(cd "$(dirname "$0")" && pwd); QUI=$(cd "$CLASSIC/.." && pwd)
LAVORO=$1; SORGENTE=${2:-https://git.rockbox.org/git/rockbox}
BASE=cd7a6c107f9ac299ab00a0c2c9d07ebeb60c9b57
[ -n "$LAVORO" ] || { echo "Uso: $0 CARTELLA_DI_LAVORO [CLONE_DI_ROCKBOX]"; exit 1; }
[ ! -e "$LAVORO" ] || { echo "$LAVORO esiste gia'"; exit 1; }
mkdir -p "$LAVORO"; LAVORO=$(cd "$LAVORO" && pwd)

git clone -q --no-checkout "$SORGENTE" "$LAVORO/rockbox"
cd "$LAVORO/rockbox"
git -c advice.detachedHead=false checkout -q "$BASE"
git apply --whitespace=nowarn "$CLASSIC/nyx-wave-classic-modifiche.patch"

mkdir "$LAVORO/build"; cd "$LAVORO/build"
../rockbox/tools/configure --target=ipod6g --type=n
make -j"$(nproc)"; make zip

mkdir "$LAVORO/pacchetto"; cd "$LAVORO/pacchetto"
unzip -q ../build/rockbox.zip
python3 "$QUI/Firmware/Tema/genera_caratteri.py" .rockbox/fonts
python3 "$QUI/Firmware/Tema/genera_tema.py" .rockbox ../rockbox/icons/tango_icons.16x16.bmp
sed -i "s/%ac%pv%ar/%ac%pv dB%ar/" .rockbox/wps/*.wps  # sul Classic il volume e' ancora in dB
python3 "$QUI/Firmware/Tema/alleggerisci_pacchetto.py" "$PWD/.rockbox"
zip -qr "$LAVORO/nyx-wave-ipodclassic.zip" .rockbox
echo "Pronto: $LAVORO/nyx-wave-ipodclassic.zip"
