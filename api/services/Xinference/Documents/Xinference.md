# Xinference (service)

**Formål:** Xinference som AI-adapter (`IAiServerAdapter`, `aiservers.md` regel 20): samtale, værktøjer og embeddings over det OpenAI-kompatible API under `/v1` (arvet fra `OpenAiCompatibleService`), de kørende modeller med evner, størrelse, VRAM og det kontekstvindue, de er startet med, fra Xinference's egne felter og endpoints.
**Brug det når:** en AI-server af typen `Xinference` skal kaldes. Kald den altid gennem `AiAdapterFactory` med serverens forbindelse.
**Brug det ikke til:** at starte, stoppe, hente eller slette modeller. Det kræver et login som administrator i Xinference (JWT), og appen bruger en API-nøgle. Modellerne startes i Xinference's brugerflade.
**Eksternt system og konfiguration:** Xinference (github.com/xorbitsai/inference, gennemgået ved v4.2.0). Ingen appsettings: adressen (serverens rod, fx `http://server:9997`), API-nøglen (`xf-…`, sendes som Bearer) og timeout kommer fra serveren i databasen. Mønster: adapter.

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `ProbeAsync(connection)` | `GET /v1/cluster/auth`, `GET /status`, `GET /v1/cluster/version`, `GET /v1/models` (5 s) | Find automatisk: de åbne `/v1/cluster/auth` (`{"auth": bool}`) og `/status` (`uptime` og `workers`). Versionen kun, når Xinference er åben. Modellerne tælles kun, når Xinference er åben, eller der er en nøgle. |
| `GetInfoAsync(connection)` | `GET /v1/cluster/auth`, `GET /v1/models`, `GET /v1/cluster/version` | Antal modeller og versionen, når Xinference er åben. Med login kan en API-nøgle ikke se versionen (403), og forklaringen gemmes på serveren. |
| `ListModelsAsync(connection)` | `GET /v1/models`, `GET /v1/models/{uid}/runtime` | De kørende sprog- og embedding-modeller (rerank, billeder og lyd udelades). Navnet er modellens uid. Evner fra `model_ability`: `chat` → completion, `tools`, `vision`, `audio`, `reasoning` og `hybrid` → thinking, `embed` → embedding. Kontekstvinduet er det, modellen er startet med (`runtime_context_length`, fra v4.2.0), ellers familiens. Størrelse fra `model_size_in_billions` og kvantisering. |
| `ListLoadedModelsAsync(connection)` | `GET /v1/models`, `GET /v1/models/{uid}/runtime` | Alle kørende modeller er indlæst. VRAM fra `gpu_memory` (Xinference's måling, kun mens den er frisk). |
| `ChatStreamAsync`, `EmbedAsync` | `POST /v1/chat/completions`, `POST /v1/embeddings` | Fra den generiske adapter. Tænkning slås fra med `enable_thinking: false`. Embeddings kræver en model startet som `embedding`. |

## Faldgruber
- **Login er slået til som standard** fra v3.0. Opret en API-nøgle i Xinference's brugerflade. Nøglen må kun liste modeller, samtale og lave embeddings.
- **Spærring:** Xinference spærrer en IP-adresse i en time efter 10 forkerte nøgler på 5 minutter (5 for samme nøgle). Statusjobbet og **Test forbindelse** sender nøglen, så ret en forkert nøgle med det samme, og slå serveren fra imens. Kald uden nøgle tæller ikke med.
- **Kontekstvinduet** sættes, når modellen startes i Xinference (`context_length`), og kan ikke sættes pr. kald. Rollens kontekstvindue må ikke være større.
- **Tænkning** vises kun adskilt, når modellen er startet med `reasoning_content: true`. Ellers står den i svaret.
- **Fejl midt i svaret** kommer som `data: {"error": "<tekst>"}` med status 200. Den generiske adapter melder dem som 502.
- Værktøjer virker kun for modelfamilier med en værktøjs-parser (fx Qwen, Llama 3.1, GLM og DeepSeek). De har `tools` i `model_ability`.
- Xinference's GPU-image kræver CUDA 13, som ikke understøtter V100-kort (Volta). Det er ikke afprøvet.
- Kilder: inference.readthedocs.io (v4.2.0) og kildekoden i `xinference/api/` og `xinference/core/` (gennemgået 2026-11-25).
