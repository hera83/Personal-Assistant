# MeetingReports (repository)

**Formål:** mødereferaterne (step 16): ét referat pr. møde med status, resumé og punkterne (hovedpunkter, beslutninger og åbne spørgsmål). Under mødet (step 17) har referatet status `Live`, og beslutninger, der er foreslået under mødet, er punkter med `LiveStatus` (`Suggested`, `Confirmed` eller `Rejected`).
**Brug det når:** opgaven handler om et mødes referat, dets punkter eller `Referat.md` i mødets mappe.
**Brug det ikke til:** opgaverne (`repositories/TaskItems/`), leverancerne (`repositories/Deliverables/`) eller transskriptionen (`repositories/TranscriptSegments/`).
**Tabeller/filer:** `MeetingReports` og `MeetingReportItems` (punkterne ejes af referatet, `repositories.md` regel 4). Referatet slettes med mødet (cascade), og `ReportFileId` peger på `Referat.md` i dokumenterne (`SET NULL`).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetByMeetingAsync(Guid userId, Guid meetingId)` | Referatet med punkterne sorteret efter type og rækkefølge, eller `null`. |
| `EnsureAsync(Guid userId, Guid meetingId, MeetingReportStatus status)` | Opretter referatet med status eller giver det, der findes. To kald samtidig giver ét referat (unikt indeks på `MeetingId`). `null`, når mødet ikke findes. |
| `GetStoppedMeetingsWithoutReportAsync(int take)` | Stoppede møder uden referat eller med et referat, der stadig har status `Live`, på tværs af brugere (baggrundsjobbet). |
| `GetLiveMeetingsAsync()` | Møder, der optager, med hvor langt forslagene er nået (`LiveExtractedMs` og `LiveExtractedAt`), på tværs af brugere (step 17, baggrundsjobbet). |
| `GetLiveItemsAsync(Guid userId, Guid meetingId)` | Mødets forslag til beslutninger i alle tre tilstande. |
| `GetLiveItemAsync(Guid userId, Guid itemId)` | Ét forslag med mødets id og referatets status (`LiveItemDto`), eller `null`. |
| `AddLiveItemsAsync(Guid userId, Guid meetingId, IReadOnlyList<SaveMeetingReportItemDto> items)` | Nye forslag til beslutninger sidst på listen. Referatet skal findes (`EnsureAsync` med `Live`). |
| `UpdateLiveItemAsync(Guid userId, Guid itemId, LiveSuggestionStatus status, string? text)` | Bekræft eller afvis, evt. med en ny tekst. Et bekræftet forslag bliver besluttet (`Decided`). `null`, når forslaget ikke findes. |
| `SetLiveExtractedAsync(Guid userId, Guid meetingId, long extractedMs, DateTime extractedAt)` | Hvor langt i transskriptionen udtrækket er nået, og hvornår. |
| `GetNextPendingAsync()` | Det ældste referat i kø, hvis mødet ikke står i kø til eller er ved at blive transskriberet igen (baggrundsjobbet). |
| `SetStatusAsync(Guid userId, Guid meetingId, MeetingReportStatus status, string? error)` | Status og fejlen (`null` rydder den). |
| `SaveGeneratedAsync(Guid userId, Guid meetingId, GeneratedMeetingReportDto dto)` | Et nyt referat fra modellen: resuméet og punkterne erstattes, og det er et udkast igen (`Ready`, `ReviewedAt = null`). Bekræftede og afviste forslag fra mødet bliver: de bekræftede står først blandt beslutningerne, og de afviste vises aldrig. |
| `UpdateSummaryAsync(Guid userId, Guid meetingId, string summary, IReadOnlyList<string> keyPoints)` | Brugerens resumé og hovedpunkter. `Empty` og `Failed` bliver `Ready`. |
| `ReplaceItemsAsync(Guid userId, Guid meetingId, MeetingReportItemKind kind, IReadOnlyList<SaveMeetingReportItemDto> items)` | Alle beslutninger eller alle åbne spørgsmål i listens rækkefølge med oprindelse, kildespor og `LiveStatus` (brugerens rettelser). Afviste forslag fra mødet bliver. |
| `SetReviewedAsync(Guid userId, Guid meetingId, DateTime? reviewedAt)` | Gennemset, eller et udkast igen (`null`). |
| `SetReportFileAsync(Guid userId, Guid meetingId, Guid? fileId, DateTime writtenAt)` | `Referat.md` og referatets `UpdatedAt`, da filen blev skrevet. |
| `GetOutdatedFilesAsync(DateTime changedBefore, int take)` | Færdige referater, der er ændret, siden `Referat.md` blev skrevet, og som har stået stille siden `changedBefore` (baggrundsjobbet). |
| `TouchAsync(Guid userId, Guid meetingId)` | Referatet er ændret uden for tabellen (fx en opgave), så `Referat.md` skrives igen. |
| `ResetGeneratingAsync()` | Ved opstart: referater, der var ved at blive lavet, kommer i kø igen. |
| `DeleteAllForUserAsync(Guid userId)` | Sletter brugerens referater med punkterne (`managers/UserData/`). |

## Faldgruber
- `GetByMeetingAsync` viser kun punkter uden `LiveStatus` og bekræftede forslag. Forslag, der venter, og afviste forslag hentes med `GetLiveItemsAsync`.
- Kildesporene (`SourceMs`) er en JSON-kolonne (EF Cores primitive samlinger). Projicér listen direkte og aldrig med `.ToList()`: så skal EF bruge `APPLY`, som SQLite ikke kan.
- `GetStoppedMeetingsWithoutReportAsync`, `GetLiveMeetingsAsync`, `GetNextPendingAsync`, `GetOutdatedFilesAsync` og `ResetGeneratingAsync` er uden `userId` og bruges kun af baggrundsjobbene via manageren.
