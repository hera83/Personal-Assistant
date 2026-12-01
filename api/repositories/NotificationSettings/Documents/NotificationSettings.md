# NotificationSettings (repository)

**Formål:** brugerens valg for notifikationer (step 19): hvilke typer der ikke giver push, og stille timer i dansk tid.
**Brug det når:** fanen **Notifikationer** under **Indstillinger** gemmer, eller jobbet skal afgøre, om en notifikation giver push.
**Brug det ikke til:** de øvrige indstillinger (`repositories/UserSettings/`).
**Tabeller/filer:** `NotificationSettings` (unikt `UserId`). Bruger-ejet.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAsync(Guid userId)` | Brugerens valg, eller standardværdierne (alle typer giver push, ingen stille timer, `UpdatedAt = null`). Skriver aldrig. |
| `SaveAsync(Guid userId, SaveNotificationSettingDto dto)` | Opretter eller retter rækken. |
| `DeleteAllForUserAsync(Guid userId)` | Sletter rækken (`managers/UserData/`). |

## Faldgruber
- `DisabledPushKinds` er en JSON-kolonne med navnene på `NotificationKind`. Navne, der ikke findes længere, springes over.
