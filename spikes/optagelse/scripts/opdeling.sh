#!/bin/bash
# Step 32: kandidaterne til opdeling af lyden i ytringer, uden genkender (fremdrift i .data/opdeling-*.log, rådata i results/).
cd "$(dirname "$0")/../../.."
run() { dotnet run --no-build --project spikes/optagelse -- "$@"; }
run opdeling --candidates baseline,e-,e2- --parallel 3 > spikes/optagelse/.data/opdeling-energi.log 2>&1
run opdeling --candidates s-,h- --parallel 3 > spikes/optagelse/.data/opdeling-silero.log 2>&1
echo klar > spikes/optagelse/.data/opdeling-done
