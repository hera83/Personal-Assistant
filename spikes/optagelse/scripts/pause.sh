#!/bin/bash
# Step 32: pause på 0,5 mod 0,7 s (med den hurtigere forstærkning) med Parakeet på alle tre sæt (fremdrift i .data/pause.log).
cd "$(dirname "$0")/../../.."
run() { dotnet run --no-build --project spikes/optagelse -- "$@"; }
P=parakeet-tdt-0.6b-v3-int8
run opdeling-wer $P --set tuning --candidates s-t0.35-p0.5-agm,s-t0.35-p0.7-agm --tracks moede-1-20,moede-21-40 --rooms ren,stoej,staerk-stoej --threads 2 --tag pause
run opdeling-wer $P --set holdout --candidates s-t0.35-p0.5-agm,s-t0.35-p0.7-agm --tracks moede-41-60,taet-41-60 --rooms ren,stoej,staerk-stoej --threads 2 --tag pause
run opdeling-wer $P --set holdout2 --candidates s-t0.35-p0.7-agm --tracks moede-41-60b,taet-41-60 --rooms ren,stoej,staerk-stoej --threads 2 --tag pause
echo klar > spikes/optagelse/.data/pause-done
