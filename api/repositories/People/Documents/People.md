# People (repository)

**Formål:** brugerens personregister (step 73): personer (brugeren selv med **Det er mig**, familien, venner og kolleger), frie oplysninger om hver person og relationerne mellem dem.
**Brug det når:** opgaven handler om personerne i registret: siden **Personregister** i web, `PeopleController` og opslaget i samtalen (step 75).
**Brug det ikke til:** hukommelsen (det er `repositories/MemoryItems/`) og mødedeltagere (det er `repositories/Meetings/`).
**Tabeller/filer:** `People`, `PersonFacts` og `PersonRelations`. Oplysningerne og relationerne slettes med personen af databasen (cascade). Ingen FTS5: registret er lille, og søgningen sker i hukommelsen.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync(Guid userId)` | Alle personer, brugeren selv først og så efter navn, med `FactCount`. |
| `GetByIdAsync(Guid userId, Guid id)` | Én person med `FactCount`, eller `null`. |
| `GetSelfAsync(Guid userId)` | Personen med `IsSelf`, eller `null`. |
| `GetFactsAsync(Guid userId, Guid personId)` | Personens oplysninger, ældste først. |
| `GetRelationsAsync(Guid userId, Guid personId)` | Personens relationer i begge retninger, som de er gemt. |
| `GetRegisterAsync(Guid userId)` | Hele registret (personer, oplysninger og relationer) i tre lister. |
| `CountAsync(Guid userId)` | Antal personer (grænsen på 500 i manageren). |
| `CreateAsync(Guid userId, CreatePersonDto dto)` | Opretter personen, de første oplysninger og evt. relationen til brugeren selv i én gemning. `IsSelf` fjernes fra den gamle først. |
| `UpdateAsync(Guid userId, Guid id, SavePersonDto dto)` | Retter personen, eller `null`. `IsSelf` fjernes fra den gamle i samme transaktion. |
| `DeleteAsync(Guid userId, Guid id)` | Sletter personen med oplysningerne og relationerne. |
| `AddFactAsync(Guid userId, Guid personId, string text, PersonFactSource source)` | Ny oplysning, eller `null`, når personen ikke findes. |
| `UpdateFactAsync(Guid userId, Guid personId, Guid factId, string text)` | Retter teksten, eller `null`. |
| `DeleteFactAsync(Guid userId, Guid personId, Guid factId)` | Sletter én oplysning. |
| `AddRelationAsync(Guid userId, CreatePersonRelationDto dto)` | "`PersonId` er `Type` for `RelatedPersonId`". `NotFound`, når en af personerne ikke er brugerens, og `Exists`, når parret har en relation i en af retningerne. |
| `DeleteRelationAsync(Guid userId, Guid personId, Guid relationId)` | Sletter en af personens relationer. |
| `DeleteAllForUserAsync(Guid userId)` | Sletter hele registret og returnerer antallet af personer (siden **Privatliv og data** og `managers/UserData/`). |

## Faldgruber
- En relation gemmes én gang og læses begge veje. Læs den aldrig direkte i en side eller i samtalen: `PersonTexts` i `managers/People/` laver ordet set fra den person, der vises ("datter" fra Jonas og "far" fra Sofie).
- `Label` gemmes kun for `Other`.
- Kun én person er brugeren selv (et filtreret unikt indeks). Sæt aldrig `IsSelf` uden om `CreateAsync` og `UpdateAsync`.
