# TaskItems (repository)

**Formål:** opgaverne (step 16): fra et mødes referat og dem, brugeren selv tilføjer. En selvstændig tabel, så opgaver i step 18 også kan høre til projekter.
**Brug det når:** opgaven handler om opgaver med ansvarlig, frist og afkrydsning.
**Brug det ikke til:** referatets andre punkter (`repositories/MeetingReports/`).
**Tabeller/filer:** `TaskItems`. Mødets opgaver slettes med mødet (cascade). `MeetingReportId` er referatet, opgaven kom fra (`null` = brugeren tilføjede den). `LiveStatus` (`Suggested`, `Confirmed` eller `Rejected`, step 17) er sat på opgaver, der er foreslået under mødet.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetForMeetingAsync(Guid userId, Guid meetingId)` | Mødets opgaver: referatets først, så brugerens egne, i rækkefølge. Forslag fra mødet kun, når de er bekræftet. |
| `GetLiveForMeetingAsync(Guid userId, Guid meetingId)` | Mødets forslag til opgaver i alle tre tilstande (step 17). |
| `AddLiveAsync(Guid userId, Guid meetingId, Guid reportId, IReadOnlyList<CreateTaskItemDto> tasks)` | Nye forslag til opgaver (`Suggested`) på mødets referat. |
| `UpdateLiveAsync(Guid userId, Guid id, LiveSuggestionStatus status, UpdateTaskItemDto? edit)` | Bekræft eller afvis, evt. med brugerens rettelse. En bekræftet eller rettet opgave bliver besluttet (`Decided`). `null`, når opgaven ikke findes. |
| `GetByIdAsync(Guid userId, Guid id)` | Én opgave, eller `null`. |
| `CreateAsync(Guid userId, CreateTaskItemDto dto)` | En ny opgave sidst i sin liste. |
| `ReplaceForReportAsync(Guid userId, Guid meetingId, Guid reportId, IReadOnlyList<CreateTaskItemDto> tasks)` | Et nyt referats opgaver erstatter de gamle fra referatet. Brugerens egne og de bekræftede og afviste forslag fra mødet bliver. |
| `UpdateAsync(Guid userId, Guid id, UpdateTaskItemDto dto)` | Titel, ansvarlig, frist og oprindelse. Kildesporene bliver. |
| `SetDoneAsync(Guid userId, Guid id, bool done, DateTime now)` | Afkrydsning med tidspunktet. |
| `DeleteAsync(Guid userId, Guid id)` | `true`, hvis opgaven fandtes. |
| `GetForProjectAsync(Guid userId, Guid projectId)` | Projektets egne opgaver (`ProjectId`) og opgaverne fra projektets møder (step 18), uden forslag, der ikke er bekræftet. Åbne først med den nærmeste frist øverst. |
| `GetOpenAsync(Guid userId, int take)` | De åbne opgaver med den nærmeste frist først og opgaver uden frist sidst (**Overblik**). |
| `CountOpenByProjectAsync(Guid userId)` | Antallet af åbne opgaver pr. projekt, også dem fra projektets møder. |
| `GetDueOnAsync(DateOnly dueDate)` | Jobbet (step 19): åbne opgaver med fristen på tværs af brugere, med projektet (også gennem mødet), til "Opgave med frist i morgen". |
| `DeleteAllForUserAsync(Guid userId)` | Sletter brugerens opgaver (`managers/UserData/`). |

## Faldgruber
- `SourceMs` er en JSON-kolonne. Projicér den direkte og aldrig med `.ToList()` (SQLite kan ikke `APPLY`).
