#!/bin/bash
# Compila NYX Wave per iPod mini 1a generazione partendo dai sorgenti di Rockbox.
# Uso: compila.sh CARTELLA_DI_LAVORO [CLONE_DI_ROCKBOX]
# Servono: git, python3 con fonttools, zip, il carattere Inter (pacchetto fonts-inter)
# e il compilatore arm-elf-eabi di Rockbox (tools/rockboxdev.sh) nel PATH.
# Il bootloader e' quello di Rockbox 4.0 senza modifiche: nei sorgenti v4.0-final,
# tools/configure --target=ipodmini1g --type=b e poi make.
set -e
MINI=$(cd "$(dirname "$0")" && pwd)
LAVORO=$1; SORGENTE=${2:-https://git.rockbox.org/git/rockbox}
BASE=cd7a6c107f9ac299ab00a0c2c9d07ebeb60c9b57
[ -n "$LAVORO" ] || { echo "Uso: $0 CARTELLA_DI_LAVORO [CLONE_DI_ROCKBOX]"; exit 1; }
[ ! -e "$LAVORO" ] || { echo "$LAVORO esiste gia'"; exit 1; }
mkdir -p "$LAVORO"; LAVORO=$(cd "$LAVORO" && pwd)

git clone -q --no-checkout "$SORGENTE" "$LAVORO/rockbox"
cd "$LAVORO/rockbox"
git -c advice.detachedHead=false checkout -q "$BASE"
git apply --whitespace=nowarn "$MINI/nyx-wave-mini-modifiche.patch"

mkdir "$LAVORO/build"; cd "$LAVORO/build"
../rockbox/tools/configure --target=ipodmini1g --type=n
make -j"$(nproc)"; make zip

mkdir "$LAVORO/pacchetto"; cd "$LAVORO/pacchetto"
unzip -q ../build/rockbox.zip
python3 "$MINI/Tema/genera_caratteri.py" .rockbox/fonts
python3 "$MINI/Tema/genera_tema.py" .rockbox
python3 "$MINI/Tema/alleggerisci_pacchetto.py" "$PWD/.rockbox"
zip -qr "$LAVORO/nyx-wave-ipodmini1g.zip" .rockbox
echo "Pronto: $LAVORO/nyx-wave-ipodmini1g.zip"
