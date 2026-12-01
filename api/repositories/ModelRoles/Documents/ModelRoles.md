# ModelRoles (repository)

**Formål:** Modelrollerne (`AiModelRoles`: **Samtale**, **Hukommelse**, **Embeddings** og **Dokumentproduktion**): hvilken aktiveret model på hvilken server hver rolle bruger, med kontekstvindue og **Hold indlæst**. Og rollevalget, som alle managers, der bruger en sprogmodel, slår op her.
**Brug det når:** en manager skal kalde rollens model (samtale, hukommelse, møder og referater), eller rollerne skal vises eller gemmes.
**Brug det ikke til:** at kalde selve serveren (det er adapteren fra `AiAdapterFactory`) eller at beregne VRAM (det er `VramCalculator` i `managers/AiServers/`).
**Tabeller/filer:** `ModelRoles` (med opslag i `AiServerModels` og `AiServers`)

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle roller, der er sat, med model og server. |
| `GetSelectionAsync(string role)` | Rollevalget: serverens type, adresse, dekrypterede nøgle, timeout og det, serveren kan (`ServerCapabilities`), modellen, kontekstvinduet og **Hold indlæst**. `null`, hvis rollen ikke er sat. Lav `AiServerConnection` af felterne, hent adapteren med `AiAdapterFactory.Get(ServerType)`, og spørg `adapter.CapabilitiesFor(ServerCapabilities)` om, hvad serveren kan. Fra step 25 også serverens seneste status (`ServerStatus`), så embeddings til søgning springes over, når statusjobbet har meldt serveren nede. |
| `SaveAllAsync(List<SetModelRoleDto> roles)` | Gemmer alle roller på én gang. Roller, der ikke er med, fjernes. |
| `IsModelInUseAsync(Guid aiServerModelId)` | Bruges modellen i en rolle? Så kan den ikke deaktiveres. |
| `IsServerInUseAsync(Guid aiServerId)` | Bruges en model på serveren i en rolle? Så kan serveren ikke slettes. |

## Faldgruber
- `ModelRoleSelectionDto` indeholder serverens nøgle i klartekst. Den må aldrig logges eller sendes ud af api (`connections.md` regel 4).
- Tjek `ServerIsActive`. En rolle på en server, der er slået fra, må ikke bruges.
- Valideringen (evnen til rollen, kontekstvinduet og VRAM-budgettet) ligger i `managers/AiServers/`, ikke her.
- Fremmednøglen til `AiServerModels` er `Restrict`: en model i en rolle kan ikke slettes i databasen.
