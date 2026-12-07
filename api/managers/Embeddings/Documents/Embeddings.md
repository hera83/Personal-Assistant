# Embeddings (manager)

**Formål:** Embeddings til hybrid søgning (step 25): baggrundsjobbet beregner vektorer med rollen **Embeddings** for godkendt hukommelse, personregistrets oplysninger (step 76), samtalernes resuméer, dokumenternes afsnit og mails, og den fælles hjælper `EmbeddingQuery` beregner en søgnings vektor, som managers giver til repositories.
**Brug det når:** `EmbeddingWorker` skal beregne det, der mangler, eller siden **Modelroller** skal vise, hvor langt søgeindekset er nået. En manager, der søger, bruger `EmbeddingQuery.CreateAsync` med sine egne repositories, fordi managers ikke kalder hinanden (`managers.md` regel 6).
**Brug det ikke til:** selve søgningen (det er repositories' `SearchAsync`) eller opdelingen i afsnit (det er `managers/Knowledge/`).
**Repositories og andet:** `IModelRoleRepository`, `IAiServerRepository`, `IMemoryItemRepository`, `IPersonRepository`, `IConversationRepository`, `IDocumentChunkRepository`, `IMailMessageRepository` og `AiAdapterFactory`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `ProcessPendingAsync()` | Ét gennemløb for `EmbeddingWorker`: tekster uden en embedding fra rollens model (på tværs af brugere) beregnes i portioner på `BatchSize` (16) og gemmes af typens repository, højst `MaxPerRound` (256) pr. gennemløb, i rækkefølgen hukommelse, personoplysninger, samtaler, afsnit og mails. Returnerer antallet, der blev gemt. 0 uden rolle, når serveren er slået fra eller meldt nede, og når alt er beregnet. |
| `GetStatusAsync()` | Rollens model, om den kan bruges, og antallet med en embedding og i alt pr. type (`EmbeddingTypes`: `Memory`, `People`, `Conversations`, `Documents` og `Mails`). Kun antal, aldrig indhold. Rollen og serveren slås op uden at dekryptere nøglen, så siden **Modelroller** også virker, når `Connections:EncryptionKey` ikke passer. |

`EmbeddingQuery` (statisk hjælper i samme mappe):

| Medlem | Beskrivelse |
|---|---|
| `CreateAsync(text, modelRoles, adapters, voiceActivity, configuration, logger)` | En søgnings vektor (`AiQueryVectorDto`: modellens nøgle, den normaliserede vektor og `Embeddings:MinSimilarity`), eller `null`: ingen tekst, ingen rolle, serveren er slået fra eller meldt nede, en tale-samtale eller et møde er i gang (`VoiceActivity`), eller kaldet fejler eller tager længere end `Embeddings:QueryTimeoutSeconds` (5). En fejl logges som en advarsel, og søgningen bruger kun FTS5. |
| `ModelKey(selection)` | Nøglen, vektorerne gemmes under: serverens id og modellens navn. En anden server eller model giver nye vektorer, og alt beregnes igen. |
| `TextChars(contextLength)` | Så mange tegn af en tekst kommer med: to pr. token i rollens kontekstvindue, mindst 500 og højst `MaxTextChars` (4000). |
| `Adapter(selection, adapters)` | Adapteren, når rollen kan bruges, ellers `null`. |
| `Request(adapter, selection, inputs)` | Kaldet med rollens kontekstvindue og **Hold indlæst**, når serveren kan bruge dem. |

## Faldgruber
- En tekst, serveren afviser (400, 413 eller 422), sendes igen alene, og afvises den stadig, gemmes den med en tom vektor, så den ikke stopper resten. Det sker kun, når serveren kan beregne en anden tekst: afviser den alle, også en kort testtekst, er det serveren, der fejler, og fejlen går til jobbet, som venter 10 minutter.
- En tekst, der er ændret, mens den blev beregnet, gemmes ikke (repositoriet sammenligner teksten), og den beregnes i næste gennemløb.
- `Embeddings:MinSimilarity` (standard 0,72) passer til `embeddinggemma-2:440m`, målt i livetesten: relevante danske tekster 0,75-0,83, urelaterede mest 0,64-0,69. En anden model har en anden skala. `nomic-embed-text` rangerede dårligt på dansk.
- Gen-indekseringen efter et skift af model stoppes ved at fjerne modellen fra rollen. De gamle vektorer bliver liggende, til den nye model har erstattet dem.
