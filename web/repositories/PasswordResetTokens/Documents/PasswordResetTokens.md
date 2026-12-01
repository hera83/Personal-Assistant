# PasswordResetTokens (repository)

**Formål:** engangs-tokens til **Glemt adgangskode?** på login-siden (step 20).
**Brug det når:** en bruger beder om at nulstille sin adgangskode, eller et nulstillingslink åbnes.
**Brug det ikke til:** brugerne selv og deres adgangskoder (det er `repositories/Users/`).
**Tabeller/filer:** `PasswordResetTokens` (`UserId`, `TokenHash`, `ExpiresAt`, `UsedAt`). Slettes med brugeren (cascade).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `CreateAsync(CreatePasswordResetTokenDto dto)` | Gemmer et nyt token som SHA-256 (hex) med udløbet. |
| `GetValidAsync(string tokenHash, DateTime nowUtc)` | Tokenet, når det hverken er brugt eller udløbet, ellers `null`. |
| `UseAsync(Guid id, DateTime nowUtc)` | Markerer tokenet som brugt, kun hvis det stadig er gyldigt (én sætning, så det ikke kan bruges to gange samtidig). `false`, hvis det allerede er brugt. |
| `InvalidateAllForUserAsync(Guid userId, DateTime nowUtc)` | Gør brugerens øvrige ubrugte tokens ugyldige, når adgangskoden er skiftet. |
| `AnyCreatedSinceAsync(Guid userId, DateTime sinceUtc)` | Har brugeren fået et token for nylig? Så sendes der ikke flere mails. |
| `DeleteExpiredAsync(DateTime beforeUtc)` | Rydder op i udløbne og brugte tokens. |

## Faldgruber
- Selve tokenet står kun i mailen og i linket. Det må aldrig gemmes, logges eller vises.
