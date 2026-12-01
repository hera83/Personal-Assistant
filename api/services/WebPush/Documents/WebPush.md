# WebPush (service)

**Formål:** push-beskeder til browsere og den installerede app (step 19), også når appen er lukket: beskeden krypteres til browserens nøgler (RFC 8291, `aes128gcm`) og sendes til browserens push-tjeneste med VAPID (RFC 8292, ES256).
**Brug det når:** en notifikation skal sendes som push til en brugers enheder (`managers/Notifications/`).
**Brug det ikke til:** notifikationerne i appen (`repositories/Notifications/`) eller realtidskanalen.
**Eksternt system og konfiguration:** browserens push-tjeneste (Google FCM, Microsoft WNS, Apple og Mozilla). Sektion `WebPush` (`PublicKey`, `PrivateKey` (secret), `Subject` og `TimeoutSeconds`). Mønster: light med HTTP uden fast `BaseAddress`, fordi hvert abonnement har sin egen adresse. Den navngivne klient `WebPush` har 5 s connect-timeout og følger ikke redirects.

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `PublicKey` | – | Appens offentlige VAPID-nøgle (base64url), som browseren abonnerer med. |
| `SendAsync(PushSubscriptionDto subscription, PushMessageDto message)` | `POST <abonnementets adresse>` | Sender `{"title","body","url","tag"}` krypteret. `Expired` ved 404 og 410 (abonnementet er udløbet). |

## Nøglerne
- `WebPushKeyStore` (singleton) bruger `WebPush:PublicKey` og `WebPush:PrivateKey`, når de er sat (begge eller ingen). Ellers læses `app_dbs/keys/vapid.json`, og findes den ikke, laves et nyt par, som gemmes der med den private nøgle krypteret med `Connections:EncryptionKey`.
- Nye nøgler gør browsernes abonnementer ugyldige. Browseren tegner et nyt af sig selv, når appen åbnes (web's `js/notifications.js`).

## Fejl (`WebPushException`)
| Udfald | Statuskode |
|---|---|
| Adressen er ikke en kendt push-tjeneste over https (`WebPushHosts`), eller nøglerne er ugyldige | 400 |
| Nøglerne i konfigurationen kan ikke bruges | 500 |
| Push-tjenesten kan ikke nås | 502 |
| Timeout (`WebPush:TimeoutSeconds`, standard 30) | 504 |
| 401 eller 403: push-tjenesten afviste VAPID-nøglen | 502 med navnene på nøglerne |
| 413 | 400 |
| 429 | 429 |
| Andet | push-tjenestens statuskode og svar |

## Faldgruber
- Adressen og nøglerne fra browseren må aldrig logges. Fejlbeskederne har kun værten.
- `WebPush:Subject` skal være en rigtig `mailto:`- eller `https:`-adresse, for at Apple sender push til iPhone. Standarden er `mailto:admin@localhost`.
- Beskeden er én post på højst 4096 bytes, så den må højst være `WebPushEncryption.MaxPayloadBytes` (3993 bytes).
