# Ollama (service)

**Formål:** Ollamas eget API som AI-adapter (`IAiServerAdapter`, `aiservers.md`): modeller, samtale, embeddings, tale til tekst og modeladministration.
**Brug det når:** en AI-server af typen `Ollama` skal kaldes. Kald den altid gennem `AiAdapterFactory` med serverens forbindelse.
**Brug det ikke til:** servere med kun det OpenAI-kompatible API (det er `OpenAiCompatible`).
**Eksternt system og konfiguration:** Ollama (afprøvet med 0.40.16). Ingen appsettings: adresse, evt. API-nøgle (Bearer) og timeout kommer fra serveren i databasen. Adressen er roden, fx `http://server:11434`. Et `/v1` til sidst fjernes. Mønster: adapter (forbindelsen gives med ved hvert kald).

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `ProbeAsync(connection)` | `GET /api/version` og `GET /api/tags` (5 s) | Find automatisk med version og antal modeller. `null`, hvis adressen ikke er Ollama. |
| `GetInfoAsync(connection)` | `GET /api/version` og `GET /api/tags` | Version og antal modeller. |
| `ListModelsAsync(connection)` | `GET /api/tags` | Modellerne med størrelse, parametre, kvantisering og familie. |
| `GetModelDetailsAsync(connection, model)` | `POST /api/show` | Evner (`capabilities`), kontekstlængde (`<arkitektur>.context_length`) og KV-cachens opbygning (`KvLayout`) fra `model_info`: lag, KV-hoveder pr. lag, key- og value-længde (også for sliding window), sliding window og mønster, delte KV-lag og rekurrente lag med SSM-tilstand. |
| `ListLoadedModelsAsync(connection)` | `GET /api/ps` | Indlæste modeller med `size` og `size_vram`. Mindre `size_vram` end `size` betyder, at en del ligger i RAM. |
| `ChatStreamAsync(connection, request)` | `POST /api/chat` (stream) | Samtale med streaming. `num_ctx`, `keep_alive` og `think` sendes, når de er sat. Lyd og billeder sendes som base64 i `images`. |
| `EmbedAsync(connection, request)` | `POST /api/embed` | Embeddings. `num_ctx` og `keep_alive` sendes, når de er sat. |
| `TranscribeAsync(connection, request)` | `POST /api/chat` (uden stream) | Tale til tekst (rollen **Tale ind**): ytringen som base64-WAV i `images` på en brugerbesked med instruksen (`AiSpeech.DanishTranscriptionInstructions`), temperatur 0, højst 400 tokens og `num_ctx`, `keep_alive` og `think`, når de er sat. Giver teksten og indlæsningstiden. |
| `PullModelAsync(connection, model)` | `POST /api/pull` (stream) | Download og opdatering med samlet fremdrift for alle lag. Også `hf.co/…`. |
| `DeleteModelAsync(connection, model)` | `DELETE /api/delete` | Sletter modellen på serveren. |
| `UnloadModelAsync(connection, model)` | `POST /api/generate` med `keep_alive: 0` | Fjerner modellen fra VRAM. |
| `LoadModelAsync(connection, request)` | `POST /api/generate` uden prompt (`stream: false`) | Opvarmning: indlæser modellen med `num_ctx` og `keep_alive` og svarer, når den er klar (`done_reason: load`). Kold indlæsning af `gemma4:12b-it-qat` tog 42,9 s. |

## Faldgruber
- Ollama har intet login. Står serveren ikke på et lukket net, skal der være en reverse proxy med token foran. Adapteren sender nøglen som `Authorization: Bearer`.
- Lyd skal sendes i `images` som base64-WAV (16 kHz mono PCM16). Feltet `audio` ignoreres stille i 0.40.x (ollama#19378, se `spikes/tale/RAPPORT.md`).
- Tale ud via `/v1/audio/speech` går ned på V100 (Volta). Tale ud laves derfor af den indbyggede Piper (`services/Piper/`).
- Kun modeller med lyd kan transskribere (fx `gemma4:e4b-it-qat` og `lfm3-omni:2b`). `gemma4:12b-it-qat` svarer på tysk eller gentager ord. Modeller, der tænker, skal have `think: false`, ellers bruger de tokens på at tænke.
- Kold indlæsning af en model tager 15-65 s på testserveren. Samtalen bør holde modellen indlæst med `keep_alive` (step 06).
- En fejl midt i et streamet svar kommer som en linje med `error` og bliver til `OllamaException` (502). Afbrydes forbindelsen midt i svaret (`IOException`), bliver det også til 502.
- Kapabiliteterne `ContextInfo` (num_ctx pr. kald), `KeepLoaded` (keep_alive), `LoadModel` (opvarmning) og `SpeechToText` (tale ind) er med. Et nyt `num_ctx` på en indlæst model får Ollama til at indlæse den igen, så opvarmning og samtale skal bruge samme værdi.
- `size` i `/api/tags` er hele filen. Nogle modeller (fx Gemma 4 e4b) holder dele i RAM, så VRAM-forbruget er mindre end filen. Brug målingen fra `/api/ps` (`size` og `size_vram`).
