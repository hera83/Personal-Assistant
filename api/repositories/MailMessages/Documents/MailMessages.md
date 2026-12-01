# MailMessages (repository)

**Formål:** de mails, appen har hentet fra postkassen (step 20), med listen over vedhæftninger og søgeindekset.
**Brug det når:** ejerens mails skal vises, søges, læses, markeres som læst eller slettes, eller overvågningen skal gemme nye mails og fjerne dem, der er slettet på serveren.
**Brug det ikke til:** postkassens opsætning (`repositories/Mailboxes/`) eller selve vedhæftningernes indhold, som hentes fra serveren (`services/Mail/`).
**Tabeller/filer:** `MailMessages` og `MailAttachments` (listen over vedhæftninger ejes af mailen, `repositories.md` regel 4) , FTS5-tabellen `MailMessageSearch` (emne, afsender og tekst) og mailenes embeddings i `MailMessageEmbeddings` (step 25, emne, afsender og starten af teksten, slettes med mailen via cascade). Bruger-ejet: `UserId` er postkassens ejer, da mailen blev hentet.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetPageAsync(Guid userId, int skip, int take, bool unreadOnly, DateTime? sinceUtc)` | Ejerens mails, nyeste først, med antal i alt og antal ulæste. |
| `SearchAsync(Guid userId, string text, int take, AiQueryVectorDto? vector)` | Søgning med `bm25` i emne (vægt 3), afsender (2) og tekst (1). Ordene sættes i anførselstegn med `DocumentSearchQuery`. Bedste først, så nyeste. Med `vector` (forespørgslens embedding fra `managers/Embeddings/EmbeddingQuery`, step 25) er søgningen hybrid: kandidaterne fra FTS5 og de gemte embeddings med samme model og cosinus mindst `vector.MinSimilarity` slås sammen med Reciprocal Rank Fusion (`VectorMath.Fuse`, k = 60), og `Score` er den vendte fusion (lavere er stadig bedre). Uden vektor er rækkefølgen `bm25` som før. |
| `GetByIdAsync(Guid userId, Guid id)` | Én mail med tekst, HTML og vedhæftningernes liste, eller `null`. |
| `SetReadAsync(Guid userId, Guid id, bool isRead)` | Læst i appen. `false`, når mailen ikke findes. |
| `AddAsync(CreateMailMessageDto dto)` | Gemmer en hentet mail med vedhæftningernes liste. `null`, når mailen allerede findes (samme postkasse, mappe, `UidValidity` og UID). Uddraget laves af mapperen (200 tegn), tekst og HTML afkortes til `MailMessageLimits`. |
| `GetUidsAsync(Guid mailboxId, string folder, long uidValidity)` | Id og UID for mappens gemte mails, så overvågningen kan finde dem, der er slettet på serveren. |
| `DeleteByIdsAsync(Guid mailboxId, IReadOnlyCollection<Guid> ids)` | Sletter mails, der er væk på serveren, i portioner på 500. |
| `DeleteAsync(Guid userId, Guid id)` | Sletter én mail (efter den er flyttet til papirkurven på serveren). |
| `DeleteFolderAsync(Guid mailboxId, string folder)` | Sletter en mappes mails, når mappen ikke overvåges længere, eller `UidValidity` er ændret. |
| `DeleteAllForMailboxAsync(Guid mailboxId)` | Sletter alle hentede mails, når postkassen slettes, eller ejeren skifter. |
| `DeleteAllForUserAsync(Guid userId)` | Sletter brugerens mails (`managers/UserData/`). |
| `GetPendingEmbeddingsAsync(string model, int maxChars, int take)` | Mails uden en embedding fra modellen på tværs af brugere (`EmbeddingWorker`), nyeste først, med teksten til embeddingen (højst `maxChars` tegn). |
| `SaveEmbeddingsAsync(string model, int maxChars, IReadOnlyList<(Guid Id, string Text, float[] Vector)> vectors)` | Gemmer vektorerne i én transaktion for de rækker, der stadig findes med samme tekst, og erstatter en ældre vektor (fx fra en anden model). En tom vektor betyder, at serveren afviste teksten. Antallet, der blev gemt. |
| `CountEmbeddingsAsync(string model)` | Antallet med en embedding fra modellen og i alt (status under **Modelroller**). |

## Faldgruber
- Søgeindekset har triggere ved indsættelse og rettelse, men ikke ved sletning (som `MemoryItemSearch`, se `api/.claude/CLAUDE.md`). Alle slettemetoder sletter derfor selv i `MailMessageSearch` i samme metode.
- Vægtene i `bm25(...)` gælder tabellens kolonner i rækkefølge, også `MailMessageId` og `UserId`, som er `UNINDEXED` og skal have 0.
- "Læst" gælder kun i appen og sendes ikke til serveren.
