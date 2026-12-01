# Sglang (service)

**Formål:** SGLang som AI-adapter (`IAiServerAdapter`, `aiservers.md` regel 20): samtale, værktøjer og embeddings over det OpenAI-kompatible API under `/v1` (arvet fra `OpenAiCompatibleService`), versionen og hukommelsen fra `/server_info` og modellens evner fra `/model_info`.
**Brug det når:** en AI-server af typen `Sglang` skal kaldes. Kald den altid gennem `AiAdapterFactory` med serverens forbindelse, og spørg `adapter.CapabilitiesFor(server.DetectedCapabilities)` om, hvad den kan.
**Brug det ikke til:** at skifte, indlæse eller hente modeller. Én SGLang-proces serverer én model.
**Eksternt system og konfiguration:** SGLang (github.com/sgl-project/sglang, gennemgået ved v0.5.23). Ingen appsettings: adressen (serverens rod, fx `http://server:30000`), evt. API-nøgle (Bearer, `--api-key`) og timeout kommer fra serveren i databasen. Mønster: adapter.

## Start
```bash
sglang serve --model-path Qwen/Qwen3-8B --served-model-name qwen3-8b --host 0.0.0.0 --port 30000 \
  --context-length 32768 --tool-call-parser qwen --reasoning-parser qwen3 --api-key "$KEY"
```
- `--host 0.0.0.0` er nødvendig, fordi SGLang ellers kun lytter på `127.0.0.1`.
- Uden `--tool-call-parser` kommer modellens værktøjskald som tekst i svaret, så adapteren melder serveren uden værktøjer.
- En embeddings-server startes med `--is-embedding` og kan ikke bruges til samtale.

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `ProbeAsync(connection)` | `GET /v1/models`, `GET /server_info` (5 s) | Find automatisk: modeller med `owned_by: "sglang"`. Har serveren en nøgle, skal den skrives i Find automatisk. |
| `GetInfoAsync(connection)` | `GET /server_info`, `GET /model_info`, `GET /v1/models` | Versionen og det, serveren kan: samtale (og værktøjer, når der er en tool-call-parser) eller embeddings (`is_generation`). Før 0.5.6 hed endpointsene `/get_server_info` og `/get_model_info`. |
| `ListModelsAsync(connection)` | `GET /v1/models`, `GET /model_info` | Modellen og evt. LoRA-adaptere med kontekstvinduet (`max_model_len`) og evnerne fra `/model_info`. |
| `ListLoadedModelsAsync(connection)` | `GET /v1/models`, `GET /server_info` | Modellen med VRAM: vægte, KV-cachens pulje og CUDA-grafer (GB som GiB) summeret over DP-ranks. SGLang reserverer puljen ved opstart, så forbruget afhænger ikke af kontekstvinduet. |
| `ChatStreamAsync`, `EmbedAsync` | `POST /v1/chat/completions`, `POST /v1/embeddings` | Fra den generiske adapter. Tænkning slås fra med `reasoning_effort: "none"`. Tankerne kommer i `reasoning_content` og bruges ikke. |

## Faldgruber
- Fejl har et fladt format: `{"object": "error", "message": …, "code": 400}`.
- Modelnavnet i samtalen tjekkes ikke af SGLang.
- `/health` kører en generering og tager mindst et sekund, så den bruges ikke.
- Kilder: SGLang's dokumentation og kildekode ved v0.5.23 (gennemgået 2026-11-25). Svarene i testene er sammensat derfra (`api.Tests/Fixtures/Sglang/`).
