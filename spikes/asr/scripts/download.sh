#!/usr/bin/env bash
# Henter modeller til .data/downloads/ (gitignored). Kører fra spikes/asr/.
# Brug: scripts/download.sh <filnavn>...  Fremdrift skrives til .data/download.log
set -u
BASE="https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models"
mkdir -p .data/downloads
for f in "$@"; do
  echo "$(date +%H:%M:%S) START $f" >> .data/download.log
  if curl -L --fail --silent --show-error --retry 5 --retry-delay 5 -C - -o ".data/downloads/$f" "$BASE/$f" 2>> .data/download.log; then
    echo "$(date +%H:%M:%S) FÆRDIG $f $(stat -c %s ".data/downloads/$f") bytes" >> .data/download.log
  else
    echo "$(date +%H:%M:%S) FEJL $f" >> .data/download.log
  fi
done
echo "$(date +%H:%M:%S) ALLE FÆRDIGE" >> .data/download.log
