# Workspace (manager)

**Formål:** Assistentens arbejdsmappe: en skjult mappe til assistentens egne kladder og mellemresultater, fx en lang rapport, der skrives i flere dele, før den lægges i dokumenterne. Brugeren ser den ikke.
**Brug det når:** assistenten skal gemme, læse, liste eller slette en kladde (værktøjet **Arbejdsmappe**), eller oprydningen skal slette gamle filer.
**Brug det ikke til:** det, brugeren selv skal se og bruge. Det gemmes i dokumenterne (`managers/Documents/`).
**Repositories:** `IWorkFileRepository`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `ListAsync(Guid userId)` | Filerne sorteret efter navn og deres samlede størrelse. |
| `SaveAsync(Guid userId, string name, string content)` | Opretter filen eller erstatter indholdet. Navnet er fladt (højst 100 tegn, ingen `/ \ : * ? " < > \|`), teksten skal være gyldig UTF-8 uden nul-tegn og ikke tom. Udfald: `InvalidName`, `InvalidContent`, `TooLarge` (over 1 MB), `TooManyFiles` (50) og `StorageFull` (20 MB i alt). |
| `ReadAsync(Guid userId, string name, int offset, int length)` | Et stykke af filen fra `offset` (højst `length` tegn, aldrig midt i et surrogatpar), og hvor meget der er i alt. `NotFound`, når filen ikke findes (fx fordi oprydningen har slettet den). |
| `DeleteAsync(Guid userId, string name)` | Sletter filen. `NotFound`, når den ikke findes. |
| `PurgeExpiredAsync()` | Sletter filer hos alle brugere, der ikke er rettet i `Workspace:RetentionHours` timer (standard 72, 0 = aldrig). Til `WorkspaceCleanupWorker`. |

## Faldgruber
- Grænserne er pr. bruger: højst 50 filer, 1 MB pr. fil og 20 MB i alt. At overskrive en fil med samme navn tæller ikke som en ny fil, og den gamle størrelse regnes fra.
- Navne sammenlignes uden forskel på store og små bogstaver (`Rapport.md` og `rapport.md` er samme fil, men kun for a-z: `Ø` og `ø` er forskellige), og filen beholder sin stavemåde fra første gang.
- Manageren kalder ikke dokumenterne (`managers.md` regel 6). Skal en kladde i dokumenterne, læser modellen den og kalder `create_file`.
- En fil i arbejdsmappen er kun en kladde: oprydningen sletter den, hvis den ikke er rettet i en tid. Kun en gemning flytter tidspunktet. En læsning gør ikke.
