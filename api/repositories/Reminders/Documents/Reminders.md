# Reminders (repository)

**Formål:** påmindelserne (step 19): teksten, næste gang de kommer (UTC), første gang og gentagelsen (dagligt, ugentligt eller månedligt).
**Brug det når:** brugeren eller assistenten opretter, retter, udsætter eller sletter en påmindelse, eller jobbet skal sende dem, der er nået.
**Brug det ikke til:** notifikationen, en påmindelse giver (`repositories/Notifications/`), eller at regne næste gang (`managers/Notifications/`, `ReminderSchedule`).
**Tabeller/filer:** `Reminders`. Bruger-ejet.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetForUserAsync(Guid userId)` | De aktive efter tid og de 50 seneste færdige. |
| `GetByIdAsync(Guid userId, Guid id)` | Én påmindelse, eller `null`. |
| `CreateAsync(Guid userId, CreateReminderDto dto)` | Opretter en aktiv påmindelse. `StartsAt` er første gang. |
| `UpdateAsync(Guid userId, Guid id, UpdateReminderDto dto)` | Ny tekst, tid og gentagelse. Aktiv igen, og gentagelsen regnes fra den nye tid. |
| `SnoozeAsync(Guid userId, Guid id, DateTime dueAt)` | Udsæt: næste gang er `dueAt`, og den er aktiv igen. |
| `DeleteAsync(Guid userId, Guid id)` | `true`, hvis den fandtes. |
| `GetDueAsync(DateTime now, int take)` | Jobbet: aktive påmindelser, der er nået, på tværs af brugere. |
| `MarkFiredAsync(Guid id, DateTime firedAt, DateTime? nextDueAt)` | Jobbet: kommet. Med `nextDueAt` kommer den igen, ellers er den færdig. |
| `DeleteDoneBeforeAsync(DateTime before)` | Jobbet: sletter færdige påmindelser, der sidst kom før `before` (`Notifications:RetentionDays`). |
| `DeleteAllForUserAsync(Guid userId)` | Sletter brugerens påmindelser (`managers/UserData/`). |
