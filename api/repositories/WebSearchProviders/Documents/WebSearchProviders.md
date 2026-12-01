# WebSearchProviders (repository)

**Formål:** Søgetjenesten til websøgning, som en administrator sætter op under **Indstillinger** → **Websøgning**: type (SearXNG), adresse, krypteret nøgle, sprog, sikker søgning, timeout, aktiv og seneste status.
**Brug det når:** opgaven handler om at gemme, slette eller forbinde til søgetjenesten.
**Brug det ikke til:** selve søgningen (det er `services/SearXng/` via `managers/WebSearch/`).
**Tabeller/filer:** `WebSearchProviders`. Der er højst én række: `SaveAsync` opretter den første gang og retter den bagefter. Alle metoder bruger den ældste række (`CreatedAt`).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAsync()` | Søgetjenesten uden nøgle (`HasApiKey`), eller `null`, når den ikke er sat op. |
| `SaveAsync(SaveWebSearchProviderDto dto)` | Opretter eller retter søgetjenesten. Nøglen beholdes, erstattes eller ryddes efter `ApiKeyChange` (`SecretChange`). Skifter typen eller adressen, nulstilles status, besked, tidspunkt og version. |
| `DeleteAsync()` | Sletter søgetjenesten. `true`, hvis der var en. |
| `GetConnectionAsync()` | Den dekrypterede forbindelse (adresse, nøgle, sprog, sikker søgning, timeout og aktiv) til `managers/WebSearch/` og `managers/Connections/`, eller `null`. Må aldrig logges eller sendes ud. |
| `UpdateStatusAsync(ConnectionStatus status, string? message, string? version)` | Gemmer resultatet af **Test forbindelse** eller statusjobbet. Beskeden afkortes til 2000 tegn. En fejl ændrer ikke versionen. `false`, hvis der ingen søgetjeneste er. |

## Faldgruber
- Nøglen krypteres med `Connections:EncryptionKey` (`ConnectionSecretProtector`). Mangler eller ændres nøglen, kaster `GetConnectionAsync` en `ConnectionSecretException` med nøglens navn.
- `WebSearchProviderDto` har kun `HasApiKey`, aldrig nøglen.
- Adressen gøres ensartet af controlleren (`ConnectionAddress.TryNormalizeHttpUrl`), før den gemmes.
