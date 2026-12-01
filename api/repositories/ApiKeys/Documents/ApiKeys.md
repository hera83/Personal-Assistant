# ApiKeys (repository)

**Formål:** API-nøglerne (`x-api-key`) i tabellen `ApiKeys`: oprettelse, rettelse, rollover, sletning og opslag af gyldige nøgler.
**Brug det når:** opgaven handler om standard-nøgler i appens egen database.
**Brug det ikke til:** master-nøglen (den står i `ApiKeys:MasterKey`) eller data fra eksterne systemer (det er en service).
**Tabeller/filer:** `ApiKeys`

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle nøgler sorteret efter navn. |
| `GetByIdAsync(Guid id)` | Én nøgle, eller `null`, hvis den ikke findes. |
| `GetValidByHashAsync(string keyHash)` | Aktiv, ikke-udløbet nøgle med det SHA-256-hash, eller `null`. Bruges kun af `ApiKeyAuthenticationHandler`. |
| `CreateAsync(CreateApiKeyDto dto)` | Genererer en rå nøgle, gemmer hash og preview og returnerer `IssuedApiKeyDto` med den rå nøgle. |
| `UpdateAsync(Guid id, UpdateApiKeyDto dto)` | Retter navn, aktiv-status, kontakt og udløb. `null`, hvis nøglen ikke findes. |
| `RolloverAsync(Guid id)` | Giver rækken en ny rå nøgle og sætter `RolledOverAt`. Den gamle nøgle virker ikke mere. `null`, hvis nøglen ikke findes. |
| `DeleteAsync(Guid id)` | Sletter. `true`, hvis rækken fandtes. |

## Faldgruber
- Rå nøgler gemmes aldrig. Kun `CreateAsync` og `RolloverAsync` returnerer den rå nøgle (`IssuedApiKeyDto.RawKey`), og den kan ikke hentes igen.
- `ApiKeyDto` har aldrig `KeyHash`.
