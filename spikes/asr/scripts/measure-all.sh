#!/usr/bin/env bash
# Kører målingerne efter hinanden (ét ad gangen, så tiderne ikke forstyrrer hinanden mere end nødvendigt).
# Venter på, at hver model er pakket ud. Kør fra løsningens rod. Fremdrift i spikes/asr/.data/measure.log.
ASR="dotnet spikes/asr/bin/Release/net10.0/asr.dll"
LOG=spikes/asr/.data/measure.log
for model in "$@"; do
  until grep -q "UDPAKKET $model " spikes/asr/.data/extract.log; do sleep 5; done
  echo "$(date +%H:%M:%S) START measure $model" >> $LOG
  $ASR measure "$model" >> $LOG 2>&1 || echo "$(date +%H:%M:%S) FEJL measure $model" >> $LOG
  echo "$(date +%H:%M:%S) FÆRDIG measure $model" >> $LOG
done
echo "$(date +%H:%M:%S) ALLE MÅLINGER FÆRDIGE" >> $LOG
