# Websøgning: SearXNG

Personlig assistent søger på nettet gennem jeres egen [SearXNG](https://docs.searxng.org/), en metasøgemaskine, der sender søgningen videre til flere søgemaskiner (fx DuckDuckGo, Brave og Wikipedia) og samler resultaterne. Det giver:

- Ingen konto og ingen API-nøgle hos en søgemaskine. Søgningerne går fra serverens IP-adresse og samles ikke hos én udbyder.
- En tjeneste, som kun appen kan nå.

Appen bruger SearXNG's JSON-API (`/search?format=json`) til værktøjet **Søg på nettet** og `/config` til statusjobbet. Værktøjet **Læs webside** bruger ikke SearXNG: det henter selv offentlige websider.

SearXNG kører som tjenesten `searxng` i `docker-compose.yml` i løsningens rod sammen med `api` og `web`. Denne mappe har dens indstillinger i `config/settings.yml`, som compose-filen giver containeren.

## Installation

Den sker sammen med resten af appen (web-manualens afsnit 5.1):

1. Lav en nøgle til SearXNG, og skriv den i `SEARXNG_SECRET` i `.env` i løsningens rod:
   ```bash
   openssl rand -hex 32
   ```
   `docker compose` stopper med en besked, hvis nøglen mangler.
2. `docker compose up -d --build` starter også SearXNG. Tjenesten har ingen port på værten: kun `api` når den, på `http://searxng:8080` i compose-netværket.
3. Test i appen med **Test forbindelse** (næste afsnit), som både henter SearXNG's konfiguration og søger. Vil I teste uden appen, så kør en lille container på compose-netværket. Svaret skal være JSON med `"query": "test"` og en liste `"results"`:
   ```bash
   docker run --rm --network personlig-assistent_default curlimages/curl:8.11.1 -s 'http://searxng:8080/search?q=test&format=json' | head -c 300
   ```

## I appen

1. Log ind som administrator, og gå til **Indstillinger** → **Websøgning**.
2. Skriv adressen `http://searxng:8080`, og klik på **Gem**.
3. Klik på **Test forbindelse**. Beskeden skal være "Forbindelsen virker. SearXNG svarer med … søgemaskiner slået til. En testsøgning gav … resultater."

Feltet **API-nøgle** skal stå tomt. Det bruges kun, hvis der står en proxy foran SearXNG, der kræver en nøgle.

## Indstillingerne (`config/settings.yml`)

- `search.formats` har `json`, ellers svarer SearXNG 403 på appens søgninger.
- `server.limiter` er slået fra, fordi limiteren ville afvise appens søgninger (429) og kræver Valkey.
- Sikker søgning og sproget sendes med fra appen ved hver søgning (**Indstillinger** → **Websøgning**).
- Nøglen står aldrig i filen, men i `SEARXNG_SECRET` i `.env`.

## Fejlfinding

| Symptom i appen | Årsag | Løsning |
|---|---|---|
| `docker compose up` stopper med "Sæt SEARXNG_SECRET i .env" | Nøglen mangler | Lav den som i trin 1, og start igen. |
| "SearXNG afviste forespørgslen … Slå JSON-formatet til" (403) | `json` mangler i `search.formats` | Tjek `config/settings.yml`, og kør `docker compose restart searxng`. |
| "SearXNG's limiter afviser for mange søgninger" (429) | Limiteren er slået til | Sæt `server.limiter: false` i `config/settings.yml`, og genstart tjenesten. |
| "Kunne ikke forbinde til SearXNG" | Forkert adresse, eller containeren kører ikke | Brug `http://searxng:8080`, og tjek `docker compose ps` og `docker compose logs searxng`. |
| "Uventet svar fra SearXNG … Er adressen en SearXNG-instans?" | Adressen peger på en anden tjeneste | Ret adressen til `http://searxng:8080`. |
| Testsøgningen nævner søgemaskiner, der ikke svarede | En søgemaskine blokerer serverens IP-adresse eller svarer for langsomt | Det er normalt for enkelte søgemaskiner. Søgemaskiner, der aldrig svarer, kan slås fra i `config/settings.yml` (se SearXNG's dokumentation om `engines`). |

## Opdatering

Ret image-tagget for `searxng` i `docker-compose.yml` til en version, der har været ude i mindst to uger (taggene står på Docker Hub under `searxng/searxng`), og kør `docker compose pull searxng && docker compose up -d searxng`. Kør testen i trin 3 og **Test forbindelse** bagefter. SearXNG gemmer ingen data, der skal tages backup af.
