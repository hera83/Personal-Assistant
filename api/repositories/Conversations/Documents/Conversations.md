# Conversations (repository)

**Formål:** Brugerens samtaler med assistenten og deres beskeder, historikken, søgningen i samtaler og resuméerne fra baggrundsjobbet (step 13).
**Brug det når:** en samtale skal startes, en besked gemmes, samtalens beskeder skal hentes til prompten eller siden, eller samtaler skal vises, findes eller slettes.
**Brug det ikke til:** at kalde sprogmodellen (det er `managers/Conversations/`).
**Tabeller/filer:** `Conversations` og `ConversationMessages`. Beskederne bruges kun gennem samtalen og ejes derfor her (`repositories.md` regel 4). Begge tabeller har `UserId`. Søgeindeksene er FTS5-tabellerne `ConversationMessageSearch` (beskederne) og `ConversationSummarySearch` (titel og resumé), som triggere holder ved lige, når der indsættes og rettes (migrationen `AddMemorySearch`). Embeddingen af titlen og resuméet ligger i `ConversationEmbeddings` (step 25) og slettes med samtalen via cascade.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetByIdAsync(Guid userId, Guid id)` | Én af brugerens samtaler, eller `null`. |
| `CreateAsync(Guid userId, CreateConversationDto dto)` | Starter en samtale med titlen (afkortet til 200 tegn) og assistentens navn og Soul, som de var, da samtalen blev startet. `IsTemporary` er sat, når **Gem samtalehistorik** er slået fra. |
| `GetMessagesAsync(Guid userId, Guid conversationId)` | Samtalens beskeder i rækkefølge. Tom for en anden brugers samtale. |
| `AddMessageAsync(Guid userId, CreateConversationMessageDto dto)` | Gemmer en besked og opdaterer `LastMessageAt`. Brugerens besked kan have de vedhæftede filer (`AttachmentsJson`) og kilden `voice` (`Source`, sagt med tale ind), og assistentens svar kilderne fra dokumenterne (`SourcesJson`), begge som JSON. `null`, hvis samtalen ikke tilhører brugeren. |
| `CompleteMessageAsync(Guid userId, Guid messageId, CompleteConversationMessageDto dto)` | Gemmer assistentens svar med status (`Complete`, `Cancelled` eller `Failed`), tokens, varighed og værktøjskaldene som JSON (`ToolCallsJson`). |
| `MarkExternalContentAsync(Guid userId, Guid conversationId)` | Markerer, at samtalen har fået indhold udefra (`HasExternalContent`, `tools.md` regel 11). Markeringen fjernes aldrig. |
| `DeleteAllForUserAsync(Guid userId)` | Sletter alle brugerens samtaler og beskeder, også de midlertidige, og deres rækker i søgeindeksene. Bruges af `managers/UserData/` og **Slet al samtalehistorik**. |
| `GetHistoryAsync(Guid userId, int skip, int take)` | Historikken: samtaler, der ikke er midlertidige og har beskeder, nyeste først, med resumé og antal beskeder og antallet i alt. Højst `MaxPageSize` (100) ad gangen. |
| `SearchAsync(Guid userId, string text, int take, Guid? excludeConversationId, AiQueryVectorDto? vector)` | Samtaler, der ikke er midlertidige, hvor beskederne, titlen eller resuméet passer til teksten (FTS5 med `DocumentSearchQuery` og `bm25`, titel og resumé vægtes højere), bedste først, med uddraget omkring ordene (`snippet`) og `HasExternalContent`. `excludeConversationId` springes over. Med `vector` (forespørgslens embedding fra `managers/Embeddings/EmbeddingQuery`, step 25) er søgningen hybrid: kandidaterne fra FTS5 og de gemte embeddings med samme model og cosinus mindst `vector.MinSimilarity` slås sammen med Reciprocal Rank Fusion (`VectorMath.Fuse`, k = 60), og `Score` er den vendte fusion (lavere er stadig bedre). Uden vektor er rækkefølgen `bm25` som før. Embeddingen er af titlen og resuméet, så en samtale, der kun er fundet med den, har intet uddrag. Siden **Samtaler** søger uden vektor (ordsøgning). |
| `DeleteAsync(Guid userId, Guid id)` | Sletter én samtale med beskeder og rækker i søgeindeksene. Hukommelse fra samtalen bliver, men mister sin kilde (`SET NULL`). |
| `GetPendingProcessingAsync(DateTime idleBefore, int take)` | Baggrundsjobbet, på tværs af brugere: samtaler, hvis seneste besked er ældre end `idleBefore` og ikke behandlet (`ProcessedAt` er `null` eller ældre end `LastMessageAt`), ældste først, med `ProcessedAt`. |
| `SetProcessedAsync(Guid userId, Guid id, string? summary, DateTime processedAt)` | Baggrundsjobbet: samtalen er behandlet til og med `processedAt`, og resuméet, når det er sat (højst `MaxSummaryLength` tegn). Et nyt resumé sletter samtalens embedding, så den beregnes igen (step 25). Samme resumé beholder den. `false`, hvis den ikke findes. |
| `DeleteTemporaryBeforeAsync(DateTime before)` | Baggrundsjobbet: sletter midlertidige samtaler, hvis seneste besked er ældre end `before`, med rækkerne i søgeindeksene. |
| `GetPendingBriefsAsync(DateTime idleBefore, int take)` | Projektbeskrivelsens baggrundsjob (step 70), på tværs af brugere: samtaler i et projekt, der ikke er midlertidige, hvis seneste besked er ældre end `idleBefore` og nyere end `BriefProcessedAt` (eller aldrig set), ældste først. Med samtalens og projektets id og `BriefProcessedAt`. |
| `SetBriefProcessedAsync(Guid userId, Guid id, Guid projectId, DateTime processedAt)` | Projektbeskrivelsens baggrundsjob: samtalen er læst til og med `processedAt` for projektet. `false`, når samtalen ikke længere hører til projektet. |
| `SetProjectAsync(Guid userId, Guid id, Guid? projectId)` | Knytter samtalen til projektet (step 18), eller fjerner tilknytningen med `null`. Tilknytningen står i `ConversationProjects`, én række pr. samtale. `false`, når samtalen ikke er brugerens. |
| `GetForProjectAsync(Guid userId, Guid projectId, int take)` | Projektets samtaler, nyeste først, uden midlertidige. |
| `CountByProjectAsync(Guid userId)` | Antallet af samtaler pr. projekt (uden midlertidige). |
| `GetPendingEmbeddingsAsync(string model, int maxChars, int take)` | Samtaler med resumé, der ikke er midlertidige, uden en embedding fra modellen på tværs af brugere (`EmbeddingWorker`), nyeste først, med teksten til embeddingen (højst `maxChars` tegn). |
| `SaveEmbeddingsAsync(string model, int maxChars, IReadOnlyList<(Guid Id, string Text, float[] Vector)> vectors)` | Gemmer vektorerne i én transaktion for de rækker, der stadig findes med samme tekst, og erstatter en ældre vektor (fx fra en anden model). En tom vektor betyder, at serveren afviste teksten. Antallet, der blev gemt. |
| `CountEmbeddingsAsync(string model)` | Antallet med en embedding fra modellen og i alt (status under **Modelroller**). |

## Faldgruber
- Søgeindeksene har ingen triggere ved sletning: en trigger kører én gang pr. række og skal lede hele indekset igennem, så sletning af al historik ville tage meget lang tid. Slet derfor kun med `DeleteAsync`, `DeleteAllForUserAsync` og `DeleteTemporaryBeforeAsync`, der også sletter i indeksene. `ExecuteDeleteAsync` direkte på tabellerne efterlader rækker i indeksene.
- Søgningen bruger rå SQL (`Database.SqlQuery`), fordi EF Core ikke kan oversætte `MATCH`, `bm25` og `snippet`. Brugerens tekst går altid gennem `DocumentSearchQuery` og sendes som parameter. Guid er tekst med store bogstaver i SQLite.
- Alle metoder tager `userId` og filtrerer på det, undtagen baggrundsjobbenes `GetPendingProcessingAsync`, `DeleteTemporaryBeforeAsync` og `GetPendingBriefsAsync`. En anden brugers samtale findes ikke (`null` eller tom liste).
- Assistentens besked oprettes med status `Streaming`, før svaret kommer, og afsluttes med `CompleteMessageAsync`, også når svaret stoppes eller fejler.
- Kilderne og vedhæftningerne er øjebliksbilleder med sti og navn, som de var, da beskeden blev sendt. Omdøbes eller slettes en fil senere, ændres beskeden ikke, og linket til filen giver 404, når filen er slettet for altid.
