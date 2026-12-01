# Tei (service)

**Formål:** Hugging Face Text Embeddings Inference som AI-adapter (`IAiServerAdapter`, `aiservers.md` regel 20): embeddings over det OpenAI-kompatible `/v1/embeddings` (arvet fra `OpenAiCompatibleService`), modellen, dens type og største input fra `/info`.
**Brug det når:** rollen **Embeddings** skal bruge en TEI-server. Kald den altid gennem `AiAdapterFactory` med serverens forbindelse.
**Brug det ikke til:** samtale. TEI har ingen samtale og ingen `/v1/models`.
**Eksternt system og konfiguration:** TEI (github.com/huggingface/text-embeddings-inference, gennemgået ved v1.9.4, aktivt projekt). GPU-billederne understøtter ikke Volta, så på en V100 skal billedet `cpu-1.9` bruges. Ingen appsettings: adressen (serverens rod, fx `http://server:8080` med Docker), evt. API-nøgle (Bearer, `--api-key`) og timeout kommer fra serveren i databasen. Mønster: adapter.

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `ProbeAsync(connection)` | `GET /info`, evt. `GET /api-doc/openapi.json` (5 s) | Find automatisk: `/info` med `model_type` og `max_input_length` og uden `router` (TGI). Kræver `/info` en nøgle, genkendes TEI på titlen i OpenAPI-dokumentet, som altid er åbent. |
| `GetInfoAsync(connection)` | `GET /info` | Versionen. En reranker eller classifier kan ikke lave embeddings til appen (`Note`). |
| `ListModelsAsync`, `ListLoadedModelsAsync` | `GET /info` | Den ene model (`served_model_name` eller `model_id`) med den største input som kontekstvindue. |
| `EmbedAsync` | `POST /v1/embeddings` | Fra den generiske adapter. Længere input afkortes som standard. |
| `ChatStreamAsync` og modeladministration | – | Ikke muligt: `TeiException` med 501. |

## Faldgruber
- `/info` kræver nøglen, når serveren har en.
- Embeddingernes dimension står ikke i `/info`.
- Kilder: TEI's dokumentation, OpenAPI og kildekode ved v1.9.4 (gennemgået 2026-11-25). OpenAPI-dokumentet ligger i `swagger.json` (hentet fra huggingface.github.io/text-embeddings-inference/openapi.json, der står version 1.10.0 i filen). Svaret i testene er sammensat fra OpenAPI-eksemplerne (`api.Tests/Fixtures/Tei/`).
