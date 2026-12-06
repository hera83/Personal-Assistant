# Projects (manager)

**Formål:** projekter som arbejdsrum (step 18): projektet med mappen **Projekter/<navn>**, noterne, samtalerne og møderne, der er knyttet til det, opgaverne (projektets egne og dem fra projektets møder), leverancerne fra projektets møder og samtaler, **Overblik** og opslagene bag værktøjerne **Find projekt**, **Knyt til projekt**, **Opret opgave**, **Åbn projekt**, **Opret projekt** og **Opdatér projektbeskrivelsen** (step 68).
**Brug det når:** opgaven handler om at oprette, vise, rette eller slette projekter, knytte en samtale eller et møde til et projekt eller oprette en opgave i et projekt.
**Brug det ikke til:** projektets kontekst og projekt-RAG i en samtale (det er `managers/Conversations/`, `ConversationManager.Projects.cs`, fordi managers ikke kalder hinanden) eller at rette, krydse af og slette opgaver (det er `managers/MeetingReports/`, som gælder alle opgaver).
**Bruger:** `IProjectRepository`, `IConversationRepository`, `IMeetingRepository`, `ITaskItemRepository`, `IDeliverableRepository`, `IDocumentFolderRepository`, `IDocumentFileRepository`, `TimeProvider` og til baggrundsjobbet (step 70) `IModelRoleRepository`, `IAiServerModelRepository`, `AiAdapterFactory`, `IConfiguration` og `ILogger<ProjectManager>`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync(Guid userId)` | Projekterne med mappens sti og antal samtaler, møder og åbne opgaver. |
| `GetAsync(Guid userId, Guid id)` | Projektet med noter, samtaler (højst 50, nyeste først), møder, opgaver (med mødernes titler), leverancer og projektbeskrivelsen (`Brief`: id, navn og sti, step 66, oprettes her for projekter fra før), eller `null`. |
| `CreateAsync(Guid userId, SaveProjectDto dto)` | Opretter projektet med mappen **Projekter/<navn>** og projektbeskrivelsen `Projektbeskrivelse.md` med projektets beskrivelse under **Formål** (step 66). Findes en mappe med navnet (fx fra en leverance), bruges den. `Invalid` på feltet (`Name`, `Description`, `Status` eller `Tags`) og `NameTaken`, når navnet er taget af et andet projekt eller en anden mappe under **Projekter**. |
| `UpdateAsync(Guid userId, Guid id, SaveProjectDto dto)` | Retter projektet og omdøber mappen. Er mappen slettet eller i papirkurven, får projektet en ny. `NotFound`, `Invalid` og `NameTaken`. |
| `DeleteAsync(Guid userId, Guid id)` | Lægger mappen med filerne i papirkurven og sletter projektet, noterne og projektets egne opgaver. Samtaler og møder bliver liggende uden projekt. `false`, når projektet ikke findes. |
| `AddNoteAsync` / `UpdateNoteAsync` / `DeleteNoteAsync` | Noterne (højst 4000 tegn, linjeskift som LF). `NotFound` og `Invalid` på feltet `Text`. |
| `LinkAsync(Guid userId, Guid? projectId, Guid? conversationId, Guid? meetingId)` | Knytter præcis én samtale eller ét møde til projektet. `projectId` null fjerner tilknytningen. `NotFound` for et projekt, en samtale eller et møde, der ikke findes, og `Invalid` uden præcis én. |
| `AddTaskAsync(Guid userId, Guid projectId, ProjectTaskDto dto)` | Opretter en af projektets egne opgaver (besluttet). `Invalid` på feltet `Title` eller `Assignee` og `NotFound`. |
| `GetOverviewAsync(Guid userId)` | **Overblik**: de 5 nyeste samtaler (uden midlertidige) og møder, de 10 åbne opgaver med den nærmeste frist og de aktive projekter. |
| `FindAsync(Guid userId, string? query, int take)` | **Find projekt**: projekter, hvor alle ordene står i navnet, beskrivelsen eller et tag, aktive først. Uden ord alle projekterne. |
| `ResolveAsync(Guid userId, string projectIdOrName)` | Projektet ud fra id'et eller navnet, som modellen skriver det: samme navn uden forskel på store og små bogstaver, ellers det eneste projekt med teksten i navnet, ellers `null`. |
| `ProjectOfAsync(Guid userId, Guid? conversationId, Guid? meetingId)` | Projektet, en samtale eller et møde hører til, eller `null`. |
| `ResolveNameAsync(Guid userId, string name)` | Projektet ud fra navnet, som brugeren sagde det (step 68, `ProjectNames.Resolve`): `Project` med `Exact` eller `Sure`, ellers højst 5 `Suggestions`. |
| `OpenAsync(Guid userId, Guid projectId, Guid? conversationId)` | Åbner projektet (step 68): knytter samtalen til det (`Linked`, når den ikke var det) og giver projektets materiale (`ProjectMaterial.LoadAsync`). `NotFound` for et projekt eller en samtale, der ikke findes. |
| `CreateAndOpenAsync(Guid userId, Guid? conversationId, string name, string? description)` | Opretter projektet (som `CreateAsync`, status aktivt) og åbner det. Samme udfald som `CreateAsync`. |
| `UpdateBriefAsync(Guid userId, Guid projectId, string section, string text, bool replace)` | Tilføjer punkter til et afsnit i projektbeskrivelsen (`ProjectBrief.Add`, uden dubletter) eller skriver afsnittet om (`ProjectBrief.Replace`) og gemmer en ny version, når teksten er ændret (`Changed`). `Invalid` på `section` (et afsnit, der ikke findes, med afsnittenes navne) eller `text` (tom eller over `MaxBriefTextLength` = 8000 tegn) og `NotFound` (også uden mappe). |
| `TargetAsync(Guid userId, string? project, Guid? conversationId, Guid? meetingId)` | Projektet til et værktøj (step 69): tomt `project` giver samtalens eller mødets projekt, et id giver projektet med id'et, og et navn slås op med `ProjectNames.Resolve` (et sikkert navn med `MatchedFrom`, så værktøjet beder modellen sige navnet). Flere, der ligner, giver `Error` med spørgsmålet til brugeren, et navn, som kun ét projekt indeholder, giver det projekt, og ellers står brugerens projekter (højst 20) i `Error`. |
| `GetContentAsync(Guid userId, Guid projectId, int maxFiles)` | **Vis projekt** (step 69): projektet, projektbeskrivelsen, noterne (nyeste først), opgaverne (projektets egne og fra projektets møder, ikke forslag), filerne i mappen med undermapper (højst `maxFiles`, nyeste først, og antallet), møderne, leverancerne, antallet af samtaler og mødernes titler. `null`, når projektet ikke findes. |
| `ReadingScopeAsync(Guid userId, Guid conversationId)` | Oplæsningen i en samtale i et projekt (step 69): projektet, projektbeskrivelsen (oprettet, hvis den mangler) og mappens id'er med undermapper, hvor et navn findes først. `null`, når samtalen ikke hører til et projekt. |
| `ProcessNextBriefAsync()` | Baggrundsjobbet (step 70, `ProjectBriefWorker`), på tværs af brugere: tager én samtale i et projekt, der har stået stille i `Projects:BriefIdleMinutes` med beskeder efter `BriefProcessedAt`, skriver de nye punkter i projektbeskrivelsen og markerer samtalen. `false`, når der ingen er, eller rollen **Hukommelse** mangler eller er slået fra. Fejl fra modellen går til jobbet, og samtalen er ikke markeret. |

## Projektbeskrivelsen (step 66)
| Hjælper | Beskrivelse |
|---|---|
| `ProjectBrief.Template(string projectName, string? description)` | Den nye projektbeskrivelse: titlen, forklaringen og alle afsnit (`ProjectBrief.Sections`). |
| `ProjectBrief.SectionName(string? name)` | Afsnittets navn i skabelonen ud fra det, modellen skrev (`decisions`, `beslutning`, `Åbne spørgsmål` …), eller `null`. |
| `ProjectBrief.ReadSection(string markdown, string section)` | Teksten i afsnittet, tom, når det mangler eller har "Intet endnu.". |
| `ProjectBrief.Add(string markdown, string section, IEnumerable<string> items)` | Punkterne som en liste uden dem, der står der (uden forskel på store og små bogstaver og tegn). Et afsnit, der mangler, kommer sidst. Giver teksten og antallet af nye punkter. |
| `ProjectBrief.Replace(string markdown, string section, string text)` | Skriver ét afsnit om. |
| `ProjectBriefFiles.EnsureAsync(userId, project, …)` | Projektbeskrivelsens fil: den med `BriefFileId`, ellers en fil med navnet i mappen, ellers en ny. `null` uden mappe. |
| `ProjectBriefFiles.FindAsync` / `ReadAsync` / `SaveAsync` | Find uden at oprette, læs teksten og gem ny tekst som en ny version med kilden `Assistant`. |

## Projekter i assistenten (step 68)
| Hjælper | Beskrivelse |
|---|---|
| `ProjectNames.Resolve(projects, query)` | Projektet ud fra navnet med reglerne fra dokumenternes navne (`DocumentNameMatcher`): det samme navn uden forskel på store og små bogstaver, mellemrum og tegn (`Exact`), et navn, der sikkert ligner (`Sure`: mindst `SureScore` og `SureGap` foran det næste), ellers højst 5 forslag med mindst `SimilarScore`. Teksten og dens begyndelser prøves, så "Kundeportal og fortæl mig status" finder Kundeportal. Ved lige score først de aktive og de senest rettede. Et tal i navnet skal også stå i teksten, før navnet er sikkert (»Budget 2027« giver »Budget 2026« som forslag). |
| `ProjectNames.Question(suggestions)` | "Mente du projektet »A« eller »B«?" (højst 3 navne). `ProjectRequest.SuggestedNames` i samtalen læser det igen. |
| `ProjectMaterial.LoadAsync(userId, project, …)` | Det, assistenten arbejder ud fra: projektbeskrivelsen (oprettet, hvis den mangler) med teksten, de åbne opgaver (projektets egne og fra projektets møder, ikke forslag, der ikke er bekræftet, med frist først), noterne (nyeste først), mappens sti og filerne i mappen med undermapper (højst 50, nyeste først). Bruges af `OpenAsync` og af samtalens kontekst (`managers.md` regel 6). |
| `ProjectMaterial.FilesAsync(userId, project, folders, files, take)` | Filerne i projektets mappe med undermapper (step 69): mappens id'er (`FolderIds`), stien, de nyeste `take` filer med stier og det samlede antal. Tom, når projektet ikke har en mappe, eller mappen er en rod. |
| `ProjectMaterial.IsTask(task)` | Er opgaven en rigtig opgave (ikke et forslag fra et møde, der ikke er bekræftet)? |

## Projektbeskrivelsen bygges op (step 70)
| Hjælper | Beskrivelse |
|---|---|
| `ProjectBriefPrompts.BuildMessages(projectName, brief, messages, contextLength)` | Instruktionen (`Instructions`: kun det nye, kun afsnittene i skabelonen, korte punkter og et fast JSON-format) og en brugerbesked med projektets navn, projektbeskrivelsen (højst 40 % af budgettet, ellers starten og en note) og de nye beskeder (`MemoryPrompts.BuildTranscript`, de nyeste inden for budgettet). |
| `ProjectBriefPrompts.Schema` | JSON-skemaet til Ollamas `format`: `punkter` med højst 10 punkter, `afsnit` fra `ProjectBrief.Sections` og `tekst` på højst 500 tegn. |
| `ProjectBriefPrompts.Parse(answer)` | Punkterne fra svaret: et objekt med `punkter` (også `items`, `points`), en liste eller ét punkt, også i en kodeblok. Afsnittet læses med `ProjectBrief.SectionName`, så engelske og bøjede navne virker. Ukendte afsnit, tomme punkter, "Intet endnu." og punkter over 500 tegn springes over. En tom liste, når svaret ikke kan læses. |

## Faldgruber
- Baggrundsjobbet læser projektbeskrivelsen igen efter kaldet til modellen og tilføjer punkterne til den nyeste tekst, så en rettelse fra brugeren eller assistenten imens ikke går tabt. Uden ændringer gemmes ingen ny version.
- `BriefProcessedAt` står på samtalens række i `ConversationProjects`, så en samtale, der flyttes til et andet projekt, læses forfra for det nye projekt, og en samtale, der fjernes fra projektet, glemmes.
- `UpdateBriefAsync` skriver kun i ét afsnit ad gangen, så brugerens egne afsnit og rettelser bliver. Et punkt, der allerede står der, tilføjes ikke igen, og uden ændringer gemmes ingen ny version.
- Projektbeskrivelsen kendes på sit id og ikke sit navn. En fil i papirkurven eller flyttet ud af projektets mappe giver en ny fil, næste gang projektet bruges.
- Ingen transaktioner på tværs af repositories: mappen oprettes, før projektet gemmes, og lægges i papirkurven, før projektet slettes, så en handling, der stopper midt i, kan gentages.
- Navnet er også mappens navn, så det tjekkes med `DocumentNames.Validate` (ingen `/` og `\`, ikke `.` eller `..`).
- Opgaverne fra et møde i projektet hører til mødet, ikke projektet: de følger med, når mødet knyttes til eller fjernes fra projektet, og slettes ikke med projektet.
