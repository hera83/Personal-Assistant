# LlamaSwap (service)

**Formål:** llama-swap som AI-adapter (`IAiServerAdapter`, `aiservers.md` regel 20). llama-swap er en proxy, der starter og stopper modellernes servere (typisk llama-server) ud fra feltet `model`. Samtale, værktøjer og embeddings går gennem det OpenAI-kompatible API under `/v1` (arvet fra `OpenAiCompatibleService`). Versionen, modellernes evner, de indlæste modeller, opvarmning og fjernelse fra VRAM kommer fra llama-swap's egne endpoints.
**Brug det når:** en AI-server af typen `LlamaSwap` skal kaldes. Kald den altid gennem `AiAdapterFactory` med serverens forbindelse.
**Brug det ikke til:** at hente eller slette modeller eller at ændre kontekstvinduet. Modellerne og deres kontekstvindue står i llama-swap's `config.yaml`.
**Eksternt system og konfiguration:** llama-swap (github.com/mostlygeek/llama-swap, gennemgået ved v275). Ingen appsettings: adressen (serverens rod, fx `http://server:8080`), evt. nøgle (`apiKeys` i llama-swap, sendes som Bearer) og timeout kommer fra serveren i databasen. Mønster: adapter.

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `ProbeAsync(connection)` | `GET /health`, `GET /running`, `GET /api/version`, `GET /v1/models` (5 s) | Find automatisk: `/health` er altid åben og svarer teksten `OK`. `/running` bekræfter det, eller llama-swap's 401 med `"src":"llama-swap"`, når serveren kræver en nøgle. |
| `GetInfoAsync(connection)` | `GET /api/version`, `GET /v1/models` | Versionen (git-tagget, fx `v275`) og antal modeller. Uden `/api/version` (ældre versioner) bruges kun det OpenAI-kompatible API, og forklaringen gemmes på serveren (`aiservers.md` regel 21). |
| `ListModelsAsync(connection)` | `GET /v1/models` | Modellerne i konfigurationen uden aliasser. Evner: `capabilities.embeddings` → embedding, ellers completion, `capabilities.function_calling` → tools, `architecture.input_modalities` med `image` → vision og `audio` → audio, `meta.llamaswap.reasoning` → thinking. Kontekstvinduet er `context_length`. En model, der aldrig har været indlæst, har ingen evner, og de sættes i hånden ved aktivering. Størrelsen oplyses ikke. |
| `ListLoadedModelsAsync(connection)` | `GET /running`, `GET /v1/models` | Modellerne med tilstanden `ready` og kontekstvinduet fra listen. |
| `LoadModelAsync(connection, request)` | `GET /upstream/<model>/health` | Opvarmning: starter modellens server og svarer, når den er klar (timeout 15 minutter). Kører en anden model i samme gruppe, stopper llama-swap den. |
| `UnloadModelAsync(connection, model)` | `POST /api/models/unload/<model>` | Stopper modellens server. |
| `ChatStreamAsync`, `EmbedAsync` | `POST /v1/chat/completions`, `POST /v1/embeddings` | Fra den generiske adapter. Tænkning slås fra med `chat_template_kwargs: {"enable_thinking": false}` (llama-server og vLLM). |

## Faldgruber
- **Kontekstvinduet** står i modellens `cmd` (fx `--ctx-size 32768`) og kan ikke sættes pr. kald. Rollens kontekstvindue må ikke være større end det.
- **Evnerne** opdager llama-swap, første gang en model er indlæst, og de glemmes ved genstart, medmindre llama-swap har `store.path`. Embedding-modeller skal have `capabilities: { embeddings: true }` i konfigurationen.
- **Værktøjer** kræver, at modellens server kan dem (llama-server med `--jinja` og en skabelon med værktøjer).
- **Indlæsning:** med `sendLoadingState: true` sender llama-swap beskeder i `reasoning_content`, mens modellen indlæses. Adapteren viser dem ikke. Fejler indlæsningen efter svaret er startet, kommer fejlen som et event i strømmen.
- **Fejl** fra llama-swap selv har `"src":"llama-swap"`. Fejl fra modellens server sendes uændret videre.
- Port 8080 er også llama-server's gamle standard og llamafile's. Find automatisk skelner dem på `/health`.
- Kilder: llama-swap's README, `docs/config.example.yaml`, vidensbasen i `docs/kb/` og kildekoden i `internal/` (gennemgået 2026-11-25).
