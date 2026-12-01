# TextGen (service)

**Formål:** TextGen (tidligere text-generation-webui) som AI-adapter (`IAiServerAdapter`, `aiservers.md` regel 20): samtale og værktøjer over det OpenAI-kompatible API under `/v1` (arvet fra `OpenAiCompatibleService`), modellerne på disken, indlæsning med kontekstvindue og fjernelse fra VRAM over TextGen's egne endpoints under `/v1/internal`.
**Brug det når:** en AI-server af typen `TextGen` skal kaldes. Kald den altid gennem `AiAdapterFactory` med serverens forbindelse.
**Brug det ikke til:** embeddings (de kommer fra en separat model, se Faldgruber) eller at hente og slette modeller. TextGen har ingen endpoints til det.
**Eksternt system og konfiguration:** TextGen (github.com/oobabooga/textgen, gennemgået ved v4.9), startet med `--api` og `--listen`. Ingen appsettings: adressen (serverens rod, fx `http://server:5000`), evt. nøgle og timeout kommer fra serveren i databasen. Nøglen sendes som Bearer. Mønster: adapter.

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `ProbeAsync(connection)` | `GET /v1/internal/model/info`, `GET /openapi.json`, `GET /v1/internal/model/list` (5 s) | Find automatisk: svaret har `model_name` og `lora_names`. Svarer TextGen 401, genkendes den på det åbne `/openapi.json` med stierne `/v1/internal/model/info` og `/v1/internal/model/load`. |
| `GetInfoAsync(connection)` | `GET /v1/internal/model/list`, ellers `GET /v1/models` | Antal modeller. TextGen har ingen version. Uden admin-nøglen (401 eller 403 på listen) meldes kapabiliteterne uden indlæsning, fjernelse og kontekstvindue, med en forklaring (`aiservers.md` regel 21). |
| `ListModelsAsync(connection)` | `GET /v1/internal/model/list`, ellers `GET /v1/models` | Modellerne på disken (GGUF-filer og mapper i `user_data/models`), uden admin-nøglen kun den indlæste. Kontekstvindue, størrelse og evner oplyses ikke, så evnerne sættes i hånden ved aktivering. |
| `ListLoadedModelsAsync(connection)` | `GET /v1/internal/model/info` | Den indlæste model. `model_name` er teksten `"None"`, når ingen er indlæst. |
| `LoadModelAsync(connection, request)` | `POST /v1/internal/model/load`, `POST /v1/internal/token-count` | Indlæser modellen med `args.ctx_size` (rollens kontekstvindue), medmindre den allerede er indlæst og klar. Kaldet blokerer, til modellen er indlæst (timeout 15 minutter). Bagefter tjekkes det med `token-count`, at modellen virkelig er indlæst. 401 eller 403 giver 502 med besked om admin-nøglen. |
| `UnloadModelAsync(connection, model)` | `POST /v1/internal/model/unload` | Kun når modellen er den indlæste. |
| `ChatStreamAsync(connection, request)` | `POST /v1/chat/completions` | Fra den generiske adapter. TextGen svarer med den indlæste model uanset feltet `model`, så rollens model indlæses først, hvis en anden er indlæst. Tænkning slås fra med `enable_thinking: false`. |
| `EmbedAsync` | – | 501. |

## Faldgruber
- **Admin-nøglen:** liste, indlæsning og fjernelse kræver `--admin-key`. Er den ikke sat, er det samme nøgle som `--api-key`. Er ingen af dem sat, er alt åbent.
- **Indlæsning blokerer hele API'et**, også `model/info`. Statusjobbet og **Test forbindelse** kan derfor melde timeout, mens en model indlæses.
- **"OK" er ikke nok:** TextGen svarer `"OK"`, selvom llama.cpp ikke fik modellen indlæst, og `model_name` er så sat alligevel. Derfor tjekkes `token-count`, som svarer 500, når ingen model er indlæst.
- **Kontekstvinduet** sættes kun ved indlæsning og kan ikke læses bagefter. Er modellen indlæst med et andet kontekstvindue (fx fra TextGen's egen brugerflade, eller fordi rollen er ændret), bruges det, indtil modellen fjernes fra VRAM. For lange samtaler afkortes i stilhed af TextGen.
- **Embeddings** kommer fra en separat sentence-transformers-model på CPU (`OPENEDAI_EMBEDDING_MODEL`), som oftest ikke er installeret, og ikke fra serverens modeller. Brug TEI eller Ollama til embeddings.
- **Værktøjer** kræver en model med værktøjer i sin chat-skabelon (fx Qwen, Mistral og GPT-OSS). Kaldet kommer samlet i det sidste stykke af svaret. Versioner før 4.1.1 følger ikke OpenAI's format helt.
- **Startet uden `--listen`** afviser TextGen alle andre værter end `localhost` med 400 `Invalid host header`.
- Port 5000 er API'et, port 7860 er TextGen's brugerflade.
- Kilder: TextGen's dokumentation (`docs/12 - OpenAI API.md`) og kildekode i `modules/api/` (gennemgået 2026-11-25).
