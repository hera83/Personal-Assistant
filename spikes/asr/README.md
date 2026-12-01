# ASR-spike (step 28, punkt 1)

Et lille konsolprojekt, der måler, hvilken talegenkendelse der skal bygges ind i `api`: sherpa-onnx på CPU, sproget låst til dansk. Det ligger uden for `PersonalAssistant.slnx`, har ingen reference til `api` eller `web` og bruger samme pakke som `api` (`org.k2fsa.sherpa.onnx` 1.13.8). Resultatet og anbefalingen står i `RAPPORT.md` (kort: `whisper-large-v3` som standard på en almindelig server, `whisper-turbo` som hurtigere valg og `parakeet-tdt-0.6b-v3-int8` på en svag CPU, og Silero VAD før alle Whisper-modeller). Rådata ligger i `results/`.

Spiket blev afsluttet før tiden: kommandoerne `lang` og `timing` er skrevet, men ikke kørt (se `RAPPORT.md`, afsnittet Ikke målt).

## Krav

- .NET 10 SDK. Almindelig `Microsoft.NET.Sdk` uden Windows-TFM.
- Testklippene fra tale-spiket: `spikes/tale/.data/clips/` (`fleurs/`, `helle/`). De ligger ikke i git. Spiket læser dem derfra og ændrer intet i `spikes/tale/`.
- Modellerne i `.data/models/<navn>/` og `.data/downloads/silero_vad.onnx`. `.data/` er gitignored, men ligger i OneDrive og fylder ca. 11,5 GB (heraf 5,6 GB i `.data/downloads/`). Slet `.data/downloads/` eller hele `.data/`, når spiket er læst.

## Hent modellerne

Alt hentes fra udgivelsen `asr-models` i https://github.com/k2-fsa/sherpa-onnx/releases/tag/asr-models. Det downloadede er data: det pakkes kun ud, aldrig køres, og hver model får sin egen nye, tomme mappe. `scripts/` er spikes egne scripts og ligger uden for model-mapperne.

```bash
cd spikes/asr
scripts/download.sh silero_vad.onnx checksum.txt sherpa-onnx-whisper-small.tar.bz2 ...   # til .data/downloads/, fremdrift i .data/download.log
scripts/extract-all.sh                    # whisper-small, parakeet, whisper-turbo, whisper-large-v3, whisper-medium
scripts/extract-more.sh                   # qwen3-asr-0.6b-int8 og omnilingual-asr-300m-ctc-v2-int8
```

`scripts/extract.sh <arkiv> <navn> [tar-valg]` laver SHA-256-tjek mod `checksum.txt` og pakker ét arkiv ud i en ny, tom mappe `.data/models/<navn>/` (kun int8-filerne og tokens, når arkivet både har float32 og int8). Fremdrift i `.data/extract.log`.

Arkiverne i udgivelsen, der blev brugt: `sherpa-onnx-whisper-small.tar.bz2`, `sherpa-onnx-whisper-medium.tar.bz2`, `sherpa-onnx-whisper-turbo.tar.bz2`, `sherpa-onnx-whisper-large-v3.tar.bz2`, `sherpa-onnx-nemo-parakeet-tdt-0.6b-v3-int8.tar.bz2`, `sherpa-onnx-qwen3-asr-0.6B-int8-2026-03-25.tar.bz2`, `sherpa-onnx-omnilingual-asr-1600-languages-300M-ctc-v2-int8-2026-02-05.tar.bz2` og `silero_vad.onnx`.

`scripts/measure-all.sh <model>...` og `scripts/post.sh` kører målingerne efter hinanden i baggrunden (fra løsningens rod, fremdrift i `.data/measure.log` og `.data/post.log`).

## Kør

Fra løsningens rod:

