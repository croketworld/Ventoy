# Boot files that carry a signature, and what all_in_one.sh, sign_efi.sh and ventoy_pack.sh do with them.
# It has no private key and it never asks for one. Use it from the INSTALL folder: ". ./efi_files.sh"

EFI_GRUB=EFI/BOOT/grubx64_real.efi
EFI_SHIM=EFI/BOOT/fbx64.efi
EFI_CERT=ENROLL_THIS_KEY_IN_MOKMANAGER.cer
EFI_SIGNED=signed

# Every file but the shim, which is signed the last one.
EFI_FILES="$EFI_GRUB EFI/BOOT/grubia32_real.efi
ventoy/iso9660_x64.efi ventoy/iso9660_ia32.efi ventoy/iso9660_aa64.efi
ventoy/udf_x64.efi ventoy/udf_ia32.efi ventoy/udf_aa64.efi
ventoy/ventoy_x64.efi ventoy/ventoy_ia32.efi ventoy/ventoy_aa64.efi
ventoy/vtoyutil_x64.efi ventoy/vtoyutil_ia32.efi ventoy/vtoyutil_aa64.efi
ventoy/wimboot.i386.efi.xz ventoy/wimboot.x86_64.xz"

# The build does not make these two, but they are signed if they are there.
for efi in EFI/BOOT/fbia32.efi EFI/BOOT/fbaa64.efi; do
    if [ -f "$efi" ]; then
        EFI_FILES="$EFI_FILES $efi"
    fi
done

efi_error() {
    echo "ERROR: $*" >&2
}

# Says no before spending an hour on a package that nobody could sign.
check_build_step() {
    case "${VENTOY_STEP:-all}" in
        build|pack) return 0 ;;
        all) ;;
        *) efi_error "VENTOY_STEP has to be build or pack."; return 1 ;;
    esac

    if [ "$VENTOY_UNSIGNED" != "YES" ]; then
        efi_error "To publish: VENTOY_STEP=build, then sign_efi.sh in another computer or container, then VENTOY_STEP=pack."
        efi_error "To try it without a signature: VENTOY_UNSIGNED=YES."
        return 1
    fi
}

check_efi_exist() {
    for efi in $EFI_FILES $EFI_SHIM; do
        if [ ! -f "$efi" ]; then
            efi_error "$efi does not exist. Build it first."
            return 1
        fi
    done
}

# The signed files have to be all there, whole, and made from the files that are here now.
check_signed() {
    if [ ! -f "$EFI_SIGNED/signed.sha256" ] || [ ! -f "$EFI_SIGNED/sources.sha256" ]; then
        efi_error "The boot files are not signed. Run sign_efi.sh, or set VENTOY_UNSIGNED=YES to try it without a signature."
        return 1
    fi

    for efi in $EFI_FILES $EFI_SHIM; do
        if ! grep -q "  $efi\$" "$EFI_SIGNED/sources.sha256" || ! grep -q "  $efi\$" "$EFI_SIGNED/signed.sha256"; then
            efi_error "$efi is not signed."
            return 1
        fi
    done

    if ! grep -q "  $EFI_CERT\$" "$EFI_SIGNED/signed.sha256"; then
        efi_error "The certificate is missing."
        return 1
    fi

    if ! sha256sum -c --quiet "$EFI_SIGNED/sources.sha256"; then
        efi_error "The boot files have changed since they were signed. Sign them again."
        return 1
    fi

    if ! (cd "$EFI_SIGNED" && sha256sum -c --quiet signed.sha256); then
        efi_error "The signed files are not the ones that sign_efi.sh made."
        return 1
    fi
}

# Writes in a shim the hash of the grub that it will open. The shim keeps 32 "&" in its place.
inject_grub_hash() {
    shim=$1
    grub=$2
    places=$(LC_ALL=C grep -aobF '&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&' "$shim" | cut -d: -f1 || true)
    if [ "$(echo $places | wc -w)" -ne 1 ]; then
        efi_error "$shim does not have one place for the hash. Build it again."
        return 1
    fi

    hash=$(sha256sum "$grub" | cut -d' ' -f1)
    for byte in $(echo "$hash" | sed 's/../& /g'); do
        printf "\\$(printf '%03o' "0x$byte")"
    done | dd of="$shim" bs=1 seek="$places" conv=notrunc 2>/dev/null
    echo "Ventoy Grub hash $hash"
}
