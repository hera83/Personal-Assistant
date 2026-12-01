# McpServers (repository)

**Formål:** Eksterne MCP-servere, som en administrator tilmelder under **Indstillinger** → **MCP-servere**: navn, adresse på MCP-endpointet, krypteret token, timeout, aktiv, seneste status og serverens værktøjer med administratorens valg.
**Brug det når:** opgaven handler om at gemme, rette, slette eller forbinde til en MCP-server, eller om hvilke af dens værktøjer assistenten må bruge.
**Brug det ikke til:** at kalde serveren (det er `services/Mcp/` via `managers/McpServers/` og `managers/Connections/`).
**Tabeller/filer:** `McpServers` og `McpServerTools`. Værktøjerne bruges kun gennem serveren og ejes derfor af dette repository (`repositories.md` regel 4). Sletning af en server sletter dens værktøjer via cascade.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle servere sorteret efter navn, uden token, med antallet af værktøjer og aktiverede værktøjer. |
| `GetByIdAsync(Guid id)` | Én server uden token, eller `null`. |
| `NameExistsAsync(string name, Guid? exceptId)` | Findes navnet på en anden server? Uden forskel på store og små bogstaver. |
| `CreateAsync(CreateMcpServerDto dto)` | Opretter serveren og krypterer tokenet. |
| `UpdateAsync(Guid id, UpdateMcpServerDto dto)` | Retter serveren. Tokenet beholdes, erstattes eller ryddes efter `ApiKeyChange`. En ny adresse nulstiller status, serverens navn og version. `null`, hvis serveren ikke findes. |
| `DeleteAsync(Guid id)` | Sletter serveren med dens værktøjer. |
| `GetConnectionAsync(Guid id)` | Den dekrypterede forbindelse (adresse, token, timeout), eller `null`. Må aldrig logges eller sendes ud. |
| `GetActiveIdsAsync()` | Id'erne på de aktive servere (statusjobbet). |
| `UpdateStatusAsync(Guid id, ConnectionStatus status, string? message, string? serverName, string? version)` | Gemmer resultatet af en test. Kun status `Ok` ændrer serverens navn og version. |
| `SyncToolsAsync(Guid id, List<McpToolDefinitionDto> tools)` | Gemmer serverens værktøjsliste (højst `MaxTools`, 200): nye værktøjer kommer til uden at være aktiveret, værktøjer, der mangler, markeres `IsAvailable = false`, og et aktiveret værktøj, hvor titlen, beskrivelsen eller skemaet er ændret, slås fra med `ChangedByServer = true`. Giver tællingen i `SyncMcpToolsResultDto`. |
| `GetToolsAsync(Guid id)` | Serverens værktøjer, de tilgængelige først, sorteret efter navn. `null`, hvis serveren ikke findes. |
| `UpdateToolsAsync(Guid id, List<UpdateMcpToolDto> tools)` | Gemmer administratorens valg (`IsEnabled` og `IsReadOnly`). Aktiveres et værktøj igen, nulstilles `ChangedByServer`. Ukendte id'er springes over. |
| `GetEnabledToolsAsync()` | Værktøjerne, assistenten må bruge: aktiveret, tilgængelige og på en aktiv server, med serverens navn. |
| `GetCallTargetAsync(Guid toolId)` | Forbindelsen og værktøjets navn til et kald, eller `null`, hvis værktøjet ikke må bruges (længere). |

## Faldgruber
- Tokenet krypteres med `Connections:EncryptionKey` (`ConnectionSecretProtector`). Mangler eller ændres nøglen, kaster `GetConnectionAsync` og `GetCallTargetAsync` en `ConnectionSecretException`.
- `DefinitionHash` er SHA-256 af titlen, beskrivelsen og skemaet, som serveren sendte dem. Beskrivelser over 4000 tegn afkortes, og et skema over 20.000 tegn gemmes som et tomt objekt-skema, men hashet beregnes af det fulde.
- Navnet i tilladelserne (`mcp_<id>`) følger værktøjets id. Et værktøj, der forsvinder og kommer igen, beholder sin række og sit id. Slettes serveren, bliver brugernes tilladelser til dens værktøjer liggende uden at blive brugt.
