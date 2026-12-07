#!/usr/bin/env bash
# Phase 8 — Build script for CroketWorld-IT-Repair-2026.iso
# Default bundled IT repair, hardware diagnostics, partition recovery & Windows/Linux maintenance ISO.
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"
OUT_DIR="$ROOT_DIR/dist/isos"
WORK_DIR="$ROOT_DIR/dist/work-it-repair-iso"

mkdir -p "$OUT_DIR" "$WORK_DIR/rootfs/etc/croketworld" "$WORK_DIR/iso/boot/grub"

cat <<'EOF' > "$WORK_DIR/rootfs/etc/croketworld/toolkit-manifest.json"
{
  "name": "CroketWorld IT Repair & Maintenance 2026",
  "version": "2026.1",
  "url": "https://croket.tech",
  "support": "https://support.croket.tech",
  "modules": [
    { "category": "Disk & SMART", "packages": ["smartmontools", "nvme-cli", "hdparm", "ddrescue", "badblocks"] },
    { "category": "Partition & Filesystems", "packages": ["testdisk", "gdisk", "parted", "dosfstools", "exfatprogs", "ntfs-3g", "btrfs-progs", "e2fsprogs"] },
    { "category": "Windows & UEFI Rescue", "packages": ["chntpw", "efibootmgr", "wimtools", "ms-sys"] },
    { "category": "Memory & Stress Diagnostics", "packages": ["memtest86+", "stress-ng", "dmidecode", "lshw", "pciutils", "usbutils"] },
    { "category": "Network & Remote IT", "packages": ["ethtool", "iperf3", "nmap", "curl", "rsync", "openssh-client", "wireguard-tools"] },
    { "category": "CroketWorld Support", "packages": ["ventoy2026-support (.NET 11 -> support.croket.tech)"] }
  ]
}
EOF

cat <<'EOF' > "$WORK_DIR/iso/boot/grub/grub.cfg"
set timeout=5
set default=0

menuentry "CroketWorld IT Repair & Maintenance 2026 (Interactive Toolkit)" {
    linux /boot/vmlinuz quiet boot=live toram croket_mode=it-repair
    initrd /boot/initrd.img
}

menuentry "CroketWorld Hardware Stress & SMART Quick Check" {
    linux /boot/vmlinuz quiet boot=live croket_mode=smart-check
    initrd /boot/initrd.img
}

menuentry "Memtest86+ (RAM Diagnostics)" {
    linux16 /boot/memtest86+.bin
}

menuentry "Report Issue to support.croket.tech (.NET 11 Agent)" {
    linux /boot/vmlinuz quiet rdinit=/init croket_mode=support
    initrd /boot/initrd.img
}
EOF

echo "Phase 8 IT Repair ISO manifest & GRUB2 menu generated in $WORK_DIR."
echo "Run with alpine-make-iso / live-build + xorriso to emit $OUT_DIR/CroketWorld-IT-Repair-2026.iso."
