# Deliverables (repository)

**Formål:** leverancerne (step 16): projektplaner og POC-specifikationer i kø, under arbejde, færdige og fejlede.
**Brug det når:** opgaven handler om at bestille eller følge en leverance.
**Brug det ikke til:** selve dokumentet, som ligger i dokumenterne (`repositories/DocumentFiles/`).
**Tabeller/filer:** `Deliverables`. Mødet, samtalen, mappen og filen er `SET NULL`, så en leverance overlever, at de slettes.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `CreateAsync(Guid userId, CreateDeliverableDto dto)` | En ny leverance i kø. |
| `GetByIdAsync(Guid userId, Guid id)` | Én leverance med mødets og samtalens titel og filens størrelse, eller `null`. |
| `GetAllAsync(Guid userId, Guid? meetingId)` | Brugerens leverancer, nyeste først, evt. kun et mødes. |
| `GetNextQueuedAsync()` | Den ældste leverance i kø på tværs af brugere (baggrundsjobbet). |
| `SetStatusAsync(Guid userId, Guid id, DeliverableStatus status, string? error)` | Status og fejlen (`null` rydder den). |
| `CompleteAsync(Guid userId, Guid id, Guid fileId, string fileName, string model, DateTime completedAt)` | Leverancen er gemt som filen med det navn, den fik. |
| `ResetGeneratingAsync()` | Ved opstart: leverancer, der var ved at blive lavet, kommer i kø igen. |
| `GetForProjectAsync(Guid userId, Guid projectId)` | Projektets leverancer (step 18): dem fra projektets møder og samtaler, nyeste først. |
| `DeleteAllForUserAsync(Guid userId)` | Sletter brugerens leverancer (`managers/UserData/`). Filerne slettes med dokumenterne. |