```bash
dotnet run --project spikes/asr -- baseline                                # Gemma-baselinen regnet om på de samme klip (19,9 % og 10,9 %)
dotnet run --project spikes/asr -- measure whisper-small                   # WER, tid og RTF på 40 FLEURS-klip og 10 Helle-sætninger
dotnet run --project spikes/asr -- noise whisper-turbo whisper-large-v3    # støjtest direkte og efter Silero VAD + tale med stilhed/støj om sig
dotnet run --project spikes/asr -- lang whisper-small --lid                # autodetektion mod dansk på 5 klip og sprogidentifikation
dotnet run --project spikes/asr -- timing whisper-turbo                    # ekstra tidsmåling på 5 klip
dotnet run --project spikes/asr -- report                                  # samler målingerne i en markdown-tabel
dotnet run --project spikes/asr -- rescore                                 # WER med og uden Whisper-løkker (gentagelser)
```

| Kommando | Valg | Skriver |
|---|---|---|
| `measure <model>` | `--sets fleurs,helle`, `--threads 2`, `--language da\|auto`, `--limit n`, `--tag t` | `results/asr-measure-<model>-<tid>.csv` og `.json` |
| `noise <model>...` | `--language da\|auto`, `--padclips 4`, `--persegment`, `--skipnoise`, `--threads 2` | `results/asr-noise-<tid>.csv` og `.json`, lydklippene i `.data/noise/` |
| `lang <model>` | `--clips 5`, `--lid`, `--threads 2` | `results/asr-lang-<model>-<tid>.csv` og `.json` |
| `timing <model>` | `--threads 2`, `--repeat 3`, `--language da\|auto` | `results/asr-timing-<model>-<tråde>t-<tid>.json` |
| `baseline` | – | `results/asr-baseline-gemma-*.csv` og `.json` |
| `report` / `rescore` | – | tabellen på skærmen / `results/asr-rescore.json` |

Modelnavnet er mappenavnet under `.data/models/`. Typen findes ud fra navnet (`whisper`, `parakeet`, `qwen3`, `omnilingual`). `models` viser de hentede modeller.

## Sådan måles det

- **WER** regnes med `text/WordErrorRate.cs`, en kopi af klassen fra tale-spiket (samme normalisering af tal, klokkeslæt og tegnsætning). Tallet er samlet: alle fejl delt med alle referenceord, som i tale-spiket.
- **Klip:** de første 40 FLEURS-klip i `manifest.json` (de samme som Gemma-baselinen) og alle 10 Helle-sætninger. Gemma-tallene regnes om fra tale-spikets CSV-filer og passer med dem (19,9 % og 10,9 %).
- **Tid:** hvert klip afkodes en gang (efter ét koldt opvarmningskald, der måles for sig), `NumThreads = 2`. Svartiden er `CreateStream` + `AcceptWaveform` + `Decode` + læsning af resultatet. Real time factor (RTF) er svartid delt med lydens længde.
- **Maskinen** er en gammel 2-kerners laptop (i7-6600U, 4 logiske kerner), og den kører samtidig andet tungt arbejde. Tiderne er derfor støjede og pessimistiske i forhold til en server.
- **VAD:** Silero VAD (`silero_vad.onnx`) med tærskel 0,5, mindst 0,5 s stilhed mellem stykker, mindst 0,25 s tale og højst 28 s pr. stykke. Hvert stykke får 0,2 s af den oprindelige lyd med før og efter, fordi VAD'en ellers klipper ordenes start og slutning.
- **Støjtest:** `noise` laver de 10 lydstykker uden tale (`makenoise`) og kører dem direkte og efter VAD. Med `--padclips n` tager den også n FLEURS-klip med 3 s stilhed og 3 s hvid støj (-50 dBFS) om sig, direkte og efter VAD (stykkerne slået sammen til højst 28 s). `--skipnoise` springer de 10 støjklip over.
- **Kendt fejl i de kørte støjtests:** et værdi-argument (`--padclips 4`) blev læst som modelnavn, så kørslerne sluttede med en fejl efter selve målingerne. Rettet i `Support.cs` bagefter. `results/asr-noise-*.csv` er komplette, men oversigts-JSON'erne for støjkørslerne blev ikke skrevet.
- **Tider:** hovedmålingerne (`results/asr-measure-*`) blev kørt, mens udpakning og OneDrive-synkronisering belastede maskinen, og er 1,4-2,4 gange for høje. Se `RAPPORT.md`.
