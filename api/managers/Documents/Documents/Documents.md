# Documents (manager)

**Formål:** Brugerens dokumenter på tværs af mapper, filer og afsnit: siden **Dokumenter** i web (`DocumentsController`), vedhæftninger fra samtalen, papirkurven med oprydningen, konverteringen af gamle filer til Markdown og de fire dokumentværktøjer.
**Brug det når:** en handling rammer mapper og filer sammen (papirkurv, gendannelse, sletning for altid), når navne, størrelse og indhold skal tjekkes før gemning, når en fil skal laves til Markdown, eller når en sti som `Dokumenthotel/Projekter/Kundeportal/POC.md` skal slås op.
**Brug det ikke til:** RAG i samtalen (samtale-manageren bruger `IDocumentChunkRepository` direkte) eller opdeling i afsnit (det er `managers/Knowledge/`).
**Repositories og andet:** `IDocumentFolderRepository`, `IDocumentFileRepository`, `IDocumentChunkRepository`, `IConfiguration` (`Documents:TrashRetentionDays`), `TimeProvider` og de rene hjælpere `DocumentNames` og `extensions/DocumentFileHelper` (som bruger `extensions/MarkdownConverter`, step 53). Partial-filer: `DocumentManager.Folders.cs`, `.Files.cs`, `.Trash.cs`, `.Versions.cs`, `.Paths.cs` og `.Migration.cs`.

