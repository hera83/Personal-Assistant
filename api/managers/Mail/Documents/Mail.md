# Mail (manager)

**Formål:** assistentens postkasse (step 20): opsætningen, overvågningen af postkassen, mails for postkassens ejer, afsendelse fra postkassen og fra **Systemets afsender** og vedhæftninger til og fra **Dokumenter**.
**Brug det når:** controllerne `MailboxController`, `MailController` og `SystemMailController`, mail-værktøjerne og `MailWorker` skal bruge postkassen.
**Brug det ikke til:** **Test forbindelse** og statusjobbet (det er `managers/Connections/`) eller notifikationernes levering (`managers/Notifications/`).
**Repositories og services:** `IMailboxRepository`, `IMailMessageRepository`, `IMailService`, `INotificationRepository`, `IDocumentFileRepository`, `IDocumentFolderRepository` og `TimeProvider`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetStatusAsync(Guid userId)` | Postkassen set fra brugeren: ejer brugeren den, kan brugeren sende (ejer, eller der er en **Systemets afsender**), adressen, IMAP-status, hvornår der sidst er hentet, og antal ulæste. |
| `HasMailboxAsync(Guid userId)` | Ejer brugeren den aktive postkasse? Bestemmer, om assistenten får mail-værktøjerne. Svaret gemmes i scopet. |
| `GetMailboxAsync()` | Postkassen uden adgangskode til administratoren, eller `null`. |
| `SaveMailboxAsync(MailboxSettingsDto request)` | Tjekker felterne (adresse, afsendernavn, brugernavn, adgangskode for en ny postkasse, hosts uden skema og port, porte 1-65535, timeout 5-300 s, 1-365 dage tilbage og højst 20 mapper) og gemmer. `Invalid` med feltet ved fejl. Skiftes ejeren, IMAP-serveren eller brugernavnet, slettes de hentede mails, og alt hentes forfra. Fjernede mapper tager deres mails med. |
| `DeleteMailboxAsync()` | Sletter postkassen og alle hentede mails i appen. Intet på serveren. |
| `MonitorAsync(TimeSpan idle)` | Én runde for `MailWorker`: henter nye mails i alle mapper (første gang kun de seneste `InitialSyncDays` dage og uden notifikationer), fjerner dem, der er slettet på serveren, henter en mappe forfra, når `UidValidity` er ændret, og laver notifikationer om nye ulæste mails (flere end 3 på én gang giver én samlet). Venter derefter med IDLE i højst `idle` på den første mappe. Ændrer en administrator postkassen undervejs, stopper runden uden at gemme. En `MailException` eller `ConnectionSecretException` gemmes som IMAP-status, og næste runde prøver igen. |
| `GetPageAsync(userId, skip, take, unreadOnly, sinceUtc)` | Ejerens mails, nyeste først, med antal i alt og ulæste. `NoMailbox` for andre. |
| `SearchAsync(userId, query, take)` | Søgning i emne, afsender og tekst. Hybrid med rollen **Embeddings**, når den kan bruges (step 25). |
| `GetAsync(userId, mailId)` | Én mail med tekst, HTML og vedhæftningernes liste. |
| `SetReadAsync(userId, mailId, isRead)` | Læst eller ulæst i appen (ikke på serveren). |
| `DeleteAsync(userId, mailId)` | Flytter mailen til serverens papirkurv og fjerner den i appen. Står i adgangsloggen (`DeleteMail`). |
| `DownloadAttachmentAsync(userId, mailId, attachmentId)` | Henter vedhæftningen fra serveren (højst 30 MB). |
| `SaveAttachmentAsync(userId, mailId, attachmentId, folderPath)` | Gemmer vedhæftningen i **Dokumenter** (standard **Dokumenthotel/Mail**, mapper, der mangler, oprettes) som Markdown med kilden `Mail` (step 54): "Tilbud.pdf" bliver "Tilbud.md", og originalen gemmes ikke. En type, der aldrig kan laves om (billeder, gamle Office-formater, lyd, video, arkiver og programmer, `DocumentFileHelper.RejectionFor`), afvises, før den hentes, og en fil, der ikke kan laves om, giver `Conflict` med forklaringen. Et navn, der er taget, får et nummer. Resultatet har `ConvertedFrom` og `Warnings`. |
| `SendAsync(userId, SendMailDto mail)` | Fra postkassen, når brugeren ejer den, med en kopi i Sendt. Ellers, når `AllowSystemSender` er sat, fra **Systemets afsender** med brugerens e-mail som svar-til og uden kopi (deling fra web). Vedhæftninger fra **Dokumenter** med id eller sti (højst 10 og 25 MB i alt). Emnet højst 500 tegn og teksten højst 100.000. Står i adgangsloggen (`SendMail` eller `SendMailAsSystem`) uden modtagere og emne. |
| `ReplyAsync(userId, mailId, ReplyMailDto reply)` | Svar fra postkassen: »Sv: « foran emnet, svar-til-adressen (og ved svar til alle de andre modtagere, aldrig postkassen selv), citatet med dansk tid og tråden (`In-Reply-To` og `References`). |
| `IsSystemSenderAvailableAsync()` | Er der en aktiv **Systemets afsender**? |
| `SendSystemAsync(SystemMailDto mail)` | Systemets mail fra web (fx **Glemt adgangskode?**) fra **Systemets afsender** uden kopi i Sendt. Står i adgangsloggen som `SendSystemMail` by `system`. |

## Rene hjælpere
| Klasse | Indhold |
|---|---|
| `MailAddresses` | Adresser adskilt af komma eller semikolon, med eller uden navn, uden dubletter og højst 50. En ugyldig adresse giver en fejl med adressen. |
| `MailReplies` | Emnet med »Sv: « (kun én gang), citatet ("Den 26. november 2026 kl. 14.05 skrev …:" og linjerne med "> "), modtagerne og referencerne til tråden. |
| `MailConnections` | Repositoriets dekrypterede forbindelse som servicens `MailConnectionDto`. |

## Udfald (`MailOutcome`)
`Success`, `NotFound` (mailen, vedhæftningen eller dokumentet findes ikke eller tilhører en anden), `NoMailbox` (brugeren ejer ikke postkassen, og der er ingen **Systemets afsender** at dele fra), `Invalid` med feltet og `Conflict` (handlingen kan ikke lade sig gøre lige nu, fx en vedhæftning, der ikke kan gemmes i **Dokumenter**). Controllerne oversætter dem til 404, 409, 400 og 409. En postkasse uden papirkurv giver `MailException` med 409 fra servicen.

## Faldgruber
- En mail er indhold udefra. Manageren handler aldrig selv på en mail: ingen automatiske svar, videresendelser, sletninger eller resuméer.
- Der er kun én postkasse, og kun ejeren kan læse og sende fra den. Andre brugere kan kun dele fra **Systemets afsender**.
- Overvågningen fanger postkassens fejl og gemmer dem som status (`connections.md` regel 9). Alle andre metoder lader `MailException` gå videre.
