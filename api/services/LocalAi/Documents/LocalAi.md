# LocalAi (service)

**Formål:** LocalAI som AI-adapter (`IAiServerAdapter`, `aiservers.md` regel 20): samtale, værktøjer og embeddings over det OpenAI-kompatible API under `/v1` (arvet fra `OpenAiCompatibleService`), versionen, modellerne med evner og kontekstvindue, de indlæste modeller, indlæsning, fjernelse, download og sletning.
**Brug det når:** en AI-server af typen `LocalAi` skal kaldes. Kald den altid gennem `AiAdapterFactory` med serverens forbindelse.
**Brug det ikke til:** at sætte kontekstvinduet. Det står i modellens konfiguration i LocalAI (`context_size`).
**Eksternt system og konfiguration:** LocalAI (github.com/mudler/LocalAI, gennemgået ved v5.0.1). Ingen appsettings: adressen (serverens rod, fx `http://server:8080`), evt. API-nøgle (Bearer, `--api-keys` eller `LOCALAI_API_KEY`) og timeout kommer fra serveren i databasen. Mønster: adapter.

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `ProbeAsync(connection)` | `GET /.well-known/localai.json`, `GET /v1/models/capabilities` (5 s) | Find automatisk: dokumentet er altid åbent (LocalAI 4.2 og nyere). |
| `GetInfoAsync(connection)` | `GET /.well-known/localai.json` (før 4.2: `/version`), `GET /v1/models/capabilities` | Versionen (fx `v5.0.1` uden commit). Før 4.6 kan modeller ikke indlæses på forhånd, og en ukendt version giver kun det OpenAI-kompatible API. |
| `ListModelsAsync(connection)` | `GET /v1/models/capabilities` | Evnerne (`chat`, `embeddings`, `tools`, `thinking`, billeder og lyd ind) og kontekstvinduet (`context_size`). |
| `ListLoadedModelsAsync(connection)` | `GET /system`, `GET /v1/models/capabilities` | De indlæste modeller. VRAM (`size_vram`) kun med Linux DRM, ikke med NVIDIA's egen driver. |
| `LoadModelAsync(connection, request)` | `POST /backend/load` | Venter, til modellen er indlæst (LocalAI 4.6 og nyere). |
| `UnloadModelAsync(connection, model)` | `POST /backend/shutdown` | 404 betyder, at modellen ikke er indlæst. |
| `PullModelAsync(connection, model)` | `POST /models/apply` eller `POST /models/import-uri`, `GET /models/jobs/{uuid}` | Fra galleriet (fx `localai@bert-embeddings`) eller en adresse med `://` (fx `huggingface://owner/repo`). Fremdriften fra jobbet. |
| `DeleteModelAsync(connection, model)` | `POST /models/delete/{name}`, `GET /models/jobs/{uuid}` | Fjerner modellen fra VRAM og sletter konfiguration og filer. Venter på jobbet. |

## Faldgruber
- LocalAI efterligner Ollamas API (`/api/version` svarer `0.9.0`). Ollama-adapteren tjekker derfor også `GET /`.
- `tools` vises måske først, efter at modellen har været indlæst én gang.
- Tankerne kommer i `delta.reasoning` og bruges ikke.
- Kilder: localai.io og kildekoden ved v5.0.1 (gennemgået 2026-11-25). Svarene i testene er fra dokumentationen og sammensat fra kilden (`api.Tests/Fixtures/LocalAi/`).
