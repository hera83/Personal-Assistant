# Tools (manager)

**Formål:** Værktøjerne med brugerens tilladelser til siden **Funktioner** (`tools.md` regel 8).
**Brug det når:** tilladelserne skal vises eller gemmes.
**Brug det ikke til:** at køre værktøjer (det gør værktøjsløkken i `managers/Conversations/`).
**Repositories og andet:** `ToolRegistry` og `IToolPermissionRepository`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetToolsAsync(Guid userId)` | Alle værktøjer med standarden, brugerens valg, den tilladelse, der gælder, og om de er slået fra for alle. |
| `UpdatePermissionsAsync(Guid userId, List<UpdateToolPermissionDto> permissions)` | Gemmer brugerens valg. Et valg, der er det samme som standarden, gemmes ikke. `UnknownTools`, hvis et navn ikke findes. |
| `UpdatePolicyAsync(Guid userId, List<UpdateToolPolicyDto> policies)` | En administrators valg om at slå værktøjer fra for alle. `userId` bruges kun til svaret (værktøjerne med administratorens egne valg). |

## Faldgruber
- Den samme regel for den gældende tilladelse bruges af værktøjsløkken. Den står ét sted: `ToolPermissionRules`.
