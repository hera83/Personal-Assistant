# People (manager)

**Formål:** personregistret (step 73): personer (brugeren selv med **Det er mig**, familien, venner og kolleger), frie oplysninger om dem og relationerne mellem dem. Validering, grænserne og relationerne set fra hver person med danske ord.
**Brug det når:** `PeopleController` (siden **Personregister** i web) skal vise eller ændre registret, og når samtalen eller værktøjerne slår op i det (step 75).
**Brug det ikke til:** hukommelsen (det er `managers/Memories/`).
**Repositories og andet:** `IPersonRepository`, `IUserSettingRepository` (**Læring og hukommelse**), `TimeProvider` (alder i dansk tid) og til søgningen efter betydning (step 76) `IModelRoleRepository`, `AiAdapterFactory`, `VoiceActivity`, `IConfiguration` og loggeren (`EmbeddingQuery`). Den rene hjælper `PersonTexts` har ordene: relationens ord efter køn, den modsatte relation, genitiv, alder og sætningerne.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetOverviewAsync(Guid userId)` | Alle personer, brugeren selv først, med alder, det de er for brugeren (fx "datter"), og om **Læring og hukommelse** er slået til. |
| `GetAsync(Guid userId, Guid id)` | Én person med oplysningerne, de tekniske noter (`TechnicalNotes`, step 78) og relationerne set fra personen, eller `null`. |
| `CreateAsync(Guid userId, CreatePersonDto dto)` | Opretter personen med de første oplysninger og evt. relationen til brugeren selv. Navnet og oplysningerne samles på én linje, kaldenavnene deles ved komma uden dubletter og uden navnet selv. `Invalid` (navn, kaldenavne over 500 tegn, fødselsdato i fremtiden eller før 1900, en oplysning over 1000 tegn, over 200 oplysninger, Other uden betegnelse, en relation til sig selv) og `Conflict` (500 personer, eller `RelationToSelf` uden en person med **Det er mig**). |
| `UpdateAsync(Guid userId, Guid id, SavePersonDto dto)` | Retter personen med samme regler. **Det er mig** flyttes fra den, der havde det. |
| `DeleteAsync(Guid userId, Guid id)` | Sletter personen med oplysningerne og relationerne. |
| `AddFactAsync(Guid userId, Guid personId, string text, PersonFactSource source, PersonFactKind kind = Fact)` | Ny oplysning eller teknisk note (step 78). `Conflict` for en dublet af samme slags (uden forskel på store og små bogstaver), ved 200 oplysninger og ved 50 tekniske noter (`AlreadyThere(kind)` er beskeden for en dublet). |
| `UpdateFactAsync(Guid userId, Guid personId, Guid factId, string text)` | Retter en oplysning eller teknisk note og beholder slagsen. `Conflict`, når en anden af samme slags har samme tekst. |
| `DeleteFactAsync(Guid userId, Guid personId, Guid factId)` | Sletter én oplysning. |
| `AddRelationAsync(Guid userId, Guid personId, Guid otherPersonId, PersonRelationType type, string? label)` | "Den anden er `type` for personen", fx at Jonas er Sofies far (`Parent`). Gemmes som "Jonas er forælder til Sofie" og returneres set fra personen. `Invalid` for en relation til sig selv og Other uden betegnelse, `NotFound`, når en af dem ikke er brugerens, og `Conflict`, når parret har en relation. |
| `DeleteRelationAsync(Guid userId, Guid personId, Guid relationId)` | Sletter en af personens relationer. |
| `DeleteAllAsync(Guid userId)` | Sletter hele registret (**Privatliv og data**). |
| `FindAsync(Guid userId, string? query, int maxResults)` | **Find person** (step 75): personerne, `query` passer til, bedst først. Navne, kaldenavne, relationsord ("datter" betyder "min datter") og brugeren selv (`PersonMentions`) vægter mest, så navne, der ligner (`DocumentNameMatcher`), og så oplysningerne: personerne med flest oplysninger med ordene og (step 76) personerne med de oplysninger, hvis embedding ligner `query` (højst `MaxSimilarFacts` = 20, `Embeddings:MinSimilarity` og fra step 77 mindst 0,07 over gennemsnittet af brugerens oplysninger med mindst 4 oplysninger, se repositoriet), lagt sammen med Reciprocal Rank Fusion (`VectorMath.Fuse`), så en person, begge finder, går først. Uden rollen **Embeddings**, under tale og møder og ved fejl kun ordene. Hver person har alder, det den er for brugeren og højst 10 oplysninger: dem, der ligner, først (bedst først), så dem med ordene. En tom `query` giver alle uden oplysninger. Højst 20. |
| `LookUpAsync(Guid userId, string? person)` | Én person til **Vis person** og **Tilføj oplysning om person** (step 75) ud fra id'et, "mig", navnet, fornavnet eller et kaldenavn (uden forskel på store og små bogstaver og tegn), et relationsord ("min datter") eller et navn, der sikkert ligner (`MatchedFrom` er det, modellen skrev). Flere, der passer, og intet, der passer, giver en fejl til modellen med navnene og id'erne, eller hvad den kan gøre (`find_people`, `create_person`). |

## `PersonTexts`
| Metode | Beskrivelse |
|---|---|
| `RelationWord(type, gender, label)` | Ordet for det, en person af kønnet er: kone, mand eller ægtefælle, kæreste, datter, søn eller barn, mor, far eller forælder, søster, bror eller søskende, barnebarn, bedstemor, bedstefar eller bedsteforælder, veninde eller ven, kollega og betegnelsen for Other ("bekendt" uden). |
| `Inverse(type)` | Barn ↔ forælder og barnebarn ↔ bedsteforælder. Resten er ens begge veje. |
| `Genitive(name)` | "Sofies", men "Jens'" og "Max'". |
| `Today(utcNow, zone)` og `Age(birthDate, today)` | Dagen i dansk tid og alderen i hele år. Født 29. februar har fødselsdag 28. februar i andre år. |
| `View(relation, fromPersonId, people)` | En gemt relation set fra en person: den anden, ordet og sætningen ("Jonas er Sofies far"). Other set fra den anden side har intet ord, og sætningen er den gemte. |
| `Clean(text)` | Ét mellemrum mellem ordene. |
| `WithYour(word)` | "din datter", "dit barn" (step 75). |

## `PersonMentions` og `PersonRelationWords` (step 75)
| Metode | Beskrivelse |
|---|---|
| `PersonMentions.Find(register, text, previousText, similarFactIds)` | De personer, en besked handler om (højst 6, aldrig brugeren selv), om den handler om brugeren (`AboutSelf`), og om personerne kom fra den forrige besked (`FollowUp`). Navne og kaldenavne (sidste ord også i genitiv, navne på højst 3 bogstaver kun med stort), relationsord efter "min", "mit", "mine" eller "vores" med højst to ord imellem ("min ældste datter"), men ikke efter "din", "hans" … eller et ord i genitiv ("min datters veninde" er ikke min veninde), "børnene", "ungerne" og "familien" uden "min", brugeren selv ("mig selv", "hvem er jeg", "min alder" og brugerens navn) og ord på mindst 5 bogstaver fra oplysningerne (et ord, der passer til over 6 personer, springes over). Uden fund og med "hun", "han", "de" … eller "og" først, eller (step 86) en kort besked på højst 12 ord med "det" eller "den" (»Hvordan har det været det sidste døgn?«): den forrige besked. Step 76: `similarFactIds` er de oplysninger, hvis embedding ligner beskeden, bedst først. Deres personer lægges sammen med dem fra ordene i oplysningerne (Reciprocal Rank Fusion) efter dem, beskeden nævner ved navn eller relation, og en oplysning om brugeren giver `AboutSelf`. De afgør aldrig, om beskeden er en opfølgning, og en opfølgning får ingen nye personer fra dem. `SimilarFactIds` i resultatet er dem, der hører til de valgte personer (og brugeren, når `AboutSelf`), så de kan stå først. |
| `PersonMentions.Named(register, text, previousText)` | Step 79: kun de personer, beskeden nævner direkte (navn, kaldenavn eller relation) og om den nævner brugeren selv, uden ord fra oplysningerne og uden embeddings. Uden fund og med "hun", "han" … eller "og" først: den forrige besked (`FollowUp`). Bruges af samtalen til at afgøre, hvem en opgave om at gemme og en automatisk teknisk note gælder. |
| `PersonMentions.HasRelationWord(text)` | Step 79: om beskeden har et relationsord for en af brugerens egne ("min datter", "min kones", "børnene"), også når registret ikke har personen endnu. |
| `PersonMentions.MentionsOwnThing(register, text)` | Step 79: om beskeden nævner noget, brugeren selv har ("mit blodsukker", "min sensor"): "min", "mit" eller "mine" uden et relationsord eller en af brugerens egne betegnelser inden for to ord. |
| `PersonMentions.RelationsToSelf(register)` | Relationerne til brugeren set fra brugeren. |
| `PersonMentions.ContentWords(text)` og `SameWord(a, b)` | Ordene uden fyldord, og om to ord er det samme (samme ord, eller det korteste på mindst 5 bogstaver er starten af det længste). |
| `PersonRelationWords.Get(word)` og `GetWithGenitive(word, out form)` | Relationstyperne og kønnet for et ord (datter, døtre, søn, børn, kone, mand, kæreste, mor, far, forældre, søster, bror, søskende, barnebarn, bedstemor, farmor, mormor, bedstefar, ven, veninde, kollega, familie …). |
| `PersonRelationWords.Parse(text)` | Et relationsord som "min datter" eller "nabo" til type, køn og betegnelse (et ukendt ord bliver `Other` med ordet som betegnelse). Bruges af **Opret person**. |

## Faldgruber
- Tekniske noter (step 78) er rækker i `PersonFacts` med `Kind = Technical`. De er assistentens egne noter og ikke brugerens oplysninger: `Facts` og `TechnicalNotes` holdes adskilt i `PersonDetailsDto`, og **Find person** viser en note med `TechnicalNotePrefix`.
- Relationen gemmes fra den anden persons side ("den anden er `type` for personen"), så `AddRelationAsync` byder på samme ord som siden viser. Vend den aldrig selv: brug `PersonTexts.View`.
- **Læring og hukommelse** slået fra skjuler ikke registret. Det betyder kun, at assistenten ikke bruger det (step 75).
- Søgningen efter betydning bruger kun oplysningernes tekst, ikke personens navn: et nyt navn kræver ingen ny embedding, og navne findes allerede med ordene (step 76).
- Oplysninger, der oprettes sammen med personen, har samme `CreatedAt`. Repositoriet giver dem sorterede id'er og sorterer på `CreatedAt` og så `Id`, så de står i den rækkefølge, de blev skrevet (step 75).
