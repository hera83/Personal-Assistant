# SherpaAsr (service)

**Formål:** tale til tekst bygget ind i api: **Indbygget talegenkendelse (sherpa-onnx)** som AI-adapter (`IAiServerAdapter`, `aiservers.md`) med sherpa-onnx 1.13.8 (samme pakke som Piper). Modellerne er servertypens modeller og hentes, aktiveres, indlæses og slettes som andre modeller. Sproget er låst til dansk, og lyd uden tale bliver ingen tekst (Silero VAD).
**Brug det når:** rollen **Tale ind** (eller **Transskription**) skal skrive tale ned uden en server med en lydmodel, eller når samtalemodellen ikke må skiftes ud i VRAM af en tale-model. Kald den altid gennem `AiAdapterFactory` med serverens forbindelse (som her er tom).
**Brug det ikke til:** tekst til tale (det er **Indbygget tale (Piper)**), samtale og embeddings (giver 501).
**Eksternt system og konfiguration:** intet eksternt system ud over downloaden af modeller og Silero VAD fra sherpa-onnx' udgivelse `asr-models` på GitHub. Sektionen `SherpaAsr`: `Language` (standard `da`), `Threads` (processortråde pr. model, standard 4), `ModelDownloadUrl` (https med `{model}`), `VadDownloadUrl` og `MaxDownloadBytes` (standard 2,5 GB). Ingen adresse og ingen nøgle (`RequiresAddress = false`), og intet kontekstvindue (`UsesContextWindow = false`: rollen gemmes med 0). Mønster: adapter, bygget ind. Modellerne ligger i `app_files/SpeechModels/<navn>/` og Silero VAD i `app_files/SpeechModels/.shared/silero_vad.onnx`.

## Modeltyper
Typen findes ud fra filerne (`SherpaAsrFiles`), og int8-filerne foretrækkes.

| Type | Filer | Eksempel på navn i `asr-models` |
|---|---|---|
| `whisper` | `*-encoder*.onnx`, `*-decoder*.onnx`, `*-tokens.txt` | `sherpa-onnx-whisper-turbo`, `sherpa-onnx-whisper-large-v3`, `sherpa-onnx-whisper-small` |
| `transducer` | `encoder`, `decoder`, `joiner` og `tokens.txt` | `sherpa-onnx-nemo-parakeet-tdt-0.6b-v3-int8` |
| `qwen3` | `conv_frontend`, `encoder`, `decoder` og en mappe med `tokenizer_config.json` | `sherpa-onnx-qwen3-asr-0.6B-int8-2026-03-25` (skriver svensk-agtig tekst til dansk i spiket) |
| `ctc` | `model` og `tokens.txt` | `sherpa-onnx-omnilingual-asr-1600-languages-300M-ctc-v2-int8-2026-02-05` |

## Hvilken model? (spiket, `spikes/asr/RAPPORT.md`)
Målt på en svag laptop (2 kerner) med danske klip: 40 FLEURS-klip og Helles 10 sætninger. Gemma (`gemma4:e4b-it-qat` på en GPU-server) er referencen: 19,9 % og 10,9 % fejl. Tiderne er fra spiket for en ytring på ca. 5 s og er 1,4-2,4 gange for høje, fordi andet kørte samtidig. Step 29 målte på en rolig laptop med 4 tråde og korte spørgsmål (2-5 s): Parakeet 0,5-0,9 s og turbo 4,1-5,3 s. En server med flere kerner er hurtigere.

| Model (`asr-models`) | Fejl FLEURS / Helle | Tid pr. ytring på laptoppen | Download / RAM | Bruges til |
|---|---|---|---|---|
| `sherpa-onnx-whisper-large-v3` | 14,3 % / 9,4 % (bedre end Gemma) | 15-50 s | 1,1 GB / 2,2-4,6 GB | **Transskription** (møder), hvor ingen venter på svaret |
| `sherpa-onnx-whisper-turbo` | 24,0 % / 10,2 % | 4-16 s | 0,6 GB / 1,4-2,3 GB | **Tale ind** på en server med mange kerner (en samtale er ca. 6 s på laptoppen, step 29) |
| `sherpa-onnx-nemo-parakeet-tdt-0.6b-v3-int8` | 28,5 % / 16,4 % | 0,5-3 s | 0,5 GB / 0,8-1,3 GB | **Tale ind** på en svag processor (en samtale er ca. 2 s, step 29. Opfinder ingen tekst, men kan ikke låses til dansk) |
| `sherpa-onnx-whisper-medium` | 22,5 % / 14,1 % | 13-22 s | 1,9 GB / 1,3-3,1 GB | Aldrig: langsommere end turbo uden at være bedre |
| `sherpa-onnx-whisper-small` | 36,3 % / 28,9 % | 7-9 s | 0,6 GB / 0,6-1,3 GB | Aldrig: for dårlig |
| Omnilingual 300M, Qwen3-ASR | 39 % og 64 % | 4-6 s | – | Aldrig: Qwen3 skriver svensk til dansk (sproget kan ikke låses i sherpa-onnx 1.13.8) |

