#!/bin/bash
# Signs the boot files and leaves them in ./signed, for ventoy_pack.sh.
#
#   bash sign_efi.sh <private key> <certificate, PEM>
#
# Run it after building, where the key is: never in the privileged container that builds.
# If the key has a passphrase, it asks for it, and it does not go through the command line.
# The certificate has to be the one of the boot menu. The one of a certification authority is refused:
# a computer that enrols it would boot everything that the authority signs.
set -eu -o pipefail

if [ $# -ne 2 ]; then
    sed -n '2,4p' "$0" >&2
    exit 1
fi

key=$(realpath "$1")
cert=$(realpath "$2")
cd "$(dirname "$0")"
. ./efi_files.sh

die() {
    efi_error "$*"
    exit 1
}

for tool in openssl sbsign sbverify sha256sum xz; do
    command -v "$tool" > /dev/null || die "$tool is not installed."
done

check_efi_exist

pass=
if ! openssl pkey -in "$key" -passin pass: -noout < /dev/null 2> /dev/null; then
    command -v expect > /dev/null || die "expect is not installed. It is needed for a key with a passphrase."
    IFS= read -r -s -p "Passphrase of the key: " pass
    echo
fi

public_key=$(printf '%s\n' "$pass" | openssl pkey -in "$key" -passin stdin -pubout) || die "The passphrase is not right, or the key cannot be read."
[ "$public_key" = "$(openssl x509 -in "$cert" -noout -pubkey)" ] || die "The certificate is not the one of this key."
if openssl x509 -in "$cert" -noout -text | grep -q 'CA:TRUE'; then
    die "This is the certificate of an authority. Use the one of the boot menu."
fi

work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
new=$work/signed
mkdir -p "$new"

# sign <file to sign> <its name in the package>
sign() {
    mkdir -p "$new/$(dirname "$2")"
    rm -f "$work/out.efi"
    if [ -n "$pass" ]; then
        printf '%s\n' "$pass" | expect -f ./sign_with_pass.exp "$key" "$cert" "$1" "$work/out.efi" || die "$2 could not be signed."
    else
        sbsign --key "$key" --cert "$cert" --output "$work/out.efi" "$1" || die "$2 could not be signed."
    fi

    sbverify --cert "$cert" "$work/out.efi" || die "The signature of $2 is not right."
    case "$2" in
        *.xz) xz --check=crc32 -c "$work/out.efi" > "$new/$2" ;;
        *) cp "$work/out.efi" "$new/$2" ;;
    esac
}

sha256sum $EFI_FILES $EFI_SHIM > "$new/sources.sha256"

for efi in $EFI_FILES; do
    case "$efi" in
        *.xz) xz -dc "$efi" > "$work/in.efi" ;;
        *) cp "$efi" "$work/in.efi" ;;
    esac
    sign "$work/in.efi" "$efi"
done

# The shim opens only the grub whose hash it has, so it goes after it.
cp "$EFI_SHIM" "$work/in.efi"
inject_grub_hash "$work/in.efi" "$new/$EFI_GRUB"
sign "$work/in.efi" "$EFI_SHIM"

openssl x509 -in "$cert" -outform DER -out "$new/$EFI_CERT"
(cd "$new" && sha256sum $EFI_FILES $EFI_SHIM $EFI_CERT > signed.sha256)

rm -rf "$EFI_SIGNED"
cp -r "$new" "$EFI_SIGNED"
check_signed
echo "Signed. Now: VENTOY_STEP=pack"
