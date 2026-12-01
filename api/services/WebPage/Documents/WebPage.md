# WebPage (service)

**Formål:** Henter en offentlig webside og gør den til læsbar tekst til værktøjet **Læs webside**.
**Brug det når:** opgaven skal læse en webside, som sprogmodellen eller brugeren har givet adressen på.
**Brug det ikke til:** søgninger (det er `services/SearXng/`) eller adresser i det lokale net, som en administrator har sat op (det er forbindelser, `connections.md`).
**Eksternt system og konfiguration:** alle offentlige websider. Sektionen `WebPage` (`TimeoutSeconds`, standard 15, og `MaxBytes`, standard 2.000.000). Mønster: light med HTTP uden fast `BaseAddress`, fordi adressen kommer udefra (afvigelsen står i `api/.claude/CLAUDE.md`).

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `FetchAsync(string url)` | `GET <url>` | Siden som tekst (`WebPageDto`): adressen efter omdirigeringer, titlen, teksten, typen og om den er afkortet. |

## Beskyttelse (SSRF, `connections.md` regel 12-15)
- `Validate` afviser alt andet end hele http- og https-adresser, brugernavn og adgangskode i adressen (400), `localhost`, navne med `.localhost`, `.local`, `.lan`, `.internal`, `.intranet`, `.home`, `.corp` og `.home.arpa` og IP-adresser, der ikke er offentlige (403).
- Den navngivne klient `WebPage` (`HttpClientName`) forbinder med `PublicAddressConnector` i `ConnectCallback`: navnet slås op, og der forbindes kun, når alle adresserne er offentlige (`PublicAddress`), og kun til dem. Så hjælper DNS rebinding ikke.
- `PublicAddress.IsPublic` afviser IPv4: 0/8, 10/8, 100.64/10, 127/8, 169.254/16, 172.16/12, 192.0.0/24, 192.0.2/24, 192.88.99/24, 192.168/16, 198.18/15, 198.51.100/24, 203.0.113/24, 224/4 og 240/4 med 255.255.255.255. IPv6: `::` og `::1`, link-local, site-local, multicast, unique local (fc00::/7), Teredo (2001::/32), 2001:db8::/32, 100::/64, 6to4 (2002::/16), NAT64 til lokal brug (64:ff9b:1::/48) og IPv4-kompatible adresser. NAT64 (64:ff9b::/96) og IPv4 i IPv6 (`::ffff:`) tjekkes som IPv4-adressen indeni.
- Omdirigeringer følges i hånden (højst `MaxRedirects`, 5), og hver ny adresse går gennem `Validate` og forbinderen igen. En omdirigering uden adresse giver 502.
- Ingen cookies, ingen proxy, `User-Agent: PersonligAssistent/1.0` og automatisk udpakning af gzip, deflate og brotli.

## HTML til tekst (`HtmlText`)
- AngleSharp læser HTML'en. Titlen er `og:title` eller `<title>`.
- Teksten er fra `main`, `[role=main]` eller `article`, når der er mindst 200 tegn, ellers fra `body`. Menuer (`nav`, `menu`), sidefod (`footer`), sidebjælker (`aside`), formularer og knapper, scripts, styles, billeder, video, lyd, iframes og skjulte elementer (`hidden`, `aria-hidden="true"` og `display: none`) springes over. `header` kommer med, fordi en artikels titel ofte står i den. Bruges hele siden, kommer sidens eget sidehoved derfor også med.
- Overskrifter bliver `#`, punkter `- `, tabelrækker `celle | celle`, og `<pre>` beholder sine linjer.

## Faldgruber
- Kun HTML, XHTML, `text/*`, JSON og XML kan læses. Andet (fx PDF og billeder) giver 415.
- Tegnsættet kommer fra headeren, ellers fra HTML'ens meta-tag, ellers UTF-8. Windows-1252 og de andre gamle tegnsæt kræver `CodePagesEncodingProvider`, som registreres i servicens statiske constructor. En BOM fjernes.
- Siden læses højst til `WebPage:MaxBytes` og teksten højst til 200.000 tegn (`MaxTextChars`). Afkortningen står i `Truncated`.
- Timeout (`WebPage:TimeoutSeconds`) gælder hele hentningen med omdirigeringer og giver 504.
- Fejl: 404 og 410 bliver 404, 401 og 403 bliver 403, 429 bliver 429, 5xx og ingen forbindelse bliver 502, og andre statuskoder videresendes. `WebPageException` har en `case` i `GlobalExceptionHandler`, men værktøjet giver modellen beskeden (`tools.md` regel 6).
