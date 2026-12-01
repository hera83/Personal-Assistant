#!/usr/bin/env bash
# Pakker de ekstra modeller ud (Qwen3-ASR og Omnilingual), når den første række er færdig. Kør fra spikes/asr/.
until grep -q "ALLE UDPAKKET" .data/extract.log; do sleep 5; done
wait_for() { until grep -q "FÆRDIG $1" .data/download.log; do sleep 5; done; }
run() { wait_for "$1"; scripts/extract.sh "$@" || echo "$(date +%H:%M:%S) FEJL $1" >> .data/extract.log; }
run sherpa-onnx-qwen3-asr-0.6B-int8-2026-03-25.tar.bz2 qwen3-asr-0.6b-int8 --exclude='*test_wavs*'
run sherpa-onnx-omnilingual-asr-1600-languages-300M-ctc-v2-int8-2026-02-05.tar.bz2 omnilingual-asr-300m-ctc-v2-int8 --exclude='*test_wavs*'
echo "$(date +%H:%M:%S) EKSTRA UDPAKKET" >> .data/extract.log
