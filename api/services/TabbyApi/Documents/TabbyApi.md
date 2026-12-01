# TabbyApi (service)

**Formål:** TabbyAPI (ExLlamaV3) som AI-adapter (`IAiServerAdapter`, `aiservers.md` regel 20): samtale, værktøjer og embeddings over det OpenAI-kompatible API under `/v1` (arvet fra `OpenAiCompatibleService`), modellerne i `model_dir`, indlæsning med kontekstvindue, fjernelse og download fra Hugging Face.
**Brug det når:** en AI-server af typen `TabbyApi` skal kaldes. Kald den altid gennem `AiAdapterFactory` med serverens forbindelse.
**Brug det ikke til:** at slette modeller. TabbyAPI har intet API til det.
**Eksternt system og konfiguration:** TabbyAPI (github.com/theroyallab/tabbyAPI, løbende udgivelse uden versioner, gennemgået ved commit 49e2d30 fra 2026-11-24). Om ExLlamaV3 kører på en V100, er ikke afklaret. Ingen appsettings: adressen (serverens rod, fx `http://server:5000`), nøglen og timeout kommer fra serveren i databasen. Skriv **admin-nøglen** fra `api_tokens.yml` i feltet **API-nøgle**: den sendes som Bearer og virker på alle endpoints. Mønster: adapter.

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `ProbeAsync(connection)` | `GET /.well-known/serviceinfo`, `GET /v1/status`, `GET /v1/models` (5 s) | Find automatisk: `software.name` er `TabbyAPI`. |
| `GetInfoAsync(connection)` | `GET /v1/status`, `GET /v1/auth/permission`, `GET /v1/models` | Versionen er backendens (fx `exllamav3 1.6.7`). Med en API-nøgle i stedet for admin-nøglen kan modeller ikke indlæses, fjernes eller hentes, og kun den indlæste model vises. |
| `ListModelsAsync(connection)` | `GET /v1/models` | Modellerne (stien i `model_dir`) med det indlæste kontekstvindue eller modellens maksimum (`n_ctx_train`) og størrelsen på den indlæste. Evnerne vælges i hånden. |
| `ListLoadedModelsAsync(connection)` | `GET /v1/models` | Den indlæste model med kontekstvinduet. VRAM oplyses ikke. |
| `LoadModelAsync(connection, request)` | `POST /v1/model/unload`, `POST /v1/model/load` | Indlæser med kontekstvinduet (`max_seq_len`) og venter på strømmen af fremdrift. En anden model fjernes først. |
| `UnloadModelAsync(connection, model)` | `POST /v1/model/unload` | Kun når modellen er indlæst. |
| `PullModelAsync(connection, model)` | `POST /v1/download` | Fra Hugging Face: `owner/repo` eller `owner/repo:branch` (fx `turboderp/Qwen2.5-VL-7B-Instruct-exl3:4.0bpw`). Kaldet blokerer i op til 6 timer uden fremdrift. Annulleres operationen, afbrydes kaldet, og TabbyAPI sletter filerne. |
| `ChatStreamAsync`, `EmbedAsync` | `POST /v1/chat/completions`, `POST /v1/embeddings` | Samtalen sørger først for, at rollens model er indlæst med rollens kontekstvindue. Embeddings kræver en separat embeddings-model i TabbyAPI. |

## Faldgruber
- TabbyAPI har én model indlæst ad gangen. Bruger to roller hver sin model på samme server, indlæses de på skift.
- Fejl under indlæsningen kommer som events med status 200 og bliver til 502.
- Med Kobold-API'et slået til svarer `/api/extra/version` som KoboldCpp. KoboldCpp-adapteren tjekker derfor `/.well-known/serviceinfo`.
- Kilder: TabbyAPI's dokumentation og kildekode (gennemgået 2026-11-25). Svarene i testene er sammensat fra kilden (`api.Tests/Fixtures/TabbyApi/`).
