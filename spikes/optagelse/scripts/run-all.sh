#!/bin/bash
# Kører alle målingerne efter hinanden (fra løsningens rod). Fremdrift i .data/*.log, rådata i results/.
# Optagelserne i Edge kører først og alene, fordi den falske mikrofon afspiller i realtid og ikke må forstyrres af andet tungt arbejde.
cd "$(dirname "$0")/../../.."
run() { dotnet run --no-build --project spikes/optagelse -- "$@"; }
P=parakeet-tdt-0.6b-v3-int8
T=whisper-turbo
run browser $P --clips 20 > spikes/optagelse/.data/browser-parakeet.log 2>&1
run codec $T --clips 20 --threads 4 --variants wav,voip-24,voip-64,audio-64 --tag turbo > spikes/optagelse/.data/codec-turbo.log 2>&1
run browser $T --clips 20 --reuse 1 --threads 4 > spikes/optagelse/.data/browser-turbo.log 2>&1
run codec $P --clips 40 --threads 4 --variants wav,voip-16,voip-24,voip-48,voip-64,audio-24,audio-48,audio-64 --tag main > spikes/optagelse/.data/codec-parakeet.log 2>&1
echo klar > spikes/optagelse/.data/done