**Dokumenthotellet indeholder kun Markdown (step 54).** Alt, der uploades, vedhæftes i samtalen eller gemmes fra en mail, laves til Markdown, før det gemmes, og navnet får endelsen `.md` ("Rapport.docx" bliver "Rapport.md"). Originalen gemmes ikke. En fil, der ikke kan laves om, afvises med forklaringen fra `MarkdownConverter` og listen over det, der kan uploades. Filer fra før step 54 laves om af `DocumentMarkdownMigrationWorker` (`MigrateToMarkdownAsync`), og originalen bliver en version. Den eneste undtagelse er mødelyden (`.ogg`), som ikke er et dokument.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetTreeAsync(Guid userId)` | Rødderne med alle mapper som træ. Opretter rødderne første gang. |
| `GetFolderAsync(Guid userId, Guid? folderId)` | En mappe med sti, brødkrummer, undermapper og filer. Uden id: **Dokumenthotel**. `null`, når mappen ikke findes. |
| `GetFolderByPathAsync(Guid userId, string path)` | Som `GetFolderAsync` ud fra en sti. `null`, når stien ikke findes (`list_folder` viser selv rødderne ved en tom sti). |
| `GetFileAsync(Guid userId, Guid fileId)` | Filen med sti, teksten op til `MaxViewChars` (1.000.000 tegn) og `Conversion` (step 54: hvad filen er lavet af, originalens version og advarslerne, eller hvorfor den ikke kunne laves om). `IsText` er kun sat for Markdown. En PDF eller DOCX, der endnu ikke er lavet om, viser den læste tekst (`TextExtracted`). |
| `ReadTextAtPathAsync(Guid userId, string path, int offset, int length)` | Et stykke af en fil ud fra stien. Bruges af `read_file`. |
| `GetDownloadAsync(Guid userId, Guid fileId)` | Stien på disken, typen og navnet til download. |
| `GetChunkAsync(Guid userId, Guid fileId, int ordinal)` | Ét afsnit, fx en kilde fra et svar. |
| `SearchAsync(Guid userId, string query, int take)` | De bedste afsnit med sti og et uddrag på højst `ExcerptChars` (300) tegn. Hybrid med rollen **Embeddings**, når den kan bruges (step 25): forespørgslens embedding beregnes med `EmbeddingQuery` og gives til repositoriet. |
| `ExportDocxAsync(Guid userId, Guid fileId)` | Et Markdown-dokument (fx en leverance) som Word med `extensions/MarkdownDocxWriter` (step 25). `NotFound`, `NotText` for andre filer end `.md` og `TooLarge` over `MaxViewChars`. |
| `CreateFolderAsync`, `UpdateFolderAsync`, `TrashFolderAsync` | Opret, omdøb eller flyt, og læg i papirkurven. Navnet tjekkes med `DocumentNames`, og det må ikke være taget af en mappe eller fil i mappen. En mappe kan ikke flyttes ind i sig selv, og rødderne kan ikke ændres. |
| `CreateTextFileAsync(..., DocumentSource source)` | Opretter en Markdown-fil (`.md`, højst 1.000.000 tegn) med kilden `User` eller `Assistant`. En anden endelse giver `InvalidName` (`DocumentNames.NotMarkdown`). |
| `UploadFileAsync(Guid userId, Guid folderId, UploadDocumentDto upload)` | Tjekker navnet (originalens og navnet med `.md`), størrelsen (højst 25 MB) og at filen ikke er tom, laver filen til Markdown med `DocumentFileHelper.ToMarkdown` (billeder, gamle Office-formater, lyd, video, arkiver og programmer afvises på navnet, og starten af PDF, Word, Excel og PowerPoint tjekkes mod endelsen) og gemmer den som `<navn>.md` med kilden `Upload`. Resultatet har `ConvertedFrom` (originalens endelse, `null` for en `.md`) og `Warnings`. Kan filen ikke laves om: `InvalidContent` med forklaringen. Er navnet med `.md` taget: `NameExists`. |
| `AttachAsync(Guid userId, UploadDocumentDto upload)` | Som `UploadFileAsync`, men i **Dokumenthotel/Vedhæftninger**, som oprettes første gang. Et navn, der er taget, får et nummer. |
| `UpdateTextAsync(..., int? expectedVersion, DocumentSource source)` | Nyt indhold i en Markdown-fil (`NotText` for andre). Det tidligere indhold bliver en version. `VersionConflict`, når filen er ændret siden `expectedVersion`. |
| `UpdateFileAsync(Guid userId, Guid id, Guid folderId, string name)` | Omdøber og flytter en fil. Endelsen kan ikke ændres (`InvalidMove`): en Markdown-fil forbliver `.md`, og mødelyd forbliver `.ogg`. |
| `TrashFileAsync`, `GetTrashAsync`, `RestoreFolderAsync`, `RestoreFileAsync`, `PurgeFolderAsync`, `PurgeFileAsync`, `EmptyTrashAsync` | Papirkurven. Ved gendannelse kommer filerne tilbage før mappen, og ved sletning for altid forsvinder filerne før mappen. En fil, hvis mappe er væk, gendannes i **Dokumenthotel**. |
| `PurgeExpiredTrashAsync()` | Sletter det, der har ligget i papirkurven længere end `Documents:TrashRetentionDays` dage (standard 30, 0 = aldrig), for alle brugere, højst 200 mapper og 200 filer pr. gennemløb. Bruges af `DocumentTrashWorker`. |
| `MigrateToMarkdownAsync(int take)` | Step 54, `DocumentMarkdownMigrationWorker`: laver op til `take` (1-100) filer, der ikke er Markdown eller mødelyd, om til Markdown på tværs af brugere, også i papirkurven. Originalen bliver en version, navnet får `.md` (er det taget, fx "Rapport (fra pdf).md"), og filen indekseres igen. `ContentUpdatedAt` og `ContentSource` er uændrede. En fil, der ikke kan laves om (fx en scannet PDF), får fejlen gemt (`MarkConversionFailedAsync`) og en advarsel i loggen og prøves ikke igen, før indholdet ændres. Giver antallet, der er fundet, lavet om og fejlet. |
| `GetVersionsAsync`, `GetVersionAsync`, `RestoreVersionAsync` | Versionerne og gendannelse. Det nuværende indhold bliver selv en version. En version i et andet format end filen (originalen fra før konverteringen) kan kun ses: gendannelse giver `OriginalFormat`. |
| `CreateFolderAtPathAsync`, `CreateFileAtPathAsync` | Opretter en mappe eller en fil ud fra en sti og opretter de mapper i stien, der mangler. Bruges af `create_folder` og `create_file`. Filnavnet tjekkes, før mapperne oprettes, så en fil med en forkert endelse ikke efterlader tomme mapper. |
| `EditFileAtPathAsync(..., string? content, string? find, string? replace, ...)` | Retter en Markdown-fil med hele indholdet (`content`) eller ved at erstatte én forekomst (`find` og `replace`). `find` skal findes præcis én gang. |
| `MoveFileAtPathAsync`, `MoveFolderAtPathAsync` | Omdøber og flytter ud fra stier. Målmappen skal findes, og en fils endelse kan ikke ændres. |
| `TrashFileAtPathAsync`, `TrashFolderAtPathAsync` | Lægger i papirkurven ud fra en sti. |

Udfald returneres som `DocumentResultDto<T>` med `DocumentOutcome` (`Success`, `NotFound`, `NameExists`, `InvalidName`, `InvalidContent`, `TooLarge`, `NotText`, `RootLocked`, `InvalidMove`, `VersionConflict`, `TextNotFound` eller `OriginalFormat`) og en dansk besked, som controlleren og værktøjerne viser (`managers.md` regel 5). Controlleren svarer `404` for `NotFound`, `409` for `NameExists`, `VersionConflict` og `OriginalFormat` og `400` for resten.

## Faldgruber
- Manageren skriver ikke atomart på tværs af repositories (`managers.md` regel 8). Rækkefølgen gør, at en handling, der stopper midt i, kan gentages: filer før mapper ved sletning, filer før mappen ved gendannelse.
- Navne sammenlignes uden forskel på store og små bogstaver, og en mappe og en fil i samme mappe kan heller ikke hedde det samme.
- Stier skrives med `/` og starter altid med en rod (`Dokumenthotel`, `Møder` eller `Projekter`). Navne må ikke indeholde `/`, så en sti kan aldrig pege uden for brugerens egne mapper.
- Uploadede filer, vedhæftninger og filer fra mail og nettet er indhold udefra. Det er kilden (`Source`), der bestemmer det, ikke typen, og konverteringen til Markdown ændrer ikke kilden.
- Konverteringen sker i hukommelsen (højst 25 MB ind og 1.000.000 tegn ud), mens anmodningen venter, og i `MigrateToMarkdownAsync` i `Task.Run`. Der gemmes kun Markdown.
- `MigrateToMarkdownAsync` laver kun en fil om, når den stadig har det navn og den version, den havde, da den blev læst, så en rettelse imens aldrig overskrives. Næste gennemløb tager den.
