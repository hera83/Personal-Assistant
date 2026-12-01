# Rapport: ASR-spike (step 28, punkt 1)

Målt 2026-12-01 kl. 17.00-19.25 (dansk tid). Rådata: `results/`. Alle målinger kan gentages med `README.md`. Spiket blev afsluttet på koordinatorens ønske, så to målinger er ikke kørt (se **Ikke målt**).

## Kort konklusion

- **Ingen model i sherpa-onnx er både bedre end Gemma og hurtig nok til en samtale på CPU.** Kun Whisper large-v3 slår Gemma på dansk (14,3 % mod 19,9 % på FLEURS, 9,4 % mod 10,9 % på Helle), men den er langsom.
- **Whisper opfinder tekst ved stilhed og støj: 10 af 10 støjklip hos alle tre Whisper-modeller, der blev testet.** Silero VAD fjerner det alt sammen (0 talestykker i alle 10 klip). VAD er derfor ikke valgfri i step 28.
- **Sproget kan låses til dansk i Whisper** (`Language = "da"`). Parakeet, Qwen3-ASR og Omnilingual har intet sprogvalg i sherpa-onnx 1.13.8.
- **Anbefaling, server med en almindelig CPU:** `sherpa-onnx-whisper-large-v3.tar.bz2` som standardmodel, med `sherpa-onnx-whisper-turbo.tar.bz2` som hurtigere valg.
- **Anbefaling, svag CPU som denne laptop:** `sherpa-onnx-nemo-parakeet-tdt-0.6b-v3-int8.tar.bz2`, eller lad Gemma/Ollama blive ved. Ingen Whisper-model er brugbar her.

## Testmiljø og metode

- **Maskine:** Windows 10, i7-6600U (2 kerner, 4 logiske, AVX2), `NumThreads = 2`. Pakken er `org.k2fsa.sherpa.onnx` 1.13.8, som `api` bruger til Piper.
- **Klip:** de første 40 FLEURS-klip (453,5 s lyd) og alle 10 Helle-sætninger (56,5 s). Det er de samme klip som Gemma-baselinen. Gemma-tallene er regnet om med denne spikes `WordErrorRate` og passer med tale-spiket: 19,9 % og 10,9 %.
- **WER:** samlet (alle fejl delt med alle referenceord), samme normalisering som tale-spiket (`text/WordErrorRate.cs` er en kopi).
- **Modeller:** alle er hentet fra udgivelsen `asr-models` (SHA-256 tjekket mod `checksum.txt`), pakket ud i hver sin tomme mappe og aldrig kørt. Hvor arkivet både har float32 og int8, er kun int8 brugt.
- **Tid:** ét koldt opvarmningskald, der ikke tæller med, derefter ét afkodningskald pr. klip. Tid er `CreateStream` til resultat.
- **Tiderne i hovedtabellen er pessimistiske.** Under målingerne kørte udpakning (bzip2), OneDrive-synkronisering af `.data/` (11 GB) og mine egne baggrundsjob samtidig. På de samme klip er det målt, hvor meget det betød: afkodning på en rolig maskine (kun spiket kørte) tog 1,8 gange længere under hovedmålingen for Parakeet, 2,4 gange for turbo og 1,4 gange for large-v3. Hovedtabellens tal er altså 1,4-2,4 gange for høje. Brug dem til at sammenligne modeller med hinanden og til at se, hvilke der slet ikke kan bruges på denne laptop, ikke som absolutte tider. Tider fra rolig maskine står i afsnittet **Hastighed**.
- **En server er ikke målt.** Der er ikke brugt SSH, og intet er installeret på serveren. Skøn for en server er markeret som skøn.

## Resultat pr. model