- Whisper finder på tekst ved stilhed og støj (10 af 10 støjklip, fx "Danske tekster af Nicolai Winther"). Silero VAD fjerner alt det (0 talestykker i alle 10 klip), og `SherpaAsrText` er et sikkerhedsnet. Sproget skal være låst (`SherpaAsr:Language`): med autodetektion gætter Whisper på engelsk på støj.
- Whisper turbo gentog det samme ord i 2 af 40 klip. `SherpaAsrText.CollapseLoops` retter det (24,0 % bliver 22,9 %).
- En dansk finjusteret Whisper (`roest-v3-whisper-1.5b`: 9,5 % mod 12,4 % for large-v3) kan bruges efter en konvertering med sherpa-onnx' `export-onnx.py`, men er ikke prøvet. Hastigheden er den samme som large-v3.

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `ProbeAsync(connection)` | – | Altid `null`: en indbygget server findes ikke på en adresse. |
| `GetInfoAsync(connection)` | – | Versionen af sherpa-onnx og antallet af modeller i `app_files/SpeechModels/`. |
| `ListModelsAsync(connection)` | – | Modellerne på disken med størrelse, evnen `audio`, typen som familie (`sherpa-onnx whisper`) og `int8` eller `float32` som kvantisering. |
| `GetModelDetailsAsync(connection, model)` | – | Evnen `audio`, typen og kvantiseringen. 404, hvis modellen ikke er hentet. |
| `ListLoadedModelsAsync(connection)` | – | Modellerne, der er indlæst i hukommelsen (RAM, ikke VRAM). |
| `LoadModelAsync(connection, request)` | – | Indlæser modellen og afkoder et sekund stilhed (opvarmning). |
| `UnloadModelAsync(connection, model)` | – | Fjerner modellen fra hukommelsen. |
| `TranscribeAsync(connection, request)` | – | Én ytring som WAV (PCM16 mono, 16 kHz, andre samplerates omsamples). Silero VAD finder stykkerne med tale (ingen tale giver tom tekst), stykkerne får 0,4 s luft og slås sammen til højst 28 s, hvert afkodes for sig, `SherpaAsrText.Clean` klipper gentagelser ("betalelsen betalelsen …") og tekstning ("Danske tekster af …") væk, og teksterne sættes sammen. Sproget fra `SherpaAsr:Language` bruges, ikke fra kaldet, og `Instructions` bruges ikke. Mangler VAD'en, afkodes al lyd. |
| `PullModelAsync(connection, model)` | `GET <SherpaAsr:ModelDownloadUrl>` | Henter Silero VAD (første gang) og modellen som tar.bz2 til en arbejdsmappe (`.download-<guid>/`) med fremdrift (`downloading`, `extracting`, `success`), pakker den ud, sletter `test_wavs` og float32-filer, når int8 findes, og flytter mappen til `app_files/SpeechModels/<navn>/`. En gammel version slettes først. |
| `DeleteModelAsync(connection, model)` | – | Fjerner modellen fra hukommelsen og sletter mappen. |
| `ChatStreamAsync`, `EmbedAsync`, `SynthesizeAsync` | – | 501. |

## Faldgruber
- Navnet skal være som en fil i udgivelsen `asr-models` uden `.tar.bz2` og passe til `^[A-Za-z0-9][A-Za-z0-9._-]{2,100}$` uden `..`. Andre navne giver 400, så navnet aldrig kan pege uden for `app_files/SpeechModels/`. Findes navnet ikke hos sherpa-onnx, giver hentningen 404.
- sherpa-onnx 2.x har ikke længere espeak-ng indbygget, som Piper bruger. Bliv på 1.13.x (samme pakke som Piper).
- Whisper bruger altid et fast vindue på 30 s, så hvert stykke koster lige meget, også en kort ytring. På en svag processor er store Whisper-modeller for langsomme til en samtale (spiket, `spikes/asr/RAPPORT.md`).
- Hvert kald afkoder ét stykke ad gangen pr. model. En model, der er indlæst, bruger 0,6-2,3 GB RAM (spiket) og ingen VRAM, så den tæller ikke med i VRAM-budgettet.
- Navnet på en model, der er hentet fra en anden udgivelse end `asr-models`, skal stadig have filerne til en af typerne ovenfor, ellers afvises arkivet (502).
