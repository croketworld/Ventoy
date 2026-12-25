#!/bin/sh
# Packs the system in memory and makes an image that boots with BIOS and UEFI.
# Usage: make-iso.sh <system> <result folder>
set -eu

system="$1"
result="$2"
iso="$(mktemp -d)"

mkdir -p "$iso/boot/grub" "$result"
cp /boot/vmlinuz-lts "$iso/boot/vmlinuz"
cp /support/grub.cfg "$iso/boot/grub/grub.cfg"
(cd "$system" && find . | sort | cpio -o -H newc | gzip -9) > "$iso/boot/initrd.img"

grub-mkrescue -o "$result/croket-support.iso" "$iso" -- -volid CROKET_SUPPORT
[ -s "$result/croket-support.iso" ] || { echo "grub-mkrescue made nothing." >&2; exit 1; }
(cd "$result" && sha256sum croket-support.iso > croket-support.iso.sha256)

# What it carries, for the notice of licences.
apk info -v > "$result/croket-support.packages.txt"
apk info -v --root "$system" >> "$result/croket-support.packages.txt"
