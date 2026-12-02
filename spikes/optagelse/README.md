# Optagelses-spike (step 30 og 32)

Et lille konsolprojekt, der måler, hvad der gør en mødeoptagelse dårligere for en talegenkender: **Opus-kodekken**, der gemmer optagelsen, og **browserens støjdæmpning**, der behandler lyden, før den sendes (step 30, `RAPPORT.md`). Step 32 måler også **opdelingen af lyden i ytringer** (kandidaterne ligger i `Segmenters.cs`, testmaterialet i `Scenarios.cs`, og resultatet står i `RAPPORT-opdeling.md`). Rådata ligger i `results/`.

Projektet ligger uden for `PersonalAssistant.slnx` og har ingen reference til `api` eller `web`. De stabile hjælpere er med som **kildefiler** (`<Compile Include=… Link=…>` i `optagelse.csproj`), så målingen bruger den rigtige kode: Silero VAD og rensning af teksten fra `api/services/SherpaAsr/`, opdelingen i ytringer (`MeetingSegmenter`), lydstyrke-jævningen (`PcmAudioHelper.Normalize`), og fra `asr`-spiket WAV-læseren og WER-beregningen. Browser-målingen bruger den rigtige `web/wwwroot/js/capture-worklet.js`.

Opus-kodningen (`Codec.Encode`) er skrevet med de samme kald som `OggOpusRecorder` i `api` og parametre for tilstand og bitrate. Den blev kontrolleret mod `OggOpusRecorder` i step 30 (samme bytes og samme afkodede lyd for tilstanden VOIP og 24 kbit/s), og kontrollen er derefter fjernet, så spiket ikke knækker, når recorderen ændres.

## Krav

- .NET 10 SDK og Edge (Playwright bruger den installerede Edge, `Channel = "msedge"`).
- Modellerne i `spikes/asr/.data/models/` (`parakeet-tdt-0.6b-v3-int8` og `whisper-turbo`) og `spikes/asr/.data/downloads/silero_vad.onnx`. Se `spikes/asr/README.md` for, hvordan de hentes.
- Testklippene fra tale-spiket: `spikes/tale/.data/clips/fleurs/` (60 klip med rigtig dansk tale og facit). De ligger ikke i git.

## Kør

Fra løsningens rod:

```bash
dotnet build spikes/optagelse
dotnet run --project spikes/optagelse -- codec parakeet-tdt-0.6b-v3-int8 --clips 40
dotnet run --project spikes/optagelse -- browser whisper-turbo --clips 20
dotnet run --project spikes/optagelse -- segments --files 1
dotnet run --project spikes/optagelse -- oracle whisper-turbo --rooms stoej,langt-vaek,ren
bash spikes/optagelse/scripts/run-all.sh      # alle målingerne efter hinanden, fremdrift i .data/*.log

# Step 32: opdeling af lyden i ytringer
dotnet run --project spikes/optagelse -- floor                                 # diagnose: gulvet mod det sande støjniveau og dækningen klip for klip
dotnet run --project spikes/optagelse -- list                                  # kandidaternes navne
dotnet run --project spikes/optagelse -- opdeling --candidates baseline,s-     # dækning, falske ytringer, forsinkelse og belastning (uden genkender)
dotnet run --project spikes/optagelse -- opdeling-wer parakeet-tdt-0.6b-v3-int8 --candidates baseline,facit,s-t0.35-p0.5-ag --tracks moede-1-20 --rooms stoej
dotnet run --project spikes/optagelse -- opdeling --set holdout --candidates baseline,s-t0.35-p0.7-agm   # klip 41-60: kun til den sidste måling
```

Rækken af målinger i step 32 står i `scripts/`: `opdeling.sh` (alle kandidater, uden genkender), `finalister.sh`, `wer-parakeet.sh`, `wer-turbo.sh`, `udeholdt.sh` og `udeholdt2.sh` (de to udeholdte målinger), `pause.sh` og `endelig.sh` (den valgte kandidat) og `stoejdaempning.sh` (step 34: støjdæmpning fra og til med den rigtige opdeling fra `api`, `--source browser-fra` og `browser-til`). Resultaterne og fortolkningen står i `RAPPORT-opdeling.md`.

