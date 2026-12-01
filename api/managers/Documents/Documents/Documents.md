# Documents (manager)

**Formål:** Brugerens dokumenter på tværs af mapper, filer og afsnit: siden **Dokumenter** i web (`DocumentsController`), vedhæftninger fra samtalen, papirkurven med oprydningen og de fire dokumentværktøjer.
**Brug det når:** en handling rammer mapper og filer sammen (papirkurv, gendannelse, sletning for altid), når navne, typer, størrelse og indhold skal tjekkes før gemning, eller når en sti som `Dokumenthotel/Projekter/Kundeportal/POC.md` skal slås op.
**Brug det ikke til:** RAG i samtalen (samtale-manageren bruger `IDocumentChunkRepository` direkte) eller opdeling i afsnit (det er `managers/Knowledge/`).
**Repositories og andet:** `IDocumentFolderRepository`, `IDocumentFileRepository`, `IDocumentChunkRepository`, `IConfiguration` (`Documents:TrashRetentionDays`), `TimeProvider` og de rene hjælpere `DocumentNames`, `Utf8ValidatingStream` og `extensions/DocumentFileHelper`. Partial-filer: `DocumentManager.Folders.cs`, `.Files.cs`, `.Trash.cs`, `.Versions.cs` og `.Paths.cs`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetTreeAsync(Guid userId)` | Rødderne med alle mapper som træ. Opretter rødderne første gang. |
| `GetFolderAsync(Guid userId, Guid? folderId)` | En mappe med sti, brødkrummer, undermapper og filer. Uden id: **Dokumenthotel**. `null`, når mappen ikke findes. |
| `GetFolderByPathAsync(Guid userId, string path)` | Som `GetFolderAsync` ud fra en sti. `null`, når stien ikke findes (`list_folder` viser selv rødderne ved en tom sti). |
| `GetFileAsync(Guid userId, Guid fileId)` | Filen med sti og, for tekstfiler, teksten op til `MaxViewChars` (1.000.000 tegn). |
| `ReadTextAtPathAsync(Guid userId, string path, int offset, int length)` | Et stykke af en tekstfil ud fra stien. Bruges af `read_file`. |
| `GetDownloadAsync(Guid userId, Guid fileId)` | Stien på disken, typen og navnet til download. |
| `GetChunkAsync(Guid userId, Guid fileId, int ordinal)` | Ét afsnit, fx en kilde fra et svar. |
| `SearchAsync(Guid userId, string query, int take)` | De bedste afsnit med sti og et uddrag på højst `ExcerptChars` (300) tegn. Hybrid med rollen **Embeddings**, når den kan bruges (step 25): forespørgslens embedding beregnes med `EmbeddingQuery` og gives til repositoriet. |
| `ExportDocxAsync(Guid userId, Guid fileId)` | Et Markdown-dokument (fx en leverance) som Word med `extensions/MarkdownDocxWriter` (step 25). `NotFound`, `NotText` for andre filer end `.md` og `TooLarge` over `MaxViewChars`. |
| `CreateFolderAsync`, `UpdateFolderAsync`, `TrashFolderAsync` | Opret, omdøb eller flyt, og læg i papirkurven. Navnet tjekkes med `DocumentNames`, og det må ikke være taget af en mappe eller fil i mappen. En mappe kan ikke flyttes ind i sig selv, og rødderne kan ikke ændres. |
| `CreateTextFileAsync(..., DocumentSource source)` | Opretter en tekstfil (`.md`, `.txt` eller `.csv`) med kilden `User` eller `Assistant`. |
| `UploadFileAsync(Guid userId, Guid folderId, UploadDocumentDto upload)` | Tjekker størrelse (højst 25 MB), endelse og starten af filen (`DocumentFileHelper.MatchesSignature`), og at tekstfiler er UTF-8 uden nul-tegn, mens filen streames til disken (`Utf8ValidatingStream`). Kilden er `Upload`. |
| `AttachAsync(Guid userId, UploadDocumentDto upload)` | Som `UploadFileAsync`, men i **Dokumenthotel/Vedhæftninger**, som oprettes første gang. Et navn, der er taget, får et nummer. |
| `UpdateTextAsync(..., int? expectedVersion, DocumentSource source)` | Nyt indhold i en tekstfil. Det tidligere indhold bliver en version. `VersionConflict`, når filen er ændret siden `expectedVersion`. |
| `UpdateFileAsync(Guid userId, Guid id, Guid folderId, string name)` | Omdøber og flytter en fil. Kun tekstfiler kan skifte endelse, og kun til en anden tekstendelse. |
| `TrashFileAsync`, `GetTrashAsync`, `RestoreFolderAsync`, `RestoreFileAsync`, `PurgeFolderAsync`, `PurgeFileAsync`, `EmptyTrashAsync` | Papirkurven. Ved gendannelse kommer filerne tilbage før mappen, og ved sletning for altid forsvinder filerne før mappen. En fil, hvis mappe er væk, gendannes i **Dokumenthotel**. |
| `PurgeExpiredTrashAsync()` | Sletter det, der har ligget i papirkurven længere end `Documents:TrashRetentionDays` dage (standard 30, 0 = aldrig), for alle brugere, højst 200 mapper og 200 filer pr. gennemløb. Bruges af `DocumentTrashWorker`. |
| `GetVersionsAsync`, `GetVersionAsync`, `RestoreVersionAsync` | Versionerne og gendannelse. Det nuværende indhold bliver selv en version. |
| `CreateFolderAtPathAsync`, `CreateFileAtPathAsync` | Opretter en mappe eller en fil ud fra en sti og opretter de mapper i stien, der mangler. Bruges af `create_folder` og `create_file`. |
| `EditFileAtPathAsync(..., string? content, string? find, string? replace, ...)` | Retter en tekstfil med hele indholdet (`content`) eller ved at erstatte én forekomst (`find` og `replace`). `find` skal findes præcis én gang. |
| `MoveFileAtPathAsync`, `MoveFolderAtPathAsync` | Omdøber og flytter ud fra stier. Målmappen skal findes. |
| `TrashFileAtPathAsync`, `TrashFolderAtPathAsync` | Lægger i papirkurven ud fra en sti. |

Udfald returneres som `DocumentResultDto<T>` med `DocumentOutcome` (`Success`, `NotFound`, `NameExists`, `InvalidName`, `InvalidContent`, `TooLarge`, `NotText`, `RootLocked`, `InvalidMove`, `VersionConflict` eller `TextNotFound`) og en dansk besked, som controlleren og værktøjerne viser (`managers.md` regel 5). Controlleren svarer `404` for `NotFound`, `409` for `NameExists` og `VersionConflict` og `400` for resten.

## Faldgruber
- Manageren skriver ikke atomart på tværs af repositories (`managers.md` regel 8). Rækkefølgen gør, at en handling, der stopper midt i, kan gentages: filer før mapper ved sletning, filer før mappen ved gendannelse.
- Navne sammenlignes uden forskel på store og små bogstaver, og en mappe og en fil i samme mappe kan heller ikke hedde det samme.
- Stier skrives med `/` og starter altid med en rod (`Dokumenthotel`, `Møder` eller `Projekter`). Navne må ikke indeholde `/`, så en sti kan aldrig pege uden for brugerens egne mapper.
- Uploadede filer, vedhæftninger og filer fra mail og nettet er indhold udefra. Det er kilden (`Source`), der bestemmer det, ikke typen.
