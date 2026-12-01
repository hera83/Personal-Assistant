# KoboldCpp (service)

**Formål:** KoboldCpp som AI-adapter (`IAiServerAdapter`, `aiservers.md` regel 20): samtale, værktøjer og embeddings over det OpenAI-kompatible API under `/v1` (arvet fra `OpenAiCompatibleService`), versionen og kontekstvinduet fra KoboldCpp's egne endpoints.
**Brug det når:** en AI-server af typen `KoboldCpp` skal kaldes. Kald den altid gennem `AiAdapterFactory` med serverens forbindelse.
**Brug det ikke til:** at skifte eller hente modeller. Modellen vælges, når KoboldCpp startes.
**Eksternt system og konfiguration:** KoboldCpp (github.com/LostRuins/koboldcpp, gennemgået ved 1.125.1). Ingen appsettings: adressen (serverens rod, fx `http://server:5001`), evt. adgangskode (`--password`, sendes som Bearer) og timeout kommer fra serveren i databasen. Mønster: adapter.

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `ProbeAsync(connection)` | `GET /.well-known/serviceinfo`, `GET /v1/models` (5 s) | Find automatisk: `software.name` er `KoboldCpp`. |
| `GetInfoAsync(connection)` | `GET /api/extra/version`, `GET /v1/models` | Versionen og antal modeller. |
| `ListModelsAsync`, `ListLoadedModelsAsync` | `GET /v1/models`, `GET /api/extra/true_max_context_length` | Modellen (`koboldcpp/<navn>`) med det indlæste kontekstvindue. Den kan samtale og kalde værktøjer. Størrelsen oplyses ikke. |
| `ChatStreamAsync`, `EmbedAsync` | `POST /v1/chat/completions`, `POST /v1/embeddings` | Fra den generiske adapter. Tænkning slås fra med `chat_template_kwargs: {"enable_thinking": false}`. Embeddings kræver `--embeddingsmodel`. |

## Faldgruber
- KoboldCpp efterligner llama.cpp (`/props`) og Ollama (`/api/version`). Adapterne for de typer tjekker derfor Server-headeren og svaret på `/`.
- Værktøjskald holdes tilbage, til svaret er færdigt, og kommer så samlet.
- Kilder: KoboldCpp's wiki, API-dokumentation og kildekode (gennemgået 2026-11-25).
