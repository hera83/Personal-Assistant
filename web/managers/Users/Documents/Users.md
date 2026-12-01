# Users (manager)

**Formål:** Handlinger på brugere, der rammer både web og api: sletning og **Glemt adgangskode?** (step 20).
**Brug det når:** en bruger skal slettes (brugerens data i api skal også væk), eller en bruger har glemt sin adgangskode.
**Brug det ikke til:** almindelig læsning og rettelse af brugere (brug `IUserRepository` direkte, hybrid-reglen i `managers.md`).
**Bruger:** `IUserRepository`, `IPasswordResetTokenRepository`, `IAssistantApiService` og `TimeProvider`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `DeleteAsync(Guid id)` | Sletter brugerens data i api (`UserData/Delete`) og derefter brugeren i web. `NotFound`, hvis brugeren ikke findes, og `Forbidden`, hvis api afviser. |
| `IsPasswordResetConfigured()` | Er `PasswordReset:PublicBaseUrl` sat? Så viser login-siden **Glemt adgangskode?**. Kalder ikke api. |
| `CanSendPasswordResetAsync()` | Konfigureret, og api har en **Systemets afsender** (`SystemMail/GetStatus`). Ellers siger siden, at appen ikke kan sende mails endnu. |
| `SendPasswordResetAsync(string email)` | Kaldes af `PasswordResetMailWorker`. Hører e-mailen til en aktiv bruger, og er der ikke sendt et link de seneste 2 minutter, laves et token (32 tilfældige bytes som base64url, kun SHA-256-hashet gemmes, udløber efter 30 minutter), og linket `<PasswordReset:PublicBaseUrl>/Account/ResetPassword?token=…` sendes med `SystemMail/Send`. Rydder op i udløbne tokens. Giver, om der blev sendt en mail. |
| `IsPasswordResetValidAsync(string? token)` | Er linket hverken brugt eller udløbet? |
| `ResetPasswordAsync(string? token, string newPassword)` | Sætter den nye adgangskode (`SetPasswordAsync`, ny security stamp, så andre logins logges ud), bruger tokenet og ugyldiggør brugerens andre tokens. `Invalid`, når linket er brugt eller udløbet. |

## Faldgruber
- Dataene i api slettes først. Fejler api (fx ikke forbundet), kastes `AssistantApiException`, og brugeren er ikke slettet.
- Kaldet til api sker på vegne af den indloggede administrator (x-user-role Admin).
- **Glemt adgangskode?** svarer det samme, uanset om e-mailen findes: anmodningen lægges i `PasswordResetQueue`, og jobbet sender mailen bagefter, så svartiden heller ikke afslører noget. E-mailen og tokenet logges aldrig. Adgangsloggen har `PasswordResetRequested` og `PasswordReset` med brugerens id.
