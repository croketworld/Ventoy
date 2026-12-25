#!/bin/bash
# Checks sign_efi.sh and efi_files.sh with made-up files, sbsign and sbverify. Its keys last as long as the test.
#   bash tests/sign_efi_test.sh
set -u
source_folder=$(cd "$(dirname "$0")/.." && pwd)
box=$(mktemp -d)
trap 'rm -rf "$box"' EXIT
failures=0

check() {
    if eval "$2" > "$box/log" 2>&1; then
        echo "ok    $1"
    else
        echo "WRONG $1"
        cat "$box/log"
        failures=$((failures + 1))
    fi
}

mkdir -p "$box/bin" "$box/install/EFI/BOOT" "$box/install/ventoy"
cp "$source_folder"/efi_files.sh "$source_folder"/sign_efi.sh "$source_folder"/sign_with_pass.exp "$box/install"
cat > "$box/bin/sbsign" <<'EOF'
#!/bin/bash
echo "$*" >> "$SIGN_LOG"
if grep -q ENCRYPTED "$2"; then
    read -r -s -p "Enter PEM pass phrase:" typed < /dev/tty
    [ "$typed" = 'a $b "c' ] || exit 1
fi
{ cat "$7"; echo SIGNED; } > "$6"
EOF
cat > "$box/bin/sbverify" <<'EOF'
#!/bin/bash
tail -n 1 "$3" | grep -q SIGNED
EOF
chmod +x "$box/bin/sbsign" "$box/bin/sbverify"
export PATH="$box/bin:$PATH" SIGN_LOG="$box/sign.log"

cd "$box/install" || exit 1
. ./efi_files.sh
for efi in $EFI_FILES; do
    case "$efi" in
        *.xz) echo "$efi" | xz -c > "$efi" ;;
        *) echo "$efi" > "$efi" ;;
    esac
done
printf 'shim&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&&end\n' > "$EFI_SHIM"

new_key() {
    openssl req -x509 -newkey rsa:2048 -nodes -keyout "$box/$1.key" -out "$box/$1.pem" -subj "/CN=$1" -addext "basicConstraints=critical,CA:$2" 2> /dev/null
}
new_key menu FALSE
new_key other FALSE
new_key authority TRUE

check 'without a signature there is no package' '! check_signed'
check 'building and packing at once is refused' '! VENTOY_STEP= VENTOY_UNSIGNED= check_build_step'
check 'without a signature, only if somebody asks for it' 'VENTOY_STEP= VENTOY_UNSIGNED=YES check_build_step'
check 'the certificate of an authority is refused' '! bash sign_efi.sh "$box/authority.key" "$box/authority.pem"'
check 'the certificate of another key is refused' '! bash sign_efi.sh "$box/menu.key" "$box/other.pem"'
check 'nothing was signed until now' '[ ! -e signed ] && [ ! -e "$SIGN_LOG" ]'
check 'everything is signed' 'bash sign_efi.sh "$box/menu.key" "$box/menu.pem" && check_signed'
check 'the shim has the hash of the signed grub' '[ "$(dd if="signed/$EFI_SHIM" bs=1 skip=4 count=32 2> /dev/null | od -An -v -tx1 | tr -d " \n")" = "$(sha256sum "signed/$EFI_GRUB" | cut -d" " -f1)" ]'
check 'the shim is the last one to be signed' '[ "$(wc -l < "$SIGN_LOG")" -eq "$(echo $EFI_FILES $EFI_SHIM | wc -w)" ] && tail -c 40 "signed/$EFI_SHIM" | grep -q SIGNED'
check 'the compressed files are still compressed' 'xz -dc signed/ventoy/wimboot.x86_64.xz | grep -q SIGNED'
check 'the certificate is ours' 'openssl x509 -inform DER -in "signed/$EFI_CERT" -noout -subject | grep -q menu'
check 'the original files do not change' 'grep -q "&&&&" "$EFI_SHIM" && ! grep -q SIGNED "$EFI_GRUB"'

echo changed >> "signed/$EFI_GRUB"
check 'a signed file that has changed is refused' '! check_signed'
bash sign_efi.sh "$box/menu.key" "$box/menu.pem" > /dev/null 2>&1
echo changed >> "$EFI_GRUB"
check 'an old signature is refused' '! check_signed'
rm "$EFI_GRUB"
check 'a missing file is refused' '! bash sign_efi.sh "$box/menu.key" "$box/menu.pem"'
echo grub > "$EFI_GRUB"

if command -v expect > /dev/null; then
    openssl pkey -in "$box/menu.key" -aes256 -passout 'pass:a $b "c' -out "$box/locked.key"
    rm -f "$SIGN_LOG"
    check 'a key with a passphrase works' 'printf "%s\n" "a \$b \"c" | bash sign_efi.sh "$box/locked.key" "$box/menu.pem" && check_signed'
    check 'the passphrase is not in the arguments' '[ -s "$SIGN_LOG" ] && ! grep -qF "\$b" "$SIGN_LOG"'
    check 'a wrong passphrase is refused' '! echo wrong | bash sign_efi.sh "$box/locked.key" "$box/menu.pem"'
else
    echo 'NOT TESTED: the key with a passphrase, because expect is not installed'
fi

echo "$failures wrong"
[ "$failures" -eq 0 ]
