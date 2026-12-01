# AiServers (manager)

**Formål:** Administration af AI-servere (`aiservers.md`): servere, **Find automatisk**, modeloversigt, aktivering af modeller, modeloperationer (download, opdatering og sletning), GPU-profiler, modelroller med VRAM-budget og **Test modeller**.
**Brug det når:** en administrator tilføjer, retter eller sletter en server, ser modellerne, aktiverer en model eller starter en modeloperation. `ModelOperationWorker` bruger den til at køre operationerne.
**Brug det ikke til:** **Test forbindelse** og statusjobbet (det er `managers/Connections/`) eller samtaler (step 07).
**Bruger:** `IAiServerRepository`, `IAiServerModelRepository`, `IModelOperationRepository`, `IModelRoleRepository` og `AiAdapterFactory`. Beregningen ligger i den rene hjælper `VramCalculator` (samme mappe).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetServerTypes()` | Servertyperne, der findes adaptere til, med visningsnavn og kapabiliteter. |
| `GetAllAsync()` / `GetByIdAsync(Guid id)` | Servere med typens visningsnavn og kapabiliteter (`AiServerSummaryDto`). |
| `DetectAsync(string baseUrl, string? apiKey)` | **Find automatisk**: prøver alle servertyper på adressen samtidig (5 s) og giver forslagene i adapternes rækkefølge (den generiske sidst). Listen kan være tom. `null`, hvis adressen ikke er http eller https. |
| `CreateAsync(CreateAiServerDto dto)` / `UpdateAsync(Guid id, UpdateAiServerDto dto)` | Gemmer serveren. Udfald: `Success`, `NotFound`, `UnknownServerType`, `InvalidBaseUrl`. Adressen gemmes uden `/` til sidst, og for alle typer undtagen den generiske uden `/v1` til sidst (`aiservers.md` regel 20). |
| `DeleteAsync(Guid id)` | `Deleted`, `NotFound` eller `OperationActive`, når en modeloperation står i kø eller kører. Aktiverede modeller og operationer slettes med serveren, modellerne på serveren røres ikke. |
| `GetModelOverviewAsync(Guid serverId)` | Modellerne på serveren med størrelse, evner, kontekst og VRAM-status, flettet med de aktiverede. Aktiverede modeller, som serveren ikke har længere, står i `MissingEnabledModels`. Fejl fra serveren går videre som `AiServerException`. |
| `GetEnabledModelsAsync(Guid serverId)` / `GetEnabledModelAsync(Guid modelId)` | De aktiverede modeller fra databasen uden kald til serveren. |
| `EnableModelAsync(Guid serverId, string modelName, List<string> capabilities)` | Aktiverer en model, der findes på serveren. Evner og kontekst hentes fra serveren. Kan serveren ikke oplyse evnerne, bruges `capabilities` (sat i hånden). |
| `UpdateEnabledModelAsync(Guid modelId, UpdateEnabledModelDto dto)` | Evner sat i hånden eller hentet fra serveren igen, og VRAM-forbrug sat i hånden. |
| `DisableModelAsync(Guid modelId)` | Deaktiverer modellen i appen: `Disabled`, `NotFound` eller `InUse`, når den bruges i en modelrolle. Modellen på serveren røres ikke. |
| `UnloadModelAsync(Guid serverId, string modelName)` | Fjerner modellen fra VRAM. Kræver **Tillad modeladministration** og kapabiliteten. |
| `StartOperationAsync(Guid serverId, StartModelOperationDto dto)` | Lægger en download, opdatering eller sletning i kø efter kontrollerne i `aiservers.md` regel 10. |
| `GetOperationsAsync(Guid serverId)` | Serverens seneste 20 operationer, nyeste først. |
| `CancelOperationAsync(Guid id)` | Beder om annullering. En operation i kø annulleres med det samme. |
| `GetGpuProfileAsync(Guid serverId)` / `UpdateGpuProfileAsync(Guid serverId, UpdateGpuProfileDto dto)` | GPU-profilen. Udfald ved gem: `Success`, `NotFound` eller `InvalidKvCacheType`. |
| `GetRolesOverviewAsync()` | Rollerne med valg, største mulige kontekstvindue, `Fits` og advarsler, de modeller, rollerne kan bruge, og VRAM-budgettet pr. server. |
| `SaveRolesAsync(List<SetModelRoleDto> roles)` | Validerer og gemmer alle roller: rollens evne, kontekstvinduet mod modellens maksimum, **Hold indlæst** og VRAM-budgettet pr. server. Fejlene står pr. rolle. |
| `TestRolesAsync(string? role)` | **Test modeller**: et kort kald pr. rolle (eller kun én) med svartid, indlæsning, tokens pr. sekund og målt VRAM, som gemmes på modellen. En fejl bliver resultatet for rollen. |
| `FailInterruptedOperationsAsync()`, `GetQueuedOperationsAsync()`, `GetCancelRequestedOperationIdsAsync()`, `RunOperationAsync(Guid id)`, `MarkOperationFailedAsync(…)`, `MarkOperationCancelledAsync(…)` | Til `ModelOperationWorker`. `RunOperationAsync` kører én operation til ende og gemmer fremdriften højst hvert halve sekund. |

## Faldgruber
- Kontrollerne ved start af en operation, i rækkefølge: serveren findes, **Tillad modeladministration** er slået til, adapteren kan handlingen, modelnavnet er gyldigt, sletning er bekræftet med modellens navn, og modellen er ikke aktiveret i appen, modellen findes på serveren (opdatering og sletning) og ingen operation for modellen står i kø eller kører.
- `RunOperationAsync` tjekker flaget og aktiveringen igen, fordi de kan være ændret, mens operationen stod i kø.
- Kald, der rammer serveren (oversigten, aktivering, start af opdatering og sletning, fjern fra VRAM), kan give `AiServerException` med 502 eller 504, når serveren ikke svarer.
- `VramCalculator`: grundforbrug + KV-cache. Grundforbruget er det målte minus KV ved det målte kontekstvindue, ellers det indskrevne, ellers filstørrelsen. Roller med samme model tæller én gang med det største kontekstvindue. Det største kontekstvindue findes ved binær søgning og rundes ned til hele 1024.
- **Test modeller** bruger rollens **Hold indlæst**, dog mindst 1 minut, så modellen stadig er indlæst, når VRAM måles i `/api/ps`. Tænkende modeller testes med tænkning slået fra.
