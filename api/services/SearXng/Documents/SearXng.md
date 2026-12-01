# SearXng (service)

**Formål:** Søgninger og status mod en selvhostet SearXNG (metasøgemaskine) via dens JSON-API.
**Brug det når:** opgaven skal søge på nettet eller tjekke, at søgetjenesten svarer.
**Brug det ikke til:** at hente en webside (det er `services/WebPage/`) eller at gemme søgetjenesten (det er `repositories/WebSearchProviders/`).
**Eksternt system og konfiguration:** SearXNG, som kører som tjenesten `searxng` i `docker-compose.yml` (adressen `http://searxng:8080`, indstillingerne i `deploy/homelab/searxng/config/`). Forbindelsen (adresse, valgfri nøgle og timeout) gives med ved hvert kald (`SearXngConnectionDto`, `connections.md`), så der er ingen sektion i appsettings. Mønster: light med HTTP uden fast `BaseAddress`. Den navngivne klient `WebSearch` (`HttpClientName`) har 5 sekunders connect-timeout og følger ikke redirects (`connections.md` regel 7 og 11).

SearXNG har ingen OpenAPI-specifikation. API'et er beskrevet på docs.searxng.org (Search API og `/config`), og testenes svar i `api.Tests/Fixtures/SearXng/` er skrevet efter kilden.

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `GetConfigAsync(SearXngConnectionDto connection)` | `GET config` | Version, navn og søgemaskinerne med `enabled`. Bruges af statusjobbet og **Test forbindelse**, fordi kaldet ikke sendes videre til søgemaskinerne. |
| `SearchAsync(SearXngConnectionDto connection, SearchRequestDto request)` | `GET search?q=&format=json&language=&safesearch=&pageno=` | Resultaterne (titel, link, uddrag, søgemaskiner, dato), korte svar (`answers`), forslag og søgemaskiner, der ikke svarede. |

## Faldgruber
- JSON-formatet er slået fra i SearXNG som standard. Uden `json` i `search.formats` svarer SearXNG 403, og servicen siger, hvordan det slås til.
- Limiteren afviser appens søgninger med 429. Den skal være slået fra på en privat instans (`server.limiter: false`).
- `answers` er tekst i ældre versioner og objekter med `answer` i nyere. Dto'en har dem som `JsonElement`, og `managers/WebSearch/` læser begge.
- Nøglen sendes som `Authorization: Bearer` og bruges kun, når en proxy foran SearXNG kræver den. En afvist nøgle (401) bliver til 502 med feltets navn, aldrig nøglen.
- En adresse, der ikke er SearXNG, giver typisk HTML. Det bliver til 502 med "Er adressen en SearXNG-instans?".
- Fejl: manglende adresse 500, en adresse, der ikke er http eller https, 400, ingen forbindelse 502, timeout 504, et svar, der ikke kan læses, 502, 401 bliver 502, 403 bliver 403, 429 bliver 429, og andre statuskoder videresendes med svarets tekst (højst 300 tegn). `SearXngException` har en `case` i `GlobalExceptionHandler`.
