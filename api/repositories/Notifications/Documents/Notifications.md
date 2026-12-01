# Notifications (repository)

**Formål:** notifikationerne i appen (step 19): titel, kort tekst, siden de åbner, om de er læst, og om jobbet har sendt dem.
**Brug det når:** noget skal give brugeren (eller alle administratorer) besked, fx at et referat er klar.
**Brug det ikke til:** at sende push (det gør `managers/Notifications/` i jobbet) eller påmindelser (`repositories/Reminders/`).
**Tabeller/filer:** `Notifications`. Bruger-ejet. En notifikation til alle administratorer har `Audience = Admins` og `UserId = null`, indtil jobbet deler den ud til hver administrator.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `CreateAsync(CreateNotificationDto dto)` | Opretter notifikationen. `false`, når modtageren allerede har en med samme `DedupeKey`. |
| `GetForUserAsync(Guid userId, int take)` | Brugerens notifikationer, nyeste først (højst 200). |
| `CountUnreadAsync(Guid userId)` | Antallet af ulæste. |
| `MarkReadAsync(Guid userId, Guid id, DateTime readAt)` | Markér som læst. Giver notifikationen (med siden, den åbner), eller `null`, når den ikke er brugerens. |
| `MarkAllReadAsync(Guid userId, DateTime readAt)` | Markér alle brugerens som læst. Giver antallet. |
| `GetUndeliveredAsync(int take)` | Jobbet: dem, der ikke er sendt, på tværs af brugere, ældste først. |
| `SetDeliveredAsync(Guid id, DateTime deliveredAt)` | Jobbet har sendt den (eller delt den ud). |
| `DeleteOlderThanAsync(DateTime before)` | Jobbet: sletter gamle notifikationer (`Notifications:RetentionDays`). |
| `DeleteAllForUserAsync(Guid userId)` | Sletter brugerens notifikationer (`managers/UserData/`). |

## Faldgruber
- `DedupeKey` tjekkes, før der indsættes, og der er intet unikt indeks, fordi notifikationer til alle administratorer har `UserId = null`. Jobbene kører én ad gangen, så det er nok.
