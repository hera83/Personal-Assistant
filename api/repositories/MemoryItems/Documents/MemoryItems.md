# MemoryItems (repository)

**Formål:** det, assistenten husker om brugeren (step 13): korte tekster i kategorierne Personer, Projekter, Præferencer og Andet med status (forslag eller godkendt) og kilde (brugeren, en samtale eller et møde).
**Brug det når:** opgaven handler om brugerens hukommelse: siden **Hukommelse**, værktøjerne **Husk** og **Søg i hukommelse**, hukommelsen i prompten og forslagene fra baggrundsjobbet.
**Brug det ikke til:** samtalernes resuméer (det er `repositories/Conversations/`).
**Tabeller/filer:** `MemoryItems`, FTS5-tabellen `MemoryItemSearch` (holdes ved lige af triggere ved indsættelse og rettelse, migrationen `AddMemorySearch`) og de godkendte hukommelsers embeddings i `MemoryItemEmbeddings` (step 25, slettes med hukommelsen via cascade og af `UpdateAsync`, når teksten rettes).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync(Guid userId)` | Alle brugerens hukommelser og forslag, senest rettet først. |
| `GetByIdAsync(Guid userId, Guid id)` | Én, eller `null`. |
| `CreateAsync(Guid userId, CreateMemoryItemDto dto)` | Opretter en hukommelse eller et forslag (`Status`). |
| `UpdateAsync(Guid userId, Guid id, UpdateMemoryItemDto dto)` | Retter tekst og kategori, eller `null`. En ny tekst sletter embeddingen, så `EmbeddingWorker` beregner den igen (step 25). |
| `ApproveAsync(Guid userId, Guid id)` | Godkender et forslag, eller `null`. |
| `DeleteAsync(Guid userId, Guid id)` | Sletter én og dens række i søgeindekset. |
| `DeleteAllForUserAsync(Guid userId)` | Sletter alle brugerens og deres rækker i søgeindekset (siden **Privatliv og data** og `managers/UserData/`). |
| `SearchAsync(Guid userId, string text, int take, bool approvedOnly, AiQueryVectorDto? vector)` | Hukommelser, der passer til teksten (FTS5 med `DocumentSearchQuery`), bedste først. Som standard kun godkendte. Med `vector` (forespørgslens embedding fra `managers/Embeddings/EmbeddingQuery`, step 25) er søgningen hybrid: kandidaterne fra FTS5 og de gemte embeddings med samme model og cosinus mindst `vector.MinSimilarity` slås sammen med Reciprocal Rank Fusion (`VectorMath.Fuse`, k = 60), og `Score` er den vendte fusion (lavere er stadig bedre). Uden vektor er rækkefølgen `bm25` som før. |
| `GetApprovedAsync(Guid userId, int take)` | De nyeste godkendte, senest rettet først (prompten og **Søg i hukommelse**, når intet passer til søgningen). |
| `GetPendingEmbeddingsAsync(string model, int maxChars, int take)` | Godkendte hukommelser uden en embedding fra modellen på tværs af brugere (`EmbeddingWorker`), nyeste først, med teksten til embeddingen (højst `maxChars` tegn). |
| `SaveEmbeddingsAsync(string model, int maxChars, IReadOnlyList<(Guid Id, string Text, float[] Vector)> vectors)` | Gemmer vektorerne i én transaktion for de rækker, der stadig findes med samme tekst, og erstatter en ældre vektor (fx fra en anden model). En tom vektor betyder, at serveren afviste teksten. Antallet, der blev gemt. |
| `CountEmbeddingsAsync(string model)` | Antallet med en embedding fra modellen og i alt (status under **Modelroller**). |

## Faldgruber
- Søgeindekset har ingen trigger ved sletning, fordi en trigger skal lede hele indekset igennem for hver række. Slet derfor kun gennem `DeleteAsync` og `DeleteAllForUserAsync`, som også sletter i indekset.
- Et forslag (`Suggested`) må aldrig bruges i prompten eller af værktøjerne, før brugeren har godkendt det.
