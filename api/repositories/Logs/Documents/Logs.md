# Logs (repository)

**Formål:** Søgning i Serilogs log-database `app_dbs/log.db` (read-only, ADO.NET).
**Brug det når:** opgaven skal finde eller vise logs.
**Brug det ikke til:** at skrive logs. Det gør kun Serilog (via `ILogger<T>`) og `LogCleanupWorker`.
**Tabeller/filer:** tabellen `Logs` i `app_dbs/log.db` (oprettet af sinken, ikke af EF Core)

## Metoder
| Metode | Beskrivelse |
|---|---|
| `SearchAsync(SearchLogsDto search)` | Filtrerer på level, delstreng i beskeden og UTC-tidsinterval med paging (højst 500 pr. side). De nyeste først. Findes `log.db` ikke endnu, returneres et tomt resultat. |

## Faldgruber
- `Timestamp` er tekst i formatet `yyyy-MM-ddTHH:mm:ss.fff` (UTC), så tidsfiltre sammenligner tekst.
- Forbindelsen er read-only. Der må aldrig skrives i `log.db` herfra.
