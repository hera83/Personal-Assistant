# WebSearch (manager)

**Formål:** Søgningen bag værktøjet **Søg på nettet**: slår søgetjenestens forbindelse op og søger med SearXNG.
**Brug det når:** opgaven skal søge på nettet med søgetjenesten fra **Indstillinger** → **Websøgning**.
**Brug det ikke til:** at teste søgetjenesten (det er `managers/Connections/`) eller at læse en webside (det er `services/WebPage/`).
**Bruger:** `IWebSearchProviderRepository` og `ISearXngService`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `SearchAsync(string query, int maxResults)` | Søger med søgetjenestens sprog og sikre søgning. Giver `Success` med højst `maxResults` resultater (1-`MaxResults`, 10), korte svar (højst 3) og forslag (højst 5), eller `NotConfigured` og `Inactive` uden at søge. |

## Faldgruber
- Kun resultater med http- og https-links kommer med, og et link, der går igen, kommer kun med én gang.
- Titler afkortes til 200 tegn og uddrag til 400 (`ToExcerpt`). Et resultat uden uddrag har en tom `Snippet`.
- Fejl fra SearXNG går videre som `SearXngException`. Værktøjet giver modellen en kort besked uden søgetjenestens adresse.