| Kommando | Valg | Skriver |
|---|---|---|
| `codec [model]` | `--clips 40`, `--variants wav,voip-24,…`, `--rooms ren,stoej,langt-vaek`, `--threads 2`, `--tag t` | `results/codec-<model>-<tid>.csv` og `.json` |
| `browser [model]` | `--clips 20`, `--rooms ren,stoej,staerk-stoej,langt-vaek`, `--threads 2`, `--reuse 1` | `results/browser-<model>-<tid>.csv` og `.json`, optagelserne i `.data/browser/` |
| `segments` | `--clips 20`, `--rooms ren,stoej,staerk-stoej,langt-vaek`, `--files 1` (måler også optagelserne fra `browser`) | `results/segments-<tid>.csv`: hvor stor en del af talen, der kommer med i en ytring, og hvor meget af starten og slutningen af klippene der klippes af (uden genkender, så den er hurtig) |
| `oracle [model]` | `--clips 20`, `--rooms …`, `--threads 2` | `results/oracle-<model>-<tid>.csv`: de samme støjede spor skrevet ned med opdelingen fra `api`, med klippenes rigtige grænser (facit) og med Silero VAD på hele sporet |

| `floor` | `--rooms …`, `--clip-room stoej`, `--clip-candidates baseline,s-t0.50-p0.5` | `results/floor-<tid>.csv` og `results/floor-klip-<rum>-<tid>.csv`: det gulv, `MeetingSegmenter` regner ud, mod det sande støjniveau, og dækningen klip for klip mod klippets signal/støj-forhold |
| `opdeling` | `--set tuning\|holdout`, `--candidates baseline,e-,e2-,s-,h-` (navne eller forstavelser, `all`), `--rooms …`, `--noise 1`, `--parallel 1` | `results/opdeling-<sæt>-<tid>.csv` (pr. spor og rum), `opdeling-stoej-…csv` (støjspor) og `opdeling-oversigt-…csv` (porte) |
| `opdeling-wer [model]` | `--candidates baseline,facit,api-silero,…`, `--set`, `--tracks moede-1-20,…`, `--rooms …`, `--source direkte\|browser-fra\|browser-til`, `--threads 2`, `--tag` | `results/opdeling-wer-<tag>-<model>-<tid>.csv`: ordfejl pr. opdeling (`facit` er klippenes rigtige grænser med 0,2 s luft) |

`--reuse 1` skriver optagelserne fra en tidligere kørsel ned med en anden model i stedet for at optage igen. Optagelserne i Edge kører i realtid (ca. 3 minutter pr. rum), og den falske mikrofon må ikke forstyrres af andet tungt arbejde på maskinen.

## Sådan måles det

- **Klip:** de første 40 (kodek) eller 20 (browser) FLEURS-klip i `manifest.json`: rigtig dansk tale, læst op tæt på en mikrofon. Browser-målingen sætter dem efter hinanden med 1 s pause og 1,5 s stilhed først.
- **Rum** (`Rooms.cs`, simulerede): **ren** (klippet som det er), **stoej** (lyserød støj 20 dB under talen, et almindeligt kontor), **staerk-stoej** (10 dB, hårdt, kun i browser-målingen) og **langt-vaek** (talen dæmpet til −35 dBFS ved spidsen og støj 15 dB under den, som en deltager i den anden ende af et bord). Signal/støj regnes ud fra de stykker, hvor der tales. Støjen har samme seed hver gang.
- **Kodek-målingen** sender hvert klip gennem PCM16 i 16 kHz → Ogg/Opus → afkodning (som **Transskribér igen**) → lydstyrke-jævning (som `api`) → Silero VAD og genkender. Ukomprimeret lyd (`wav`) er facit.
- **Browser-målingen** afspiller hele optagelsen gennem Edges falske mikrofon og optager med `capture-worklet.js` (lavpasfilter på 7 kHz og nedsampling til 16 kHz), med `echoCancellation: true`, `autoGainControl: false` og støjdæmpning fra og til. Optagelsen deles i ytringer (`MeetingSegmenter`) og skrives ned som under et møde. Til sammenligning skrives den samme lyd ned uden browseren.
- **Step 32, testmaterialet** (`Scenarios.cs`): **tæt** (som step 30: klip med 1 s pause), **møde** (tilfældige pauser på 0,3-6 s, tre stilheder på 20-40 s, to talere med 12 dB forskel, en ventilator, der slår til midtvejs, og klap, tastaturklik og bump i pauserne) og **støjspor** uden tale (lyserød støj 20 og 10 dB, brum, klik og mumlen) til at tælle falske ytringer. Klip 1-40 tunes på, og klip 41-60 er aldrig brugt til andet end den sidste måling.
- **WER** regnes som i de andre spikes (samlet: alle fejl delt med alle referenceord). Forskellen til ukomprimeret lyd regnes parvist over klippene med et 95 %-konfidensinterval. Forskelle inden for intervallet tæller som lige gode.
- **Maskinen** er en gammel 2-kerners laptop. Tiderne er ikke målt her (kun fejlprocenter og størrelser).
