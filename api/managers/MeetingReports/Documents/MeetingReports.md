# MeetingReports (manager)

**Formål:** mødereferaterne og leverancerne (step 16) og forslagene til beslutninger og opgaver under mødet (step 17, `MeetingReportManager.Live.cs`) på tværs af møder, transskription, referater, opgaver, leverancer, dokumenter og modelroller.
**Brug det når:** opgaven handler om et mødes referat, opgaverne fra det, forslagene under mødet, **Transskribér igen** eller en projektplan eller POC-specifikation.
**Brug det ikke til:** optagelsen og transskriptionen under mødet (`managers/Meetings/`) eller forslag til hukommelse fra møder (`managers/Memories/`).
**Repositories og services:** `IMeetingRepository`, `ITranscriptSegmentRepository`, `IMeetingReportRepository`, `ITaskItemRepository`, `IDeliverableRepository`, `IDocumentFolderRepository`, `IDocumentFileRepository`, `IConversationRepository`, `IModelRoleRepository`, `IAiServerModelRepository`, `IUserSettingRepository` og `AiAdapterFactory`. Rene hjælpere: `MeetingReportPrompts`, `MeetingReportMarkdown` og `DeliverablePrompts`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAsync(Guid userId, Guid meetingId)` | Referatet med opgaverne og Transskribér igen. Er mødet stoppet uden referat, oprettes det efter brugerens valg (Altid: transskriptionen i kø før referatet. Spørg: `AwaitingDecision`). `null`: intet møde. |
| `UpdateSummaryAsync` / `UpdateItemsAsync` | Brugerens rettelser. Besluttet og foreslået følger punkterne, og en beslutning, der er bekræftet under mødet, bliver bekræftet (`Confirmed`). `Busy` (409), mens referatet laves eller venter på et valg, og `NotStopped`, mens mødet optager. |
| `ApproveAsync(Guid userId, Guid meetingId)` | Gennemset (ikke længere et udkast). |
| `RegenerateAsync(Guid userId, Guid meetingId)` | Lav referatet igen, også efter en fejl. Brugerens egne opgaver bliver. |
| `RetranscribeAsync(Guid userId, Guid meetingId)` | Transskribér igen i kø. `NoAudio` og `NoTranscriptionModel` med en forklaring. |
| `DecideAsync(Guid userId, Guid meetingId, bool retranscribe)` | Svaret på Spørg. |
| `AddTaskAsync` / `UpdateTaskAsync` / `SetTaskDoneAsync` / `DeleteTaskAsync` | Opgaverne. Referatet "røres", så `Referat.md` skrives igen. |
| `ExportAsync(Guid userId, Guid meetingId)` | Referatet som Markdown (`MeetingReportMarkdown`), eller `null` uden et færdigt referat. |
| `ExportDocxAsync(Guid userId, Guid meetingId)` | Samme referat som Word (`extensions/MarkdownDocxWriter`, step 25) med filnavnet "Referat – <titel>.docx", eller `null`. |
| `CreateDeliverableAsync(Guid userId, NewDeliverableDto dto)` | Bestiller en leverance fra et stoppet møde eller en samtale i en mappe (id, sti med mapper, der oprettes, eller projektets mappe, når mødet eller samtalen hører til et projekt (step 18), ellers mødets mappe eller Dokumenthotel). Svarer med stien, filen får. |
| `GetDeliverablesAsync` / `GetDeliverableAsync` / `RetryDeliverableAsync` | Leverancerne og en ny chance for en, der fejlede. |
| `GetSuggestionsAsync(Guid userId, Guid meetingId)` | Forslagene under mødet (beslutninger og opgaver) i alle tre tilstande efter tidspunktet, eller `null`: intet møde. |
| `UpdateSuggestionAsync(Guid userId, Guid id, LiveSuggestionStatus status, EditSuggestionDto? edit)` | Bekræft (evt. rettet: **Ret**) eller afvis et forslag. `NotLive` (409), når mødet er stoppet, og `Invalid` for en tom tekst. |
| `ProcessLiveAsync()` | Baggrundsjobbet for forslagene: højst ét udtræk pr. kald for det møde, der har ventet længst, når brugerens interval (`LiveSuggestionMinutes`) er gået, og der er sagt noget nyt. Svarer med de nye forslag til realtidskanalen, eller `null`. |
| `RecoverInterruptedAsync()` | Ved opstart: referater, Transskribér igen og leverancer, der var i gang, kommer i kø igen. |
| `PrepareAsync()` | Baggrundsjobbet uden model: referater til stoppede møder og `Referat.md` for referater, der er ændret og har stået stille i `MeetingReports:FileDelaySeconds`. |
| `ProcessNextAsync()` | Baggrundsjobbet: ét stykke arbejde med en model (Transskribér igen før referater før leverancer). Fejl gemmes på arbejdet, og annulleres det (tale), kommer det i kø igen. |

## Faldgruber
- Et referat laves med rollen **Dokumentproduktion** i et fast JSON-format. Kan svaret ikke læses, spørges der én gang mere med modellens svar og en påmindelse, og ellers fejler det med en besked.
- Et langt møde deles mellem linjerne efter rollens kontekstvindue (`MeetingReportPrompts.TranscriptBudgetChars`), og et kald mere samler resumé og hovedpunkter.
- `Referat.md` og leverancer fra et møde har kilden `Meeting` (indhold udefra). Databasen er sandheden: en rettelse af filen i editoren bliver en version, som næste rettelse på mødets side lægger en ny version oven på.
- **Forslagene under mødet** bruger rollen **Dokumentproduktion** med referatets format på transskriptionen siden sidste udtræk med et minuts overlap (`LiveOverlapMs`) og højst rollens kontekstvindue (de nyeste linjer). Prompten har de kendte forslag og markeringer, og dubletter springes over (også afviste): `MeetingReportPrompts.Similar` (teksterne ligner hinanden) og `SameItem` (samme slags punkt fra samme afsnit med mindst to ord til fælles, fordi minuttet, der overlapper, kommer med igen). Uden model, når modellen ikke kan nås, eller når svaret ikke kan læses, gemmes kun tidspunktet, og samme transskription kommer med næste gang.
- Begge prompter har assistentens navn (`ReportPromptContextDto.AssistantName`) og reglen om, at assistentens svar (og under mødet også spørgsmål til den) ikke er beslutninger eller opgaver. Assistenten er aldrig ansvarlig: `MeetingReportPrompts.ClearAssistantAssignee` fjerner en ansvarlig med assistentens navn, medmindre en deltager hedder det samme.
- Et forslag bliver aldrig en beslutning af sig selv. Når referatet laves, får modellen de bekræftede og afviste forslag med som data, og punkter, der ligner dem, springes over (`Similar` for alle slags og `SameItem` for samme slags, så en opgave, brugeren har rettet under mødet, ikke kommer med igen med modellens ord). Punkternes tekst får stort forbogstav (`MeetingReportPrompts.Capitalize`), fordi et bekræftet forslag står i referatet, som det er.
- Managers kalder ikke managers: mapper i en sti oprettes direkte med repositorierne og `DocumentNames.Validate` som i `managers/Documents/`.