| Model (mappe i `.data/models/`) | Download | Disk (int8) | Indlæsning | WER FLEURS | WER Helle | Median / p90 FLEURS | Median RTF | RAM efter indlæsning / spids |
|---|---|---|---|---|---|---|---|---|
| **Gemma `gemma4:e4b-it-qat` via chat (baseline, GPU-server)** | – | – | – | **19,9 %** | **10,9 %** | 1,02 / 1,47 s | 0,10 | – |
| `whisper-small` | 639 MB | 375 MB | 3,5 s | 36,3 % | 28,9 % | 9,0 / 14,8 s | 0,83 | 0,6 / 1,3 GB |
| `whisper-medium` | 1 931 MB | 946 MB | 9,4 s | 22,5 % | 14,1 % | 21,6 / 36,4 s | 2,02 | 1,3 / 3,1 GB |
| `whisper-turbo` | 564 MB | 1 037 MB | 5,2 s | 24,0 % (22,9 % uden løkker) | 10,2 % | 24,9 / 37,2 s | 2,43 | 1,4 / 2,3 GB |
| **`whisper-large-v3`** | 1 068 MB | 1 776 MB | 29,5 s | **14,3 %** | **9,4 %** | 52,4 / 96,5 s | 5,25 | 2,2 / 4,6 GB |
| `parakeet-tdt-0.6b-v3-int8` (NeMo, 25 sprog) | 487 MB | 671 MB | 7,6 s | 28,5 % | 16,4 % | 2,8 / 5,5 s | 0,25 | 0,8 / 1,3 GB |
| `qwen3-asr-0.6b-int8` | 879 MB | 987 MB | 6,8 s | 63,5 % | 73,4 % | 6,2 / 12,9 s | 0,59 | 1,2 / 2,8 GB |
| `omnilingual-asr-300m-ctc-v2-int8` | 292 MB | 366 MB | 2,5 s | 39,3 % | 35,2 % | 4,1 / 6,5 s | 0,34 | 0,5 / 1,0 GB |

Svartiderne på Helles 10 korte sætninger (median / p90): Gemma 0,74 / 0,86 s (GPU), Parakeet 1,5 / 2,3 s, small 6,7 / 9,5 s, medium 12,7 / 15,0 s, turbo 15,7 / 19,6 s, large-v3 24,7 / 26,2 s. RTF er svartid delt med lydens længde.

Download er arkivets størrelse i udgivelsen. Disk er de udpakkede int8-filer. Whisper small har også float32-filer i arkivet (og medium formentlig også), som ikke er pakket ud. RAM er procesens spids (working set) efter indlæsning og efter alle kald, målt med `NumThreads = 2`.

### Hvad tallene siger

- **Whisper large-v3** har 28 % færre fejl end Gemma på FLEURS og 14 % færre på Helle. Den løber ikke i løkker (0 af 50 klip). Den er den eneste, der slår Gemma på begge sæt.
- **Whisper turbo** er på højde med Gemma på Helle (10,2 % mod 10,9 %), men dårligere på FLEURS (24,0 % mod 19,9 %). Det er dårligere end udgivne tal for turbo (ca. 12,5 % på FLEURS i Open Danish ASR Leaderboard). Mulige årsager er int8-udgaven i sherpa-onnx og grådig afkodning, men det er ikke undersøgt.
- **Løkker:** turbo gentog det samme ord, til den løb tør for tokens, i 2 af 40 FLEURS-klip ("betalelsen betalelsen ...", "fjernefjerne ..."). Med en simpel gentagelsesvagt (`rescore`) falder turbos FLEURS-WER fra 24,0 % til 22,9 %. Det skete også med turbo ved 3 s stilhed om en ytring (se Støjtest). Large-v3, medium og small løb ikke i løkker på tale, men medium løb i en løkke på 10 s stilhed.
- **Parakeet** er hurtig og opfinder ikke tekst, men er dårligere end Gemma (28,5 % og 16,4 %). Typiske fejl er danske egennavne og sammensatte ord.
- **Qwen3-ASR 0.6B** understøtter dansk på papiret, men sherpa-onnx 1.13.8 har ingen sprogindstilling til den. Den skriver svensk til danske klip ("Finner man ett fantastiskt resmål för seiler ...", "Således är det ofte kunden ..."): 32 af de 50 svar indeholder svenske ord eller tegn (ä, ö, och, är ...). Den er ubrugelig til dansk.
- **Omnilingual 300M** (CTC) er for dårlig (39 % og 35 %).
- **Whisper small** er for dårlig (36 % og 29 %).

