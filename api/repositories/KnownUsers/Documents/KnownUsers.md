# KnownUsers (repository)

**Formål:** brugerne, api har set, og om de er administratorer (step 19), så notifikationer til alle administratorer kan deles ud. Brugerne og rollerne ejes af web, som sender dem i `x-user-id` og `x-user-role`.
**Brug det når:** noget skal sendes til alle administratorer.
**Brug det ikke til:** adgang. Den afgøres altid af kaldets egen rolle (`UserContext`).
**Tabeller/filer:** `KnownUsers` (unikt `UserId`).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `RecordAsync(Guid userId, bool isAdmin, DateTime seenAt)` | Gemmer brugeren med rollen. To kald på samme tid giver ikke en fejl. |
| `GetAsync(Guid userId)` | Brugeren, eller `null`. |
| `GetAdminIdsAsync()` | Administratorerne. |
| `DeleteAllForUserAsync(Guid userId)` | Sletter rækken (`managers/UserData/`). |

## Faldgruber
- Login-håndteringen kalder kun `RecordAsync`, når brugeren er ny for processen, har skiftet rolle eller ikke er set i et døgn (`KnownUserCache`), så der ikke skrives i databasen ved hvert kald.
