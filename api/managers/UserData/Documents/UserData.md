# UserData (manager)

**Formål:** Sletter alle data, der tilhører en bruger, på tværs af repositories. Bruges, når en bruger slettes i web.
**Brug det når:** en bruger skal slettes helt.
**Brug det ikke til:** at slette enkelte ting (det gør hvert område selv).
**Repositories:** `IMailboxRepository`, `IMailMessageRepository`, `IWorkFileRepository`, `INotificationRepository`, `IPushDeviceRepository`, `IReminderRepository`, `ICalendarEventRepository`, `INotificationSettingRepository`, `IKnownUserRepository`, `IProjectRepository`, `IMemoryItemRepository`, `IConversationRepository`, `IToolPermissionRepository`, `IUserSettingRepository`, `IAvatarRepository`, `IMeetingRepository`, `ITranscriptSegmentRepository`, `IMeetingReportRepository`, `ITaskItemRepository`, `IDeliverableRepository`, `IDocumentFileRepository` og `IDocumentFolderRepository`. Hvert step, der laver en tabel med `UserId` eller gemmer filer for brugeren, tilføjer sit repository her.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `DeleteAllAsync(Guid userId)` | Sletter brugerens data i alle områder og returnerer antallet pr. område. Kan køres igen, hvis den stopper halvvejs. |

## Områder, der slettes
| Område | Repository | Fra step |
|---|---|---|
| `MailboxOwner` (postkassen mister brugeren som ejer, men er stadig **Systemets afsender**) | `IMailboxRepository.ClearOwnerAsync` | 20 |
| `MailMessages` (de hentede mails og deres rækker i søgeindekset; intet slettes på mailserveren) | `IMailMessageRepository.DeleteAllForUserAsync` | 20 |
| `WorkFiles` (assistentens arbejdsmappe: rækkerne og filerne i `app_files/Workspace/`) | `IWorkFileRepository.DeleteAllForUserAsync` | 52 |
| `Notifications` (notifikationerne, også dem, der er delt ud til en administrator) | `INotificationRepository.DeleteAllForUserAsync` | 19 |
| `PushDevices` (enhederne med push og deres abonnementer) | `IPushDeviceRepository.DeleteAllForUserAsync` | 19 |
| `Reminders` (påmindelserne) | `IReminderRepository.DeleteAllForUserAsync` | 19 |
| `CalendarEvents` (aftalerne i kalenderen) | `ICalendarEventRepository.DeleteAllForUserAsync` | 21 |
| `NotificationSettings` (typerne uden push og de stille timer) | `INotificationSettingRepository.DeleteAllForUserAsync` | 19 |
| `KnownUsers` (brugeren som kendt bruger, så notifikationer til alle administratorer ikke går til den) | `IKnownUserRepository.DeleteAllForUserAsync` | 19 |
| `Projects` (projekterne med noterne, samtalernes tilknytning og projektets egne opgaver; mapperne slettes med dokumenterne) | `IProjectRepository.DeleteAllForUserAsync` | 18 |
| `MemoryItems` (hukommelsen og forslagene og deres rækker i søgeindekset) | `IMemoryItemRepository.DeleteAllForUserAsync` | 13 |
| `Conversations` (samtaler og deres beskeder og rækker i søgeindeksene, antallet er samtaler) | `IConversationRepository.DeleteAllForUserAsync` | 07, 13 |
| `ToolPermissions` (brugerens tilladelser til værktøjerne) | `IToolPermissionRepository.DeleteAllForUserAsync` | 08 |
| `UserSettings` (brugerens indstillinger) | `IUserSettingRepository.DeleteAllForUserAsync` | 10 |
| `Avatars` (assistentens billede, rækken og filen i `app_files/Avatars/`) | `IAvatarRepository.DeleteAllForUserAsync` | 10 |
| `SpeechAbbreviations` (brugerens egne forkortelser til oplæsning) | `ISpeechAbbreviationRepository.DeleteAllForUserAsync` | 58 |
| `People` (personregistret: personerne med oplysninger og relationer) | `IPersonRepository.DeleteAllForUserAsync` | 73 |
| Mødelyd uden række (en optagelse, der blev afbrudt af en genstart, slettes på disken) | `IMeetingRepository.GetRecordingPathsAsync` og `IDocumentFileRepository.DeleteRecordingAsync` | 15 |
| `Deliverables` (leverancerne; filerne ligger i dokumenterne og slettes med dem) | `IDeliverableRepository.DeleteAllForUserAsync` | 16 |
| `TaskItems` (opgaverne) | `ITaskItemRepository.DeleteAllForUserAsync` | 16 |
| `MeetingReports` (referaterne med punkterne) | `IMeetingReportRepository.DeleteAllForUserAsync` | 16 |
| `TranscriptSegments` (mødernes transskription) | `ITranscriptSegmentRepository.DeleteAllForUserAsync` | 15 |
| `Meetings` (møderne med deltagere, noter og markeringer; lyden og Transskription.md slettes med filerne) | `IMeetingRepository.DeleteAllForUserAsync` | 15 |
| `DocumentFiles` (filerne i dokumenterne med versioner og afsnit og filerne i `app_files/DocumentFiles/`, også i papirkurven) | `IDocumentFileRepository.DeleteAllForUserAsync` | 14 |
| `DocumentFolders` (mapperne i dokumenterne, også rødderne) | `IDocumentFolderRepository.DeleteAllForUserAsync` | 14 |

## Faldgruber
- Ingen transaktion: hvert repository sletter for sig, så en afbrudt sletning kan bare køres igen.
- Filer i `app_files/` slettes af det repository, der ejer dem (`files.md` regel 5).
