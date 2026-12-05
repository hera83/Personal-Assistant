# DocumentFiles (repository)

**Formål:** Filerne i brugernes dokumenter: rækkerne med metadata, selve filerne på disken, filernes versioner, filernes del af papirkurven og køen til indekseringen.
**Brug det når:** en fil skal gemmes, læses, hentes, rettes, omdøbes, flyttes, lægges i papirkurven, gendannes, slettes for altid, eller når en version skal vises eller gendannes.
**Brug det ikke til:** mapper (det er `repositories/DocumentFolders/`) eller søgning i filernes tekst (det er `repositories/DocumentChunks/`). Tjek af navn, type, størrelse og indhold sker i `managers/Documents/`, før repositoriet kaldes.
**Tabeller/filer:** `DocumentFiles` (modellen `DocumentFile`), `DocumentFileVersions` (modellen `DocumentFileVersion`, ejes af filen, `repositories.md` regel 4) og `DocumentFileConversions` (modellen `DocumentFileConversion`, step 54: hvad en fil er lavet af, ejes af filen og slettes med den via cascade), alle bruger-ejede, og filerne i `app_files/DocumentFiles/<guid><endelse>` (`files.md`).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetByIdAsync(Guid userId, Guid id)` | Én fil uden for papirkurven, eller `null`. |
| `GetInTrashAsync(Guid userId, Guid id)` | En fil, der selv er lagt i papirkurven (ikke en, der fulgte med en mappe), eller `null`. |
| `GetByIdsAsync(Guid userId, IReadOnlyCollection<Guid> ids)` | Filerne uden for papirkurven blandt id'erne. Bruges til vedhæftninger. |
| `GetInFolderAsync(Guid userId, Guid folderId)` | Filerne i mappen uden for papirkurven. |
| `GetNamesAsync(Guid userId)` | Id, mappe, navn og `ContentUpdatedAt` for alle brugerens filer uden for papirkurven, uden indhold (step 62): titeltræet og navnesøgningen (`managers/Documents/DocumentLookup`). |
| `CreateAsync(Guid userId, CreateDocumentFileDto dto)` | Streamer indholdet til en ny fil og gemmer derefter rækken med version 1 og `IndexState = Pending`. Er `ConvertedFrom` sat (step 54: filen er lavet til Markdown), gemmes også en række i `DocumentFileConversions` med endelsen og advarslerne (`ConversionWarnings`). Fejler databasen, slettes filen igen. |
| `GetConversionAsync(Guid userId, Guid fileId)` | Hvad filen er lavet af (step 54): endelsen, originalens versionsnummer og id (når versionen stadig findes), advarslerne og fejlen, når filen ikke kunne laves om. `null` for en fil, der altid har været Markdown. |
| `GetMarkdownMigrationCandidatesAsync(int take)` | Filer for alle brugere, også i papirkurven, der ikke er Markdown (`.md`) og ikke er mødelyd (`.ogg` eller en `audio/`-type), ældste først (step 54). Filer, hvis nuværende version ikke kunne laves om (`FailedVersion`), springes over. Kun til `DocumentMarkdownMigrationWorker` via `managers/Documents/`. |
| `ConvertToMarkdownAsync(ConvertDocumentFileDto dto)` | Laver en eksisterende fil om til Markdown (step 54), kun når filen stadig har `ExpectedVersion` og `ExpectedName`. Skriver Markdown til en ny fil, gemmer originalen som en version, sætter navnet (unikt blandt alle filer i mappen, også i papirkurven, og `TakenNames`, ellers med `NameLabel`, fx "Rapport (fra pdf).md"), typen `text/markdown`, størrelsen og en ny version, og filen skal indekseres igen. `ContentUpdatedAt` og `ContentSource` ændres ikke: indholdet er det samme. Gemmer rækken i `DocumentFileConversions` med originalens version. Fejler databasen, slettes den nye fil. `null`, når filen er ændret, slettet eller ikke findes. |
| `MarkConversionFailedAsync(Guid userId, Guid fileId, int version, string convertedFrom, string error)` | Gemmer, at filen ikke kunne laves om i den version (step 54), så den ikke prøves igen, før indholdet ændres. |
| `UpdateContentAsync(Guid userId, Guid id, UpdateDocumentFileContentDto dto)` | Skriver det nye indhold til en ny fil, og det nuværende indhold bliver en version. Versionsnummeret tælles op, filen skal indekseres igen, og der gemmes højst `MaxVersions` (20) versioner, så de ældste slettes med deres filer. `null`, når filen ikke findes. |
| `UpdateAsync(Guid userId, Guid id, Guid folderId, string name, string contentType)` | Omdøber og flytter. Skifter typen, skal filen indekseres igen (fra step 54 kan endelsen ikke ændres, så det sker ikke længere fra appen). |
| `GetContentAsync(Guid userId, Guid id)` | Den absolutte sti, typen og navnet til download, eller `null`, når rækken eller filen mangler. |
| `ReadTextAsync(Guid userId, Guid id, int maxChars)` | Teksten op til `maxChars` tegn, og om den er afkortet: UTF-8 for tekstfiler, og for PDF og DOCX teksten læst ud af filen med `extensions/DocumentTextExtractor` (step 25, PdfPig og DocumentFormat.OpenXml) med `Extracted`. DOCX bliver Markdown med overskrifter, lister og tabeller. En PDF eller DOCX, der ikke kan læses, giver `Unreadable` og en advarsel i loggen. `null`, når filen ikke findes. |
| `TrashAsync(Guid userId, Guid id, DateTime deletedAt)` | Lægger filen i papirkurven. `false`, når den ikke findes. |
| `TrashInFoldersAsync(Guid userId, IReadOnlyCollection<Guid> folderIds, Guid trashedWithId, DateTime deletedAt)` | Lægger filerne i mapperne i papirkurven sammen med mappen `trashedWithId`. |
| `RestoreAsync(Guid userId, Guid id, Guid folderId)` | Gendanner filen i mappen. Er navnet taget, får den "(gendannet)". `null`, når den ikke ligger i papirkurven. |
| `RestoreTrashedWithAsync(Guid userId, Guid trashedWithId)` | Gendanner de filer, der fulgte med mappen i papirkurven. |
| `GetTrashAsync(Guid userId)` | Filerne, der selv er lagt i papirkurven, nyeste først. |
| `GetExpiredTrashAsync(DateTime deletedBefore, int take)` | Filer for alle brugere, der er lagt i papirkurven før tidspunktet. Bruges af oprydningen. |
| `PurgeAsync(Guid userId, IReadOnlyCollection<Guid> ids)` | Sletter filerne for altid: rækkerne (versioner og afsnit følger med) og derefter filerne på disken, også versionernes. |
| `PurgeInFoldersAsync(Guid userId, IReadOnlyCollection<Guid> folderIds)` | Som `PurgeAsync` for alle filer i mapperne, også dem, der lå i papirkurven hver for sig. |
| `GetVersionsAsync(Guid userId, Guid fileId)` | Filens tidligere versioner, nyeste først, eller `null`, når filen ikke findes. |
| `GetVersionAsync(Guid userId, Guid versionId)` | Én version, eller `null`. |
| `ReadVersionTextAsync(Guid userId, Guid versionId, int maxChars)` | Versionens tekst op til `maxChars` tegn. For en original i PDF eller DOCX (step 54) teksten læst ud af filen som i `ReadTextAsync`. |
| `RestoreVersionAsync(Guid userId, Guid versionId, DocumentSource contentSource)` | Kopierer versionen til en ny fil og gør den til filens indhold. Det nuværende indhold bliver selv en version. |
| `GetPendingIndexAsync(int take)` | Filer for alle brugere, der venter på indeksering, ældste ændring først. Ikke filer i papirkurven. |
| `SetIndexStateAsync(Guid id, int version, DocumentIndexState state)` | Sætter `IndexState`, men kun hvis filen stadig har versionen. Er filen rettet imens, bliver den stående som `Pending`. |
| `DeleteAllForUserAsync(Guid userId)` | Sletter alle brugerens filer, versioner og afsnit og filerne på disken. Bruges af `managers/UserData/` før mapperne. |
| `BeginRecording(string extension)` | Mødeoptagelser (step 15): stien til en ny fil i `app_files/DocumentFiles/`, som optagelsen skriver til, mens mødet varer. Filen har ingen række endnu. |
| `CompleteRecordingAsync(Guid userId, CompleteDocumentRecordingDto dto)` | Giver en færdig optagelse sin række i mødets mappe med filens størrelse og kilden `Meeting`. Har filen allerede sin række, gives den. `null`, hvis filen ikke findes. |
| `DeleteRecordingAsync(string relativePath)` | Sletter en optagelse uden række (en afbrudt optagelse, når mødet eller brugeren slettes). `false`, hvis stien ikke er en optagelse, eller filen har en række. |

## Faldgruber
- En version ændres aldrig: nyt indhold og en gendannet version skrives altid til en ny fil. Derfor kan en download af en version, der er i gang, ikke blive afbrudt af en rettelse.
- Kan en fil på disken ikke slettes, fordi den er i brug (fx en download på Windows), bliver den liggende uden række, frem for at en sletning, der allerede er gemt i databasen, fejler. Det logges som en advarsel med filens sti i `app_files/`, så den kan slettes i hånden (afvigelse fra `files.md` regel 5, se projektfilen).
- `Name` er det navn, brugeren ser og kan ændre, og det bruges ved download. `OriginalFileName` er navnet, filen blev uploadet med. Ingen af dem bruges på disken.
- `Source` er filens kilde (`User`, `Assistant`, `Upload`, `Mail`, `Web` eller `Meeting`) og ændres aldrig. `ContentSource` er, hvem der sidst skrev indholdet. `Upload`, `Mail`, `Web` og `Meeting` (det, deltagerne i et møde sagde) regnes som indhold udefra (`tools.md` regel 11).
- En mødeoptagelse skrives til sin fil, mens mødet varer, og får først sin række, når optagelsen stopper (udvidelse af `files.md` regel 5, se projektfilen). Slet aldrig en optagelses fil direkte: `DeleteRecordingAsync` sletter kun en fil uden række.
- Metoderne til oprydning, indeksering og konvertering (`GetExpiredTrashAsync`, `GetPendingIndexAsync`, `SetIndexStateAsync`, `GetMarkdownMigrationCandidatesAsync`, `ConvertToMarkdownAsync` og `MarkConversionFailedAsync`) går på tværs af brugere og må kun bruges af baggrundsjobbene via managerne.
- Alle filer i dokumenterne er Markdown fra step 54 (undtagen mødelyden). Repositoriet gemmer det, det får: managerens tjek sørger for, at det er Markdown. `DocumentFileConversions` er en egen tabel og ikke kolonner på `DocumentFiles`, fordi SQLite bygger tabellen om, når en kolonne ændres, og søgeindeksets triggere på tabellen ville forsvinde.
- Originalen fra før konverteringen er en almindelig version og ryddes op som de andre efter `MaxVersions`. `GetConversionAsync` giver derfor kun `OriginalVersionId`, når versionen stadig findes.
