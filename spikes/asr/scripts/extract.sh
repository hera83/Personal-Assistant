#!/usr/bin/env bash
# Pakker et downloadet arkiv ud i sin egen nye, tomme mappe under .data/models/<navn>/ (kun udpakning, intet køres).
# Brug: scripts/extract.sh <arkiv-uden-sti> <modelnavn> [tar-wildcards...]
# Kør fra spikes/asr/. Verificerer først SHA-256 mod checksum.txt fra udgivelsen.
set -eu
archive="$1"; name="$2"; shift 2
src=".data/downloads/$archive"
dest=".data/models/$name"
expected=$(grep -F "$archive" .data/downloads/checksum.txt | head -1 | cut -f2)
actual=$(sha256sum "$src" | cut -d' ' -f1)
if [ "$expected" != "$actual" ]; then echo "$(date +%H:%M:%S) CHECKSUM-FEJL $archive" >> .data/extract.log; exit 1; fi
if [ -e "$dest" ] && [ -n "$(ls -A "$dest" 2>/dev/null)" ]; then echo "$(date +%H:%M:%S) $dest er ikke tom, springer over" >> .data/extract.log; exit 1; fi
mkdir -p "$dest"
echo "$(date +%H:%M:%S) UDPAKKER $archive -> $dest" >> .data/extract.log
tar -xjf "$src" -C "$dest" --strip-components=1 "$@"
echo "$(date +%H:%M:%S) UDPAKKET $name $(du -sm "$dest" | cut -f1) MB" >> .data/extract.log
