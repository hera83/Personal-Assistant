# OpenAiCompatible (service)

**Formål:** Det OpenAI-kompatible API (`/v1`) som AI-adapter (`IAiServerAdapter`, `aiservers.md`): modeller, samtale med streaming, værktøjskald og embeddings. Klassen er også basis for alle servertyper, der taler samme protokol (`aiservers.md` regel 20). De arver den og tilføjer kun deres egne endpoints.
**Brug det når:** en AI-server af typen `OpenAiCompatible` skal kaldes, dvs. en server uden egen adapter (fx Jan, GPT4All eller Ollamas `/v1`). Kald den altid gennem `AiAdapterFactory` med serverens forbindelse.
**Brug det ikke til:** servertyper med egen adapter (fx vLLM, LM Studio og llama.cpp). Brug deres type, så deres egne muligheder kommer med.
**Eksternt system og konfiguration:** ethvert OpenAI-kompatibelt API. Ingen appsettings: adresse (med `/v1`, fx `http://server:8000/v1`), evt. API-nøgle (Bearer) og timeout kommer fra serveren i databasen. Servertyper, der arver klassen, gemmes med serverens rod og sætter `OpenAiPath = "v1/"`. Mønster: adapter (forbindelsen gives med ved hvert kald).

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `ProbeAsync(connection)` | `GET models` på adressen med og uden `/v1` (5 s) | Find automatisk. Svaret skal være en modelliste (`object: list` eller modeller i `data`). Foreslår adressen, der svarede. |
| `GetInfoAsync(connection)` | `GET models` | Antal modeller. Standarden har ingen version. |
| `ListModelsAsync(connection)` | `GET models` | Modellernes id'er. Standarden oplyser hverken størrelse eller evner, så evnerne sættes i hånden. |
| `ChatStreamAsync(connection, request)` | `POST chat/completions` (stream, `include_usage`) | Samtale med streaming. Billeder sendes som `image_url` med data-URL. Værktøjskald samles efter `index` og gives videre i det sidste stykke. Feltet `timings` (llama.cpp) giver svartiden. |
| `EmbedAsync(connection, request)` | `POST embeddings` | Embeddings i samme rækkefølge som input. |
| `GetModelDetailsAsync`, `ListLoadedModelsAsync`, `PullModelAsync`, `DeleteModelAsync`, `UnloadModelAsync`, `LoadModelAsync` | – | Ikke i standarden: servertypens exception med 501. |

## Til servertyper, der arver klassen
| Medlem | Bruges til |
|---|---|
| `ServerType`, `DisplayName`, `Capabilities`, `OpenAiPath` | Typens navn, visningsnavn, kapabiliteter og stien til `/v1` i forhold til roden. |
| `CreateException` | Typens egen exception. Alle fejl fra hjælperne går herigennem. |
| `PrepareChatRequest` | Typens felter i samtalen, fx at slå tænkning fra (`ChatTemplateKwargs`, `ReasoningEffort` eller `EnableThinking`). |
| `IsKeyRejected` | Hvornår et fejlsvar er en afvist nøgle (standard 401, LiteLLM også 400 `no_db_connection`). |
| `ApplyApiKey` | Nøglen sendes som `Authorization: Bearer`, medmindre typen kræver andet. |
| `RootUrl` | Serverens rod uden `/v1` i Find automatisk. |
| `GetJsonAsync`, `GetJsonIfFoundAsync`, `PostJsonAsync`, `SendWithoutResultAsync` | Kald af typens egne endpoints. `GetJsonIfFoundAsync` giver `null` ved 404, fx et endpoint, der kun findes i nyere versioner. |
| `ProbeJsonAsync`, `ProbeGetAsync`, `ProbeTextAsync` | Find automatisk med 5 sekunders timeout. Et svar, der ikke passer, er `null` og ikke en fejl. |
| `SendAsync`, `EnsureSuccessAsync`, `ReadJsonAsync`, `ReadEventsAsync` | Fejl efter `services.md` regel 15: 502 når serveren ikke kan nås, 504 ved timeout, 502 når nøglen afvises, ellers serverens statuskode og besked. |

## Faldgruber
- Fejl kommer som `{"error": {"message": …}}`, `{"error": "…"}`, `{"detail": …}` (FastAPI) eller `{"message": …}`. Alle læses.
- En fejl midt i et streamet svar (`data: {"error": …}` med status 200) stopper svaret med serverens statuskode fra `http_status_code` eller `code` (som tal eller tekst), ellers 502.
- Ikke alle servere sender `usage` i det sidste stykke. Så er antallet af tokens `null`.
- `num_ctx`, `keep_alive` og `think` findes ikke i standarden og sendes ikke. Mod Ollamas `/v1` indlæses modellen derfor med Ollamas eget kontekstvindue (32768 på testserveren), og et skift mellem `/api` og `/v1` indlæser modellen igen (51 s for `gemma4:12b-it-qat`).
- Afbrydes forbindelsen midt i et streamet svar (`IOException`), bliver det til 502.
- Felterne `reasoning` og `reasoning_content` (tænkning) vises ikke.