## Hastighed

Whisper i sherpa-onnx afkoder altid et fast 30 s-vindue: encoderen koster det samme for en ytring på 3 s som på 25 s. Dertil kommer decoderen, der koster pr. token. Det passer med målingerne: store dele af tiden er fast.

Afkodning på en rolig maskine (kun spiket kørte), `NumThreads = 2`:

| Model | Fast pris pr. kald (støjklip på 3-5 s, 1-10 tokens), median | FLEURS-klip på 5-11 s, gennemsnit pr. klip | RTF |
|---|---|---|---|
| `parakeet-tdt-0.6b-v3-int8` | 0,9 s | 1,4 s (4 klip) | 0,18 |
| `whisper-turbo` | 8,1 s | 9,9 s (4 klip) | 1,2 |
| `whisper-medium` | 8,3 s | – | – |
| `whisper-large-v3` | 14,9 s | 37,6 s (3 klip) | 4,8 |

Groft afledt: encoderen koster ca. 7-8 s for både turbo og large-v3 (de har samme encoder), og decoderen koster ca. 0,1-0,2 s pr. token i turbo (4 lag) og ca. 0,7-1,2 s pr. token i large-v3 (32 lag). Derfor er large-v3 3-4 gange langsommere end turbo, selv om encoderen er den samme.

**Er det hurtigt nok til en samtale på CPU?**

- **På denne laptop: kun Parakeet** (ca. 1-3 s pr. ytring). Whisper tager 10 s (turbo) til 40 s (large-v3) pr. ytring og kan ikke bruges i en samtale.
- **På en server er det ikke målt.** Skøn (ikke målt): en almindelig server med 4-8 hurtige kerner er 3-5 gange hurtigere end denne laptop, hvilket giver ca. 2-4 s for turbo og ca. 8-12 s for large-v3 pr. almindelig ytring. Turbo kan altså være brugbar i en samtale, large-v3 er det næppe, men fint til møder og dokumenter, hvor der ikke ventes på svaret. Skønnet skal afprøves på serverens CPU (step 29).
- Hastigheden vokser næsten ikke med længden af lyd op til 30 s, så en hel mødeoptagelse i bidder på 25-28 s er billigere pr. sekund lyd end korte ytringer.

## Støjtest og VAD

Ti lydstykker uden tale (`.data/noise/`, laves af `makenoise`, fast seed): stilhed (digital nul) 3 s og 10 s, svag hvid støj (-50 og -40 dBFS), svag brum og brum (50 Hz med overtoner, -40 og -30 dBFS), hvid støj løftet til -20 dBFS, lyserød og brun støj (-20 dBFS) og seks klik i svag støj. Sproget var låst til dansk (`Language = "da"`).

| Model | Klip med tekst, direkte | Klip med tekst efter Silero VAD | Hvad den finder på |
|---|---|---|---|
| `parakeet-tdt-0.6b-v3-int8` | 0 af 10 | 0 af 10 | Intet. |
| `whisper-turbo` | **10 af 10** | 0 af 10 | "Danske tekster af Nicolai Winther" (2), "Hvis du har hø Hvis du har hø", "Hæææææææ..." (2), "Hvad er det?" (2), "Hælp." (2), "Sådan." |
| `whisper-medium` | **10 af 10** | 0 af 10 | "[Tekstet af Amara.org]" (5), "(Skibet)" (2), "(Skål)", "(Tekstet af borgernes borgere)" og på 10 s stilhed en løkke: "- Hvad er det, du har? - Jeg har en kæmpe. - Hvad er det, du har? ..." (31,6 s) |
| `whisper-large-v3` | **10 af 10** | 0 af 10 | "Danske tekster af Nicolai Winther" i alle 10 klip |

