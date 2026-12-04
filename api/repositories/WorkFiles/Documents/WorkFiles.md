# WorkFiles (repository)

**Formål:** Filerne i assistentens arbejdsmappe: kladder og mellemresultater, som assistenten selv skriver og læser. Metadata og filen efter `files.md`.
**Brug det når:** en fil i arbejdsmappen skal gemmes, læses, listes eller slettes, eller oprydningen skal finde gamle filer.
**Brug det ikke til:** det, brugeren selv skal se og bruge (det er dokumenterne, `repositories/DocumentFiles/`).
**Tabeller/filer:** `WorkFiles` (modellen `WorkFile`, unik på `UserId` og `Name` uden forskel på store og små bogstaver) og filerne i `app_files/Workspace/<guid><endelse>`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync(Guid userId)` | Brugerens filer sorteret efter navn. |
| `GetByNameAsync(Guid userId, string name)` | Filens metadata, eller `null`. Navnet sammenlignes uden forskel på store og små bogstaver. |
| `GetUsageAsync(Guid userId)` | Antal filer og samlet størrelse i bytes (til grænserne i `managers/Workspace/`). |
| `ReadTextAsync(Guid userId, string name)` | Hele teksten (højst 1 MB), eller `null`, når filen ikke findes. |
| `SaveAsync(Guid userId, SaveWorkFileDto dto)` | Opretter filen eller erstatter indholdet af en med samme navn. Skriver den nye fil først, så rækken, og sletter til sidst den gamle fil. Fejler databasen, slettes den nye fil igen. Navnet beholder sin stavemåde fra første gang. |
| `DeleteAsync(Guid userId, string name)` | Sletter rækken og filen. `false`, når filen ikke findes. |
| `DeleteAllForUserAsync(Guid userId)` | Sletter alle brugerens filer. Bruges af `managers/UserData/`. |
| `DeleteNotChangedSinceAsync(DateTime beforeUtc)` | Sletter filer hos alle brugere, der ikke er rettet siden tidspunktet (UTC). Giver antallet. Bruges af `WorkspaceCleanupWorker` via `managers/Workspace/`. |

## Faldgruber
- Repositoriet tjekker hverken navn, størrelse eller tegn. Det gør `managers/Workspace/` (`files.md` regel 8).
- Filnavnet på disken er altid en ny guid med endelsen fra navnet. Assistentens navn bruges aldrig som sti.
- Hver gemning giver en ny fil på disken, så rækken altid er rettet, og `UpdatedAt` (hvornår filen sidst er rettet) flyttes. Oprydningen bygger på den.
- Forskellen på store og små bogstaver gælder kun a-z (SQLite's `NOCASE`): `Ø` og `ø` er to forskellige navne. Modellen får navnene fra `list_work_files`, så det er sjældent et problem.
