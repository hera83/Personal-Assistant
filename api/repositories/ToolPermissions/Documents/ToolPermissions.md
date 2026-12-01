# ToolPermissions (repository)

**Formål:** Tilladelserne til værktøjerne (`tools.md` regel 8): brugernes valg og en administrators valg om at slå et værktøj fra for alle.
**Brug det når:** siden **Funktioner** eller værktøjsløkken skal kende eller gemme tilladelserne.
**Brug det ikke til:** værktøjerne selv (de er kode i `tools/` og ligger i `ToolRegistry`).
**Tabeller/filer:** `ToolPermissions`. En række med `UserId` er en brugers valg, der afviger fra standarden. En række uden `UserId` med `Mode = Off` betyder "slået fra for alle".

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetForUserAsync(Guid userId)` | Brugerens egne valg. Værktøjer med standarden har ingen række. |
| `SetForUserAsync(Guid userId, List<SetToolPermissionDto> permissions)` | Gemmer brugerens valg. `Mode = null` fjerner rækken, så standarden gælder. |
| `GetDisabledForAllAsync()` | Navnene på de værktøjer, en administrator har slået fra for alle. |
| `SetDisabledForAllAsync(List<SetToolPolicyDto> policies)` | Slår værktøjer fra eller til for alle. |
| `DeleteAllForUserAsync(Guid userId)` | Sletter brugerens valg. Bruges af `managers/UserData/`. |

## Faldgruber
- Bruger-metoderne filtrerer altid på `UserId == userId`, og metoderne for alle på `UserId == null`, så en brugers valg aldrig gælder andre.
- Standarden (`ToolPermissionRules.Default`) gemmes ikke. Skifter standarden for et værktøj, gælder den for alle, der ikke selv har valgt.
