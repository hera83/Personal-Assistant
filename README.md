# Personlig assistent

En personlig AI-assistent, der kører på din egen server og dine egne AI-servere. Den taler dansk med tekst og tale, husker det, du beder den om, kender dine dokumenter, møder, mail og kalender og kan installeres som app på computer, tablet og mobil (PWA).

**Ingen data sendes til en ekstern AI-tjeneste.** Sprogmodellerne kører på de AI-servere, du selv tilmelder i appen (fx Ollama, vLLM eller LM Studio), og alle data ligger i databaser og filer på din egen server.

## Indhold

- [Hvad er det?](#hvad-er-det)
- [Funktioner](#funktioner)
- [Krav](#krav)
- [Installation med Docker](#installation-med-docker)
- [Drift: opdatering, logs og backup](#drift-opdatering-logs-og-backup)
- [Arkitektur](#arkitektur)
- [Udvikling](#udvikling)
- [Teknisk reference](#teknisk-reference)
- [Licens](#licens)

## Hvad er det?

Personlig assistent er en webapp, hvor du taler eller skriver med en assistent, der kender din hverdag: dine dokumenter, dine møder og referater, dine mails, din kalender og dine projekter. Du giver den selv et navn og en personlighed (**Soul**), og du bestemmer, hvad den må gøre af sig selv, og hvad den skal spørge om først.

- **Din egen server:** appen kører som tre Docker-containere. Du får den til at pege på de AI-servere, du allerede har.
- **Flere brugere:** hver bruger har sit eget login og ser kun sine egne samtaler, dokumenter, møder, mails og indstillinger. Administratorer sætter AI-servere, modeller og postkasse op.
- **Dansk:** brugerfladen er på dansk, og tale ud bruger en dansk stemme.
- **Installeres som app:** appen er en PWA med notifikationer og push på computer, Android og iPhone eller iPad.

Løsningen består af to ASP.NET Core-projekter på .NET 10: **web** (brugerfladen og login) og **api** (al logik og alle data), plus en SearXNG-container til websøgning.

## Funktioner

- **Assistent** med tekst og tale: svarene streames og vises som Markdown, og med mikrofonen er samtalen håndfri på dansk med afbrydelse midt i et svar. Tale ind kører på en AI-server, og tale ud kører med Piper, som er bygget ind i api.
- **Værktøjer**, som assistenten kan bruge: tid og dato, lommeregner, dokumenter, websøgning og websider, hukommelse, møder, referater og leverancer, projekter og opgaver, påmindelser, mail og kalender, og værktøjer fra eksterne MCP-servere (fx Home Assistant). Brugeren bestemmer pr. værktøj, om det må køre af sig selv, og alt, der ændrer, sletter eller sender noget, kan kræve en godkendelse.
- **Samtalehistorik og langtidshukommelse**: samtalerne kan søges i og får et resumé, og assistenten foreslår, hvad den skal huske. Brugeren godkender forslagene.
- **Dokumenthotel**: mapper og filer (Markdown, tekst, CSV, PDF og DOCX) med versioner og papirkurv. Assistenten svarer ud fra dokumenterne med kilder (RAG) og søger både på ord og betydning (embeddings). Markdown kan hentes som Word.
- **Møder**: optagelse i browseren med live transskription, svar, når assistentens navn bliver sagt, forslag til beslutninger og opgaver under mødet og et referat bagefter med kildespor til lyden. Ud fra et møde kan assistenten skrive en projektplan eller en POC-specifikation.
- **Projekter og Overblik**: projekter som arbejdsrum med filer, samtaler, møder, noter, opgaver og leverancer.
- **Notifikationer og påmindelser** i appen og som push på computer, mobil og iPhone (appen på hjemmeskærmen).
- **Mail**: assistentens egen postkasse med IMAP og SMTP, og referater og leverancer kan deles som mail.
- **Kalender** med dag, uge, måned og dagsorden, gentagelser og påmindelser.
- **AI-servere**: 15 servertyper og den indbyggede Piper til tale ud (se [kapabilitetsmatrixen](#ai-servere-kapabilitetsmatrix)), **Find automatisk**, modeladministration, modelroller og et VRAM-budget pr. GPU.
- **Sikkerhed**: login med cookies, API-nøgler mellem web og api, krypterede nøgler og adgangskoder til forbindelserne, CSP uden inline-scripts, rate limiting på login, en adgangslog og beskyttelse mod prompt injection og SSRF.
- **Backup og gendannelse** med et færdigt script og en vejledning ([deploy/homelab/backup/README.md](deploy/homelab/backup/README.md)).

## Krav

- En **server med Docker og Docker Compose version 2** (med BuildKit). Vejledningen nedenfor er skrevet til Linux.
- En **AI-server**, som Docker-maskinen kan nå over netværket, med mindst én model til samtale, fx Ollama på en maskine med GPU. Til tale ind skal en model kunne høre lyd (fx `gemma4:e4b-it-qat`), og til søgning på betydning skal der bruges en embedding-model. Tale ud kører uden AI-server med den indbyggede Piper.
- Et **domænenavn og en reverse proxy med et certifikat**, som enhederne stoler på (fx Caddy, nginx, Traefik eller Nginx Proxy Manager). Containerne kører kun http. Login-cookien, installationen som app, mikrofonen og push kræver https.
- Valgfrit: en **postkasse** med IMAP og SMTP (til mail og **Glemt adgangskode?**) og MCP-servere.

## Installation med Docker

Appen kører i tre containere:

| Container | Port | Rolle |
|---|---|---|
| **api** | 5000 | Al logik og alle data. Kræver altid en nøgle. Bør kun kunne nås fra dit lokale net. |
| **web** | 8080 | Brugerfladen. Det er den, reverse proxyen sender til. |
| **searxng** | ingen på værten | Websøgning. Kun api bruger den (`http://searxng:8080`). |

Data ligger i fire Docker-volumes (`app_dbs` og `app_files` for både api og web) og overlever, når containerne bygges igen.

### 1. Hent koden

```bash
git clone <repository-url> /opt/personlig-assistent
cd /opt/personlig-assistent
```

### 2. Lav `.env`

```bash
cp .env.example .env
chmod 600 .env
```

Udfyld værdierne i `.env`. Filen er aldrig med i git og aldrig i et image.

| Nøgle | Værdi |
|---|---|
| `ApiKeys__MasterKey` | En lang tilfældig værdi, fx fra `openssl rand -hex 32`. Bruges til at oprette nøgler i api'et. |
| `Connections__EncryptionKey` | 32 tilfældige bytes i base64, fx fra `openssl rand -base64 32`. Krypterer nøgler og adgangskoder til forbindelserne i databasen. **Gem den et sikkert sted uden for serveren.** Uden den skal alle gemte forbindelser skrives ind igen. |
| `Users__InitialAdmin__UserName` og `Users__InitialAdmin__Password` | Den første administrator, som oprettes ved første start. Adgangskoden skal være mindst 12 tegn. |
| `AssistantApi__ApiKey` | Lad den stå tom indtil trin 4. |
| `PasswordReset__PublicBaseUrl` | Appens https-adresse, fx `https://assistent.example.dk`, så **Glemt adgangskode?** virker. |
| `WebPush__Subject` | En rigtig e-mailadresse, fx `mailto:it@example.dk`. Apple sender kun push til iPhone og iPad med den. Lad `WebPush__PublicKey` og `WebPush__PrivateKey` stå tomme, så laver api dem selv. |
| `SEARXNG_SECRET` | En tilfældig værdi, fx fra `openssl rand -hex 32`. `docker compose` stopper med en besked, hvis den mangler. |
| `BACKUP_DIR` og `BACKUP_KEEP` | Lad dem stå tomme: backupperne ligger så i `./backups`, og de seneste 14 beholdes. |

Adresser og nøgler til AI-servere, postkasse, websøgning og MCP-servere står ikke i `.env`. De tilmeldes i appen under **Indstillinger**. Alle andre indstillinger har en standard i `appsettings.json` og kan ændres i `.env` med `__` i stedet for `:` (fx `Documents__TrashRetentionDays=30`).

### 3. Byg og start

```bash
docker compose up -d --build
docker compose ps
```

Første gang hentes .NET og SearXNG, og bygningen tager nogle minutter. Alle tre containere skal stå som `running`. Databaserne oprettes og opdateres automatisk. Følg med i `docker compose logs -f api`, til der står `Now listening on`.

### 4. Lav web-appens nøgle

web kalder api med sin egen nøgle, som skal have rettigheden **Må handle på vegne af brugere**. Lav den med master-nøglen fra `.env`, enten i Swagger UI på `http://<maskine>:5000/swagger` (**Authorize**, derefter `POST /Keys/Create`) eller med curl:

```bash
curl -X POST http://localhost:5000/Keys/Create \
  -H "x-api-key: <ApiKeys__MasterKey fra .env>" \
  -H "Content-Type: application/json" \
  -d '{"name": "Web-appen", "canActOnBehalfOfUsers": true}'
```

Svaret viser nøglen i feltet `key` **én gang**. Sæt den i `AssistantApi__ApiKey` i `.env`, og start web igen:

```bash
docker compose up -d web
```

### 5. Sæt reverse proxyen op

Reverse proxyen skal:

- have et certifikat, som enhederne stoler på (fx fra Let's Encrypt),
- sende videre til `http://<maskine>:8080` med `Host`-headeren uændret,
- sende `X-Forwarded-For` og `X-Forwarded-Proto` med,
- understøtte WebSocket på `/Realtime/Connect` og holde forbindelsen åben i mindst 3 minutter uden trafik,
- tage imod forespørgsler på mindst 26 MB (filer op til 25 MB kan uploades),
- sende http videre til https og sætte HSTS (`Strict-Transport-Security`).

Port 8080 må kun kunne nås fra reverse proxyen, fordi web stoler på dens `X-Forwarded`-headere, og port 5000 bør kun kunne nås fra det lokale net. Brug firewallen, eller ret `ports` i `docker-compose.yml` til fx `"127.0.0.1:8080:8080"`, hvis proxyen kører på samme maskine.

Eksempel med **Caddy** (henter selv certifikatet og klarer WebSocket og headere):

```text
assistent.example.dk {
    reverse_proxy <maskine>:8080
    header Strict-Transport-Security "max-age=31536000"
}
```

Eksempel med **nginx**:

```nginx
map $http_upgrade $connection_upgrade {
    default upgrade;
    ''      close;
}

server {
    listen 80;
    server_name assistent.example.dk;
    return 301 https://$host$request_uri;
}

server {
    listen 443 ssl;
    server_name assistent.example.dk;
    ssl_certificate     /etc/letsencrypt/live/assistent.example.dk/fullchain.pem;
    ssl_certificate_key /etc/letsencrypt/live/assistent.example.dk/privkey.pem;
    add_header Strict-Transport-Security "max-age=31536000" always;
    client_max_body_size 26m;

    location / {
        proxy_pass http://<maskine>:8080;
        proxy_http_version 1.1;
        proxy_set_header Host $host;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto $scheme;
        proxy_set_header Upgrade $http_upgrade;
        proxy_set_header Connection $connection_upgrade;
        proxy_read_timeout 3600s;
    }
}
```

### 6. Log ind

Åbn `https://<din adresse>/`, og log ind med den første administrator. Skift adgangskoden i brugermenuen. Fjern derefter `Users__InitialAdmin__Password` fra `.env`, og kør `docker compose up -d web`.

### 7. Tilmeld AI-serveren og vælg modeller

1. Under **Indstillinger** → **AI-servere** → **Tilføj AI-server** skriver du adressen, fx `http://<gpu-serveren>:11434`, klikker på **Find automatisk** og **Gem** og derefter på **Test forbindelse**. Aktivér de modeller, du vil bruge, under **Modeller**.
2. Vælg modellerne under **Indstillinger** → **Modelroller**: **Samtale**, **Hukommelse**, **Dokumentproduktion**, **Tale ind** og evt. **Embeddings** og **Transskription**. På en delt GPU er det en fordel at lade rollerne dele én model med samme kontekstvindue. Klik på **Test modeller**: alle roller skal svare OK.
3. **Tale ud:** tilføj **Indbygget tale (Piper)** under **AI-servere** (den har ingen adresse) med **Tillad modeladministration**, hent stemmen `da_DK-talesyntese-medium` under **Modeller**, aktivér den, og vælg den til **Tale ud** under **Modelroller**.
4. **Websøgning:** under **Indstillinger** → **Websøgning** skriver du `http://searxng:8080`, klikker på **Gem** og **Test forbindelse**.
5. **Valgfrit:** assistentens postkasse (**Postkasse**, med **Systemets afsender** til **Glemt adgangskode?**), MCP-servere og push (**Notifikationer** → **Slå push til**).

### Hurtigt tjek

- `curl http://<maskine>:5000/Health/Get` svarer med `"status": "Healthy"`.
- `https://<din adresse>/` sender videre til `https://<din adresse>/Account/Login`, altså til https og ikke http.
- Statusfeltet nederst i menuen viser **Klar**, og assistenten svarer på en besked.
- `docker compose exec api date` og `docker compose exec web date` viser dansk tid (containerne kører i `Europe/Copenhagen`).

### Fejlfinding ved installationen

| Symptom | Årsag | Løsning |
|---|---|---|
| `docker compose` stopper med "Sæt SEARXNG_SECRET i .env" | `SEARXNG_SECRET` er tom | Udfyld den (`openssl rand -hex 32`), og kør kommandoen igen. |
| Statusfeltet viser "Forbindelsen er ikke sat op" | `AssistantApi__ApiKey` er tom | Gør trin 4, og kør `docker compose up -d web`. |
| "Serveren afviser appens nøgle" | Nøglen i `AssistantApi__ApiKey` er forkert, deaktiveret eller rullet | Opret en ny nøgle (trin 4). |
| "Appens nøgle mangler rettigheder" | Nøglen blev lavet uden `canActOnBehalfOfUsers` | Lav nøglen igen med `"canActOnBehalfOfUsers": true`. |
| "Ingen forbindelse til serveren" | api kører ikke | `docker compose ps` og `docker compose logs api`. |
| Der tilbydes ingen installation, og mikrofonen virker ikke | Appen er ikke åbnet over https, eller browseren er i privat tilstand | Brug https-adressen i et almindeligt browservindue. |
| "Sprogmodellens server svarer ikke" | AI-serveren kører ikke, eller adressen er forkert | Tjek serveren under **AI-servere** med **Test forbindelse**. |
| Første svar tager op til et minut | Modellen indlæses i grafikkortets hukommelse | Vent, og sæt **Hold indlæst** på rollen, så modellen bliver liggende. |

Send de relevante linjer fra `docker compose logs` (uden secrets), hvis noget andet fejler.

## Drift: opdatering, logs og backup

### Opdatering

1. Tag en backup (se nedenfor).
2. Hent den nye version: `git pull`. Behold din `.env`.
3. Byg og start igen: `docker compose up -d --build`. Databaserne opdateres automatisk, og brugerne forbliver logget ind.
4. Tjek, at `.env.example` ikke har fået nye nøgler. Har den det, så tilføj dem i `.env`, og kør `docker compose up -d`.
5. Ryd gamle images op med `docker image prune`.

### Logs og drift

| Opgave | Kommando |
|---|---|
| Se, om containerne kører | `docker compose ps` |
| Følg loggen | `docker compose logs -f web` eller `docker compose logs -f api` |
| Stop og start | `docker compose stop` og `docker compose start` |
| Fjern containerne (data bliver) | `docker compose down` |
| Start efter ændringer i `.env` | `docker compose up -d` |

`docker compose down -v` sletter også alle data og må kun bruges, hvis alt skal slettes. Loggen gemmes også i `log.db`, og api'ets log kan søges med `GET /Logs/Search` med master-nøglen.

### Data og volumes

| Volume | Indhold |
|---|---|
| `personlig-assistent_web_app_dbs` | Brugerne og linkene til **Glemt adgangskode?** (`app.db`), loggen (`log.db`) og nøglerne til login i `keys/` |
| `personlig-assistent_web_app_files` | Tom endnu |
| `personlig-assistent_api_app_dbs` | Samtaler, hukommelse, møder, indstillinger, AI-servere, modeller, nøgler, dokumenternes metadata og søgeindeks, notifikationer, postkasse og mails, nøglerne til push og loggen |
| `personlig-assistent_api_app_files` | Assistentens billeder, dokumenterne med versioner og papirkurv, mødernes lyd og stemmerne til Piper |

### Backup og gendannelse

Backuppen kopierer databaserne med SQLite's backup-API (konsistent, også mens appen kører), tjekker dem, pakker filerne og skriver en liste med kontrolsummer. Kør den fra mappen med `docker-compose.yml`:

```bash
mkdir -p backups && chmod 700 backups
docker compose -f docker-compose.yml -f deploy/homelab/backup/docker-compose.backup.yml run --rm backup
```

- Planlæg den hver nat med cron, og kopiér backupperne til en anden maskine. De er ikke krypterede i sig selv.
- **`.env` er ikke med i backuppen.** Gem en kopi et sikkert sted, fx i en adgangskodemanager. Uden `Connections__EncryptionKey` kan de gemte nøgler og adgangskoder ikke læses.
- Hele vejledningen, med cron-eksempel og gendannelse, står i [deploy/homelab/backup/README.md](deploy/homelab/backup/README.md). SearXNG's indstillinger står i [deploy/homelab/searxng/README.md](deploy/homelab/searxng/README.md).

### Sikkerhed i drift

- Appen krypterer forbindelsernes nøgler og adgangskoder, men **ikke** databaserne og filerne. Brug diskkryptering (fx LUKS) på serverens datadisk og krypter kopier uden for huset.
- Kun administratorer kan se og rette AI-servere, websøgning, MCP-servere og postkassen. Assistenten kan kun læse offentlige websider, aldrig adresser på serveren eller i det lokale net.
- Har samtalen fået indhold udefra (en mail, en webside, et dokument eller et svar fra en MCP-server), skal alle funktioner, der ændrer, sletter eller sender noget, godkendes resten af samtalen.

## Arkitektur

```mermaid
flowchart LR
    subgraph Enheder["Computer, tablet og mobil"]
        Browser["Browser eller PWA"]
    end

    subgraph Server["Din server (Docker)"]
        Proxy["Reverse proxy (https)"]
        Web["web: sider, login og relay til realtidskanalen"]
        Api["api: logik, data, værktøjer og Piper"]
        WebData[("web: app.db med brugerne")]
        ApiData[("api: app.db, log.db og app_files")]
    end

    subgraph Eksterne["Systemer, du tilmelder i appen"]
        Ai["AI-servere, fx Ollama, vLLM og LM Studio"]
        Mail["Postkasse (IMAP og SMTP)"]
        Search["SearXNG"]
        Mcp["MCP-servere"]
        Push["Push-tjenester"]
    end

    Browser -- "https og WebSocket" --> Proxy --> Web
    Web -- "HTTP med x-api-key og brugerens id" --> Api
    Web --> WebData
    Api --> ApiData
    Api --> Ai
    Api --> Mail
    Api --> Search
    Api --> Mcp
    Api --> Push
```

- Browseren taler kun med **web**. web kalder api på vegne af den indloggede bruger med sin egen API-nøgle og brugerens id og rolle i headerne `x-user-id` og `x-user-role`. Samtalen og tale går over en WebSocket, som web videresender til api uændret.
- **api** ejer alle data. Alle tabeller med brugerens data har brugerens id, og hvert repository filtrerer på det.
- Adresser, nøgler og modelnavne til AI-servere, postkassen, websøgningen og MCP-serverne står ikke i konfigurationen. De tilmeldes i appen under **Indstillinger** og gemmes i databasen med nøglerne krypteret.
- **Prompten** har en systembesked, som er den samme fra besked til besked, med værktøjerne. Dato og klokkeslæt, hukommelsen, tidligere samtaler, projektet, udsnit fra dokumenterne og mødets transskription står før brugerens nyeste besked. Så kan AI-serveren genbruge begyndelsen af prompten (målt på testserveren: 0,2 s mod 4,3 s med ca. 6.000 tokens).

### Projekter og mapper

| Mappe | Indhold |
|---|---|
| [api/](api/) | API'et (ASP.NET Core, controllere, EF Core og SQLite) med Swagger UI på `/swagger`, og `api/Dockerfile` |
| [web/](web/) | Brugerfladen og PWA'en (ASP.NET Core MVC med Razor-views, uden SPA-framework), og `web/Dockerfile` |
| [deploy/homelab/](deploy/homelab/) | SearXNG's indstillinger (containeren står i `docker-compose.yml`) og backup og gendannelse |
| `docker-compose.yml` og `.env.example` | Docker-opsætningen af api (port 5000), web (port 8080) og SearXNG (kun til api) |

## Udvikling

Kræver .NET SDK 10.

```bash
dotnet build
dotnet run --project api     # http://localhost:5101, Swagger UI på /swagger
dotnet run --project web     # http://localhost:5201
```

Lokale secrets står i `appsettings.Development.json` i hvert projekt (filen er ikke i git). Eksempel:

```jsonc
// api/appsettings.Development.json
{
  "ApiKeys": { "MasterKey": "<lang tilfældig værdi>" },
  "Connections": { "EncryptionKey": "<32 tilfældige bytes i base64>" }
}

// web/appsettings.Development.json
{
  "AssistantApi": { "BaseUrl": "http://localhost:5101", "ApiKey": "<nøgle lavet i api med canActOnBehalfOfUsers>" },
  "Users": { "InitialAdmin": { "UserName": "admin", "Password": "<mindst 12 tegn>" } }
}
```

Lav web's nøgle på samme måde som i trin 4 ovenfor, mod `http://localhost:5101`. Testprojekterne (xUnit v3 og Playwright) er ikke med i repositoriet.

## Teknisk reference

### AI-servere: kapabilitetsmatrix

Gennemgået mod dokumentation og kildekode 2026-11-25. **Fast** betyder, at kontekstvinduet sættes, når serveren eller modellen startes. I appen er det så kun budgettet for prompten, og rollens kontekstvindue må ikke være større.

| Server (gennemgået version) | Adresse (standardport) | Kontekstvindue | Indlæs og fjern fra VRAM | Download | Slet | Embeddings |
|---|---|---|---|---|---|---|
| Ollama (0.40) | Rod, 11434 | Pr. kald (`num_ctx`), og **Hold indlæst** pr. kald | Ja | Ja | Ja | Ja |
| LM Studio (0.4.28) | Rod, 1234 | Ved indlæsning | Ja | Ja (katalog og Hugging Face) | Nej | Ja |
| llama.cpp `llama-server` (b12723) | Rod, 9931 (8080 før b11521) | Fast. I routertilstand pr. model i preset-filen | Kun i routertilstand | Kun i routertilstand | Som download | Med `--embeddings` |
| vLLM (0.34.0) | Rod, 8000 | Fast (`--max-model-len`) | Nej | Nej | Nej | Separat instans (`--runner pooling`) |
| SGLang (0.5.23) | Rod, 30000 | Fast (`--context-length`) | Nej | Nej | Nej | Separat instans (`--is-embedding`) |
| TGI (3.3.7, arkiveret 2026) | Rod, 3000 (8080 med Docker) | Fast (`--max-total-tokens`) | Nej | Nej | Nej | Nej |
| TEI (1.9.4) | Rod, 3000 (8080 med Docker) | Fast | Nej | Nej | Nej | Ja (ingen samtale) |
| LocalAI (5.0.1) | Rod, 8080 | Modellens `context_size` | Ja (fra 4.6) | Ja (galleri eller adresse) | Ja | Ja |
| TabbyAPI (commit 49e2d30) | Rod, 5000 | Ved indlæsning | Ja (admin-nøgle) | Ja (Hugging Face, uden fremdrift) | Nej | Ja |
| KoboldCpp (1.125.1) | Rod, 5001 | Fast | Nej | Nej | Nej | Med `--embeddingsmodel` |
| TextGen, tidligere text-generation-webui (4.9) | Rod, 5000 | Ved indlæsning | Ja (admin-nøgle) | Nej | Nej | Nej (separat model) |
| llama-swap (v275) | Rod, 8080 | Fast pr. model i `config.yaml` | Ja (opvarmning starter modellen) | Nej | Nej | Ja |
| LiteLLM (1.111.0) | Rod, 4000 | Fra `model_info` | Nej (router) | Nej | Nej | Ja |
| Xinference (4.2.0) | Rod, 9997 | Fast, når modellen startes | Nej (kræver login) | Nej | Nej | Embedding-modeller |
| Generisk OpenAI-kompatibel | Med `/v1` | Ukendt | Nej | Nej | Nej | Ja |
| Piper (sherpa-onnx 1.13.8, bygget ind i api) | Ingen adresse | Intet (tale ud) | Ja (stemmen i hukommelsen, CPU) | Ja (stemmer fra sherpa-onnx på GitHub) | Ja | Nej |

**Værktøjskald** kræver ud over en model, der kan dem: vLLM `--enable-auto-tool-choice` og `--tool-call-parser`, SGLang `--tool-call-parser`, llama.cpp og llama-swap `--jinja` (standard fra b7180) og en model med værktøjer i chat-skabelonen til TextGen og Xinference. Ollama, LM Studio, LocalAI, TabbyAPI, KoboldCpp og TGI kræver intet ud over modellen.

**Tale:** tale ind (`SpeechToText`) med Ollama og modeller med evnen `audio` (fx `gemma4:e4b-it-qat`), tale ud (`TextToSpeech`) med den indbyggede Piper og den danske stemme `da_DK-talesyntese-medium`.

**Uden egen adapter:** Jan bruger den generiske adapter (`http://<ip>:1337/v1`), llamafile svarer som llama.cpp, og GPT4All understøttes ikke (lytter kun på `127.0.0.1` og kan hverken streame eller kalde værktøjer).

### Kontrakten for AI-adaptere

Alle servertyper taler med resten af systemet gennem `IAiServerAdapter` i `api/infrastructure/AiAdapters/`. En ny servertype er en ny adapter i `api/services/<Servertype>/`, ikke en ændring af resten.

- **Forbindelsen gives med ved hvert kald** (`AiServerConnection` med adresse, evt. nøgle og timeout), fordi der kan være mange servere af samme type. En adapter læser aldrig databasen.
- **`ServerType` og `Capabilities`**: navnet, der gemmes på serveren, og det, adapteren kan (`AiServerCapabilities`): `ListModels`, `ModelDetails`, `LoadedModels`, `Chat`, `Embeddings`, `PullModel`, `UpdateModel`, `DeleteModel`, `UnloadModel`, `ContextInfo` (kontekstvinduet pr. kald), `Version`, `KeepLoaded`, `LoadModel` (opvarmning), `Tools`, `SpeechToText` og `TextToSpeech`. Afhænger det af serverens version eller opstart, melder `GetInfoAsync` det, den enkelte server kan, og al kode spørger `CapabilitiesFor(...)`.
- **Metoderne**: `ProbeAsync` (Find automatisk genkender serveren på noget, kun den har), `GetInfoAsync`, `ListModelsAsync`, `GetModelDetailsAsync` (med KV-cachens opbygning til VRAM-beregningen), `ListLoadedModelsAsync`, `ChatStreamAsync` (streaming med værktøjskald), `EmbedAsync`, `PullModelAsync` (med fremdrift), `DeleteModelAsync`, `UnloadModelAsync`, `LoadModelAsync`, `TranscribeAsync` og `SynthesizeAsync`. Det, adapteren ikke kan, giver `AiServerException` med 501.
- **Fejl** kastes som adapterens egen exception, der arver `AiServerException` med statuskoden, appen svarer med: serveren kan ikke nås (502), timeout (504), en afvist nøgle (502 med navnet på feltet), et svar, der ikke kan læses (502), og serverens egne fejl med dens statuskode.
- **Adapterne kører aldrig selv værktøjer.** De sender definitionerne med og returnerer modellens kald.
- Servere, der taler det OpenAI-kompatible API, arver den generiske adapter (`OpenAiCompatibleService`) og tilføjer kun deres egne endpoints.

### Kontrakten for værktøjer

Et værktøj ligger i `api/tools/<Navn>/` og implementerer `ITool`. Det står på niveau med en controller: det bruger ét repository, én service eller én manager.

| Medlem | Betydning |
|---|---|
| `Name` | Navnet i tilladelserne og adgangsloggen, fx `calculator`. Ændres aldrig. |
| `DisplayName` og `Description` | Det, brugeren ser under **Indstillinger** → **Funktioner**, på dansk. |
| `Effect` | `Read` for værktøjer, der kun læser, og `Change` for alt, der ændrer, sletter eller sender noget. |
| `DefaultMode` | Standardtilladelsen: **Tillad automatisk** for `Read` og **Spørg altid** for `Change`. |
| `AlwaysConfirm` | Hvert kald skal godkendes, uanset tilladelsen (fx at sende eller slette en mail). |
| `ReturnsExternalContent` | Værktøjet henter indhold udefra (mail, websider, dokumenter og MCP-servere). |
| `IsAvailableAsync` | Om brugeren kan bruge værktøjet, fx kun postkassens ejer. |
| `Functions` | Funktionerne til modellen (`AIFunction` fra Microsoft.Extensions.AI) med navne og beskrivelser på engelsk. |
| `DescribeCallAsync` | Teksten på bekræftelseskortet, fx "Send mailen »Referat« til …". |

- **Tilladelser** pr. bruger og værktøj: **Tillad automatisk**, **Spørg altid** og **Slået fra**. En administrator kan slå et værktøj fra for alle.
- **Prompt injection**: har samtalen fået indhold udefra, skal alle værktøjer med `Effect = Change` godkendes resten af samtalen, uanset tilladelsen. Det er testet med en mail, en webside, et dokument og et MCP-svar, der prøver at få assistenten til at sende, slette eller gemme noget uden godkendelse.
- **Løkken** sender de tilladte værktøjer med, kører kaldene og sender resultaterne tilbage, til modellen svarer uden kald: højst `Tools:MaxCallsPerAnswer` kald pr. svar (8) og `Tools:TimeoutSeconds` pr. kald (30). En fejl i et værktøj gives til modellen som resultat, så svaret kan fortsætte.
- **MCP-servere**: værktøjerne fra en ekstern MCP-server kan først bruges, når en administrator har aktiveret dem, og de slås fra igen, hvis serveren ændrer deres beskrivelse eller skema.

De indbyggede værktøjer:

| Værktøj | `Name` | `Effect` |
|---|---|---|
| Tid og dato | `date_time` | Read |
| Lommeregner | `calculator` | Read |
| Læs dokumenter | `documents_read` | Read, indhold udefra |
| Opret og ret dokumenter | `documents_write` | Change |
| Flyt og omdøb dokumenter | `documents_move` | Change |
| Slet dokumenter | `documents_delete` | Change (kun til papirkurven) |
| Søg på nettet | `web_search` | Read, indhold udefra |
| Læs webside | `web_page` | Read, indhold udefra |
| Husk | `memory_remember` | Change |
| Søg i hukommelse | `memory_search` | Read |
| Søg i tidligere samtaler | `conversation_search` | Read, indhold udefra |
| Find møde | `meetings_find` | Read, indhold udefra |
| Hent transskription | `meetings_transcript` | Read, indhold udefra |
| Hent referat | `meetings_report` | Read, indhold udefra |
| Lav leverance | `deliverables_create` | Change |
| Find projekt | `projects_find` | Read |
| Knyt til projekt | `projects_link` | Change |
| Opret opgave | `tasks_create` | Change |
| Opret påmindelse | `reminders_create` | Change, standard **Tillad automatisk** |
| Vis påmindelser | `reminders_list` | Read |
| Slet påmindelse | `reminders_delete` | Change |
| Læs mails | `mail_read` | Read, indhold udefra, kun postkassens ejer |
| Send mail | `mail_send` | Change, spørger altid |
| Svar på mail | `mail_reply` | Change, spørger altid |
| Gem vedhæftning | `mail_save_attachment` | Change |
| Slet mail | `mail_delete` | Change, spørger altid |
| Vis aftaler | `calendar_list` | Read |
| Find ledig tid | `calendar_free_time` | Read |
| Opret aftale | `calendar_create` | Change |
| Ret aftale | `calendar_update` | Change |
| Slet aftale | `calendar_delete` | Change |

Værktøjerne fra MCP-servere har navnet `mcp_<id>` og `Effect = Change`, medmindre administratoren har markeret dem som kun læsning, og de giver altid indhold udefra.

### Tredjepartskomponenter

- web: skrifttypen Inter (OFL-1.1), ikonerne Lucide (ISC), marked (MIT) og DOMPurify (Apache-2.0 eller MPL-2.0) i `web/wwwroot/lib/` med licensfilerne.
- api: bl.a. EF Core og SQLite, Serilog, Swashbuckle (Swagger UI), Microsoft.Extensions.AI, ModelContextProtocol.Core, MailKit, sherpa-onnx (Piper), Concentus (Opus), PdfPig, DocumentFormat.OpenXml, AngleSharp og SharpZipLib fra NuGet.

## Licens

Creative Commons Attribution-NonCommercial 4.0 International (CC BY-NC 4.0). Se [LICENSE.txt](LICENSE.txt).
