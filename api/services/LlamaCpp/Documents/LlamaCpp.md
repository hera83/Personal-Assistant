# LlamaCpp (service)

**Formål:** llama.cpp's `llama-server` som AI-adapter (`IAiServerAdapter`, `aiservers.md` regel 20): samtale, værktøjer og embeddings over det OpenAI-kompatible API under `/v1` (arvet fra `OpenAiCompatibleService`), versionen og tilstanden fra `/props`, modeller med kontekst, størrelse og kvantisering fra `/v1/models` og i routertilstand indlæsning, fjernelse, download og sletning.
**Brug det når:** en AI-server af typen `LlamaCpp` skal kaldes. Kald den altid gennem `AiAdapterFactory` med serverens forbindelse, og spørg `adapter.CapabilitiesFor(server.DetectedCapabilities)` om, hvad den enkelte server kan.
**Brug det ikke til:** andre servere bygget på llama.cpp med eget API (KoboldCpp, llama-swap). llamafile svarer som llama-server og genkendes som denne type.
**Eksternt system og konfiguration:** `llama-server` fra github.com/ggml-org/llama.cpp (stabil v1.0.0 og builds `bNNNNN`). Ingen appsettings: adressen (serverens rod, fx `http://server:9931`, før build b11521 port 8080), evt. API-nøgle (Bearer, `--api-key`) og timeout kommer fra serveren i databasen. Mønster: adapter.

## To tilstande
| Tilstand | Start | Det, appen kan (`GetInfoAsync`) |
|---|---|---|
| Én model | `llama-server -m model.gguf -c 32768` | Modeller, indlæste modeller, samtale, værktøjer, embeddings og version. Modellen og kontekstvinduet er faste fra opstarten. |
| Router | `llama-server --models-dir /models` eller `--models-preset presets.ini` | Desuden indlæsning og fjernelse fra VRAM og, når modellerne har feltet `can_remove`, download fra Hugging Face og sletning af modeller i cachen. Kontekstvinduet pr. model sættes i preset-filen. |

En version, der ikke har formatet `bNNNNN-hash`, kendes ikke, og så bruges kun det OpenAI-kompatible API. Builds før b7180 havde ikke `--jinja` som standard, så de får ingen værktøjer.

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `ProbeAsync(connection)` | `GET /health` (åben), `GET /props`, `GET /v1/models` (5 s) | Find automatisk: headeren `Server: llama.cpp` på `/health`. Uden nøgle foreslås typen uden version og antal modeller. Adressen gemmes uden `/v1`. |
| `GetInfoAsync(connection)` | `GET /props`, `GET /v1/models` | Versionen (`build_info`), antal modeller og det, serveren kan (`Capabilities` og `Note`). |
| `ListModelsAsync(connection)` | `GET /v1/models` | Navn, størrelse (`meta.size`), parametre, kvantisering (`meta.ftype`) og kontekst: den indlæste (`meta.n_ctx`), ellers `context_length` (routertilstand). Evnerne oplyses ikke og vælges i hånden. |
| `ListLoadedModelsAsync(connection)` | `GET /v1/models` | Den indlæste model (én model) eller modellerne med status `loaded` (router). VRAM kun i routertilstand med `--models-memory-margin` (`memory.effective`). |
| `LoadModelAsync(connection, request)` | `POST /models/load` og `GET /v1/models` | Router: indlæser og venter, til status er `loaded` (højst serverens timeout). Kontekstvinduet kan ikke sendes med. |
| `UnloadModelAsync(connection, model)` | `POST /models/unload` | Router. En model, der ikke kører, er ikke en fejl. |
| `PullModelAsync(connection, model)` | `POST /models` og `GET /v1/models` | Router: henter fra Hugging Face (fx `ggml-org/gemma-3-4b-it-GGUF:Q4_K_M`) og melder fremdriften fra modellens status. Annulleres operationen, sættes overførslen på pause (`/models/unload`), og modellen står som `incomplete`. |
| `DeleteModelAsync(connection, model)` | `DELETE /models?model=` | Router: kun modeller i cachen, ikke modeller fra preset-filen eller mappen. |
| `ChatStreamAsync`, `EmbedAsync` | `POST /v1/chat/completions`, `POST /v1/embeddings` | Fra den generiske adapter. Tænkning slås fra med `chat_template_kwargs: {"enable_thinking": false}`. `timings` i det sidste stykke giver svartiden (`EvalSeconds`). |

## Faldgruber
- `/v1/models` og `/props` kræver nøglen fra build b10519. Kun `/health` er åben.
- Med én model ignoreres `model` i samtalen. I routertilstand vælger den modellen og indlæser den automatisk, hvis den ikke er indlæst (`--models-autoload`).
- `meta.size` er kun vægtene. VRAM med KV-cache kendes kun med `--models-memory-margin`, så Test modeller kan ikke kalibrere VRAM uden det.
- Embeddings kræver en instans startet med `--embeddings`, og den kan ikke bruges til samtale. Ellers svarer serveren 501.
- Mens modellen indlæses, svarer alle endpoints 503 "Loading model".
- Kilder: `tools/server/README.md` og serverens kildekode i github.com/ggml-org/llama.cpp (gennemgået 2026-11-25). Svarene i testene er sammensat derfra (`api.Tests/Fixtures/LlamaCpp/`).
