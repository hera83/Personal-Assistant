# Projects (manager)

**Formål:** projekter som arbejdsrum (step 18): projektet med mappen **Projekter/<navn>**, noterne, samtalerne og møderne, der er knyttet til det, opgaverne (projektets egne og dem fra projektets møder), leverancerne fra projektets møder og samtaler, **Overblik** og opslagene bag værktøjerne **Find projekt**, **Knyt til projekt** og **Opret opgave**.
**Brug det når:** opgaven handler om at oprette, vise, rette eller slette projekter, knytte en samtale eller et møde til et projekt eller oprette en opgave i et projekt.
**Brug det ikke til:** projektets kontekst og projekt-RAG i en samtale (det er `managers/Conversations/`, `ConversationManager.Projects.cs`, fordi managers ikke kalder hinanden) eller at rette, krydse af og slette opgaver (det er `managers/MeetingReports/`, som gælder alle opgaver).
**Bruger:** `IProjectRepository`, `IConversationRepository`, `IMeetingRepository`, `ITaskItemRepository`, `IDeliverableRepository`, `IDocumentFolderRepository`, `IDocumentFileRepository` og `TimeProvider`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync(Guid userId)` | Projekterne med mappens sti og antal samtaler, møder og åbne opgaver. |
| `GetAsync(Guid userId, Guid id)` | Projektet med noter, samtaler (højst 50, nyeste først), møder, opgaver (med mødernes titler) og leverancer, eller `null`. |
| `CreateAsync(Guid userId, SaveProjectDto dto)` | Opretter projektet med mappen **Projekter/<navn>**. Findes en mappe med navnet (fx fra en leverance), bruges den. `Invalid` på feltet (`Name`, `Description`, `Status` eller `Tags`) og `NameTaken`, når navnet er taget af et andet projekt eller en anden mappe under **Projekter**. |
| `UpdateAsync(Guid userId, Guid id, SaveProjectDto dto)` | Retter projektet og omdøber mappen. Er mappen slettet eller i papirkurven, får projektet en ny. `NotFound`, `Invalid` og `NameTaken`. |
| `DeleteAsync(Guid userId, Guid id)` | Lægger mappen med filerne i papirkurven og sletter projektet, noterne og projektets egne opgaver. Samtaler og møder bliver liggende uden projekt. `false`, når projektet ikke findes. |
| `AddNoteAsync` / `UpdateNoteAsync` / `DeleteNoteAsync` | Noterne (højst 4000 tegn, linjeskift som LF). `NotFound` og `Invalid` på feltet `Text`. |
| `LinkAsync(Guid userId, Guid? projectId, Guid? conversationId, Guid? meetingId)` | Knytter præcis én samtale eller ét møde til projektet. `projectId` null fjerner tilknytningen. `NotFound` for et projekt, en samtale eller et møde, der ikke findes, og `Invalid` uden præcis én. |
| `AddTaskAsync(Guid userId, Guid projectId, ProjectTaskDto dto)` | Opretter en af projektets egne opgaver (besluttet). `Invalid` på feltet `Title` eller `Assignee` og `NotFound`. |
| `GetOverviewAsync(Guid userId)` | **Overblik**: de 5 nyeste samtaler (uden midlertidige) og møder, de 10 åbne opgaver med den nærmeste frist og de aktive projekter. |
| `FindAsync(Guid userId, string? query, int take)` | **Find projekt**: projekter, hvor alle ordene står i navnet, beskrivelsen eller et tag, aktive først. Uden ord alle projekterne. |
| `ResolveAsync(Guid userId, string projectIdOrName)` | Projektet ud fra id'et eller navnet, som modellen skriver det: samme navn uden forskel på store og små bogstaver, ellers det eneste projekt med teksten i navnet, ellers `null`. |
| `ProjectOfAsync(Guid userId, Guid? conversationId, Guid? meetingId)` | Projektet, en samtale eller et møde hører til, eller `null`. |

## Faldgruber
- Ingen transaktioner på tværs af repositories: mappen oprettes, før projektet gemmes, og lægges i papirkurven, før projektet slettes, så en handling, der stopper midt i, kan gentages.
- Navnet er også mappens navn, så det tjekkes med `DocumentNames.Validate` (ingen `/` og `\`, ikke `.` eller `..`).
- Opgaverne fra et møde i projektet hører til mødet, ikke projektet: de følger med, når mødet knyttes til eller fjernes fra projektet, og slettes ikke med projektet.
