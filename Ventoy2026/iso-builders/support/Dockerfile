# Support image of Ventoy by CroketWorld: Linux kernel, BusyBox, wired network and the support program.
FROM mcr.microsoft.com/dotnet/sdk:11.0-alpine AS program
WORKDIR /source
COPY Directory.Build.props .editorconfig ./
COPY src/Ventoy2026.SupportIso/ src/Ventoy2026.SupportIso/
RUN dotnet publish src/Ventoy2026.SupportIso/Ventoy2026.SupportIso.csproj -c Release -o /program

FROM alpine:3.25 AS image
RUN apk add --no-cache \
    linux-lts linux-firmware-rtl_nic linux-firmware-tigon linux-firmware-bnx2 \
    kmod cpio gzip xz zstd xorriso mtools

# Without its scripts: they look for the drive that starts the computer, and a container has none.
RUN apk add --no-cache --no-scripts grub grub-bios grub-efi

# System that runs in memory. Its libraries are the ones that .NET needs.
RUN apk add --no-cache --initdb --root /system \
        --keys-dir /etc/apk/keys --repositories-file /etc/apk/repositories --no-scripts \
        busybox musl libgcc libstdc++ libssl3 libcrypto3 ca-certificates-bundle kbd-bkeymaps \
    && mkdir -p /system/proc /system/sys /system/dev /system/tmp /system/etc/udhcpc \
    && chroot /system /bin/busybox --install -s

COPY --from=program /program/ventoy2026-support /system/opt/support/ventoy2026-support
COPY iso-builders/support/ /support/
RUN find /support -type f -exec sed -i 's/\r$//' {} + \
    && install -m 755 /support/init /system/init \
    && install -m 755 /support/network.sh /system/etc/udhcpc/network.sh \
    && sh /support/copy-modules.sh /support/modules.txt /system \
    && sh /support/make-iso.sh /system /result

FROM scratch
COPY --from=image /result/ /
