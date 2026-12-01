#!/usr/bin/env bash
# Støjtest, sprogtest og ekstra tidsmåling, når alle målinger er færdige (maskinen skal være så rolig som muligt). Kør fra løsningens rod.
LOG=spikes/asr/.data/post.log
until [ "$(grep -c 'ALLE MÅLINGER FÆRDIGE' spikes/asr/.data/measure.log)" -ge 2 ]; do sleep 10; done
dotnet build spikes/asr/asr.csproj -c Release > /dev/null 2>&1
ASR="dotnet spikes/asr/bin/Release/net10.0/asr.dll"
step() { echo "$(date +%H:%M:%S) START $*" >> $LOG; $ASR "$@" >> $LOG 2>&1 || echo "$(date +%H:%M:%S) FEJL $*" >> $LOG; echo "$(date +%H:%M:%S) FÆRDIG $*" >> $LOG; }
# 1. Støjtest med sproget låst til dansk: alle fire Whisper-/Parakeet-modeller, kun støjklippene
step noise parakeet-tdt-0.6b-v3-int8 whisper-turbo whisper-medium whisper-large-v3 --padclips 0
# 2. Støjtest med autodetektion: hvilket sprog finder modellerne på ved støj?
step noise whisper-turbo whisper-large-v3 --language auto --padclips 0
# 3. Tale med stilhed og støj om sig, direkte og efter VAD
step noise parakeet-tdt-0.6b-v3-int8 --skipnoise --padclips 4
step noise whisper-turbo --skipnoise --padclips 4
step noise whisper-large-v3 --skipnoise --padclips 3
# 4. Sprogtest: 5 klip med dansk og autodetektion, og Whisper-sprogidentifikationen
step lang whisper-turbo --lid
step lang whisper-large-v3
step lang whisper-small --lid
# 5. Ekstra tidsmåling (varm model, 5 klip, 3 gentagelser)
step timing parakeet-tdt-0.6b-v3-int8 --threads 2
step timing whisper-turbo --threads 2
step timing whisper-turbo --threads 4
step timing whisper-large-v3 --threads 2
step timing whisper-medium --threads 2
echo "$(date +%H:%M:%S) ALT FÆRDIGT" >> $LOG
