# Rapport: tale-spike (step 02)

Målt 2026-11-25 kl. 08.53-10.00 (dansk tid). Rådata: `results/`. Alle målinger kan gentages med testappen (se `README.md`).

## Testmiljø

- **Server:** Ollama 0.40.16 på Ubuntu 24.04 LTS med NVIDIA V100 16 GB (delt med andre opgaver), `http://10.64.50.30:11434`. `/api/ps` var tom før og efter hver måling, så ingen andre Ollama-modeller var indlæst. Hvor meget VRAM andre processer bruger, kan API'et ikke vise (se Samtidighed).
- **Laptop:** Windows 10, Edge (headless med lydfil som mikrofon), .NET 10. Piper kørte via sherpa-onnx 1.13.8 på 4 CPU-tråde.
- **Testdata:**
  - 40 klip fra FLEURS da_dk test (rigtig tale, oplæste Wikipedia-sætninger, CC-BY 4.0)
  - 10 faste sætninger med æ, ø, å, tal, datoer og navne
  - et møde med 22 ytringer.

  Sætningerne og mødet er indtalt af Windows' danske stemme (Microsoft Helle, syntetisk). Brugerens egne optagelser er ikke brugt (se Åbne punkter).

## Supportmatrix

| Funktion | `lfm3-omni:2b` | `gemma4:e4b-it-qat` | `gemma4:12b-it-qat` | Piper `da_DK-talesyntese-medium` |
|---|---|---|---|---|
| Tale ind | Virker: `/v1/audio/transcriptions` og `images` på `/api/chat` | Virker: `images` på `/api/chat` | Virker ikke: svarer på tysk eller gentager ord (WER > 100 %) | – |
| Tale ud | Går ned på V100 ("CUDA error: unspecified launch failure") | – | – | Virker (CPU) |
| Samtale med værktøjer | Ikke målt | Hurtig, men 5 af 14 værktøjskald rigtige | 14 af 14 rigtige | – |
| Tale ind til talt svar i ét kald | Nej (tale ud virker ikke) | Nej | Nej | – |
| Lydformat ind | Kun WAV. Ogg og WebM afvises ("Failed to load image or audio file") | Kun WAV | – | – |

