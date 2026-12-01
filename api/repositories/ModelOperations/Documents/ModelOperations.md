# ModelOperations (repository)

**Formål:** Køen af modeloperationer på AI-serverne (download, opdatering og sletning) med status, fremdrift og annullering. `ModelOperationWorker` kører dem.
**Brug det når:** en model skal hentes, opdateres eller slettes, eller fremdriften skal vises.
**Brug det ikke til:** selve kaldet til serveren (det er adapteren).
**Tabeller/filer:** `ModelOperations`

## Metoder
| Metode | Beskrivelse |
|---|---|
| `CreateAsync(CreateModelOperationDto dto)` | Lægger en operation i kø. |
| `GetByIdAsync(Guid id)` | Én operation, eller `null`. |
| `GetForServerAsync(Guid aiServerId, int take)` | Serverens seneste operationer, nyeste først. |
| `HasActiveAsync(Guid aiServerId, string modelName)` | Er der en operation i kø eller i gang for modellen? |
| `HasActiveForServerAsync(Guid aiServerId)` | Er der en operation i kø eller i gang på serveren? Bruges, før serveren slettes. |
| `GetQueuedAsync()` | Operationer i kø, ældste først. |
| `GetCancelRequestedRunningIdsAsync()` | Operationer i gang, som skal annulleres. |
| `MarkRunningAsync(Guid id)` | Sætter en operation i kø til i gang. `false`, hvis den ikke længere står i kø. |
| `UpdateProgressAsync(Guid id, string? statusText, long? completedBytes, long? totalBytes)` | Gemmer fremdriften. |
| `FinishAsync(Guid id, ModelOperationStatus status, string? error)` | Afslutter med `Completed`, `Failed` eller `Cancelled`. |
| `RequestCancelAsync(Guid id)` | Beder om annullering. En operation i kø annulleres med det samme. |
| `FailInterruptedAsync(string error)` | Markerer operationer, der stod som i gang, da api blev stoppet, som fejlet. |

## Faldgruber
- Kun én operation ad gangen pr. server (`aiservers.md` regel 10). Det håndhæves af `ModelOperationWorker`.
- Fremdriften opdateres med `ExecuteUpdate` uden at læse rækken, så hyppige opdateringer er billige.
