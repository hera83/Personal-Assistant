# LiteLlm (service)

**Formål:** LiteLLM-proxyen som AI-adapter (`IAiServerAdapter`, `aiservers.md` regel 20). LiteLLM er en router foran andre servere og indlæser aldrig selv modeller. Samtale, værktøjer og embeddings går gennem det OpenAI-kompatible API under `/v1` (arvet fra `OpenAiCompatibleService`). Versionen og modellernes evner og kontekstvindue kommer fra LiteLLM's egne endpoints.
**Brug det når:** en AI-server af typen `LiteLlm` skal kaldes. Kald den altid gennem `AiAdapterFactory` med serverens forbindelse.
**Brug det ikke til:** at indlæse, fjerne, hente eller slette modeller. Det sker på serverne bag LiteLLM. LiteLLM's `/model/new` og `/model/delete` ændrer kun routingen og bruges ikke.
**Eksternt system og konfiguration:** LiteLLM (github.com/BerriAI/litellm, gennemgået ved v1.111.0). Ingen appsettings: adressen (serverens rod, fx `http://server:4000`), nøglen (master-nøglen eller en virtuel nøgle, `sk-…`, sendes som Bearer) og timeout kommer fra serveren i databasen. Mønster: adapter.

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `ProbeAsync(connection)` | `GET /health/liveliness`, `GET /openapi.json`, `GET /v1/models` (5 s) | Find automatisk: `/health/liveliness` er åben og svarer `"I'm alive!"`. Versionen kommer fra det åbne `/openapi.json` (`info.title` er `LiteLLM API`). `GET /health` kaldes aldrig, for den sender et rigtigt kald til hver model. |
| `GetInfoAsync(connection)` | `GET /health/readiness/details`, ellers `GET /health/readiness`, og `GET /v1/models` | Versionen (`litellm_version`) og antal modeller. `readiness/details` kræver nøglen og findes fra v1.84. Før det stod versionen i det åbne `readiness`. |
| `ListModelsAsync(connection)` | `GET /v1/models`, `GET /v1/model/info` | Modellerne, nøglen må bruge. Kontekstvinduet er `max_input_tokens`. Evner: `mode: embedding` → embedding, ellers completion med `supports_function_calling` → tools, `supports_vision` → vision, `supports_audio_input` → audio og `supports_reasoning` → thinking. Har en model flere deployments, bruges den første, der kender en værdi. |
| `ChatStreamAsync`, `EmbedAsync` | `POST /v1/chat/completions`, `POST /v1/embeddings` | Fra den generiske adapter. LiteLLM har ingen fælles måde at slå tænkning fra, så der sendes intet. |

## Faldgruber
- **Egne modeller** (fx Ollama eller vLLM bag LiteLLM) står ikke i LiteLLM's omkostningskort, så kontekstvinduet og evnerne er tomme, medmindre de står under `model_info` i LiteLLM's konfiguration (`max_input_tokens`, `supports_function_calling: true`). Ellers sættes evnerne i hånden ved aktivering.
- **En forkert nøgle uden database** giver 400 `no_db_connection` og ikke 401, for uden database virker kun master-nøglen. Adapteren melder det som en afvist nøgle (502). Virtuelle nøgler kræver LiteLLM med en Postgres-database.
- **Fejl midt i svaret** kommer som `data: {"error": …}` med `code` som tekst (fx `"500"`). Den generiske adapter læser koden som statuskode.
- **Server, der ikke kan nås** bag LiteLLM, giver 500 med "Connection error." i beskeden, ikke 502.
- `/openapi.json` kan være stort, så versionen kan mangle i Find automatisk på en langsom forbindelse. **Test forbindelse** henter den med nøglen.
- Kilder: docs.litellm.ai og kildekoden i `litellm/proxy/` (gennemgået 2026-11-25).