- **VAD'en (Silero, `silero_vad.onnx`) fandt 0 talestykker i alle 10 klip**, også ved støj på -20 dBFS og brum. Med VAD før modellen bliver alle hallucinationerne til "ingen besked", og modellen kaldes slet ikke (spare 8-15 s pr. støjklip for Whisper).
- Transducer-modellen (Parakeet) hallucinerer ikke på støj. Den er konstrueret anderledes end Whisper (ingen sprogmodel-decoder, der kan finde på tekst).
- **Med autodetektion (sprog tomt) finder Whisper på engelsk** i stedet for dansk: turbo giver "Thank you.", "you", "so" og "So"; large-v3 giver "you", "I'm going to make a new one.", "I'm going to take a walk in the park.", "Kansai, Japan" og "Teksting av Nicolai Winther" (norsk). Det er den fransk/tysk-adfærd, der er set før. Autodetektion bør ikke bruges.

### Tale med stilhed og støj om sig

Fire FLEURS-klip (tre for large-v3) med 3 s stilhed eller 3 s hvid støj (-50 dBFS) før og efter. WER direkte mod efter VAD (stykkerne slået sammen til højst 28 s, 0,2 s ekstra lyd på hver side):

| Model | Ren, direkte | Ren, VAD | Stilhed om, direkte | Stilhed om, VAD | Støj om, direkte | Støj om, VAD |
|---|---|---|---|---|---|---|
| `parakeet-tdt-0.6b-v3-int8` (4 klip) | 29,7 % | 28,1 % | 28,1 % | 26,6 % | 45,3 % | 25,0 % |
| `whisper-turbo` (4 klip) | 23,4 % | 23,4 % | **96,9 %** | 18,8 % | 18,7 % | 20,3 % |
| `whisper-large-v3` (3 klip, 47 ord) | 8,5 % | 10,6 % | 8,5 % | 14,9 % | 8,5 % | 12,8 % |

- Turbo gik i en løkke i ét klip med stilhed om ("nogle af nogle af nogle af ..."). VAD'en løste det. Parakeet blev meget bedre med støj om sig (45,3 % til 25,0 %).
- **Large-v3 blev lidt dårligere efter VAD** (1-3 flere fejl i 47 ord). Stikprøven er lille (3 klip), men det tyder på, at 0,2 s ekstra lyd er for lidt, og at VAD'en klipper ordenes start og slutning. Brug mere luft (ca. 0,3-0,5 s) i step 28 og mål igen.
- VAD-indstillinger i spiket: tærskel 0,5, mindst 0,5 s stilhed mellem stykker, mindst 0,25 s tale, højst 28 s, vindue 512 ved 16 kHz.
- Små stykker koster ikke mindre i Whisper (fast vindue), så stykkerne bør slås sammen til bidder på op til 28 s (`Vad.Merge`), i stedet for at afkode hvert stykke for sig.

## Sprogvalget

- **Whisper:** `OfflineWhisperModelConfig.Language = "da"` virker. Ingen af Whisper-svarene på de 50 klip indeholder engelske eller svenske ord (stikprøve med ordlister). Uden låsning (tomt sprog) gætter modellen på støj og stilhed som engelsk, norsk eller japansk (se ovenfor). Sproget skal altid låses.
- **Parakeet, Qwen3-ASR og Omnilingual:** ingen sprogindstilling i sherpa-onnx 1.13.8. Parakeet v3 dækker 25 europæiske sprog og gætter selv. På de 50 danske klip kom der dansk tekst (1 svar med svensk-lignende tegn), men det er ikke garanteret. Qwen3-ASR gætter forkert (svensk i 32 af 50 svar).
- **Ikke målt:** den planlagte sammenligning af 5 FLEURS-klip med `"da"` og autodetektion på tale (kommandoen `lang`, inkl. Whispers sprogidentifikation) er skrevet, men ikke kørt. Autodetektion er kun målt på støjklip.

