#!/usr/bin/env bash
# Builds croket-support.iso, the support screen that Ventoy opens with F8.
# It only needs Docker. It never writes to a drive: the result stays in dist/isos.
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
out="$root/dist/isos"

command -v docker >/dev/null || { echo "Docker is needed to build the image." >&2; exit 1; }

mkdir -p "$out"
docker buildx build \
    --platform linux/amd64 \
    --file "$root/iso-builders/support/Dockerfile" \
    --output "type=local,dest=$out" \
    "$root"

[ -s "$out/croket-support.iso" ] || { echo "The image was not created." >&2; exit 1; }
(cd "$out" && sha256sum -c croket-support.iso.sha256)
echo "Ready: $out/croket-support.iso"
