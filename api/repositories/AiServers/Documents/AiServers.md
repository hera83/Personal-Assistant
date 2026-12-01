# AiServers (repository)

**Formål:** De AI-servere, en administrator har tilmeldt: adresse, servertype, krypteret API-nøgle, timeout, flaget **Tillad modeladministration**, seneste status og GPU-profilen (GPU'erne, reserveret VRAM, KV-cache-type, samtidige forespørgsler og sikkerhedsmargen).
**Brug det når:** opgaven handler om at oprette, rette, slette eller forbinde til en AI-server.
**Brug det ikke til:** modellerne på serveren (`AiServerModels`) eller operationer (`ModelOperations`).
**Tabeller/filer:** `AiServers` og `AiServerGpus`. GPU'erne bruges kun gennem serveren og ejes derfor af dette repository (`repositories.md` regel 4). Sletning sletter også serverens GPU'er, `AiServerModels` og `ModelOperations` via cascade.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle servere sorteret efter navn, uden nøgler. |
| `GetByIdAsync(Guid id)` | Én server uden nøgle, eller `null`. |
| `GetConnectionAsync(Guid id)` | Den dekrypterede forbindelse (adresse, nøgle, timeout) til adapteren, eller `null`. Må aldrig logges eller sendes ud. |
| `GetActiveIdsAsync()` | Id'erne på de aktive servere (statusjobbet). |
| `CreateAsync(CreateAiServerDto dto)` | Opretter serveren og krypterer nøglen. |
| `UpdateAsync(Guid id, UpdateAiServerDto dto)` | Retter serveren. Nøglen beholdes, erstattes eller ryddes efter `ApiKeyChange`. `null`, hvis serveren ikke findes. |
| `UpdateStatusAsync(Guid id, ConnectionStatus status, string? message, string? version, AiServerCapabilities? capabilities)` | Gemmer resultatet af en test eller et statustjek. Er status `Ok`, gemmes også det, serveren kan (`DetectedCapabilities`, null: alt, servertypen kan). En fejl ændrer hverken versionen eller kapabiliteterne. |
| `DeleteAsync(Guid id)` | Sletter serveren med dens GPU'er, modeller og operationer. |
| `GetGpuProfileAsync(Guid id)` / `GetGpuProfilesAsync()` | GPU-profilen for én eller alle servere. |
| `UpdateGpuProfileAsync(Guid id, UpdateGpuProfileDto dto)` | Erstatter GPU'erne (tomme rækker og 0 VRAM springes over) og gemmer indstillingerne. Margenen holdes mellem 0 og 50 %, og samtidige forespørgsler er mindst 1. `null`, hvis serveren ikke findes. |

## Faldgruber
- Nøglen krypteres med `Connections:EncryptionKey` (`ConnectionSecretProtector`). Mangler eller ændres nøglen, kan den gemte nøgle ikke dekrypteres, og `GetConnectionAsync` kaster en fejl med nøglens navn.
- `AiServerDto` har kun `HasApiKey`, aldrig nøglen.
- Nye GPU-rækker tilføjes med `AddRange`. Et færdigt id (UUIDv7 fra `EntityBase`) får ellers EF til at opfatte dem som eksisterende rækker.
- Kolonnerne `KvCacheType`, `ParallelRequests` og `SafetyMarginPercent` har standardværdier i databasen (f16, 1 og 10), så servere fra før GPU-profilen får dem.
