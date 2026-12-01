# Connections (manager)

**Formål:** Test forbindelse og statusjobbet for alle forbindelser, der sættes op i brugerfladen (`connections.md`): AI-serverne, søgetjenesten til websøgning og MCP-serverne.
**Brug det når:** en forbindelse skal testes, eller statusjobbet skal tjekke alle.
**Brug det ikke til:** at oprette eller rette forbindelser (det gør deres repositories og managers).
**Bruger:** `IAiServerRepository`, `AiAdapterFactory`, `IWebSearchProviderRepository`, `ISearXngService`, `IMcpServerRepository` og `IMcpService`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `TestAiServerAsync(Guid aiServerId)` | Kalder serverens adapter (`GetInfoAsync`), gemmer resultatet som status (`Ok` eller `Error` med beskeden og versionen) og returnerer det. `null`, hvis serveren ikke findes. |
| `TestWebSearchAsync()` | Kalder SearXNG's `/config` og laver en testsøgning med "test", gemmer resultatet som status og returnerer det. Beskeden har antallet af søgemaskiner, der er slået til, antallet af resultater og de søgemaskiner, der ikke svarede. `null`, hvis der ingen søgetjeneste er. |
| `TestMcpServerAsync(Guid mcpServerId)` | Henter MCP-serverens værktøjsliste, gemmer den (`SyncToolsAsync`) og resultatet som status. Beskeden fortæller om nye værktøjer, aktiverede værktøjer, der er ændret og slået fra, og værktøjer, der er væk. `null`, hvis serveren ikke findes. |
| `CheckAllAsync()` | Tester alle aktive AI-servere, en aktiv søgetjeneste og alle aktive MCP-servere efter hinanden og returnerer antallet. Bruges af `ConnectionHealthWorker`. |

## Faldgruber
- Her fanges forbindelsens exception (`AiServerException`, `SearXngException`, `McpException` og en secret, der ikke kan dekrypteres) for den enkelte forbindelse og gemmes som status, så én forbindelse, der er nede, ikke stopper de andre (`connections.md` regel 9). Værktøjerne oversætter de samme exceptions til `ToolException` (`tools.md` regel 6).
- Statusjobbet kalder kun søgetjenestens `/config` og søger aldrig, så der ikke sendes søgninger videre til søgemaskinerne ved hvert tjek (`connections.md` regel 10). Kun **Test forbindelse** søger, fordi kun en søgning viser, om JSON-formatet er slået til.
- Statusjobbet henter også MCP-serverens værktøjsliste, så et værktøj, serveren har ændret, slås fra hurtigt, og ikke først ved næste **Test forbindelse**.
- Nye typer forbindelser tilføjer deres tjek her, ikke i en ny worker.
