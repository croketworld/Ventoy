# Phases 6, 7 & 8 — C/GRUB2 Branding, Bootable Support ISO & Default IT Repair ISO

## Phase 6: Minimal Surgical C / GRUB2 Branding
To keep 100% compatibility with upstream Ventoy bootloaders and avoid risky changes to ISO/WIM/VHD chainloading, only three targeted places are patched:

1. `GRUB2/MOD_SRC/grub-2.04/grub-core/normal/main.c` (`grub_normal_init_page`):
   - Renders the console pixel-art USB emblem, **Ventoy by CroketWorld**, `https://croket.tech`, and `F8: support.croket.tech` (with an automatic single-line compact fallback on terminals narrower than 116 columns).
2. `GRUB2/MOD_SRC/grub-2.04/grub-core/normal/menu.c`:
   - Binds `GRUB_TERM_KEY_F8` (and key `8`) to `VTOY_COMM_HOTKEY("VTOY_F8_CMD");`.
3. `INSTALL/grub/grub.cfg`, `INSTALL/grub/themes/ventoy/theme.txt`, `INSTALL/grub/menu/es_ES.json` & `en_US.json`:
   - Updates `VTOY_TEXT_MENU_VER` to `Ventoy by CroketWorld $VENTOY_VERSION <ARCH> croket.tech`.
   - Registers `VTOY_F8_CMD="ventoy_croket_support"` and displays `F8:Soporte` / `F8:Support` in the hotkey bar.

## Phase 7: Bootable "Soporte" Menu Option (`support.croket.tech`)
```text
[Ventoy by CroketWorld Boot Menu]
        │  User presses F8 (Soporte / Support)
        ▼
[GRUB2 function ventoy_croket_support]
        │  Loopback-mounts /ventoy/croket-support.iso (Partition 1)
        ▼
[Minimal Linux Kernel + BusyBox /init]
        │  Loads generic Ethernet drivers (e1000e, igb, r8169, tg3, virtio_net, vmxnet3, usbnet, r8152)
        │  Runs udhcpc for automatic IPv4 DHCP lease
        ▼
[Ventoy2026.SupportIso (.NET 11 Self-Contained linux-x64)]
        │  Collects DMI hardware, UEFI/BIOS mode, RAM, NIC link, Ventoy version
        │  User enters issue category + description + optional email
        ▼
  HTTPS POST https://support.croket.tech/api/v1/reports  ──► Returns Ticket ID (CRKW-YYYYMMDD-XXXX)
  (If no Ethernet link: writes offline diagnostic JSON + recovery code)
```

## Phase 8: Default IT Repair & Maintenance ISO (`CroketWorld-IT-Repair-2026.iso`)
Included out-of-the-box via `ventoy2026 repair install --drive <USB>` (or enabled by default from the Console/WinForms UI), providing:
- **Disk & SMART:** `smartmontools`, `nvme-cli`, `ddrescue`, `hdparm`
- **Partitions & Filesystems:** `testdisk`, `gdisk`, `parted`, `ntfs-3g`, `exfatprogs`, `btrfs-progs`
- **Windows & UEFI Boot Rescue:** `chntpw`, `efibootmgr`, `wimtools`
- **RAM & Hardware Diagnostics:** `memtest86+`, `stress-ng`, `dmidecode`, `lshw`
- **Network & Remote IT:** `ethtool`, `iperf3`, `nmap`, `curl`, `rsync`, `wireguard-tools`
- **Integrated Phase 7 Support Agent:** one-key escalation to `support.croket.tech`
