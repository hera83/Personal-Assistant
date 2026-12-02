#!/bin/bash
# Step 32: den udeholdte måling på klip 41-60 (andre støjfrø). Kun grundlinjen, vinderen og den bedste energi-opdeling.
cd "$(dirname "$0")/../../.."
run() { dotnet run --no-build --project spikes/optagelse -- "$@"; }
C=baseline,e-P2w30-t8-8-m58-p700,s-t0.35-p0.5-ag
run opdeling --set holdout --candidates $C --parallel 1 > spikes/optagelse/.data/udeholdt-dakning.log 2>&1
run opdeling-wer parakeet-tdt-0.6b-v3-int8 --set holdout --candidates baseline,facit,e-P2w30-t8-8-m58-p700,s-t0.35-p0.5-ag --tracks moede-41-60,taet-41-60 --rooms ren,stoej,staerk-stoej --threads 3 --tag udeholdt > spikes/optagelse/.data/udeholdt-parakeet.log 2>&1
run opdeling-wer whisper-turbo --set holdout --candidates baseline,facit,e-P2w30-t8-8-m58-p700,s-t0.35-p0.5-ag --tracks moede-41-60 --rooms stoej,ren --threads 4 --tag udeholdt > spikes/optagelse/.data/udeholdt-turbo.log 2>&1
echo klar > spikes/optagelse/.data/udeholdt-done
