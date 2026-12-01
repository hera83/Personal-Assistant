# Projects (repository)

**Formål:** projekterne som arbejdsrum (step 18): navn, beskrivelse, status, tags, projektets mappe og noterne.
**Brug det når:** opgaven handler om brugerens projekter eller deres noter.
**Brug det ikke til:** samtalernes, mødernes og opgavernes tilknytning til projektet (de ejes af `repositories/Conversations/`, `repositories/Meetings/` og `repositories/TaskItems/`) eller filerne i projektets mappe (`repositories/DocumentFiles/`).
**Tabeller/filer:** `Projects` og `ProjectNotes` (noterne bruges kun gennem projektet, `repositories.md` regel 4). `FolderId` er projektets mappe "Projekter/<navn>" (`SET NULL`, når mappen slettes for altid). Bruger-ejet.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync(Guid userId)` | Brugerens projekter sorteret efter navn (dansk, uden forskel på store og små bogstaver). |
| `GetByIdAsync(Guid userId, Guid id)` | Ét projekt, eller `null`. |
| `NameTakenAsync(Guid userId, string name, Guid? exceptId)` | Om et andet af brugerens projekter har navnet uden forskel på store og små bogstaver, også æ, ø og å. |
| `CreateAsync(Guid userId, CreateProjectDto dto)` | Opretter projektet med mappen, manageren har lavet. |
| `UpdateAsync(Guid userId, Guid id, UpdateProjectDto dto)` | Retter navn, beskrivelse, status, tags og mappen, eller `null`. |
| `DeleteAsync(Guid userId, Guid id)` | Sletter projektet. Noterne, samtalernes tilknytning og projektets egne opgaver forsvinder med det (cascade), og møderne bliver uden projekt (`SET NULL`). Mappen lægger manageren i papirkurven først. |
| `GetNotesAsync` / `AddNoteAsync` / `UpdateNoteAsync` / `DeleteNoteAsync` | Noterne, nyeste først. `null` eller `false`, når projektet eller noten ikke er brugerens. |
| `DeleteAllForUserAsync(Guid userId)` | Sletter brugerens projekter med noterne (`managers/UserData/`). |

## Faldgruber
- Tags er en JSON-kolonne (EF Cores primitive samlinger). Projicér listen direkte og aldrig med `.ToList()`: så skal EF bruge `APPLY`, som SQLite ikke kan.
- Navnet har collation `NOCASE` og et unikt indeks pr. bruger, men `NOCASE` ser kun bort fra store og små bogstaver i a-z. Tjek derfor med `NameTakenAsync` før oprettelse og omdøbning.
