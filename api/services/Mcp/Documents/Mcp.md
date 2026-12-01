# Mcp (service)

**Formål:** Klienten til eksterne MCP-servere (Model Context Protocol) over Streamable HTTP: hente værktøjslisten og kalde et værktøj.
**Brug det når:** opgaven skal tale med en MCP-server, som en administrator har tilmeldt.
**Brug det ikke til:** at gemme servere eller værktøjer (det er `repositories/McpServers/`).
**Eksternt system og konfiguration:** alle MCP-servere med Streamable HTTP, fx Home Assistant (`/api/mcp`). Forbindelsen (adresse, valgfrit token som Bearer og timeout) gives med ved hvert kald (`McpConnectionDto`, `connections.md`), så der er ingen sektion i appsettings. Mønster: light uden egen HTTP-kode, fordi SDK'et `ModelContextProtocol.Core` 2.4.0 taler protokollen. Den navngivne klient `Mcp` (`HttpClientName`) har 5 sekunders connect-timeout og følger ikke redirects (`connections.md` regel 7 og 11).

Specifikationen er modelcontextprotocol.io (Streamable HTTP, `initialize`, `tools/list` og `tools/call`).

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `ListToolsAsync(McpConnectionDto connection)` | `initialize` og `tools/list` | Serverens navn og version (serverInfo) og alle værktøjer med titel, beskrivelse, JSON-skema og `readOnlyHint`. |
| `CallToolAsync(McpConnectionDto connection, string toolName, IReadOnlyDictionary<string, object?> arguments)` | `initialize` og `tools/call` | Resultatet som tekst og `IsError`, når værktøjet selv melder en fejl. |

## Faldgruber
- Hvert kald åbner sin egen session og lukker den igen, så der aldrig holdes forbindelser åbne (`bgworkers.md` regel 4). Et kald koster derfor mindst to HTTP-forespørgsler.
- Kun Streamable HTTP. Den ældre SSE-transport bruges ikke, fordi serveren dér selv kan pege på en anden adresse til beskederne.
- Timeoutet gælder hele kaldet (forbindelse, initialisering og selve kaldet).
- Tekst og tekst-ressourcer gives videre. Billeder og lyd erstattes af en kort besked, links skrives som tekst, og uden indhold bruges `structuredContent` som JSON.
- Fejl: manglende adresse 500, en adresse, der ikke er http eller https, 400, et afvist token (401) 502 med feltet **Token**, 403 som 403, 404 og 405 502 med "svarer ikke som en MCP-server", andre statuskoder og ingen forbindelse 502, timeout 504, protokolfejl fra serveren (fx et ukendt værktøj) og svar, der ikke kan læses, 502. SDK'et kan pakke `HttpRequestException` ind, så hele kæden undersøges. `McpException` (ikke SDK'ets `ModelContextProtocol.McpException`) har en `case` i `GlobalExceptionHandler`.
- Tokenet står aldrig i fejlbeskederne. Serverens adresse gør, så værktøjerne giver modellen en egen besked uden den.
