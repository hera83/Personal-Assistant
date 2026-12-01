# Mail (service)

**Formål:** assistentens postkasse (step 20): IMAP til at hente, overvåge, flytte til papirkurven og lægge kopier i Sendt og SMTP til at sende.
**Brug det når:** en mail skal hentes, sendes eller flyttes på serveren, eller postkassens forbindelse skal testes. Kaldes af `managers/Mail/` og `managers/Connections/`.
**Brug det ikke til:** de mails, appen allerede har hentet (`repositories/MailMessages/`), eller postkassens opsætning (`repositories/Mailboxes/`).
**Eksternt system og konfiguration:** postkassens IMAP- og SMTP-server, fx one.com (`imap.one.com` 993 og `send.one.com` 465, begge SSL/TLS). Forbindelsen (`MailConnectionDto`: adresse, afsendernavn, brugernavn, adgangskode, IMAP og SMTP med host, port og sikkerhed og timeout) gives med ved hvert kald (`connections.md` regel 4) og kommer fra `repositories/Mailboxes/`. Sektion `Mail` (`MaxMessageBytes`, standard 30 MB). Mønster: light uden HTTP med MailKit 5.0.0.

## Metoder
| Metode | Protokol | Beskrivelse |
|---|---|---|
| `OpenSessionAsync(connection)` | IMAP | Forbinder og logger ind. Giver en `IMailSession` til overvågningen, som lukkes med `DisposeAsync` (logger ud). |
| `IMailSession.OpenFolderAsync(folder)` | `EXAMINE` | Åbner en mappe til læsning: `UidValidity`, `UidNext` og antal. 404, når mappen ikke findes. |
| `IMailSession.SearchSinceAsync(sinceUtc)` | `UID SEARCH SINCE` | UID'erne på mails modtaget siden datoen (første hentning). |
| `IMailSession.SearchAfterAsync(lastUid)` | `UID SEARCH UID n:*` | UID'erne over `lastUid` (serveren giver altid den højeste med, så den filtreres fra). |
| `IMailSession.GetAllUidsAsync()` | `UID SEARCH ALL` | Alle UID'er, så mails, der er slettet på serveren, kan findes. |
| `IMailSession.FetchAsync(uids)` | `UID FETCH` | Henter og læser mails (`MailParser`): afsender, svar-til, modtagere, emne, tidspunkt, tekst og HTML, vedhæftningernes liste og om den er læst på serveren. Mails over `Mail:MaxMessageBytes` hentes kun med headerne (`IsPartial`). |
| `IMailSession.WaitForChangesAsync(timeout)` | `IDLE` | Venter på nye eller slettede mails i højst `timeout`. `false` med det samme, når serveren ikke kan IDLE. |
| `TestImapAsync(connection)` | IMAP | **Test forbindelse**: logger ind og henter mapperne, papirkurven og Sendt (`MailFolders`: SPECIAL-USE, ellers navne som Trash, Papirkurv, Sent og Sendt) og om serveren kan IDLE. |
| `TestSmtpAsync(connection)` | SMTP | **Test forbindelse**: forbinder og logger ind uden at sende noget. |
| `GetAttachmentAsync(connection, folder, uidValidity, uid, ordinal, maxBytes)` | `UID FETCH` | Én vedhæftning ud fra dens nummer i mailen. 404, når mailen eller vedhæftningen ikke findes, eller `UidValidity` er ændret, og 400, når den er større end `maxBytes`. |
| `MoveToTrashAsync(connection, folder, uidValidity, uid)` | `UID MOVE` | Flytter mailen til papirkurven (eller sletter den helt, når den allerede ligger der, med `UID STORE \Deleted` og `UID EXPUNGE`). `false`, når mailen ikke findes på serveren længere. 409 uden papirkurv. |
| `SendAsync(connection, mail)` | SMTP og `APPEND` | Sender mailen (`OutgoingMailDto`: modtagere, cc, svar-til, emne, tekst, tråd og vedhæftninger). Message-ID er `<id>@<domæne>`. Med `SaveToSent` lægges en kopi i Sendt som læst. Kan kopien ikke lægges i Sendt, er mailen stadig sendt: `SavedToSent = false` og en note (se Faldgruber). |

## Fejl (`MailException`)
`MailErrors.Translate` oversætter MailKit's og netværkets exceptions efter `services.md` regel 15. Beskederne nævner host, port og feltnavnene under **Indstillinger** → **Postkasse**, aldrig adgangskoden.

| Udfald | Statuskode |
|---|---|
| Host eller adgangskode mangler (tjekkes før forbindelsen) | 500 med feltets navn |
| Login afvist (`AuthenticationException`) | 502: "afviste login. Tjek Brugernavn og Adgangskode under Indstillinger → Postkasse" |
| TLS-forhandlingen fejler, eller certifikatet er ikke betroet | 502 |
| Serveren kan ikke nås (`SocketException`), eller forbindelsen afbrydes | 502 med host og port |
| Timeout: 5 s til at forbinde (inklusive TLS og serverens hilsen, `MailService.ConnectTimeout`, `connections.md` regel 11), ellers forbindelsens timeout fra Indstillinger | 504 med grænsen, der blev ramt |
| Mappen findes ikke | 404 |
| Mailen findes ikke længere | 404 |
| SMTP afviser en modtager eller selve mailen | 400 |
| SMTP afviser afsenderen | 502 |
| Andre protokol- og serverfejl | 502 med serverens svar |

`GlobalExceptionHandler` har en `case` for `MailException`. Overvågningen og **Test forbindelse** gemmer fejlen som status (`connections.md` regel 9).

## Faldgruber
- **TLS:** kun SSL/TLS fra starten eller STARTTLS, der skal lykkes. Certifikatet tjekkes altid mod systemets. `MailTlsOptions` (singleton) er tom i appen. Kun testene lægger deres testcertifikat i den.
- **Navnet `IMailService`** findes også i MailKit (`MailKit.IMailService`). Brug det fulde navn (`api.Services.Mail.Interfaces.IMailService`) i filer, der også bruger MailKit, fx `Program.cs`.
- **Kopien i Sendt** er en bevidst afvigelse fra `services.md` regel 14: `SendAsync` fanger sin egen `MailException` fra `APPEND`, fordi mailen allerede er sendt med SMTP, og brugeren ellers ville sende den igen (`api/.claude/CLAUDE.md`).
- **UID'er** gælder kun sammen med mappens `UidValidity`. Skifter den, er alle UID'er i mappen nye, og mappen skal hentes forfra.
- Ingen vedhæftninger åbnes på serveren. De gemmes kun i **Dokumenter**, når brugeren beder om det, med de samme tjek som en upload.
