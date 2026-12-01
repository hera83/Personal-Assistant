# PushDevices (repository)

**Formål:** push-abonnementerne pr. enhed og browser (step 19): adressen hos push-tjenesten, nøglerne til krypteringen, navnet og om det seneste push lykkedes.
**Brug det når:** en enhed slår push til eller fra, eller jobbet skal sende push til en bruger.
**Brug det ikke til:** at sende push (det gør `services/WebPush/` via `managers/Notifications/`).
**Tabeller/filer:** `PushDevices`. Bruger-ejet. Adressen er unik: en enhed hører til én bruger ad gangen.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `RegisterAsync(Guid userId, RegisterPushDeviceDto dto)` | Gemmer abonnementet. En adresse, der findes, får nye nøgler og navn og flyttes til brugeren. |
| `GetForUserAsync(Guid userId)` | Brugerens enheder til listen, uden adresse og nøgler, men med `EndpointHash`. |
| `GetTargetsAsync(Guid userId)` | Brugerens enheder med adresse og nøgler til at sende push. |
| `DeleteAsync(Guid userId, Guid id)` / `DeleteByEndpointAsync(Guid userId, string endpoint)` | Fjerner en enhed. |
| `DeleteExpiredAsync(Guid id)` | Jobbet: abonnementet er udløbet (404 eller 410 fra push-tjenesten). |
| `RecordResultAsync(Guid id, bool ok, DateTime at)` | Om det seneste push lykkedes. Fejl tælles i `FailureCount`, til et push lykkes. |
| `DeleteAllForUserAsync(Guid userId)` | Sletter brugerens enheder (`managers/UserData/`). |

## Faldgruber
- Adressen og nøglerne må aldrig logges. Med dem kan andre sende til enheden.
- `EndpointHash` er SHA-256 af adressen som base64url uden udfyldning. Browseren regner den samme værdi for at kende sin egen enhed.
