# Settings (manager)

**Formål:** Brugerens indstillinger og assistentens billede til siden **Indstillinger** i web.
**Brug det når:** indstillingerne skal vises eller gemmes, eller når der uploades et billede.
**Brug det ikke til:** at vise eller slette billedet (`SettingsController` bruger `IAvatarRepository` direkte efter hybrid-reglen) eller at bygge systembeskeden (det gør `managers/Conversations/`).
**Repositories og andet:** `IUserSettingRepository`, `IAvatarRepository`, `IModelRoleRepository` og `IAiServerModelRepository` (stemmerne) og den rene hjælper `ImageFileHelper` i `extensions/`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAsync(Guid userId)` | Indstillingerne (eller standardværdierne), billedet, stemmerne, brugeren kan vælge (`Voices`: de aktiverede modeller med evnen `speech` på serveren til rollen **Tale ud**), og rollens egen stemme (`DefaultVoice`, `null`, når tale ud ikke er sat op). `TranscriptionAvailable` siger, om rollen **Transskription** har en model, så **Transskribér igen** kan bruges (step 16). |
| `SaveAsync(Guid userId, SaveUserSettingDto dto)` | Gemmer alle felter. Navnet og aktiveringsordet trimmes, og et aktiveringsord, der er tomt eller det samme som navnet, gemmes som `null` (følger navnet). En tom stemme gemmes som `null` (rollens stemme), og talehastigheden holdes inden for 0,7-1,5. Soul'en gemmes med `\n` som linjeskift. |
| `SetAvatarAsync(Guid userId, UploadAvatarDto upload)` | Tjekker størrelsen (højst `MaxAvatarBytes`, 2 MB), endelsen (`.png`, `.jpg`, `.jpeg` eller `.webp`) og indholdet (de første bytes), og gemmer billedet. Udfald: `Success`, `Empty`, `TooLarge` eller `InvalidType`. |

## Faldgruber
- SVG tages ikke imod, fordi det kan indeholde scripts.
- Upload-streamen skal kunne spoles tilbage (`CanSeek`), fordi starten læses, før filen gemmes. Det kan ASP.NET Core's `IFormFile`.
