#!/bin/bash
# Step 32: den anden udeholdte måling (klip 41-60 i et andet arrangement og med andre støjfrø), efter rettelsen af forstærkningen.
cd "$(dirname "$0")/../../.."
run() { dotnet run --no-build --project spikes/optagelse -- "$@"; }
run opdeling --set holdout2 --candidates baseline,s-t0.35-p0.5-agm --parallel 1 > spikes/optagelse/.data/udeholdt2-dakning.log 2>&1
run opdeling-wer parakeet-tdt-0.6b-v3-int8 --set holdout2 --candidates baseline,facit,s-t0.35-p0.5-agm --tracks moede-41-60b,taet-41-60 --rooms ren,stoej,staerk-stoej --threads 3 --tag udeholdt2 > spikes/optagelse/.data/udeholdt2-parakeet.log 2>&1
run opdeling-wer whisper-turbo --set holdout2 --candidates baseline,facit,s-t0.35-p0.5-agm --tracks moede-41-60b --rooms stoej,ren --threads 4 --tag udeholdt2 > spikes/optagelse/.data/udeholdt2-turbo.log 2>&1
echo klar > spikes/optagelse/.data/udeholdt2-done
