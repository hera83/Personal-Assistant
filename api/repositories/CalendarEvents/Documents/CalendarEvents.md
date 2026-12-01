# CalendarEvents (repository)

**Formål:** brugernes kalendere (step 21): aftaler med klokkeslæt eller hele dage, gentagelser (dagligt, ugentligt, månedligt og årligt, evt. med en slutdato), aflyste forekomster og påmindelser før aftalerne.
**Brug det når:** siden **Kalender**, kalenderens værktøjer eller notifikationsjobbet skal læse eller ændre aftaler.
**Brug det ikke til:** påmindelser uden en aftale (`repositories/Reminders/`) eller møder (`repositories/Meetings/`).
**Tabeller/filer:** `CalendarEvents` (aflyste datoer i JSON-kolonnen `CancelledDates`). Bruger-ejet.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetByIdAsync(Guid userId, Guid id)` | Aftalen (serien) med de aflyste datoer, eller `null`. |
| `GetOccurrencesAsync(Guid userId, DateTime fromUtc, DateTime toUtc)` | Forekomsterne, der overlapper perioden, efter start. Aflyste er ikke med. Serierne slås op med `RangeStart` og `RangeEnd` og regnes ud med `CalendarSchedule`. |
| `CreateAsync(Guid userId, CreateCalendarEventDto dto)` | Opretter aftalen og sætter `RangeStart` og `RangeEnd`. Felterne tjekkes af kalderen med `CalendarEventRules`. |
| `UpdateAsync(Guid userId, Guid id, UpdateCalendarEventDto dto)` | Retter hele serien. Aflyste datoer beholdes. `null`, når aftalen ikke findes. |
| `CancelOccurrenceAsync(Guid userId, Guid id, DateOnly date)` | Aflyser forekomsten, der begynder på datoen (dansk tid). `NoOccurrence` for en aftale, der ikke gentages, eller en dato uden forekomst. |
| `DeleteAsync(Guid userId, Guid id)` | Sletter hele serien. `false`, når den ikke findes. |
| `GetRemindersDueAsync(DateTime now)` | Jobbet: forekomster på tværs af brugere, hvor `start - ReminderMinutes` er nået, men aftalen ikke er begyndt for mere end et minut siden (`ReminderGrace`, så en påmindelse, når aftalen begynder, når at komme), de næste 7 dage. |
| `DeleteAllForUserAsync(Guid userId)` | Sletter brugerens aftaler (`managers/UserData/`). |

## Rene hjælpere
| Klasse | Indhold |
|---|---|
| `CalendarSchedule` | Forekomsterne i en periode, regnet i dansk tid fra første gang (sommertid, den sidste dag i kortere måneder og skuddag), perioden til opslag (`Range`) og om en dato har en forekomst. |
| `CalendarFreeTime` | Ledig tid mellem aftalerne inden for arbejdstiden hver dag (`Find`) og et tidspunkt rundet op til næste kvarter. |
| `CalendarEventRules` | Reglerne for en aftale, som endpoints og værktøjerne bruger, så de giver samme fejl med feltets navn. |

## Faldgruber
- Tiderne gemmes i UTC og heldagsaftaler som datoer. Gentagelser regnes altid i dansk tid (serverens tidszone), aldrig ved at lægge 24 timer til.
- Første gang bruges de gemte UTC-tider direkte, så et tidspunkt i den time, der findes to gange, når uret stilles tilbage, ikke flytter.
- `CancelledDates` sættes som en ny liste, når en forekomst aflyses, så EF Core ser ændringen.
- Datoerne i en aftale ligger mellem år 1900 og 2200 (`CalendarEventLimits`), og en periode, der slås op, mellem år 1800 og 2300, så en gentagelse aldrig regnes ud over år 9999.
