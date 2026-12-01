# Tgi (service)

**Formål:** Hugging Face Text Generation Inference som AI-adapter (`IAiServerAdapter`, `aiservers.md` regel 20): samtale og værktøjer over Messages API'et under `/v1` (arvet fra `OpenAiCompatibleService`), versionen og kontekstvinduet fra `/info`.
**Brug det når:** en AI-server af typen `Tgi` skal kaldes. Kald den altid gennem `AiAdapterFactory` med serverens forbindelse.
**Brug det ikke til:** embeddings (brug TEI) eller til at skifte model.
**Eksternt system og konfiguration:** TGI (github.com/huggingface/text-generation-inference, sidste version 3.3.7). Projektet er i vedligeholdelsestilstand og blev arkiveret i marts 2026, og V100 står ikke på listen over understøttede GPU'er. Ingen appsettings: adressen (serverens rod, fx `http://server:8080` med Docker), evt. API-nøgle (Bearer, `--api-key`) og timeout kommer fra serveren i databasen. Mønster: adapter.

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `ProbeAsync(connection)` | `GET /info` (åben, 5 s) | Find automatisk: `router` er `text-generation-router`. |
| `GetInfoAsync(connection)` | `GET /info` | Versionen. 3.3.6 og 3.3.7 melder begge `3.3.6-dev0`. |
| `ListModelsAsync`, `ListLoadedModelsAsync` | `GET /info` | Den ene model med kontekstvinduet fra opstarten (`max_total_tokens`). Modellen er altid indlæst. |
| `ChatStreamAsync` | `POST /v1/chat/completions` | Fra den generiske adapter. Værktøjskald streames i stykker med id `"0"` og uden `finish_reason`. |
| `EmbedAsync` og modeladministration | – | Ikke muligt: `TgiException` med 501. |

## Faldgruber
- En afvist nøgle giver 401 uden body.
- Fejl midt i strømmen kommer som `data: {"error": {…, "http_status_code": 422}}` og bliver til 422.
- Modelnavnet i samtalen bruges som LoRA-adapter. Et ukendt navn giver basismodellen.
- Kilder: TGI's dokumentation, OpenAPI og kildekode ved v3.3.7 (gennemgået 2026-11-25). OpenAPI-dokumentet ligger i `swagger.json` (hentet fra huggingface.github.io/text-generation-inference/openapi.json, der står version 3.3.6-dev0 i filen). Svaret i testene er sammensat fra OpenAPI-eksemplerne (`api.Tests/Fixtures/Tgi/`).
