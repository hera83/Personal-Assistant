# Piper (service)

**Formål:** tekst til tale bygget ind i api: **Indbygget tale (Piper)** som AI-adapter (`IAiServerAdapter`, `aiservers.md`) med sherpa-onnx og Pipers stemmer. Stemmerne er servertypens modeller og hentes, aktiveres og slettes som andre modeller.
**Brug det når:** rollen **Tale ud** skal lave tale, eller en stemme skal hentes, indlæses eller slettes. Kald den altid gennem `AiAdapterFactory` med serverens forbindelse (som her er tom).
**Brug det ikke til:** tale til tekst (det er rollen **Tale ind**, fx Ollama) eller samtale og embeddings (giver 501).
**Eksternt system og konfiguration:** intet eksternt system ud over downloaden af stemmer fra sherpa-onnx' udgivelser på GitHub (`Piper:VoiceDownloadUrl`, https med `{voice}`, standard `https://github.com/k2-fsa/sherpa-onnx/releases/download/tts-models/vits-piper-{voice}.tar.bz2`), `Piper:Threads` (CPU-tråde pr. stemme, standard 4) og `Piper:MaxDownloadBytes` (standard 300 MB). Ingen adresse og ingen nøgle (`RequiresAddress = false`). Pakkerne `org.k2fsa.sherpa.onnx` 1.13.8 og `SharpZipLib`. Mønster: adapter, bygget ind.

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `ProbeAsync(connection)` | – | Altid `null`: en indbygget server findes ikke på en adresse. |
| `GetInfoAsync(connection)` | – | Versionen af sherpa-onnx og antallet af stemmer i `app_files/Voices/`. |
| `ListModelsAsync(connection)` | – | Stemmerne på disken med størrelse, evnen `speech` og kvaliteten (`x_low`, `low`, `medium` eller `high`) som kvantisering. |
| `GetModelDetailsAsync(connection, model)` | – | Evnen `speech`, størrelse og ingen kontekstlængde. 404, hvis stemmen ikke findes. |
| `ListLoadedModelsAsync(connection)` | – | Stemmerne, der er indlæst i hukommelsen. |
| `LoadModelAsync(connection, request)` | – | Indlæser stemmen i hukommelsen (opvarmning). |
| `UnloadModelAsync(connection, model)` | – | Fjerner stemmen fra hukommelsen. |
| `SynthesizeAsync(connection, request)` | – | Tale som PCM16 mono i stemmens hastighed (22050 Hz for `medium`). Højst 2000 tegn. `Speed` 0,5-2,0 (1 er normal) og evt. `Speaker` for stemmer med flere talere. |
| `PullModelAsync(connection, model)` | `GET <Piper:VoiceDownloadUrl>` | Henter stemmen som tar.bz2 til en arbejdsmappe (`.download-<guid>/`) med fremdrift (`downloading`, `extracting`, `success`), pakker den ud og flytter mappen med `.onnx`, `tokens.txt` og `espeak-ng-data/` til `app_files/Voices/<stemme>/`. En gammel version slettes først. |
| `DeleteModelAsync(connection, model)` | – | Fjerner stemmen fra hukommelsen og sletter mappen (og en evt. kopi, se Faldgruber). |
| `ChatStreamAsync`, `EmbedAsync`, `TranscribeAsync` | – | 501. |

## Faldgruber
- Stemmens navn skal passe til `^[a-z]{2,3}_[A-Z]{2}-[a-z0-9_]{1,40}-(x_low|low|medium|high)$` (fx `da_DK-talesyntese-medium`). Andre navne giver 400, så navnet aldrig kan pege uden for `app_files/Voices/`.
- sherpa-onnx 2.x har ikke længere espeak-ng indbygget, som Piper bruger til udtalen. Bliv på 1.13.x, til der er en løsning (tale-spiket, step 02).
- espeak-ng kan ikke åbne stier med mellemrum eller andre tegn end ASCII på Windows. Så kopieres stemmen til `%LOCALAPPDATA%/personlig-assistent/voices/<stemme>/` (ellers `%TEMP%`) og bruges derfra. I Docker sker det ikke.
- Pakken har runtimes til alle platforme. Docker-imaget publiceres med `-r linux-x64` (step 26), så kun Linux-delen kommer med.
- En stemme bruger CPU, ikke VRAM, og tæller ikke med i VRAM-budgettet.
- 404 fra downloaden betyder, at stemmen ikke findes i sherpa-onnx' udgivelser. Det bliver til `PiperException` med 404 og navnet.
