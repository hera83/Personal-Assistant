# Users (repository)

**Formål:** Brugerne i tabellen `Users`: login, oprettelse, rettelse, adgangskoder og sletning.
**Brug det når:** opgaven handler om brugere og login i appens egen database.
**Brug det ikke til:** brugerens data i `api` (de slettes via `api`, når brugeren slettes).
**Tabeller/filer:** `Users`

## Metoder
| Metode | Beskrivelse |
|---|---|
| `AnyAsync()` | Findes der brugere? Bruges til første administrator. |
| `GetAllAsync()` | Alle brugere sorteret efter brugernavn. |
| `GetByIdAsync(Guid id)` | Én bruger, eller `null`. Bruges også af `UserCookieEvents` ved hvert request. |
| `ValidateCredentialsAsync(string userName, string password)` | Aktiv bruger med korrekt adgangskode, ellers `null`. Sætter `LastLoginAt` og opgraderer hashet, hvis `PasswordHasher` beder om det. |
| `CreateAsync(CreateUserDto dto)` | Opretter og returnerer brugeren, eller `null`, hvis brugernavnet findes. |
| `UpdateAsync(Guid id, UpdateUserDto dto)` | Opdaterer, eller `null`. Skifter `SecurityStamp`, hvis `IsActive` ændres. |
| `SetPasswordAsync(Guid id, string newPassword)` | Administratoren sætter en ny adgangskode. Skifter `SecurityStamp`. `false`, hvis brugeren ikke findes. |
| `ChangePasswordAsync(Guid id, string currentPassword, string newPassword)` | Brugerens egen ændring. `null`, hvis den nuværende adgangskode er forkert. Skifter `SecurityStamp`. |
| `DeleteAsync(Guid id)` | `true`, hvis rækken fandtes. |

## Faldgruber
- Adgangskoder gemmes kun som hash fra `PasswordHasher<User>` og returneres aldrig.
- Brugernavne er unikke uden forskel på store og små bogstaver (collation `NOCASE`).
- Al ændring af adgangskode, aktiv-status og sletning skal gå herigennem, så `SecurityStamp` skiftes og gamle cookies afvises.
