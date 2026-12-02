#!/bin/bash
# Step 32: ordfejl med Parakeet for finalisterne på møde-sporene i alle rum (fremdrift i .data/wer-parakeet.log).
cd "$(dirname "$0")/../../.."
C=baseline,facit,s-t0.30-p0.3-ag,s-t0.30-p0.5-ag,s-t0.35-p0.3-ag,s-t0.35-p0.5-ag,s-t0.50-p0.5-ag,s-t0.50-p0.5,s-t0.25-p0.3-ag,e-P2w30-t8-8-m58-p700,e2-M20-t9-6-v1-m50,e2-P5w20-t6-4-v6-bp-m58,h-t0.35-p0.5-ag
dotnet run --no-build --project spikes/optagelse -- opdeling-wer parakeet-tdt-0.6b-v3-int8 --candidates $C --tracks moede-1-20,moede-21-40 --rooms ren,stoej,staerk-stoej,langt-vaek --threads 3 --tag tuning > spikes/optagelse/.data/wer-parakeet.log 2>&1
echo klar > spikes/optagelse/.data/wer-parakeet-done