## Finjusterede danske modeller (hviske, roest)

Kilderne er Hugging Face-modelkort og Open Danish ASR Leaderboard (RyeAI, WER i %, FLEURS dansk). Hugging Face afviste direkte opslag (429), så modelkortene er læst via en spejling. Intet er hentet eller konverteret, og Python har hverken torch eller transformers installeret.

| Model | Arkitektur og størrelse | FLEURS-WER (leaderboard) | Licens | Kan bruges i sherpa-onnx? |
|---|---|---|---|---|
| `openai/whisper-large-v3` (til sammenligning) | Whisper, 1,54 mia. | 12,4 | MIT | Ja, som `whisper-large-v3` (målt her: 14,3 %) |
| `CoRal-project/roest-v3-whisper-1.5b` | Whisper-large-v3 finjusteret, 1,54 mia. | **9,5** | Tilpasset OpenRAIL-M: kommerciel brug tilladt, men forbud mod bl.a. talesyntese og biometrisk identifikation | **Ja, efter konvertering** (se nedenfor) |
| `syvai/hviske-v2` | Whisper-large-v3 finjusteret | ikke i uddraget | OpenRAIL | Ja, efter konvertering |
| `syvai/hviske-v3-conversation` | Whisper-large-v3 finjusteret, 1,54 mia. | 13,5 | Låst repo (kræver accept) | Ja, efter konvertering |
| `syvai/hviske-v6` | Whisper-turbo-encoder (RoPE-tilpasset) og Qwen3-0.6B som decoder, 1,24 mia. | **7,7** | CC BY-NC 4.0 (ikke kommerciel) | **Nej.** Ikke en Whisper-arkitektur, så sherpa-onnx' Whisper-eksport passer ikke |
| `syvai/hviske-v5-tiny` | 263 mio., "cohere_asr"-arkitektur, destilleret | 11,0 | CC BY-NC 4.0 | Uafprøvet. Har egne ONNX-filer (fp32-encoder 678 MB, int8-decoder 94 MB), men eksporteret til transformers.js. sherpa-onnx har `OfflineCohereTranscribeModelConfig`, men om filerne passer til den, er ikke undersøgt. Det er et spor, ikke et svar |
| `syvai/hviske-v5`, `v5.3` | 2,07 mia., encoder-decoder | 9,5-9,8 | CC BY-NC 4.0 | Nej (ikke Whisper) |
| `CoRal-project/roest-v3-wav2vec2-315m` | wav2vec2 XLS-R CTC, 315 mio. | 14,1 | Tilpasset OpenRAIL-M | Nej. sherpa-onnx 1.13.8 har ingen konfiguration til et almindeligt Hugging Face-wav2vec2-CTC |

**Udgivelsen `asr-models` indeholder ingen dansk finjusteret model.** Distil-Whisper-udgaverne (`distil-large-v3` m.fl.) er kun til engelsk.

### Hvad kræver det at bruge en Whisper-finjustering (roest-v3-whisper-1.5b, hviske-v2, hviske-v3-conversation)?

