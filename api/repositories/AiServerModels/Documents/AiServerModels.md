# AiServerModels (repository)

**Formål:** De modeller på AI-serverne, som administratoren har aktiveret i appen, med evner, størrelse, kontekstlængde, KV-cachens opbygning (`KvLayoutJson`), manuelt angivet VRAM og KV pr. token og den seneste måling af VRAM (kalibrering). Findes rækken, er modellen aktiveret.
**Brug det når:** opgaven handler om, hvilke modeller assistenten må bruge.
**Brug det ikke til:** modellerne, serveren har, men som ikke er aktiveret (dem henter adapteren live fra serveren).
**Tabeller/filer:** `AiServerModels` (unik på server og navn)

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetForServerAsync(Guid aiServerId)` | Serverens aktiverede modeller sorteret efter navn. |
| `GetAllAsync()` | Alle aktiverede modeller på alle servere (modelrollerne). |
| `GetByIdAsync(Guid id)` | Én aktiveret model, eller `null`. |
| `FindAsync(Guid aiServerId, string name)` | Den aktiverede model med navnet på serveren, eller `null`. |
| `CreateAsync(CreateAiServerModelDto dto)` | Aktiverer modellen. `null`, hvis den allerede er aktiveret. |
| `UpdateAsync(Guid id, UpdateAiServerModelDto dto)` | Retter evner, manuelt VRAM og manuel KV pr. token. `null`, hvis den ikke findes. |
| `UpdateMetadataAsync(Guid id, UpdateAiServerModelMetadataDto dto)` | Gemmer metadata, der er hentet igen fra serveren (størrelse, kontekst og KV-opbygning). Felter uden værdi beholder den gamle. |
| `SaveMeasurementAsync(Guid id, long vramBytes, int contextLength)` | Gemmer det målte VRAM ved kontekstvinduet (fra **Test modeller**). `false`, hvis modellen ikke findes. |
| `DeleteAsync(Guid id)` | Deaktiverer modellen (sletter rækken). |

## Faldgruber
- Evnerne gemmes kommasepareret med små bogstaver (`completion`, `tools`, `vision`, `audio`, `embedding`, `thinking` …).
- En aktiveret model skal deaktiveres, før den kan slettes på serveren (`aiservers.md` regel 10). En model i en modelrolle kan ikke deaktiveres (`aiservers.md` regel 16), og fremmednøglen fra `ModelRoles` er `Restrict`.
- `KvLayoutJson` er `AiKvLayoutDto` som JSON (camelCase). Den læses af `VramCalculator` via `managers/AiServers/`.
