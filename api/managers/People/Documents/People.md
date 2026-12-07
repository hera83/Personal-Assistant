# People (manager)

**Formål:** personregistret (step 73): personer (brugeren selv med **Det er mig**, familien, venner og kolleger), frie oplysninger om dem og relationerne mellem dem. Validering, grænserne og relationerne set fra hver person med danske ord.
**Brug det når:** `PeopleController` (siden **Personregister** i web) skal vise eller ændre registret, og når samtalen eller værktøjerne slår op i det (step 75).
**Brug det ikke til:** hukommelsen (det er `managers/Memories/`).
**Repositories og andet:** `IPersonRepository`, `IUserSettingRepository` (**Læring og hukommelse**) og `TimeProvider` (alder i dansk tid). Den rene hjælper `PersonTexts` har ordene: relationens ord efter køn, den modsatte relation, genitiv, alder og sætningerne.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetOverviewAsync(Guid userId)` | Alle personer, brugeren selv først, med alder, det de er for brugeren (fx "datter"), og om **Læring og hukommelse** er slået til. |
| `GetAsync(Guid userId, Guid id)` | Én person med oplysningerne og relationerne set fra personen, eller `null`. |
| `CreateAsync(Guid userId, CreatePersonDto dto)` | Opretter personen med de første oplysninger og evt. relationen til brugeren selv. Navnet og oplysningerne samles på én linje, kaldenavnene deles ved komma uden dubletter og uden navnet selv. `Invalid` (navn, kaldenavne over 500 tegn, fødselsdato i fremtiden eller før 1900, en oplysning over 1000 tegn, over 200 oplysninger, Other uden betegnelse, en relation til sig selv) og `Conflict` (500 personer, eller `RelationToSelf` uden en person med **Det er mig**). |
| `UpdateAsync(Guid userId, Guid id, SavePersonDto dto)` | Retter personen med samme regler. **Det er mig** flyttes fra den, der havde det. |
| `DeleteAsync(Guid userId, Guid id)` | Sletter personen med oplysningerne og relationerne. |
| `AddFactAsync(Guid userId, Guid personId, string text, PersonFactSource source)` | Ny oplysning. `Conflict` for en dublet (uden forskel på store og små bogstaver) og ved 200 oplysninger. |
| `UpdateFactAsync(Guid userId, Guid personId, Guid factId, string text)` | Retter en oplysning. `Conflict`, når en anden oplysning har samme tekst. |
| `DeleteFactAsync(Guid userId, Guid personId, Guid factId)` | Sletter én oplysning. |
| `AddRelationAsync(Guid userId, Guid personId, Guid otherPersonId, PersonRelationType type, string? label)` | "Den anden er `type` for personen", fx at Jonas er Sofies far (`Parent`). Gemmes som "Jonas er forælder til Sofie" og returneres set fra personen. `Invalid` for en relation til sig selv og Other uden betegnelse, `NotFound`, når en af dem ikke er brugerens, og `Conflict`, når parret har en relation. |
| `DeleteRelationAsync(Guid userId, Guid personId, Guid relationId)` | Sletter en af personens relationer. |
| `DeleteAllAsync(Guid userId)` | Sletter hele registret (**Privatliv og data**). |

## `PersonTexts`
| Metode | Beskrivelse |
|---|---|
| `RelationWord(type, gender, label)` | Ordet for det, en person af kønnet er: kone, mand eller ægtefælle, kæreste, datter, søn eller barn, mor, far eller forælder, søster, bror eller søskende, barnebarn, bedstemor, bedstefar eller bedsteforælder, veninde eller ven, kollega og betegnelsen for Other ("bekendt" uden). |
| `Inverse(type)` | Barn ↔ forælder og barnebarn ↔ bedsteforælder. Resten er ens begge veje. |
| `Genitive(name)` | "Sofies", men "Jens'" og "Max'". |
| `Today(utcNow, zone)` og `Age(birthDate, today)` | Dagen i dansk tid og alderen i hele år. Født 29. februar har fødselsdag 28. februar i andre år. |
| `View(relation, fromPersonId, people)` | En gemt relation set fra en person: den anden, ordet og sætningen ("Jonas er Sofies far"). Other set fra den anden side har intet ord, og sætningen er den gemte. |
| `Clean(text)` | Ét mellemrum mellem ordene. |

## Faldgruber
- Relationen gemmes fra den anden persons side ("den anden er `type` for personen"), så `AddRelationAsync` byder på samme ord som siden viser. Vend den aldrig selv: brug `PersonTexts.View`.
- **Læring og hukommelse** slået fra skjuler ikke registret. Det betyder kun, at assistenten ikke bruger det (step 75).