1. Modellen har samme arkitektur som large-v3 (1,54 mia. parametre), så det udkomne format er det samme: `<navn>-encoder.int8.onnx`, `<navn>-decoder.int8.onnx` og `<navn>-tokens.txt`. Adapteren i step 28 indlæser den uden kodeændring, hvis den kaldes som en Whisper-model.
2. **Konvertering:** sherpa-onnx' `scripts/whisper/export-onnx.py` tager kun modeller i OpenAI-Whisper-formatet. Hugging Face-finjusteringerne er i transformers-format, så de skal først omskrives til OpenAI-formatet (nøgler omdøbes). Scriptet skal rettes, så `load_model` læser den lokale fil (det kender kun faste navne og faste filnavne), og `--model large-v3` skal bruges, så der bruges 128 mel-bånd.
3. **Krav:** Python med `torch`, `openai-whisper`, `onnx`, `onnxruntime` (og `kaldi-native-fbank` til test), skønsmæssigt 16 GB RAM og 15-20 GB disk (ikke målt). Eksporten giver store `.weights`-filer og laver int8 med `quantize_dynamic`. Resultatet er ca. 1,8 GB, som large-v3.
4. **Hastigheden bliver den samme som large-v3** (samme arkitektur), altså langsom på CPU. Gevinsten er færre fejl: leaderboardet har 9,5 mod 12,4 på FLEURS og på CoRal-samtaler 19,6 mod 48,6. Hallucination og løkker forsvinder ikke af sig selv, så VAD og gentagelsesvagt skal stadig bruges.
5. **Licens:** tjek hver models licens. `hviske-v6` og `hviske-v5*` er CC BY-NC 4.0 (ikke kommerciel). Roest bruger en tilpasset OpenRAIL-M med forbud mod talesyntese og biometrisk identifikation.
6. Intet af dette er prøvet. Det er en vej med usikkerhed (konverteringen af en finjustering er ikke dokumenteret af sherpa-onnx). Den bør kun tages, hvis large-v3 ikke er god nok i praksis. `roest-v3-whisper-1.5b` er første kandidat.

## Anbefaling

### Server med en almindelig CPU (standardmodel)

