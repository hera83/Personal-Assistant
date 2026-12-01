# UserSettings (repository)

**Formål:** Brugernes indstillinger: assistentens navn og aktiveringsord, personligheden (Soul), privatlivsvalgene, temaet, stemmen og talehastigheden. Én række pr. bruger.
**Brug det når:** opgaven skal læse eller gemme en brugers indstillinger, fx når systembeskeden bygges.
**Brug det ikke til:** assistentens billede (det er `repositories/Avatars/`) eller værktøjernes tilladelser (`repositories/ToolPermissions/`).
**Tabeller/filer:** `UserSettings` (modellen `UserSetting`, `UserId` er unik).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAsync(Guid userId)` | Brugerens indstillinger. Har brugeren ikke gemt nogen, kommer standardværdierne fra `UserSettingDefaults` med `UpdatedAt = null`. Skriver aldrig i databasen. |
| `SaveAsync(Guid userId, SaveUserSettingDto dto)` | Gemmer alle felterne. Rækken oprettes første gang. |
| `DeleteAllForUserAsync(Guid userId)` | Sletter brugerens række. Bruges af `managers/UserData/`. |

## Faldgruber
- `WakeWord = null` betyder, at aktiveringsordet er det samme som navnet, så det følger med, når navnet ændres.
- `Voice = null` betyder rollen **Tale ud**'s stemme. `SpeechRate` er 1 som standard (`UserSettingDefaults.SpeechRate`) og 0,7-1,5 (`MinSpeechRate` og `MaxSpeechRate`).
- `RetranscribeMode` (step 16) er `Always` som standard (`UserSettingDefaults.RetranscribeMode`), `Ask` eller `Never` og gemmes som tekst. Uden en model i rollen **Transskription** virker alle tre som `Never`.
- `LiveSuggestionMinutes` (step 17) er hvor ofte der kommer forslag til beslutninger og opgaver under møder: 0 (slået fra), 1, 2, 5 eller 10 minutter, standard 2 (`UserSettingDefaults.LiveSuggestionMinutes`). Kolonnen har databasens standard 2 med EF's sentinel -1, så 0 kan gemmes.
- Privatlivsvalgene gemmes nu og bruges fra step 13 (samtalehistorik og hukommelse) og step 14 (dokumenter).
- Ændres standardværdierne, gælder de for alle, der ikke har gemt deres egne indstillinger.
