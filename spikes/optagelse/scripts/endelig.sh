#!/bin/bash
# Step 32: den endelige kandidat (s-t0.35-p0.7-agm) mod grundlinjen: porte på alle tre sæt, og Whisper turbo (fremdrift i .data/endelig-*.log).
cd "$(dirname "$0")/../../.."
run() { dotnet run --no-build --project spikes/optagelse -- "$@"; }
D=spikes/optagelse/.data
for set in tuning holdout holdout2; do
  run opdeling --set $set --candidates baseline,s-t0.35-p0.7-agm --parallel 1 > $D/endelig-dakning-$set.log 2>&1
done
run opdeling-wer whisper-turbo --set tuning --candidates s-t0.35-p0.7-agm --tracks moede-1-20 --rooms stoej,ren --threads 4 --tag endelig > $D/endelig-turbo-tuning.log 2>&1
run opdeling-wer whisper-turbo --set holdout --candidates s-t0.35-p0.7-agm --tracks moede-41-60 --rooms stoej --threads 4 --tag endelig > $D/endelig-turbo-holdout.log 2>&1
run opdeling-wer whisper-turbo --set holdout2 --candidates s-t0.35-p0.7-agm --tracks moede-41-60b --rooms stoej --threads 4 --tag endelig > $D/endelig-turbo-holdout2.log 2>&1
echo klar > $D/endelig-done
