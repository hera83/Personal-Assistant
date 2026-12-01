# LmStudio (service)

**Formål:** LM Studio som AI-adapter (`IAiServerAdapter`, `aiservers.md` regel 20): samtale, værktøjer og embeddings over det OpenAI-kompatible API under `/v1` (arvet fra `OpenAiCompatibleService`) og modellerne, indlæsning med kontekstvindue, fjernelse og download over LM Studio's REST API v1 (`/api/v1`).
**Brug det når:** en AI-server af typen `LmStudio` skal kaldes. Kald den altid gennem `AiAdapterFactory` med serverens forbindelse.
**Brug det ikke til:** at slette modeller. LM Studio har intet API til det.
**Eksternt system og konfiguration:** LM Studio 0.4 eller nyere (appen eller den hovedløse `llmster`), gennemgået ved 0.4.28. Ingen appsettings: adressen (serverens rod, fx `http://server:1234`), evt. API-token (Bearer, slås til under **Developer** → **Server Settings** → **Require Authentication**) og timeout kommer fra serveren i databasen. Mønster: adapter.

## Opsætning
- Start serveren på netværket: `lms server start --bind 0.0.0.0` (standard er kun `127.0.0.1`), eller slå **Serve on Local Network** til.
- Et API-token har formatet `sk-lm-…:…` og skrives i feltet **API-nøgle** på serveren i appen.

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `ProbeAsync(connection)` | `GET /lmstudio-greeting`, `GET /api/v1/models` (5 s) | Find automatisk: `{"lmstudio": true}`, eller 401 med koden `invalid_api_key` fra LM Studio, når serveren kræver et token. Adressen gemmes uden `/v1`. |
| `GetInfoAsync(connection)` | `GET /api/v1/models` | Antal modeller. LM Studio oplyser ikke sin version. Uden REST API v1 (før 0.4) bruges kun det OpenAI-kompatible API (`Note`). |
| `ListModelsAsync(connection)` | `GET /api/v1/models` | Modellerne med størrelse, parametre, kvantisering, arkitektur, maksimal kontekst og evner: `llm` giver tekst og værktøjer (LM Studio kan kalde værktøjer med alle modeller), `vision` billeder, `reasoning` tænkning, og `embedding` embeddings. |
| `ListLoadedModelsAsync(connection)` | `GET /api/v1/models` | De indlæste instanser med deres kontekstvindue. VRAM oplyses ikke. |
| `LoadModelAsync(connection, request)` | `POST /api/v1/models/load` | Indlæser med kontekstvinduet. Er modellen indlæst med et andet, fjernes den først. Kun `model` og `context_length` sendes, fordi LM Studio afviser ukendte felter. |
| `UnloadModelAsync(connection, model)` | `POST /api/v1/models/unload` | Fjerner alle modellens instanser. |
| `PullModelAsync(connection, model)` | `POST /api/v1/models/download`, `GET /api/v1/models/download/status/{job_id}` | Henter fra LM Studio's katalog (fx `ibm/granite-4-micro`) eller et link til Hugging Face og melder fremdriften. LM Studio har intet API til at stoppe en download, så en annullering stopper kun operationen i appen. |
| `ChatStreamAsync`, `EmbedAsync` | `POST /v1/chat/completions`, `POST /v1/embeddings` | Sørger først for, at modellen er indlæst med rollens kontekstvindue (MLX-modeller bruger altid deres eget). Tænkning slås fra med `reasoning_effort: "none"`. |

## Faldgruber
- LM Studio svarer 200 med `{"error": "Unexpected endpoint or method. …"}` på ukendte stier. Find automatisk og `GetInfoAsync` ser derfor altid på body'en.
- Med kun én model indlæst ignorerer LM Studio modelnavnet i samtalen. Adapteren indlæser rollens model først, så den rigtige model altid bruges.
- Kontekstvinduet kan ikke sættes pr. kald. Skiftes det, indlæses modellen igen.
- Fejl efter starten af et streamet svar kommer som `event: error` med status 200 og bliver til 502 med LM Studio's besked.
- `reasoning_effort: "none"` virker kun for modeller, hvis skabelon bruger det (LM Studio 0.4.8 og nyere).
- Kilder: lmstudio.ai/docs/developer (REST API v1, OpenAI-kompatibelt API og authentication), lmstudio-js og lmstudio-bug-tracker (gennemgået 2026-11-25). Svarene i testene er fra dokumentationen (`api.Tests/Fixtures/LmStudio/`).
