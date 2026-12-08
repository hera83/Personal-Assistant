# People (repository)

**Formål:** brugerens personregister (step 73): personer (brugeren selv med **Det er mig**, familien, venner og kolleger), frie oplysninger om hver person og relationerne mellem dem.
**Brug det når:** opgaven handler om personerne i registret: siden **Personregister** i web, `PeopleController` og opslaget i samtalen (step 75).
**Brug det ikke til:** hukommelsen (det er `repositories/MemoryItems/`) og mødedeltagere (det er `repositories/Meetings/`).
**Tabeller/filer:** `People`, `PersonFacts`, `PersonRelations` og `PersonFactEmbeddings` (step 76). Oplysningerne og relationerne slettes med personen af databasen (cascade), og embeddings med oplysningen. Ingen FTS5: registret er lille, og søgningen sker i hukommelsen.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync(Guid userId)` | Alle personer, brugeren selv først og så efter navn, med `FactCount`. |
| `GetByIdAsync(Guid userId, Guid id)` | Én person med `FactCount`, eller `null`. |
| `GetSelfAsync(Guid userId)` | Personen med `IsSelf`, eller `null`. |
| `GetFactsAsync(Guid userId, Guid personId)` | Personens oplysninger, ældste først. |
| `GetRelationsAsync(Guid userId, Guid personId)` | Personens relationer i begge retninger, som de er gemt. |
| `GetRegisterAsync(Guid userId)` | Hele registret (personer, oplysninger og relationer) i tre lister. |
| `CountAsync(Guid userId)` | Antal personer (grænsen på 500 i manageren). |
| `CreateAsync(Guid userId, CreatePersonDto dto)` | Opretter personen, de første oplysninger og evt. relationen til brugeren selv i én gemning. `IsSelf` fjernes fra den gamle først. |
| `UpdateAsync(Guid userId, Guid id, SavePersonDto dto)` | Retter personen, eller `null`. `IsSelf` fjernes fra den gamle i samme transaktion. |
| `DeleteAsync(Guid userId, Guid id)` | Sletter personen med oplysningerne og relationerne. |
| `AddFactAsync(Guid userId, Guid personId, string text, PersonFactSource source, PersonFactKind kind = Fact)` | Ny oplysning eller teknisk note (step 78), eller `null`, når personen ikke findes. |
| `UpdateFactAsync(Guid userId, Guid personId, Guid factId, string text)` | Retter teksten, eller `null`. En ny tekst sletter oplysningens embedding, så den beregnes igen (step 76). |
| `DeleteFactAsync(Guid userId, Guid personId, Guid factId)` | Sletter én oplysning. |
| `AddRelationAsync(Guid userId, CreatePersonRelationDto dto)` | "`PersonId` er `Type` for `RelatedPersonId`". `NotFound`, når en af personerne ikke er brugerens, og `Exists`, når parret har en relation i en af retningerne. |
| `DeleteRelationAsync(Guid userId, Guid personId, Guid relationId)` | Sletter en af personens relationer. |
| `DeleteAllForUserAsync(Guid userId)` | Sletter hele registret med oplysningernes embeddings og returnerer antallet af personer (siden **Privatliv og data** og `managers/UserData/`). |
| `GetSimilarFactsAsync(Guid userId, AiQueryVectorDto vector, int take)` | Step 76: brugerens oplysninger, hvis embedding fra vektorens model ligner mindst `vector.MinSimilarity`, bedste først, højst `take`. Step 77: og mindst `MinSimilarityMargin` (0,07) mere end gennemsnittet af brugerens oplysninger med modellen, og kun med mindst `MinFactsForSimilarity` (4) oplysninger, ellers intet (`VectorMath.RankAboveAverage` i hukommelsen). |
| `GetPendingEmbeddingsAsync(string model, int maxChars, int take)` | Oplysninger uden en embedding fra modellen, på tværs af brugere, nyeste først. Teksten er oplysningen afkortet til `maxChars` (`PersonMapper.EmbeddingText`). |
| `SaveEmbeddingsAsync(string model, int maxChars, vectors)` | Gemmer vektorerne for de oplysninger, der stadig findes med samme tekst (i én transaktion), og returnerer antallet. |
| `CountEmbeddingsAsync(string model)` | Antallet med en embedding fra modellen og i alt, på tværs af brugere (**Modelroller**). |

## Faldgruber
- `PersonFacts.Kind` (step 78) skiller oplysninger (`Fact`) fra assistentens tekniske noter (`Technical`). `FactCount` tæller kun oplysninger, og `TechnicalNoteCount` tæller noterne. Embeddings, søgning og cascade gælder begge slags.
- **Lighed er relativ (step 77):** med `embeddinggemma-2:440m` ligner en kort oplysning som "Går i 2. klasse." næsten alle beskeder (0,70-0,80), også "Lav en indkøbsliste til tacos.". Målt på et opdigtet register med 17 oplysninger og 45 beskeder gav grænsen 0,72 alene 124 forkerte oplysninger i 23 beskeder uden personer. Med marginen over gennemsnittet: 0 forkerte, 17 af 23 rigtige fund og 2 forkerte i beskeder om personer. Ord, modellen ikke kender godt ("sukkersygen", "glukoseværdi"), findes sjældnere, men tit gennem navne og relationsord.
- En relation gemmes én gang og læses begge veje. Læs den aldrig direkte i en side eller i samtalen: `PersonTexts` i `managers/People/` laver ordet set fra den person, der vises ("datter" fra Jonas og "far" fra Sofie).
- `Label` gemmes kun for `Other`.
- En oplysnings embedding er kun teksten, ikke personens navn, så et nyt navn ikke kræver en ny beregning (step 76).
- Kun én person er brugeren selv (et filtreret unikt indeks). Sæt aldrig `IsSelf` uden om `CreateAsync` og `UpdateAsync`.
