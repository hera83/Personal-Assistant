#!/usr/bin/env bash
# Pakker de hentede modeller ud i den rækkefølge, de skal måles. Venter på, at hver download er færdig.
# Kør fra spikes/asr/. Fremdrift i .data/extract.log.
wait_for() { until grep -q "FÆRDIG $1" .data/download.log; do sleep 5; done; }
run() { wait_for "$1"; scripts/extract.sh "$@" || echo "$(date +%H:%M:%S) FEJL $1" >> .data/extract.log; }
run sherpa-onnx-whisper-small.tar.bz2 whisper-small --wildcards '*int8*' '*tokens*'
run sherpa-onnx-nemo-parakeet-tdt-0.6b-v3-int8.tar.bz2 parakeet-tdt-0.6b-v3-int8 --exclude='*test_wavs*'
run sherpa-onnx-whisper-turbo.tar.bz2 whisper-turbo --exclude='*test_wavs*'
run sherpa-onnx-whisper-large-v3.tar.bz2 whisper-large-v3 --exclude='*test_wavs*'
run sherpa-onnx-whisper-medium.tar.bz2 whisper-medium --wildcards '*int8*' '*tokens*'
echo "$(date +%H:%M:%S) ALLE UDPAKKET" >> .data/extract.log
