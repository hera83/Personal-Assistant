#!/usr/bin/env bash
# Kører de ekstra modeller, når den første række målinger er færdig. Kør fra løsningens rod.
until grep -q "ALLE MÅLINGER FÆRDIGE" spikes/asr/.data/measure.log; do sleep 10; done
spikes/asr/scripts/measure-all.sh qwen3-asr-0.6b-int8 omnilingual-asr-300m-ctc-v2-int8
