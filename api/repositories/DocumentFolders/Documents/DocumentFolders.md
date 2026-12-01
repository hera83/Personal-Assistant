# DocumentFolders (repository)

**Formål:** Mapperne i brugernes dokumenter (siden **Dokumenter** i web og dokumentværktøjerne): de tre rødder, undermapper, stier og mappernes del af papirkurven.
**Brug det når:** en mappe skal findes, oprettes, omdøbes, flyttes, lægges i papirkurven, gendannes eller slettes, eller når en sti som `Dokumenthotel/Projekter/Kundeportal` skal slås op eller vises.
**Brug det ikke til:** filerne i mapperne (det er `repositories/DocumentFiles/`). Operationer, der rammer både mapper og filer (papirkurven, sletning for altid), går gennem `managers/Documents/`.
**Tabeller/filer:** `DocumentFolders` (modellen `DocumentFolder`, bruger-ejet). Ingen filer.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `EnsureRootsAsync(Guid userId)` | De tre rødder **Dokumenthotel**, **Møder** og **Projekter** i den rækkefølge. Mangler de, oprettes de. Opretter en anden forespørgsel dem samtidig, læses de igen (det unikke indeks på `UserId` og `Root` for rødder). |
| `GetByIdAsync(Guid userId, Guid id)` | Én mappe, der ikke ligger i papirkurven, eller `null`. |
| `GetInTrashAsync(Guid userId, Guid id)` | En mappe, der selv er lagt i papirkurven (ikke en undermappe, der fulgte med), eller `null`. |
| `GetAllAsync(Guid userId)` | Alle brugerens mapper uden for papirkurven. Bruges til træet og til at slå stier op i hukommelsen. |
| `GetChildrenAsync(Guid userId, Guid parentId)` | Undermapperne uden for papirkurven. |
| `ResolvePathAsync(Guid userId, string path)` | Mappen med stien, fx `Dokumenthotel/Projekter/Kundeportal`, uden forskel på store og små bogstaver. `null`, når stien ikke starter med en rod, eller en del ikke findes. Opretter rødderne, hvis de mangler. |
| `GetPathsAsync(Guid userId, IReadOnlyCollection<Guid> ids)` | Stierne til mapperne som opslag fra id til sti. Også mapper i papirkurven, så en slettet fil kan vise, hvor den lå. |
| `CreateAsync(Guid userId, Guid parentId, string name)` | Opretter en mappe i overmappen med overmappens rod. `null`, når overmappen ikke findes. Navnet tjekkes af manageren først. |
| `UpdateAsync(Guid userId, Guid id, Guid parentId, string name)` | Omdøber og flytter. Flyttes mappen til en anden rod, skifter hele undertræet rod. `null` for en rod, en mappe i papirkurven eller en overmappe, der ikke findes. |
| `GetSubtreeIdsAsync(Guid userId, Guid id)` | Mappen og alle dens undermapper, også dem i papirkurven. |
| `TrashAsync(Guid userId, Guid id, DateTime deletedAt)` | Lægger mappen i papirkurven. Undermapperne får samme `DeletedAt` og `TrashedWithId` = mappens id. Mapper, der allerede lå i papirkurven, beholder deres egen plads. Svarer med id'erne på de mapper, der blev lagt i papirkurven (tom for en rod). |
| `RestoreAsync(Guid userId, Guid id)` | Gendanner mappen og de undermapper, der fulgte med. Findes overmappen ikke længere, kommer mappen i sin rod, og er navnet taget, får den "(gendannet)". `null`, når mappen ikke ligger i papirkurven. |
| `GetTrashAsync(Guid userId)` | Mapperne, der selv er lagt i papirkurven, nyeste først. |
| `GetExpiredTrashAsync(DateTime deletedBefore, int take)` | Mapper for alle brugere, der er lagt i papirkurven før tidspunktet. Bruges af oprydningen. |
| `PurgeAsync(Guid userId, Guid id)` | Sletter mappen og undertræet for altid (aldrig en rod). Filerne skal være slettet først, se faldgruberne. |
| `DeleteAllForUserAsync(Guid userId)` | Sletter alle brugerens mapper, også rødderne. Bruges af `managers/UserData/` efter filerne. |

`DocumentPath` (i samme mappe) er en ren hjælper til stier: `Split`, `Combine` og `UniqueName` (et ledigt navn med et nummer eller "(gendannet)", og endelsen bevares for filer).

## Faldgruber
- Navne er unikke i en mappe uden forskel på store og små bogstaver (`NOCASE` og et filtreret unikt indeks på `ParentId` og `Name` for mapper uden for papirkurven). Manageren tjekker navnet, før repositoriet kaldes.
- Rækken for en fil peger på sin mappe med en fremmednøgle med `Cascade`. Slettes mapperækkerne, før filerne er slettet med `DocumentFiles.PurgeInFoldersAsync`, forsvinder fil-rækkerne, men filerne bliver liggende på disken. `DocumentManager` sletter derfor altid filerne først.
- Rødder kan ikke omdøbes, flyttes, lægges i papirkurven eller slettes for altid. Metoderne returnerer `null`, en tom liste eller 0 for dem.
