# Memories (manager)

**Formål:** Langtidshukommelsen (step 13): siden **Hukommelse**, værktøjerne **Husk**, **Søg i hukommelse** og **Søg i tidligere samtaler** og baggrundsjobbet, der laver resuméer af samtaler og forslag til hukommelse med rollen **Hukommelse**. Indstillingerne **Gem samtalehistorik** og **Læring og hukommelse** håndhæves her.
**Brug det når:** noget skal huskes, findes, rettes eller slettes i hukommelsen, eller når en samtale, der har stået stille, skal have resumé og forslag.
**Brug det ikke til:** hukommelsen i prompten (samtale-manageren henter den selv via repositories, `managers.md` regel 6) og visning eller sletning af samtaler (`IConversationRepository` direkte, én afhængighed).
**Repositories og andet:** `IMemoryItemRepository`, `IConversationRepository`, `IUserSettingRepository`, `IModelRoleRepository`, `IAiServerModelRepository`, `AiAdapterFactory`, `IConfiguration` (`Memory:IdleMinutes` og `Conversations:TemporaryRetentionHours`) og `TimeProvider`. Partial-filen `MemoryManager.Processing.cs` er baggrundsjobbet. Mappen hedder `Memories/`, fordi et namespace `Memory` ville skygge for `System.Memory<T>`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetOverviewAsync(Guid userId)` | Alle brugerens hukommelser og forslag, senest rettet først, og om **Læring og hukommelse** er slået til. |
| `CreateAsync(Guid userId, SaveMemoryDto dto)` | **Tilføj hukommelse**: gemmes godkendt med kilden `User`. Teksten samles på én linje. `Empty`, `TooLong` (over 500 tegn) og `Duplicate` (samme tekst uden forskel på store og små bogstaver og punktum). Er det samme allerede foreslået, godkendes forslaget. |
| `UpdateAsync(Guid userId, Guid id, SaveMemoryDto dto)` | Retter tekst og kategori. Status og kilde ændres ikke. `NotFound`, `Empty`, `TooLong` og `Duplicate`. |
| `ApproveAsync(Guid userId, Guid id)` | Godkender et forslag, eller `null`. |
| `DeleteAsync(Guid userId, Guid id)` | Sletter en hukommelse eller afviser et forslag. |
| `DeleteAllAsync(Guid userId)` | **Slet al hukommelse**. Returnerer antallet. |
| `RememberAsync(Guid userId, Guid? conversationId, bool hasExternalContent, MemoryCategory category, string text)` | **Husk**: `Saved` (godkendt med kilden `Conversation`, eller `Meeting`, når `conversationId` er `null`, fordi den kom fra et møde), `Suggested` (samtalen har indhold udefra, så det skal godkendes), `AlreadyKnown`, `AlreadySuggested`, `Disabled` (**Læring og hukommelse** er slået fra), `Empty` og `TooLong`. Beder brugeren uden indhold udefra om noget, der allerede er foreslået, godkendes forslaget. |
| `SearchAsync(Guid userId, string query, int take)` | **Søg i hukommelse**: godkendte hukommelser, der passer (højst `MaxSearchResults`, 10). Passer intet, er det de nyeste (`Newest`). `Disabled` uden **Læring og hukommelse**. Hybrid med rollen **Embeddings**, når den kan bruges (step 25). |
| `SearchConversationsAsync(Guid userId, Guid currentConversationId, string query, int take)` | **Søg i tidligere samtaler**: samtaler, der ikke er midlertidige, uden den, brugeren er i. `Disabled` uden **Gem samtalehistorik** eller **Læring og hukommelse**. Hybrid med rollen **Embeddings** på titel og resumé, når den kan bruges (step 25). |
| `DeleteExpiredTemporaryAsync()` | Baggrundsjobbet: sletter midlertidige samtaler, når der er gået `Conversations:TemporaryRetentionHours` (standard 24, 1-720) siden seneste besked. |
| `ProcessNextAsync()` | Baggrundsjobbet: behandler den ældste samtale, der har stået stille i `Memory:IdleMinutes` (standard 10). `false`, når der ikke er flere, eller når rollen **Hukommelse** mangler eller dens server er slået fra. |
| `ProcessNextMeetingAsync()` | Baggrundsjobbet (step 16): forslag til hukommelse fra det ældste møde med et færdigt referat, som jobbet ikke har set, ud fra det, deltagerne sagde (`MemoryPrompts.MeetingExtractionInstructions`). Alt bliver forslag med kilden `Meeting`, og kun med **Læring og hukommelse**. Mødet markeres som set, også uden forslag. |

## Baggrundsjobbet (`MemoryManager.Processing.cs`)
- To kald til rollen **Hukommelse** med rollens kontekstvindue og **Hold indlæst**, temperatur 0,2, uden værktøjer og med tænkning slået fra for modeller, der kan tænke (`aiservers.md` regel 15):
  1. **Resumé** (højst 300 tokens) af hele samtalen. `MemoryPrompts.ParseSummary` fjerner overskrifter som "Resumé:" og citationstegn og gemmer højst 2000 tegn.
  2. **Forslag** (højst 600 tokens), kun med **Læring og hukommelse** og kun ud fra beskederne efter sidste behandling, så et forslag, brugeren har afvist, ikke kommer igen. Modellen får det, der allerede huskes (højst 50), og svarer med en JSON-liste med `kategori` og `tekst`. `MemoryPrompts.ParseSuggestions` læser listen, også i en kodeblok, og giver højst 5 forslag. Et svar, der ikke er JSON, giver ingen forslag. Dubletter springes over.
- Samtalen gives til modellen i `<samtale>`-tags som data og ikke som instrukser. De nyeste beskeder kommer med inden for rollens kontekstvindue (`MemoryPrompts.BuildTranscript`).
- Midlertidige samtaler markeres som behandlet uden resumé og forslag.
- `ProcessedAt` sættes til den nyeste besked, jobbet har set. Kommer der nye beskeder, behandles samtalen igen, når den har stået stille.
- Fejl fra serveren går videre til `MemoryWorker`, som logger dem og venter 10 minutter. Samtalen er ikke markeret og behandles igen.

## Faldgruber
- Et forslag (`Suggested`) må aldrig bruges i prompten eller af værktøjerne, før brugeren har godkendt det.
- Hukommelsen er skrevet til brugeren ("Du foretrækker korte svar."), som på siden **Hukommelse**. Systembeskeden forklarer, at »du« er brugeren.
- Teksten tjekkes for dubletter i hukommelsen (`MemoryPrompts.Normalize`), ikke i databasen. Hver bruger har kun få hundrede, så alt hentes.
