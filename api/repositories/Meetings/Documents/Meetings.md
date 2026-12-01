# Meetings (repository)

**Formål:** møderne (step 15): titel, deltagere (navn og evt. e-mail), samtykke, status (`Ready`, `Recording`, `Paused` eller `Stopped`), tidspunkter og længde, mødets mappe og filer i dokumenterne, stien til lydfilen, mens der optages, noter og markeringer (beslutning eller opgave).
**Brug det når:** opgaven handler om et møde: siden **Møder**, optagelsen, værktøjerne **Find møde** og **Hent transskription** og svar i møder.
**Brug det ikke til:** det, der blev sagt (det er `repositories/TranscriptSegments/`), og lyden og transskriptionen som filer (det er `repositories/DocumentFiles/`).
**Tabeller/filer:** `Meetings`, `MeetingParticipants`, `MeetingNotes` og `MeetingMarkers` (deltagere, noter og markeringer bruges kun gennem mødet og ejes her, `repositories.md` regel 4). Status og typen af markering gemmes som tekst.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `CreateAsync(Guid userId, CreateMeetingDto dto)` | Opretter mødet med deltagerne i rækkefølge, samtykkets tidspunkt og mappen. |
| `GetByIdAsync(Guid userId, Guid id)` | Mødet med deltagere, noter og markeringer, eller `null`. |
| `GetAllAsync(Guid userId)` | Brugerens møder, nyeste først (startet eller oprettet), med antallet af deltagere. |
| `SearchAsync(Guid userId, IReadOnlyList<string> words, int take)` | Møder, hvor titlen eller en deltagers navn indeholder et af ordene, flest ord først. |
| `UpdateAsync(Guid userId, Guid id, UpdateMeetingDto dto)` | Titel og deltagere, eller `null`. |
| `StartRecordingAsync(Guid userId, Guid id, string recordingPath, DateTime startedAt)` | Status `Recording`, lydfilens sti og starttidspunktet første gang. `false`, hvis mødet ikke findes. |
| `SetRecordingStateAsync(Guid userId, Guid id, MeetingStatus status, long durationMs)` | Pause eller videre og længden. Ændrer ikke et stoppet møde. |
| `UpdateDurationAsync(Guid userId, Guid id, long durationMs)` | Længden indtil nu (kun større), så den er kendt, hvis api genstartes. |
| `CompleteRecordingAsync(Guid userId, Guid id, CompleteMeetingRecordingDto dto)` | Status `Stopped`, sluttidspunkt, længde og filerne. Stien til lydfilen ryddes. |
| `GetInterruptedAsync()` | Møder, der optager eller holder pause, på tværs af brugere (oprydning ved opstart). |
| `AddNoteAsync` / `DeleteNoteAsync` | En note med evt. tidspunkt i optagelsen. |
| `AddMarkerAsync` / `DeleteMarkerAsync` | En markering (beslutning eller opgave) på et tidspunkt med evt. tekst. |
| `DeleteAsync(Guid userId, Guid id)` | Sletter mødet med deltagere, noter, markeringer og transskription (cascade). Mappen og filerne lægges i papirkurven af manageren. |
| `GetRecordingPathsAsync(Guid userId)` | Lydfilernes stier, også dem uden række (sletning af brugerens data). |
| `DeleteAllForUserAsync(Guid userId)` | Sletter alle brugerens møder (`managers/UserData/`). |
| `SetRetranscriptionAsync(Guid userId, Guid id, RetranscriptionStatus status, string? error, DateTime? at)` | Transskribér igen (step 16): status, fejlen (`null` rydder den) og tidspunktet, når den er færdig. |
| `GetNextRetranscriptionAsync()` | Det møde, der har stået længst i kø til Transskribér igen, på tværs af brugere (`MeetingReportWorker`). |
| `ResetRunningRetranscriptionsAsync()` | Ved opstart: Transskribér igen, der var i gang, kommer i kø igen. |
| `GetPendingMemoryAsync(int take)` | Stoppede møder med et færdigt referat, som hukommelsens baggrundsjob ikke har set, på tværs af brugere (`MemoryWorker`). |
| `SetMemoryProcessedAsync(Guid userId, Guid id, DateTime processedAt)` | Hukommelsens baggrundsjob har set mødet. |
| `SetProjectAsync(Guid userId, Guid id, Guid? projectId)` | Knytter mødet til projektet (step 18), eller fjerner det med `null`. `false`, når mødet ikke er brugerens. |
| `GetForProjectAsync(Guid userId, Guid projectId)` | Projektets møder, nyeste først. |
| `CountByProjectAsync(Guid userId)` | Antallet af møder pr. projekt. |

## Faldgruber
- `RecordingPath` peger på en fil i `app_files/DocumentFiles/`, som først får sin række, når optagelsen stopper. Slet aldrig filen direkte: brug `IDocumentFileRepository.DeleteRecordingAsync`, som kun sletter en fil uden række.
- `GetInterruptedAsync`, `GetNextRetranscriptionAsync`, `ResetRunningRetranscriptionsAsync` og `GetPendingMemoryAsync` er de eneste metoder uden `userId`. De bruges kun af baggrundsjobbene via managerne.
