#!/bin/bash
# Step 32: ordfejl med Whisper turbo (langsom) for de udvalgte metoder på møde-sporet (fremdrift i .data/wer-turbo.log).
cd "$(dirname "$0")/../../.."
C=baseline,facit,e-P2w30-t8-8-m58-p700,s-t0.50-p0.5,s-t0.35-p0.5-ag,s-t0.30-p0.5-ag
dotnet run --no-build --project spikes/optagelse -- opdeling-wer whisper-turbo --candidates $C --tracks moede-1-20 --rooms stoej,ren --threads 4 --tag tuning > spikes/optagelse/.data/wer-turbo.log 2>&1
echo klar > spikes/optagelse/.data/wer-turbo-done
