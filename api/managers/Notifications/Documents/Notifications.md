# Notifications (manager)

**Formål:** notifikationer og påmindelser (step 19): jobbets gennemløb, levering med push efter brugerens indstillinger, oprydningen og **Send test**.
**Brug det når:** påmindelser skal komme, notifikationer skal leveres, eller push skal testes.
**Brug det ikke til:** at lave en notifikation. Det gør den manager, hændelsen sker i, med `INotificationRepository.CreateAsync` og teksterne i `NotificationTexts`. Listen, læst, indstillingerne, enhederne og påmindelserne bruger controllerne direkte (én afhængighed).
**Repositories og services:** `INotificationRepository`, `IReminderRepository`, `ITaskItemRepository`, `ICalendarEventRepository`, `IKnownUserRepository`, `INotificationSettingRepository`, `IPushDeviceRepository` og `IWebPushService`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `ProcessAsync()` | Jobbet: påmindelser, der skal komme nu, bliver til notifikationer (gentagne får næste gang, andre bliver færdige), opgaver med frist i morgen giver en notifikation fra kl. 8 i dansk tid (én pr. opgave og frist), aftaler i kalenderen giver en påmindelse, når tiden til den er nået (step 21, én pr. forekomst, så en flyttet aftale giver en ny), notifikationer til alle administratorer deles ud, og nye notifikationer leveres med push. Giver de leverede og antallet af ulæste pr. bruger. |
| `CleanupAsync()` | Sletter notifikationer og færdige påmindelser ældre end `Notifications:RetentionDays` (standard 60). |
| `SendTestAsync(Guid userId)` | En push til alle brugerens enheder uden om indstillingerne. Udløbne abonnementer slettes. |
| `WantsPush(settings, kind, localTime)` (statisk) | Push, medmindre typen er slået fra. I de stille timer kun påmindelser og påmindelser før aftaler (`CalendarEvent`, step 21). |

## Rene hjælpere
| Klasse | Indhold |
|---|---|
| `ReminderSchedule` | Dansk tid til og fra UTC (tider, der ikke findes eller findes to gange, når uret stilles om, via `extensions/TimeZoneHelper`) og næste gang for en påmindelse, der gentages. |
| `QuietHours` | Om et klokkeslæt er i de stille timer (også over midnat). |
| `NotificationTexts` | Titler, tekster, sider og nøgler mod dubletter for alle typer og push-beskeden. |

## Faldgruber
- En notifikation markeres som leveret, før push sendes, så en push højst kommer én gang.
- En enhed, der fejler 10 gange i træk (`MaxPushFailures`), eller som push-tjenesten siger er udløbet (404 eller 410), slettes. Browseren melder sig igen, når appen åbnes.
- Mangler nøglerne til push (eller `Connections:EncryptionKey`), leveres notifikationerne kun i appen, og loggen siger det.
- Notifikationer til alle administratorer går til de brugere, api har set med rollen Admin (`KnownUsers`).