**`sherpa-onnx-whisper-large-v3.tar.bz2`** i udgivelsen `asr-models` (https://github.com/k2-fsa/sherpa-onnx/releases/tag/asr-models), SHA-256 `2d0e134b3b5fc4a0533baf24a0c9d473b629aa47f030af0a165a05f461df7a03`.

| | |
|---|---|
| Download | 1 068 MB |
| Plads på disk | 1,78 GB (int8: `large-v3-encoder.int8.onnx` 767 MB, `large-v3-decoder.int8.onnx` 1 008 MB, `large-v3-tokens.txt`) |
| RAM | 2,2 GB efter indlæsning, op til 4,6 GB under afkodning. Regn med mindst 6 GB til containeren |
| Indlæsning | 29 s fra disk (på laptoppen) |
| WER | 14,3 % FLEURS, 9,4 % Helle (Gemma: 19,9 % og 10,9 %) |
| Svartid (skøn, ikke målt på en server) | ca. 8-12 s pr. almindelig ytring, ca. 40 s på denne laptop |

Begrundelse: det er den eneste model, der er bedre end Gemma, og den løber ikke i løkker. Hastigheden er prisen. **Regel for step 29:** måler serveren mere end ca. 8 s til en ytring på 5 s, og skal modellen bruges i en løbende samtale, så skift standarden til `sherpa-onnx-whisper-turbo.tar.bz2` (564 MB download, 1,04 GB på disk, 1,4 GB RAM efter indlæsning og 2,3 GB i spids, skøn 2-4 s på en server). Turbo giver ikke bedre dansk end Gemma, men får hallucinationer, sprog og VRAM under kontrol. Large-v3 er stadig det rigtige valg til møder og dokumenter. Adapteren bør kunne vælge model pr. rolle.

### Svag CPU som denne laptop

**`sherpa-onnx-nemo-parakeet-tdt-0.6b-v3-int8.tar.bz2`** (SHA-256 `1495e91b59d7fc53ddca91f3431758ec99f8fa253fdb0e1e851be0f72b14b0f9`).

| | |
|---|---|
| Download | 487 MB |
| Plads på disk | 671 MB (`encoder.int8.onnx`, `decoder.int8.onnx`, `joiner.int8.onnx`, `tokens.txt`) |
| RAM | 0,8 GB efter indlæsning, 1,3 GB i spids |
| WER | 28,5 % FLEURS, 16,4 % Helle (dårligere end Gemma) |
| Svartid | 0,9-2,8 s pr. ytring på laptoppen (RTF 0,18-0,27) |

Den er den eneste model, der er hurtig nok, og den opfinder ikke tekst på støj. Til gengæld er den dårligere end Gemma, kan ikke låses til dansk og er svagere på danske egennavne. Hvis laptoppen eller serveren har en GPU med plads, er Gemma via Ollama stadig mere præcis end Parakeet. Brug Whisper small eller medium aldrig: small er for dårlig, og medium er langsommere end turbo uden at være bedre.

### Det skal være med i step 28, uanset model

1. **Silero VAD før modellen** (`silero_vad.onnx`, 644 KB, SHA-256 `9e2449e1087496d8d4caba907f23e0bd3f78d91fa552479bb9c23ac09cbb1fd6`): ingen talestykker betyder ingen besked og intet modelkald. Giv 0,3-0,5 s luft om stykkerne og slå dem sammen til bidder på højst 28 s.
2. **Sproget låst til dansk** for Whisper. Aldrig autodetektion.
3. **Gentagelsesvagt** på Whisper-svar (løkker af samme ord eller stavelse). En simpel regel (`Rescore.CollapseLoops`) fjerner de løkker, der er set.
4. **Filter for kendte hallucinationer** som sikkerhedsnet: "Danske tekster af Nicolai Winther", "Tekstet af Amara.org", "Teksting av ...".
5. **Højst 30 s pr. kald** (Whisper). Længere lyd deles ved pauser.
6. **Én model indlæst ad gangen**, 6 GB RAM og mindst 3 GB i `app_files/` til large-v3. `NumThreads` sættes efter serverens kerner (spiket brugte 2).
7. Pakken skal blive på sherpa-onnx 1.13.x (2.x må ikke bruges).

## Ikke målt

- **Ekstra tidsmåling på 5 klip** (`timing`) og sammenligning af 2 mod 4 tråde: ikke kørt. Kommandoen er skrevet. Rolig-maskine-tallene i afsnittet Hastighed kommer i stedet fra støjtestens afkodninger.
- **Sprogtest på tale** (`lang`, 5 klip med `"da"` og autodetektion samt Whispers sprogidentifikation): ikke kørt. Kun autodetektion på støj er målt.
- **Støjtest med large-v3 og tale med stilhed om:** den sidste kørsel blev færdig (3 klip), men kørslen med de øvrige modeller sluttede med en fejl efter selve målingerne (et argument blev læst som modelnavn, rettet bagefter). CSV-filerne i `results/asr-noise-*.csv` er komplette. Oversigts-JSON'erne for støjkørslerne blev ikke skrevet.
- **Støjtest på `whisper-small`, Qwen3-ASR og Omnilingual:** ikke kørt (kun de fire bedste og Parakeet).
- **Rigtige optagelser** fra brugerens mikrofon og mødeoptagelsen (`spikes/tale/.data/clips/meeting/`): ikke brugt. FLEURS er oplæst Wikipedia-tekst, og Helle er syntetisk tale, så tallene siger mindre om støjende hverdagsoptagelser.
- **Server-CPU:** ingen af hastighederne er målt på serveren.

## Filer

- `results/asr-baseline-gemma*.csv/json`: Gemma regnet om på de samme klip.
- `results/asr-measure-<model>-<tid>.csv/json`: pr. klip og samlet pr. model (WER, tid, RTF, indlæsning, RAM).
- `results/asr-noise-*.csv`: støjtest og tale med stilhed/støj om (`asr-noise-auto-*.csv` er med autodetektion).
- `results/asr-rescore.json`: WER med og uden løkker.
- Støjklippene: `.data/noise/` (genereres af `makenoise`). Modeller og downloads: `.data/` (11,5 GB, gitignored, men inde i OneDrive. Slet `.data/downloads/` (5,6 GB) og evt. hele `.data/`, når målingerne ikke skal bruges igen).
