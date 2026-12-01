# DocumentChunks (repository)

**Formål:** Afsnittene af brugernes tekstfiler og søgningen i dem med SQLite's FTS5: til RAG i samtalen, søgefeltet under **Dokumenter** og funktionen `search_documents`.
**Brug det når:** en fils afsnit skal erstattes efter en opdeling, når der skal søges i dokumenterne, eller når et bestemt afsnit (en kilde) skal vises.
**Brug det ikke til:** selve filerne (det er `repositories/DocumentFiles/`) eller opdelingen i afsnit (det er `managers/Knowledge/` med den rene hjælper `DocumentChunker`).
**Tabeller/filer:** `DocumentChunks` (modellen `DocumentChunk`, bruger-ejet, slettes med filen via cascade), FTS5-tabellen `DocumentChunkSearch`, som triggere i databasen holder ved lige (migrationen `AddDocumentChunkSearch`), og afsnittenes embeddings i `DocumentChunkEmbeddings` (step 25, én pr. afsnit, slettes med afsnittet via cascade, migrationen `AddEmbeddings`). Ingen filer.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `ReplaceForFileAsync(Guid userId, Guid fileId, IReadOnlyList<NewDocumentChunkDto> chunks)` | Sletter filens afsnit og indsætter de nye i én transaktion. Triggerne opdaterer søgeindekset. |
| `SearchAsync(Guid userId, string text, int take, AiQueryVectorDto? vector)` | De bedste afsnit for teksten i brugerens filer uden for papirkurven, bedste først. Teksten laves om til et FTS5-udtryk af `DocumentSearchQuery`. Henter `take × 4` kandidater med `bm25` (filnavn og overskrift vægter dobbelt) og filtrerer filer i papirkurven fra. Med `vector` (forespørgslens embedding fra `managers/Embeddings/EmbeddingQuery`, step 25) er søgningen hybrid: kandidaterne fra FTS5 og de gemte embeddings med samme model og cosinus mindst `vector.MinSimilarity` slås sammen med Reciprocal Rank Fusion (`VectorMath.Fuse`, k = 60), og `Score` er den vendte fusion (lavere er stadig bedre). Uden vektor er rækkefølgen `bm25` som før. Tom liste, når der hverken er ord at søge på eller en vektor. |
| `SearchInFoldersAsync(Guid userId, string text, IReadOnlyCollection<Guid> folderIds, int take, AiQueryVectorDto? vector)` | Som `SearchAsync`, men kun afsnit fra filer i mapperne (step 18: projektets mappe med undermapper til projekt-RAG). Der hentes flere kandidater fra FTS5 (mindst 400), før der filtreres på mapperne. Embeddings filtreres på mapperne, før de sammenlignes. |
| `GetAsync(Guid userId, Guid fileId, int ordinal)` | Ét afsnit, eller `null`. |
| `CountForFileAsync(Guid userId, Guid fileId)` | Antallet af afsnit i filen. |
| `DeleteForFileAsync(Guid userId, Guid fileId)` | Sletter filens afsnit, fx når en fil ikke længere kan læses som tekst. |
| `DeleteAllForUserAsync(Guid userId)` | Sletter alle brugerens afsnit. |
| `GetPendingEmbeddingsAsync(string model, int maxChars, int take)` | Afsnit i filer uden for papirkurven uden en embedding fra modellen på tværs af brugere (`EmbeddingWorker`), nyeste først, med teksten til embeddingen (højst `maxChars` tegn). |
| `SaveEmbeddingsAsync(string model, int maxChars, IReadOnlyList<(Guid Id, string Text, float[] Vector)> vectors)` | Gemmer vektorerne i én transaktion for de rækker, der stadig findes med samme tekst, og erstatter en ældre vektor (fx fra en anden model). En tom vektor betyder, at serveren afviste teksten. Antallet, der blev gemt. |
| `CountEmbeddingsAsync(string model)` | Antallet med en embedding fra modellen og i alt (status under **Modelroller**). |

Embeddingens tekst er overskrifterne og afsnittet (`DocumentChunkMapper.EmbeddingText`). Et afsnit ændres aldrig: en ny opdeling giver nye afsnit, og de gamle slettes med deres embeddings.

`DocumentSearchQuery` (i samme mappe) er en ren hjælper: den fjerner danske fyldord, sætter hvert ord i anførselstegn (så brugerens tekst aldrig bliver til FTS5-syntaks), lader ord på mindst 4 tegn matche længere ord med `*`, sætter `OR` imellem og bruger højst 16 ord. Har teksten både ord og tal, skal et fund have mindst ét af ordene: `(ord OR ord) AND (alle ordene og tallene)` (step 25, fundet i livetesten i step 18: "Hvad er 12 gange 14?" fandt "12. december"). Tal alene søges stadig som før.

## Søgeindekset
| Kolonne | Indhold |
|---|---|
| `ChunkId`, `FileId`, `UserId` | `UNINDEXED`. Guid som tekst med store bogstaver, ligesom EF Core gemmer dem. Søgningen filtrerer altid på `UserId`. |
| `FileName` | Filens navn. Triggeren `DocumentFiles_SearchRename` opdaterer det, når filen omdøbes. |
| `Heading` | Afsnittets overskrifter som sti, fx "Kundeportal POC › Arkitektur". |
| `Content` | Afsnittets tekst. |

Tokenizeren er `unicode61 remove_diacritics 0`, så "å" ikke bliver til "a". Der er ingen dansk ordstamme: "budgettet" finder ikke "budget", og "portal" finder ikke "kundeportalen". Det klarer embeddings (step 25), når rollen **Embeddings** har en model.

## Faldgruber
- I rå SQL skal en Guid sendes som `ToString().ToUpperInvariant()`, fordi EF Core gemmer den sådan i SQLite.
- Søgeindekset ændres kun af triggerne. Skriv aldrig selv i `DocumentChunkSearch`.
- Triggerne sletter med `WHERE "ChunkId" = …` på en kolonne uden indeks, så sletning og omdøbning gennemløber indekset. Det er hurtigt nok til en persons dokumenter, men ikke til millioner af afsnit.
- Filer i papirkurven beholder deres afsnit, så de kan gendannes uden ny opdeling. `SearchAsync` filtrerer dem fra.
- Embeddings sammenlignes i hukommelsen: søgningen henter brugerens vektorer for modellen (768 tal pr. afsnit med `embeddinggemma`) og regner cosinus. Det er hurtigt nok til en persons dokumenter (step 25, Beslutninger), men ikke til millioner af afsnit.
