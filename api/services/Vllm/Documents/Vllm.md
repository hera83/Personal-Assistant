# Vllm (service)

**Formål:** vLLM som AI-adapter (`IAiServerAdapter`, `aiservers.md` regel 20): samtale, værktøjer og embeddings over det OpenAI-kompatible API under `/v1` (arvet fra `OpenAiCompatibleService`), versionen fra `/version` og modellen med det kontekstvindue, serveren er startet med.
**Brug det når:** en AI-server af typen `Vllm` skal kaldes. Kald den altid gennem `AiAdapterFactory` med serverens forbindelse.
**Brug det ikke til:** at skifte model, indlæse eller hente modeller. Én vLLM-proces serverer én model (plus evt. LoRA-adaptere), og den skiftes kun ved at starte serveren igen.
**Eksternt system og konfiguration:** vLLM (github.com/vllm-project/vllm, gennemgået ved v0.34.0). Ingen appsettings: adressen (serverens rod, fx `http://server:8000`), evt. API-nøgle (Bearer, `--api-key`) og timeout kommer fra serveren i databasen. Mønster: adapter.

## Start
```bash
vllm serve Qwen/Qwen3-8B --served-model-name qwen3-8b --max-model-len 32768 \
  --enable-auto-tool-choice --tool-call-parser hermes --reasoning-parser qwen3 --api-key "$KEY"
```
- Værktøjer kræver `--enable-auto-tool-choice` og `--tool-call-parser` (parseren afhænger af modellen, fx `hermes` til Qwen og `llama3_json` til Llama). Uden dem svarer serveren 400 på en samtale med værktøjer, og Test modeller viser fejlen.
- Embeddings kræver en separat instans med en embeddings-model (`--runner pooling`).

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `ProbeAsync(connection)` | `GET /version`, `GET /v1/models`, evt. `GET /metrics` (5 s) | Find automatisk: `/version` og modeller med `owned_by: "vllm"`. Kræver modellerne en nøgle, der ikke er skrevet ind, genkendes vLLM på serierne `vllm:` på `/metrics`. Adressen gemmes uden `/v1`. |
| `GetInfoAsync(connection)` | `GET /version`, `GET /v1/models` | Versionen og antal modeller. Kapabiliteterne afhænger ikke af versionen. |
| `ListModelsAsync(connection)` | `GET /v1/models` | Modellerne med `max_model_len` som kontekstvindue. LoRA-adaptere har basismodellens. vLLM oplyser hverken størrelse eller evner, så evnerne vælges i hånden. |
| `ListLoadedModelsAsync(connection)` | `GET /v1/models` | Alle modeller er indlæst, så længe serveren kører. VRAM oplyses ikke. |
| `ChatStreamAsync`, `EmbedAsync` | `POST /v1/chat/completions`, `POST /v1/embeddings` | Fra den generiske adapter. Tænkning slås fra med `chat_template_kwargs: {"enable_thinking": false}`. Tankerne kommer i feltet `reasoning` og bruges ikke. |
| `GetModelDetailsAsync`, `LoadModelAsync`, `UnloadModelAsync`, `PullModelAsync`, `DeleteModelAsync` | – | Ikke muligt: `VllmException` med 501. Sleep mode (`/sleep`) kræver udviklertilstand og bruges ikke. |

## Faldgruber
- Kun stier under `/v1` kræver nøglen. `/version`, `/health` og `/metrics` er altid åbne.
- En nøgle, der afvises, giver 401 med `{"error": "Unauthorized"}`.
- Kilder: vLLM's dokumentation og kildekode ved v0.34.0 (gennemgået 2026-11-25). Svarene i testene er sammensat derfra (`api.Tests/Fixtures/Vllm/`).
