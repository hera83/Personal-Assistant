# Avatars (repository)

**Formål:** Assistentens billede for hver bruger (avatar): filen og dens metadata efter `files.md`.
**Brug det når:** billedet skal vises, erstattes eller slettes.
**Brug det ikke til:** brugerens øvrige indstillinger (det er `repositories/UserSettings/`).
**Tabeller/filer:** `Avatars` (modellen `Avatar`, `UserId` er unik) og filerne i `app_files/Avatars/<guid>.<endelse>`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAsync(Guid userId)` | Billedets metadata, eller `null`. `UpdatedAt` ændres ved hver upload og bruges som version i billedets adresse. |
| `GetFileAsync(Guid userId)` | Den absolutte sti og typen til visning, eller `null`, når der intet billede er, eller filen mangler. |
| `SaveAsync(Guid userId, SaveAvatarDto dto)` | Skriver filen, gemmer rækken (opretter eller erstatter) og sletter derefter den gamle fil. Fejler databasen, slettes den nye fil igen. |
| `DeleteAsync(Guid userId)` | Sletter rækken og filen. `false`, når der intet billede er. |
| `DeleteAllForUserAsync(Guid userId)` | Som `DeleteAsync`, men giver antallet af rækker. Bruges af `managers/UserData/`. |

## Faldgruber
- Repositoriet tjekker ikke filen. Type og størrelse tjekkes, før den gemmes (`managers/Settings/`, `files.md` regel 8).
- Filnavnet på disken er altid en ny guid med endelsen. Brugerens filnavn gemmes kun i `OriginalFileName`.
