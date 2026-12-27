#!/usr/bin/env bash
# Installs Ventoy on a made-up USB drive (a file), boots it in QEMU and presses F8, in English and in Spanish.
# Usage: boot_test.sh <ventoy-linux.tar.gz> <croket-support.iso> <folder for the screenshots> ["bios-en bios-es uefi-en uefi-es"]
# It needs root, qemu-system-x86, ovmf, dosfstools, exfat-fuse, socat, imagemagick and tesseract-ocr. It never touches a real drive.
set -euo pipefail

package=$(realpath "$1")
support=$(realpath "$2")
mkdir -p "$3"
shots=$(realpath "$3")
box=$(mktemp -d)
loop=""
clean() {
    [ -z "${qemu:-}" ] || kill "$qemu" 2>/dev/null || true
    mountpoint -q "$box/data" && umount "$box/data"
    [ -z "$loop" ] || losetup -d "$loop"
    rm -rf "$box"
}
trap clean EXIT

echo "Installing on a file"
truncate -s 2G "$box/usb.img"
loop=$(losetup --find --show --partscan "$box/usb.img")
mkdir "$box/ventoy" "$box/data"
tar -xzf "$package" -C "$box/ventoy"
(cd "$box"/ventoy/ventoy-*/ && printf 'y\ny\n' | bash Ventoy2Disk.sh -I "$loop")
partprobe "$loop" 2>/dev/null || true
sleep 1
losetup -d "$loop"
loop=""

# Copies a file to the folder "ventoy" of the drive.
put() {
    loop=$(losetup --find --show --partscan "$box/usb.img")
    sleep 1
    mount.exfat-fuse "${loop}p1" "$box/data"
    mkdir -p "$box/data/ventoy"
    cp "$1" "$box/data/ventoy/$2"
    umount "$box/data"
    losetup -d "$loop"
    loop=""
}
put "$support" croket-support.iso

monitor() { printf '%s\n' "$1" | timeout 5 socat - "UNIX-CONNECT:$box/monitor" >/dev/null; }

# Waits until the screen says one of the words. The picture stays in the folder even if it does not.
wait_for() {
    local name=$1 words=$2 limit=$((SECONDS + $3))
    while [ "$SECONDS" -lt "$limit" ]; do
        sleep 3
        monitor "screendump $box/screen.ppm" || continue
        sleep 1
        convert "$box/screen.ppm" "$shots/$name.png" 2>/dev/null || continue
        convert "$box/screen.ppm" -colorspace Gray -resize 200% "$box/large.png"
        tesseract "$box/large.png" "$box/text" >/dev/null 2>&1 || true
        # Ventoy's own warning about a wrong drive also has its name.
        if grep -Eiq 'NOT a standard' "$box/text.txt"; then
            break
        fi
        if grep -Eiq "$words" "$box/text.txt"; then
            echo "ok    $name"
            return 0
        fi
    done
    echo "WRONG $name. The screen said:"
    cat "$box/text.txt"
    return 1
}

speed=(-accel tcg)
[ -w /dev/kvm ] && speed=(-accel kvm -cpu host)
wrong=0
for mode in ${4:-bios-en bios-es uefi-en uefi-es}; do
    firmware=()
    if [ "${mode#*-}" = es ]; then
        language=es_ES menu='Soporte|Ayuda|Idioma' questions='desatendida|recono' report='foto|pantalla'
    else
        language=en_US menu='Support|Help|Localboot' questions='unattended|recogni' report='photo|screen'
    fi
    printf '{ "control": [ { "VTOY_MENU_LANGUAGE": "%s" } ] }\n' "$language" > "$box/ventoy.json"
    put "$box/ventoy.json" ventoy.json
    [ "${mode%-*}" = uefi ] && firmware=(-bios /usr/share/ovmf/OVMF.fd)
    qemu-system-x86_64 "${speed[@]}" -m 2048 -smp 2 -display none -vga std "${firmware[@]}" \
        -drive "id=usb,if=none,format=raw,file=$box/usb.img,snapshot=on" \
        -device qemu-xhci -device usb-storage,drive=usb,bootindex=0 \
        -nic user,model=e1000 -no-reboot -monitor "unix:$box/monitor,server,nowait" &
    qemu=$!
    if wait_for "$mode-1-menu" "$menu" 90; then
        sleep 3
        monitor 'sendkey f8'
        # The questions, and then the report with the address: nothing is sent.
        if wait_for "$mode-2-questions" "$questions" 240; then
            monitor 'sendkey ret'
            for key in t e s t ret; do sleep 0.3; monitor "sendkey $key"; done
            wait_for "$mode-3-report" "$report" 30 || wrong=1
        else
            wrong=1
        fi
    else
        wrong=1
    fi
    kill "$qemu" 2>/dev/null || true
    wait "$qemu" 2>/dev/null || true
    qemu=""
done
exit "$wrong"
