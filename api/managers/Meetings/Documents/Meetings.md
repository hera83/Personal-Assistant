# Meetings (manager)

**Formål:** møderne (step 15): oprettelse med samtykke, optagelse og transskription med rollen **Tale ind**, aktiveringsnavnet, mødets mappe og filer i dokumenterne, noter og markeringer, sletning af lyd og møder og søgningen bag værktøjerne.
**Brug det når:** opgaven handler om at optage, vise, søge i eller slette møder.
**Brug det ikke til:** svar fra assistenten i et møde (det er `managers/Conversations/`, `AnswerInMeetingAsync`, fordi managers ikke kalder hinanden).
**Bruger:** `IMeetingRepository`, `ITranscriptSegmentRepository`, `IDocumentFolderRepository`, `IDocumentFileRepository`, `IModelRoleRepository`, `IAiServerModelRepository`, `IUserSettingRepository`, `IProjectRepository` (step 18), `AiAdapterFactory`, `MeetingRecordings` (optagelserne i gang), `IConfiguration` og `TimeProvider`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `CreateAsync(Guid userId, NewMeetingDto dto)` | Opretter mødet og mappen **Møder/<dato> <titel>**. `ConsentMissing` uden samtykke og `Invalid` uden titel eller med for mange deltagere. Med `ProjectId` hører mødet til projektet (step 18, `Invalid` på feltet `ProjectId`, når projektet ikke findes). |
| `UpdateAsync(Guid userId, Guid id, NewMeetingDto dto)` | Retter titel, deltagere og projektet (step 18). |
| `GetAsync(Guid userId, Guid id)` | Mødet med transskription, lyd, mappens sti, om det optager nu, og længden. |
| `GetAllAsync(Guid userId)` | Møderne, nyeste først, med lydens størrelse. |
| `GetAudioOverviewAsync(Guid userId)` | Oversigten over mødelyd med størrelser og den samlede størrelse. Lyd i papirkurven er ikke med. |
| `StartRecordingAsync(Guid userId, Guid id)` | Starter optagelsen, eller tager den op igen efter en tabt forbindelse (`AlreadyRecording`). `Stopped` for et stoppet møde, og et møde, der blev afbrudt af en genstart, afsluttes med det, der blev gemt. |
| `PauseRecordingAsync` / `ResumeRecordingAsync` | Pause og videre. Pausen giver den ytring, der var i gang (`PendingSegment`). |
| `WarmUpAsync()` | Optagelsen starter: indlæser modellerne til **Tale ind** og **Tale ud** med rollernes kontekstvindue og **Hold indlæst**, men ikke **Samtale**, så den ikke skubber **Tale ind** ud af VRAM. En server, der ikke svarer, logges som en advarsel. |
| `TranscribeSegmentAsync(Guid userId, Guid id, MeetingAudioSegment segment, bool findQuestion)` | Transskriberer en ytring med **Tale ind**, gemmer den og finder spørgsmålet, når aktiveringsnavnet blev sagt (`MeetingWakeWord`). `NoModel` og `ServerInactive`, når rollen mangler. |
| `StopRecordingAsync(Guid userId, Guid id)` | Stopper: den sidste ytring transskriberes, lyden og Transskription.md får deres rækker i mødets mappe (en ny, hvis den er slettet), og mødet er færdigt. |
| `RecoverInterruptedAsync()` | Ved opstart: optagelser, der kørte, da api blev stoppet, afsluttes. |
| `StopIdleRecordingsAsync(DateTime idleBefore)` | Stopper optagelser uden forbindelse og lyd siden `idleBefore`. |
| `SaveLiveDurationsAsync()` | Gemmer længden af optagelserne i gang (statusjobbet hvert minut), så den er kendt efter en genstart. |
| `AddNoteAsync` / `DeleteNoteAsync` / `AddMarkerAsync` / `DeleteMarkerAsync` | Noter og markeringer. Uden tidspunkt under en optagelse bruges tidspunktet i optagelsen nu. |
| `DeleteAudioAsync(Guid userId, Guid id)` | Lyden i papirkurven. Mødet og transskriptionen bliver. `Recording`, mens der optages. |
| `DeleteAsync(Guid userId, Guid id)` | Sletter mødet og lægger mappen med lyd og transskription i papirkurven. `Recording`, mens der optages. |
| `GetAudioAsync(Guid userId, Guid id)` | Lydfilen til afspilning, eller `null`. |
| `FindAsync(Guid userId, string query, int take)` | **Find møde**: titel, deltagere og transskription. |
| `GetTranscriptAsync(Guid userId, Guid id)` | **Hent transskription**: afsnittene med tidspunkter og assistentens navn. |

## Faldgruber
- Stop fra browseren, statusjobbet, opstarten og sletning kan ramme samme møde samtidig. `MeetingRecordings.TryClaim` giver eneret, så lyden kun får én række, og en sletning ikke rammer en optagelse, der er ved at blive afsluttet.
- Den sidste ytring ved stop må ikke koste mødets lyd: svarer **Tale ind** ikke, logges det, og optagelsen stopper alligevel (bevidst undtagelse fra `services.md` regel 14).
- Det, deltagerne sagde, logges aldrig. Loggen har kun id'er og længder.
