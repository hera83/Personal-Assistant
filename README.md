# Personlig assistent

## Hvad er projektet?

Personlig assistent er en AI-assistent, der kører på din egen server og dine egne AI-servere. Den taler dansk med tekst og tale, husker det, du beder den om, og kender dine dokumenter, møder, mail og kalender. Den kan installeres som app på computer, tablet og mobil (PWA).

**Ingen data sendes til en ekstern AI-tjeneste.** Sprogmodellerne kører på de AI-servere, du selv tilmelder i appen (fx Ollama, vLLM eller LM Studio), og alle data ligger på din egen server. Flere brugere kan have hvert deres login og ser kun deres egne data.

### Det kan assistenten

- **Samtale med tekst og tale:** svarene streames, og med mikrofonen er samtalen håndfri på dansk, med afbrydelse midt i et svar. Tale ud kører med Piper, som er bygget ind.
- **Hukommelse og historik:** samtalerne kan søges i og får et resumé, og assistenten foreslår, hvad den skal huske. Du godkender forslagene.
- **Dokumenter:** mapper og filer (Markdown, tekst, CSV, PDF og Word) med versioner og papirkurv. Assistenten svarer ud fra dem med kilder.
- **Møder:** optagelse i browseren med live transskription, forslag til beslutninger og opgaver under mødet og et referat bagefter. Ud fra et møde kan assistenten skrive en projektplan eller en POC-specifikation.
- **Projekter, opgaver og påmindelser:** projekter som arbejdsrum, og notifikationer og påmindelser i appen og som push.
- **Mail og kalender:** assistentens egen postkasse (IMAP og SMTP) og en kalender med gentagelser og påmindelser.
- **Værktøjer og websøgning:** assistenten kan søge på nettet og bruge værktøjer, også fra eksterne MCP-servere (fx Home Assistant). Du bestemmer pr. værktøj, om det må køre af sig selv, og alt, der ændrer, sletter eller sender noget, kan kræve din godkendelse.
- **AI-servere:** 15 servertyper (bl.a. Ollama, LM Studio, llama.cpp og vLLM), modeladministration og modelroller.
- **Sikkerhed:** login med cookies, krypterede nøgler og adgangskoder til forbindelserne, en adgangslog og beskyttelse mod prompt injection.

Løsningen består af to ASP.NET Core-projekter på .NET 10: **web** (brugerfladen og login) og **api** (al logik og alle data), plus en SearXNG-container til websøgning.

Licens: Creative Commons Attribution-NonCommercial 4.0 International (se [LICENSE.txt](LICENSE.txt)).

## Installation med Docker

### Det skal du bruge

- En **server med Docker og Docker Compose version 2** (med BuildKit). Vejledningen er skrevet til Linux.
- En **AI-server**, som Docker-maskinen kan nå over netværket, med mindst én model til samtale, fx Ollama på en maskine med GPU. Til tale ind skal en model kunne høre lyd (fx `gemma4:e4b-it-qat`), og til søgning på betydning skal der bruges en embedding-model. Tale ud kører uden AI-server med den indbyggede Piper.
- Et **domænenavn og en reverse proxy med et certifikat**, som enhederne stoler på (fx Caddy, nginx, Traefik eller Nginx Proxy Manager). Containerne kører kun http, og login-cookien, installationen som app, mikrofonen og push kræver https.
- Valgfrit: en **postkasse** med IMAP og SMTP (til mail og **Glemt adgangskode?**).

Appen kører i tre containere:

| Container | Port | Rolle |
|---|---|---|
| **api** | 5000 | Al logik og alle data. Kræver altid en nøgle. Bør kun kunne nås fra dit lokale net. |
| **web** | 8080 | Brugerfladen. Det er den, reverse proxyen sender til. |
| **searxng** | ingen på værten | Websøgning. Kun api bruger den (`http://searxng:8080`). |

Data ligger i fire Docker-volumes og overlever, når containerne bygges igen.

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
| `SEARXNG_SECRET` | En tilfældig værdi, fx fra `openssl rand -hex 32`. `docker compose` stopper med en besked, hvis den mangler. |

**Valgfrit.** Disse nøgler står ikke i `.env.example`. Skriv dem selv ind i `.env`, når du skal bruge dem:

| Nøgle | Værdi |
|---|---|
| `PasswordReset__PublicBaseUrl` | Appens https-adresse, fx `https://assistent.example.dk`, så **Glemt adgangskode?** virker. Uden den viser login-siden ikke linket. |
| `WebPush__Subject` | En rigtig e-mailadresse, fx `mailto:it@example.dk`. Apple sender kun push til iPhone og iPad med den. Sæt ikke `WebPush__PublicKey` og `WebPush__PrivateKey`: api laver nøglerne selv. |
| `BACKUP_DIR` og `BACKUP_KEEP` | Mappen til backupperne (standard `./backups`) og antallet af backups, der beholdes (standard 14). |

Adresser og nøgler til AI-servere, postkasse, websøgning og MCP-servere står ikke i `.env`. De tilmeldes i appen under **Indstillinger**.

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

<details>
<summary>Eksempel med nginx</summary>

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

</details>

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

### Fejlfinding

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

### Efter installationen

- **Opdatering:** tag en backup, kør `git pull` (behold din `.env`), og kør `docker compose up -d --build`. Databaserne opdateres automatisk, og brugerne forbliver logget ind.
- **Backup:** `docker compose -f docker-compose.yml -f deploy/homelab/backup/docker-compose.backup.yml run --rm backup`. Vejledningen med planlægning og gendannelse står i [deploy/homelab/backup/README.md](deploy/homelab/backup/README.md). `.env` er ikke med i backuppen, så gem en kopi et sikkert sted.
