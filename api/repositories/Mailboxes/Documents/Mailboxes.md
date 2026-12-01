# Mailboxes (repository)

**Formål:** assistentens postkasse (step 20), højst én: adresse, afsendernavn, brugernavn, den krypterede adgangskode, IMAP og SMTP, ejer, **Systemets afsender**, status og de mapper, der overvåges, med hvor langt de er hentet.
**Brug det når:** postkassen skal vises, gemmes, testes, overvåges eller slettes, eller når dens ejer slettes.
**Brug det ikke til:** de hentede mails (`repositories/MailMessages/`) eller at tale med mailserveren (`services/Mail/`).
**Tabeller/filer:** `Mailboxes` og `MailboxFolders` (mapperne ejes af postkassen og slettes med den, `repositories.md` regel 4). Postkassen er ikke bruger-ejet: den har en ejer (`OwnerUserId`), og de hentede mails tilhører ejeren.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAsync()` | Postkassen uden adgangskode (`HasPassword`) med mapperne og status for IMAP og SMTP, eller `null`. |
| `GetAccessAsync()` | Kun id, ejer, aktiv og **Systemets afsender**: det, der skal til for at afgøre adgang, uden at dekryptere noget. |
| `SaveAsync(SaveMailboxDto dto)` | Opretter eller retter postkassen. Adgangskoden krypteres med `ConnectionSecretProtector` (`SecretChange`: `Keep`, `Replace` eller `Clear`). Mapperne gemmes i rækkefølge. Giver `SavedMailboxDto` med `Created`, `SyncReset` (en ny ejer, IMAP-server eller et nyt brugernavn: mapperne nulstilles, så alt hentes forfra) og `RemovedFolders` (mapper, der ikke overvåges længere). Ændres IMAP eller SMTP, nulstilles den del af status. |
| `DeleteAsync()` | Sletter postkassen og mapperne. `false`, når der ingen er. De hentede mails slettes af manageren først. |
| `GetConnectionAsync()` | Den dekrypterede forbindelse til servicen (`connections.md` regel 4) med mapperne og hvor langt de er hentet. Må aldrig logges eller sendes ud af appen. `ConnectionSecretException`, når adgangskoden ikke kan dekrypteres. |
| `UpdateImapStatusAsync(status, message, synced)` | IMAP-status med besked og tidspunkt. Med `synced` også `LastSyncedAt`. |
| `UpdateSmtpStatusAsync(status, message)` | SMTP-status med besked og tidspunkt. |
| `UpdateFolderAsync(Guid folderId, long uidValidity, long lastUid)` | Hvor langt en mappe er hentet. |
| `ResetFoldersAsync()` | Nulstiller alle mapper, så de hentes forfra. |
| `ClearOwnerAsync(Guid userId)` | Fjerner ejeren, når brugeren slettes (`managers/UserData/`). Postkassen bliver og er stadig **Systemets afsender**. |

## Faldgruber
- Adgangskoden står kun krypteret i databasen og forlader kun repositoriet gennem `GetConnectionAsync`. Mistes `Connections:EncryptionKey`, skal adgangskoden skrives ind igen.
- En mappes `LastUid` gælder kun sammen med dens `UidValidity`. Manageren henter mappen forfra, når serveren giver en anden.
