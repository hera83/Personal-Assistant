# ReadAloudProfiles (repository)

**Formål:** Oplæsningsprofilen (step 60), "metafilen" for et dokument, der læses op: dokumentets data og brugerens svar på, hvad der skal springes over (indholdsfortegnelsen, tabellerne, kildelisten og bilagene). Én profil pr. bruger og dokument.
**Brug det når:** `ReadAloudManager` skal læse eller gemme profilen for et dokument, eller brugerens data skal slettes.
**Brug det ikke til:** brugerens generelle indstillinger for oplæsning (stemme og hastighed ligger i `UserSettings`) eller dokumentets tekst (det er `DocumentFiles`).
**Tabeller/filer:** `ReadAloudProfiles` (modellen `ReadAloudProfile`, unik på `UserId` og `DocumentFileId`, slettes med dokumentet, når det slettes helt).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAsync(Guid userId, Guid documentFileId)` | Brugerens profil for dokumentet, eller `null`. |
| `SaveAsync(Guid userId, Guid documentFileId, SaveReadAloudProfileDto dto)` | Opretter eller retter profilen (hash af teksten og data som JSON). `null`, når dokumentet ikke er brugerens (også i papirkurven tæller det som brugerens). |
| `DeleteAllForUserAsync(Guid userId)` | Sletter alle brugerens profiler. Bruges af `managers/UserData/`. |

## Faldgruber
- `Data` er JSON efter den faste skabelon `ReadAloudProfileData` (version i `template`). Den skrives og læses kun med `ReadAloudProfileTemplate` i `managers/ReadAloud/`, så strukturen altid er den samme. Repositoriet kender ikke indholdet.
- To oplæsninger af samme dokument på samme tid: den anden retter den række, den første oprettede (fanger `DbUpdateException` på det unikke indeks).
- `ContentHash` er SHA-256 af dokumentets tekst. Den bruges kun til at se, at dokumentet er ændret. Der spørges igen ud fra de dele, dokumentet har nu, ikke ud fra hashen.
