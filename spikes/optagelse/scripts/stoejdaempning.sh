#!/bin/bash
# Step 34: støjdæmpning fra og til målt igen med den rigtige opdeling fra api (api-silero), på optagelserne fra step 30
# (.data/browser/, sporet taet-1-20). Parakeet først (hurtig), så Whisper turbo (langsom).
cd "$(dirname "$0")/../../.."
run() { dotnet run --no-build --project spikes/optagelse -- "$@"; }
D=spikes/optagelse/.data
R=ren,stoej,staerk-stoej,langt-vaek
for src in browser-fra browser-til direkte; do
  run opdeling-wer parakeet-tdt-0.6b-v3-int8 --source $src --candidates api-silero,facit --tracks taet-1-20 --rooms $R --threads 3 --tag ns-$src > $D/ns-parakeet-$src.log 2>&1
done
echo klar > $D/ns-parakeet-done
for src in browser-fra browser-til; do
  run opdeling-wer whisper-turbo --source $src --candidates api-silero --tracks taet-1-20 --rooms $R --threads 4 --tag ns-$src > $D/ns-turbo-$src.log 2>&1
done
echo klar > $D/ns-turbo-done
