#!/bin/sh
# Copies the drivers of a list, and what they depend on, to the system of the image.
# Usage: copy-modules.sh <list> <system>
set -eu

list="$1"
system="$2"
kernel="$(ls /lib/modules)"
[ "$(echo "$kernel" | wc -l)" -eq 1 ] || { echo "One kernel was expected: $kernel" >&2; exit 1; }

target="$system/lib/modules/$kernel"
mkdir -p "$target"
cp "/lib/modules/$kernel/modules.builtin" "/lib/modules/$kernel/modules.builtin.modinfo" "/lib/modules/$kernel/modules.order" "$target/"
: > "$system/etc/modules"

grep -v -e '^#' -e '^$' "$list" | while read -r need name; do
    if ! steps="$(modprobe -S "$kernel" --show-depends "$name" 2>/dev/null)"; then
        [ "$need" = optional ] || { echo "The kernel does not have $name." >&2; exit 1; }
        echo "Not in this kernel, skipped: $name"
        continue
    fi

    echo "$steps" | while read -r action file _; do
        [ "$action" = insmod ] || continue
        folder="$target/$(dirname "${file#"/lib/modules/$kernel/"}")"
        mkdir -p "$folder"
        # BusyBox may not open the compressed ones.
        case "$file" in
            *.gz) gzip -dc "$file" > "$folder/$(basename "$file" .gz)" ;;
            *.xz) xz -dc "$file" > "$folder/$(basename "$file" .xz)" ;;
            *.zst) zstd -dc "$file" > "$folder/$(basename "$file" .zst)" ;;
            *) cp "$file" "$folder/" ;;
        esac
    done
    echo "$name" >> "$system/etc/modules"
done

depmod -b "$system" "$kernel"

# Firmware of the network cards that ask for it.
mkdir -p "$system/lib/firmware"
for folder in rtl_nic tigon bnx2; do
    [ -d "/lib/firmware/$folder" ] || { echo "Firmware missing: $folder" >&2; exit 1; }
    cp -a "/lib/firmware/$folder" "$system/lib/firmware/"
done