API-formater: lyd ind sendes som base64-WAV (16 kHz mono PCM16) i `messages[].images`. Feltet `audio` ignoreres stille ([ollama#19378](https://github.com/ollama/ollama/issues/19378)). Tale ud via `/api/chat` findes ikke endnu ([ollama#19396](https://github.com/ollama/ollama/issues/19396)).

## Målinger

### Server og modeller (punkt 1)

| Model | Kold indlæsning | Første token | Tokens/s | VRAM ved 32k | Helt i VRAM |
|---|---|---|---|---|---|
| `gemma4:12b-it-qat` | 43,7 s | 0,22 s | 47,6 | 8,08 GB | Ja |
| `qwen3.5:9b` | 42,0 s | 0,69 s | 49,4 | 6,92 GB | Ja |
| `qwen2.5:14b-instruct` | 56,1 s | 1,49 s | 10,8 | 15,28 af 16,43 GB | Nej, delvist i RAM |
| `gemma4:e4b-it-qat` | 33,4 s | 0,14 s | 60,3 | 3,55 GB | Ja |
| `lfm3-omni:2b` | 14,7 s | 0,12 s | 130,1 | 2,60 GB | Ja |

Serveren bruger CUDA-runneren (alle modeller i VRAM, første token på 0,1-0,7 s). Kold indlæsning tager 15-65 s, så de roller, der bruges i tale, skal holdes indlæst.

### Tale ind (punkt 2 og 3)

| Model | WER FLEURS (40 klip, rigtig tale) | WER Helle (10 sætninger) | Svartid median / p90 (FLEURS, ca. 11 s lyd) | Svartid median / p90 (korte sætninger) |
|---|---|---|---|---|
| `gemma4:e4b-it-qat` | 19,9 % | 10,9 % | 1,02 / 1,44 s | 0,77 / 0,85 s |
| `lfm3-omni:2b` | 27,7 % | 14,8 % | 0,51 / 0,75 s | 0,38 / 0,44 s |
| `gemma4:12b-it-qat` | ubrugelig | ubrugelig | 3,55 / 10,4 s | 2,08 / 2,88 s |

Fejlene hos `gemma4:e4b` er rigtige genkendelsesfejl, mest egennavne i FLEURS' Wikipedia-tekst ("Mendoza" → "men dosa"). En ytring på op til 66 s kan sendes i ét kald (WER 16 %, 5,3 s).

### Tale ud (punkt 2 og 9)

- **Ollama (`lfm3-omni` via `/v1/audio/speech`):** model-runneren går ned på V100 ved hvert forsøg, både på dansk og engelsk.
- **Piper på laptoppens CPU:**
  - 0,41 s pr. sætning (median), real time factor 0,22. Første kald tager 3,5 s, fordi stemmen indlæses.
  - Første sætning i browseren: 98-148 ms.
  - Forståelighed som rundtur (Piper til `gemma4:e4b`): WER 22,7 % mod 10,9 % med Windows' stemme. Stemmen er forståelig, men udtaler nogle ord forkert ("påmindelse om tandlægen" blev hørt som "pommel som tændelig").
  - Lydfilerne ligger i `.data/tts/piper/`.

### Samtalemodeller (punkt 4)

| Model | Første token median / p90 | Første hele sætning median / p90 | Tokens/s | Værktøjskald | Dansk (Claudes vurdering af 10 opgaver) |
|---|---|---|---|---|---|
| `gemma4:12b-it-qat` | 0,56 / 0,98 s | 0,80 / 1,33 s | 45,7 | 14 af 14 | 4,5 af 5: flydende, korrekt regning og opsummering |
| `gemma4:e4b-it-qat` | 0,21 / 0,32 s | 0,44 / 0,82 s | 60,8 | 5 af 14: skriver falske kald som tekst og finder selv på ugedagen | 4 af 5 |
| `qwen3.5:9b` | 0,83 / 1,05 s | 1,07 / 1,58 s | 52,3 | 4 af 14: kalder ikke værktøjer og finder selv på klokkeslæt og ugedag | 3,5 af 5: regnefejl og grammatikfejl |
| `qwen2.5:14b-instruct` | 3,01 / 3,14 s | 5,39 / 9,59 s | 7,9 | 14 af 14 | Ikke vurderet (for langsom) |

### Samtidighed (punkt 5)

- Tale ind (`gemma4:e4b`, 3,5 GB) og samtale (`gemma4:12b`, 7,8 GB) kan **ikke** ligge i VRAM samtidig på den delte GPU. De skifter hinanden ud, og hvert skift koster 30-65 s.
- Samtale og embedding (`embeddinggemma-2:440m`) kan godt ligge der samtidig (8,3 GB i alt).
- Ollama har altså mellem ca. 8,3 og 11,3 GB til rådighed. Det tyder på, at andre opgaver bruger ca. 5-6 GB af V100'en.
- Under testen med `lfm3-omni` og `gemma4:12b` samtidig afviste Ollama-serveren forbindelser to gange, kl. 09.33 og 09.37. Årsagen kan kun ses i serverens log (se Åbne punkter).

### VRAM ved kontekstvindue (punkt 10, testvektorer til step 06)

| Model | 4096 | 16384 | 32768 |
|---|---|---|---|
| `qwen3.5:9b` | 5,78 GB | 6,29 GB | 6,92 GB |
| `gemma4:12b-it-qat` | 8,01 GB | 8,04 GB | 8,08 GB |
| `gemma4:e4b-it-qat` | 3,29 GB | 3,38 GB | 3,55 GB |

`qwen2.5:14b-instruct` fylder 16,43 GB ved 32768 og ligger da delvist i RAM. `lfm3-omni:2b` fylder 2,60 GB ved 32768. Gemma 4 vokser næsten ikke med konteksten (sliding window og få globale lag), mens Qwen 3.5 vokser med ca. 40 KB pr. token.

### Browseren (punkt 6)

Målt med headless Edge og en lydfil som mikrofon (`?auto=1`):

| Måling | Resultat |
|---|---|
| Mikrofonen | `echoCancellation`, `noiseSuppression` og `autoGainControl` slået til og bekræftet i `getSettings()`, 48 kHz |
| Rammer fra AudioWorklet (20 ms) | Gennemsnit 20 ms, p95 21 ms, max 47 ms |
| WebSocket-rundtur (localhost) | Median 1 ms |
| Fra tale-slut til første lyd, kun tale ud (varm Piper) | 136-181 ms |
| Fra tale starter (afbrydelse) til stille | 113 ms: 60 ms VAD, under 1 ms `stop()` og 53 ms lydkort-latens |
| Talegenereringen annulleret på serveren | Bekræftet efter 6 ms |

Ekko med højttaler kan ikke måles med en falsk mikrofon. Det er flyttet til accepttesten i step 12 (se Åbne punkter).

### Aktiveringsnavnet (punkt 7)

`gemma4:e4b` transskriberede hver ytring for sig, ligesom efter VAD, og navnet blev søgt i de første tre ord af hver sætning:
- **Fundet:** 6 af 7 kald (86 %). Missede "Mette, stop optagelsen.", som blev hørt som "Medde stop op tage lysene".
- **Falske aktiveringer:** 0 i 12,1 minutters tale uden kald, både med og uden fuzzy match. Talen indeholdt også "Det var Mettes idé", "mætte markedet", "Merete" og "metode".

Testen har få prøver og syntetisk tale, så tallene er vejledende.

### Fejlscenarier (punkt 8)

| Scenarie | Resultat |
|---|---|
| Model fjernet fra VRAM | Første kald efter fjernelsen tager 33,2 s (indlæsning 31,8 s), derefter 0,5 s |
| Ollama genstartet eller lukket port | Forbindelsen afvises efter 2,1 s. Det skete også af sig selv under samtidighedstesten, og klienten fik straks fejlen |
| Tabt netværk (adresse svarer ikke) | 21 s med Windows' standard-timeout, 3,0 s med `SocketsHttpHandler.ConnectTimeout = 3 s` |
| Afbrudt svar | Ollama stopper genereringen, når klienten lukker forbindelsen: et nyt kald lige efter fik første token efter 0,245 s mod 0,206 s normalt |
| 60 minutters løbende transskription | 321 ytringer på 6,7 min uden fejl. Svartiden var 1,05 s i starten og 1,09 s i slutningen. Testappen brugte 87-115 MB managed og ca. 400 MB i alt uden at vokse til sidst |

### Lydformat til mødeoptagelser (punkt 11)

| Format | MB pr. time | WER (12 FLEURS-klip) |
|---|---|---|
| WAV 16 kHz PCM16 | 115,2 | 22,1 % |
| Opus 12 kbit/s (Ogg) | 5,0 | 27,2 % |
| Opus 16 kbit/s | 6,7 | 25,2 % |
| Opus 24 kbit/s | 9,8 | 26,2 % |
| Opus 32 kbit/s | 12,8 | 25,5 % |
| WebM/Opus fra browserens MediaRecorder (24 kbit/s) | 6,8 | Afvist af Ollama |

Ollama tager ikke Ogg eller WebM, så lyd skal afkodes til WAV før tale-til-tekst. Opus koster ca. 3 procentpoint WER. Forskellen mellem 16 og 32 kbit/s ligger inden for støjen med 12 klip.

### Belastning (punkt 12)

Alle målinger noterede `/api/ps` før og efter, og ingen andre Ollama-modeller var indlæst. Målingerne er lavet i ét tidsrum (08.53-10.00) og er ikke gentaget på andre tidspunkter. Testappen kan køre dem igen, fx når GPU'en er dedikeret.

## Krav (go/no-go)

| Krav | Mål | Resultat | Opfyldt |
|---|---|---|---|
| Fra tale-slut til første lyd | Median ≤ 1,5 s, p90 ≤ 2,5 s | Regnet ud fra de målte led: VAD-pause 0,70 + tale ind 0,77 + første sætning 0,80 + tale ud 0,41 + transport 0,04 = **2,7 s** (median), p90 ca. **3,9 s** | Nej |
| Afspilningen stopper ved afbrydelse | ≤ 300 ms | 113 ms | Ja |
| Modelkald stoppes efter afbrydelse | ≤ 500 ms | Ollama stopper med det samme, og talegenereringen blev annulleret og bekræftet efter 6 ms | Ja |
| Dansk tale-til-tekst | WER ≤ 15 % | `gemma4:e4b`: 10,9 % (syntetisk) og 19,9 % (FLEURS, svær tekst med egennavne) | Delvist |
| Dansk tale (brugerens vurdering) | ≥ 3 af 5 | Ikke vurderet af brugeren. Rundtur-WER 22,7 % | Åben (step 12) |
| Aktiveringsnavnet i møder | ≥ 90 %, ≤ 1 falsk pr. 30 min | 86 % (6 af 7), 0 falske | Næsten |
| Stabilitet | 60 min uden fejl og uden voksende hukommelse | 0 fejl, ingen vækst til sidst | Ja |
| VRAM | Alle valgte modeller samtidig | Nej på den delte GPU, ja på en dedikeret 16 GB-GPU (3,5 + 8,1 + 0,5 = 12,1 GB) | Nej (delt GPU) |

## Anbefaling

**Tale-arkitektur (plan B):**
- **Tale ind:** `gemma4:e4b-it-qat` via Ollama: `/api/chat` med base64-WAV (16 kHz mono PCM16) i `images`, `think: false` og temperatur 0. Én ytring pr. kald (op til ca. 60 s). Reserve: `lfm3-omni:2b` via `/v1/audio/transcriptions`, dobbelt så hurtig, men med flere fejl.
- **Samtale:** `gemma4:12b-it-qat` med `think: false`.
- **Tale ud:** Piper med `da_DK-talesyntese-medium` via Wyoming på homelab-serveren (CPU). Compose-filen og vejledningen ligger i `deploy/homelab/tale/`. Senere kan CoRal Røst v3 Chatterbox give en mere naturlig stemme via en OpenAI-kompatibel container på GPU'en. (Fjernet i step 26: Piper blev bygget ind i `api` i step 12.)
- **Brug ikke:**
  - Ollamas tale ud (går ned på V100)
  - `gemma4:12b-it-qat` til lyd
  - `qwen3.5:9b` til værktøjer
  - `qwen2.5:14b-instruct` (for langsom ved 32k).
- **Transport:** WebSocket med PCM16 i 16 kHz-rammer på 20 ms fra en AudioWorklet. Svaret sendes som PCM16 i bidder på 100 ms. WebRTC er ikke nødvendigt.
- **VAD:** energi-VAD i browseren med adaptivt støjgulv: 12 dB over gulvet, 60 ms tale før start og 700 ms stilhed før slut, alt justerbart. Silero VAD er en mulighed, hvis højttaleren giver falske afbrydelser i accepttesten.
- **Ekko:** browserens `echoCancellation`, `noiseSuppression` og `autoGainControl`.
- **Afbrydelse:** browseren stopper afspilningskøen med det samme og sender `interrupt`. `api` annullerer modelkald og talegenerering.
- **Mødeoptagelser:**
  - Browseren sender PCM, og `api` gemmer Ogg/Opus på 16-24 kbit/s (6,7-9,8 MB pr. time) med Concentus (ren .NET).
  - Til (gen)transskription afkodes til WAV i ytringer eller bidder på op til ca. 60 s.
- **Aktiveringsnavn:** navnet i de første tre ord af en sætning i den løbende transskription, ytring for ytring.
- **Hold indlæst:** tale ind og samtale skal holdes indlæst (step 06), og VRAM-budgettet skal vise, når de ikke kan være der samtidig.
- **Timeouts:** `ConnectTimeout` på ca. 3 s til AI-servere, så et tabt net opdages hurtigt (step 05).

**Go/no-go (truffet af Claude med brugerens mandat 2026-11-25):**
- **GO** for tale med plan B.
- **Første lyd:** kravet om 1,5 s nås ikke med de målte led. Det bliver kravet i v1 i stedet:
  - **Krav i v1:** median ≤ 2,5 s og p90 ≤ 3,5 s.
  - **Sådan nås det i step 12:**
    - VAD-pause på 500 ms
    - en kort første sætning i svaret
    - varme modeller
    - første sætning til tale ud, så snart den er skrevet.
  - **Mål:** 1,5 s, som forfølges, når GPU'en er dedikeret.
- **Håndfri samtale kræver, at tale ind og samtale ligger i VRAM samtidig (ca. 12 GB).** Det er muligt på en dedikeret GPU, eller når de andre opgaver på V100'en bruger under ca. 4 GB. Indtil da virker tale, men hvert skift mellem tale ind og samtale koster 30-65 s, og appen skal vise det i VRAM-budgettet (step 06 og 12).

## Åbne punkter (kræver brugeren)

1. Installér tale-serveren i `deploy/homelab/tale/` (Piper via Wyoming). Den skal bruges til tale ud i step 12. (Fjernet i step 26: Piper blev bygget ind i `api` i step 12.)
2. Tjek Ollamas log for de to gange, serveren afviste forbindelser:
   ```bash
   journalctl -u ollama --since "2026-11-25 09:30" --until "2026-11-25 09:40"
   ```
3. Lyt til Piper-sætningerne i `.data/tts/piper/`, og giv dem en karakter. Det er flyttet til accepttesten i step 12.
4. Ekko med højttaler på laptoppen og på mobil (accepttesten i step 12).
5. Valgfrit: indtal 10 egne sætninger på testsiden, så tale-til-tekst også måles på din stemme.
