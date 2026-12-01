# McpServers (manager)

**Formål:** Værktøjerne fra eksterne MCP-servere til assistenten: hvilke der må bruges, og kald med den rigtige forbindelse.
**Brug det når:** samtalen skal bruge et MCP-værktøj (via `tools/Mcp/`).
**Brug det ikke til:** Test forbindelse og statusjobbet (det er `managers/Connections/`) eller administration af servere (det er `repositories/McpServers/` direkte fra controlleren).
**Bruger:** `IMcpServerRepository` og `IMcpService`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetEnabledToolsAsync()` | De aktiverede værktøjer på aktive servere med serverens navn. `McpToolSource` bygger værktøjerne til `ToolRegistry` ud fra dem. |
| `CallToolAsync(Guid toolId, IReadOnlyDictionary<string, object?> arguments)` | Henter forbindelsen igen og kalder værktøjet. `NotAvailable`, hvis værktøjet eller serveren er slået fra, siden listen blev hentet. Fejl fra serveren går videre som `McpException`. |

## Faldgruber
- Forbindelsen hentes ved hvert kald, så et token, der lige er skiftet, bruges med det samme.
- Værktøjet `McpFunction` oversætter `McpException` til en `ToolException` med serverens navn og statuskoden, men uden adressen (`tools.md` regel 6).
