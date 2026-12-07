#!/usr/bin/env bash
# Phase 7 — Build script for croket-support.iso (Ventoy by CroketWorld F8 Support Agent)
# Packages a minimal Linux kernel + BusyBox initramfs + generic Ethernet drivers + .NET 11 support app.
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"
OUT_DIR="$ROOT_DIR/dist/isos"
WORK_DIR="$ROOT_DIR/dist/work-support-iso"

mkdir -p "$OUT_DIR" "$WORK_DIR/initramfs"/{bin,sbin,etc,proc,sys,dev,tmp,opt/croket-support,lib/modules} "$WORK_DIR/iso/boot/grub"

echo "[1/4] Publishing Ventoy2026.SupportIso (.NET 11 self-contained linux-x64)..."
dotnet publish "$ROOT_DIR/src/Ventoy2026.SupportIso/Ventoy2026.SupportIso.csproj" \
  -c Release -r linux-x64 --self-contained true \
  -p:PublishSingleFile=true -p:PublishTrimmed=true \
  -o "$WORK_DIR/initramfs/opt/croket-support"

echo "[2/4] Writing minimal /init with generic Ethernet driver auto-probe & DHCP..."
cat <<'EOF' > "$WORK_DIR/initramfs/init"
#!/bin/sh
mount -t proc none /proc
mount -t sysfs none /sys
mount -t devtmpfs none /dev

# Load generic wired & USB Ethernet drivers (Intel, Realtek, Broadcom, VirtIO, VMware, USB-C NICs)
for mod in e1000 e1000e igb ixgbe r8169 tg3 bnx2 virtio_net vmxnet3 usbnet cdc_ether r8152 ax88179_178a; do
    modprobe "$mod" 2>/dev/null || true
done

# Bring up detected Ethernet links and request DHCP lease
for nic in /sys/class/net/*; do
    dev=$(basename "$nic")
    [ "$dev" = "lo" ] && continue
    ip link set "$dev" up 2>/dev/null || true
    udhcpc -i "$dev" -n -q -t 4 2>/dev/null || true
done

export DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1
/opt/croket-support/ventoy2026-support
reboot -f
EOF
chmod +x "$WORK_DIR/initramfs/init"

echo "[3/4] Assembling initrd.img and GRUB2 boot config..."
(cd "$WORK_DIR/initramfs" && find . -print0 | cpio --null -ov --format=newc 2>/dev/null | gzip -9 > "$WORK_DIR/iso/boot/initrd.img")

cat <<'EOF' > "$WORK_DIR/iso/boot/grub/grub.cfg"
set timeout=0
set default=0
menuentry "Ventoy by CroketWorld — Boot Support Agent (support.croket.tech)" {
    linux /boot/vmlinuz quiet rdinit=/init croket_endpoint=https://support.croket.tech/api/v1/reports
    initrd /boot/initrd.img
}
EOF

echo "[4/4] Building hybrid UEFI/BIOS ISO -> $OUT_DIR/croket-support.iso"
if [ -f "/boot/vmlinuz-$(uname -r)" ]; then
    cp "/boot/vmlinuz-$(uname -r)" "$WORK_DIR/iso/boot/vmlinuz"
    grub-mkrescue -o "$OUT_DIR/croket-support.iso" "$WORK_DIR/iso"
    echo "Done! Place croket-support.iso in <USB>/ventoy/croket-support.iso (invoked by F8 in Ventoy)."
else
    echo "Kernel image not found at /boot/vmlinuz-$(uname -r). Staging files ready in $WORK_DIR/iso."
fi
