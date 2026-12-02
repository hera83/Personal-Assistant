#!/bin/bash
# Step 32: finalisterne sammen med grundlinjen, en ad gangen (så belastningen måles rigtigt).
cd "$(dirname "$0")/../../.."
run() { dotnet run --no-build --project spikes/optagelse -- "$@"; }
C=baseline,e-P2w30-t8-8-m58-p700,e2-M20-t9-6-v1-m50,e2-P5w20-t6-4-v6-bp-m58,s-t0.50-p0.5,s-t0.50-p0.5-ag,s-t0.35-p0.3-ag,s-t0.35-p0.5-ag,s-t0.30-p0.3-ag,s-t0.30-p0.5-ag,s-t0.25-p0.3-ag,s-t0.25-p0.5-ag,h-t0.35-p0.5-ag
run opdeling --candidates $C --parallel 1 > spikes/optagelse/.data/finalister.log 2>&1
echo klar > spikes/optagelse/.data/finalister-done
