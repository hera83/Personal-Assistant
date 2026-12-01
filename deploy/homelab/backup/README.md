# Backup og gendannelse

Backuppen kopierer alt, Personlig assistent gemmer, fra Docker-volumes til en mappe på serveren. Den køres af en lille container med Python (`python:3.13-slim`) og scriptsene i denne mappe og kræver ingen ændringer i appen.

## Hvad er med

For både `api` og `web`:

| Del | Indhold |
|---|---|
| `app_dbs/app.db` | Alle data: samtaler, hukommelse, dokumenternes metadata og afsnit, møder med transskription og referater, projekter, opgaver, kalender, mails, notifikationer, indstillinger, AI-servere, brugere (web) og nøgler til API'et |
| `app_dbs/log.db` | Loggen med adgangsloggen |
| `app_dbs/keys/` | web: nøglerne til login-cookies og formularer (Data Protection). api: VAPID-nøglerne til push (den private nøgle er krypteret med `Connections__EncryptionKey`) |
| `app_files/` | Dokumenterne med versioner og papirkurv, mødelyd, assistentens billeder og stemmerne til tale |

Databaserne kopieres med SQLite's backup-API, så kopien er konsistent, også mens appen kører. Kopierne tjekkes med `PRAGMA integrity_check`, og hver fil står med størrelse og SHA-256 i `manifest.json`. En backup, der fejler, gemmes ikke, og en backup er først synlig (som en mappe med dato og tid, fx `2026-11-28_023000`), når den er færdig.

**Ikke med:** `.env` med jeres secrets. Den skal gemmes for sig (se Nøglerne nedenfor).

## Tag en backup

Kør fra mappen med `docker-compose.yml` (fx `/opt/personlig-assistent`):

```bash
docker compose -f docker-compose.yml -f deploy/homelab/backup/docker-compose.backup.yml run --rm backup
```

Backupperne lægges i `./backups` ved siden af `docker-compose.yml`. Vil I have dem et andet sted, så sæt `BACKUP_DIR` i `.env`, fx `BACKUP_DIR=/srv/backup/personlig-assistent`. Mappen indeholder alle jeres data og nøglerne til login, så kun root må læse den:

```bash
mkdir -p backups && chmod 700 backups
```

En backup tager få sekunder for en database på nogle MB og længere tid med meget mødelyd. Den skriver én linje pr. projekt med databaserne, nøglerne og antallet af filer.

## Planlæg den

Kør backuppen hver nat, fx kl. 02.30, med cron som root (`crontab -e`):

```cron
30 2 * * * cd /opt/personlig-assistent && docker compose -f docker-compose.yml -f deploy/homelab/backup/docker-compose.backup.yml run --rm backup >> /var/log/personlig-assistent-backup.log 2>&1
```

Tjek loggen efter første nat. Om natten bruges appen ikke, så en fil, der lægges op, mens backuppen kører, ikke kommer med uden sin række i databasen.

## Hvor længe

`BACKUP_KEEP` (standard 14) er antallet af backups, der beholdes. Med én om natten er det 14 dage. Det, I sletter i appen (fx mødelyd, mails, dokumenter, samtaler og hukommelse), ligger stadig i backupperne, til de er roteret ud. Med 14 dage er det væk fra backupperne 14 dage efter, at det er slettet for altid i appen. Dokumenternes papirkurv tømmes efter 30 dage (`Documents__TrashRetentionDays`), så en fil kan i alt findes i op til 44 dage efter, at den er lagt i papirkurven. Vælg et kortere antal, hvis I vil have slettede data hurtigere væk, og et længere, hvis I vil kunne gå længere tilbage.

## En kopi uden for serveren

En backup på samme disk som appen hjælper ikke, hvis disken eller serveren går tabt. Kopiér mappen til en anden maskine eller en NAS hver nat (fx med `rsync` fra NAS'en), og læg jævnligt en krypteret kopi uden for huset (fx en krypteret USB-disk). Backupperne er ikke krypterede i sig selv, så en kopi uden for huset skal krypteres.

## Nøglerne

`.env` indeholder bl.a. `Connections__EncryptionKey`, `ApiKeys__MasterKey`, web's nøgle til API'et (`AssistantApi__ApiKey`) og evt. `WebPush__PrivateKey`. Gem en kopi af `.env` et sikkert sted uden for serveren, fx i en adgangskodemanager. Uden `Connections__EncryptionKey` kan de gemte nøgler og adgangskoder til AI-servere, postkassen, websøgningen og MCP-serverne ikke læses, og de skal skrives ind igen under **Indstillinger**, og push skal slås til igen på alle enheder. Skift aldrig nøglen i `.env` uden at skrive forbindelsernes nøgler ind igen bagefter.

## Prøv en gendannelse

Prøv en gendannelse en gang om måneden, så I ved, at backupperne kan bruges. Den laves i et særskilt Docker-projekt med egne, tomme volumes, så driftens data aldrig røres:

```bash
ls backups/
docker compose -p pa-test -f docker-compose.yml -f deploy/homelab/backup/docker-compose.backup.yml run --rm restore /backups/2026-11-28_023000 --yes
docker compose -p pa-test -f docker-compose.yml down -v
```

Gendannelsen tjekker manifestet og alle filers SHA-256, før den skriver noget, og databaserne med `integrity_check` bagefter. Står der "Backuppen fra … er gendannet.", er backuppen i orden. Den sidste kommando sletter prøvens volumes igen.

## Gendan i drift

1. Stop appen:
   ```bash
   docker compose stop api web
   ```
2. Tag en backup af det, der er nu, så I kan gå tilbage:
   ```bash
   docker compose -f docker-compose.yml -f deploy/homelab/backup/docker-compose.backup.yml run --rm backup
   ```
3. Gendan den backup, I vil tilbage til (`--yes` bekræfter, at de nuværende data erstattes):
   ```bash
   docker compose -f docker-compose.yml -f deploy/homelab/backup/docker-compose.backup.yml run --rm restore /backups/2026-11-28_023000 --yes
   ```
4. Start appen igen:
   ```bash
   docker compose start api web
   ```
5. Log ind, og tjek dokumenterne og en samtale. Klik på **Test forbindelse** under **Indstillinger** → **AI-servere**: virker den, passer `Connections__EncryptionKey` i `.env` til backuppen.

Brug samme `.env` som da backuppen blev taget. Gendannelsen giver filerne appens bruger (UID 1654), så containerne kan skrive i dem igen.

## Fejlfinding

| Symptom | Årsag | Løsning |
|---|---|---|
| "Mappen /data/api findes ikke" | Kommandoen er ikke kørt fra mappen med `docker-compose.yml`, eller volumes hedder noget andet | Kør fra mappen med `docker-compose.yml`, og tjek `docker volume ls` (navnene starter med `personlig-assistent_`). |
| "integrity_check gav …" | Databasen er beskadiget | Backuppen er ikke gemt. Stop appen, og gendan den seneste backup, der er i orden. |
| "… mangler eller er ændret siden backuppen" | En fil i backuppen er ændret eller mangler | Brug en anden backup. Intet er ændret. |
| "Backuppen er i orden. Kør igen med --yes …" | `--yes` mangler | Stop appen, og kør igen med `--yes`. |
| Appen kan ikke skrive efter en gendannelse | Filerne har en anden ejer end appens bruger | Gendan igen med containeren (den sætter ejeren), eller kør `chown -R 1654:1654` på volumes. |
