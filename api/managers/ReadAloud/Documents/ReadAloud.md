# ReadAloud (manager)

**Formål:** Oplæsning af et Markdown-dokument i chatten (step 56): dokumentet findes ud fra stien og deles i sætninger, og hver sætning laves til tale med rollen **Tale ud** og brugerens stemme og hastighed. Fra step 58 også **Prøv oplæsningen** under **Indstillinger** → **Oplæsning**: en tekst, som den læses op, og som lyd.
**Brug det når:** værktøjet **Læs dokument op** skal starte en oplæsning, realtidskanalen skal have lyden til næste sætning, eller `ReadAloudController` skal vise eller læse en prøvetekst op.
**Brug det ikke til:** at læse et svar op (det gør samtalemotoren, `managers/Conversations/`) eller at give modellen dokumentets tekst (det gør `read_file`).
**Repositories:** `IDocumentFolderRepository`, `IDocumentFileRepository`, `IModelRoleRepository`, `IUserSettingRepository`, `IAiServerModelRepository`, `ISpeechAbbreviationRepository` (brugerens egne forkortelser, step 58). Stemmen findes med den fælles hjælper `SpeechTargets` og forkortelserne med `SpeechVocabulary` (begge i `managers/Conversations/`).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `PrepareAsync(Guid userId, string path, string? fromHeading)` | Finder filen (som filværktøjerne: stien med roden, uden forskel på store og små bogstaver), tjekker, at den er Markdown, og at **Tale ud** kan bruges, og deler den i sætninger med `ReadAloudText`. Med `fromHeading` starter oplæsningen ved den overskrift, der passer (først præcis, ellers den første, der indeholder teksten). Udfald: `NotFound`, `NotMarkdown`, `NoSpeechOut`, `Empty` og `HeadingNotFound` (beskeden nævner overskrifterne). Giver også et skøn i minutter (150 ord i minuttet ved normal hastighed). |
| `PreviewAsync(Guid userId, string text)` | **Prøv oplæsningen** (step 58): teksten delt i sætninger som et dokument, med `Text` og `Spoken` og brugerens egne forkortelser. Controlleren afviser tekster over `MaxPreviewLength` (2000 tegn). |
| `SpeakAsync(Guid userId, string text)` | **Prøv oplæsningen** (step 58): hele teksten som én lyd (`ReadAloudSampleDto`, PCM16) med brugerens stemme, hastighed og forkortelser og pauserne fra dokumentet. Sætningerne samples om til den første sætnings rate. Udfald: `NoSpeechOut` og `Empty`. |
| `SynthesizeAsync(Guid userId, string text)` | Én sætning som PCM16 med brugerens stemme og hastighed. `null`, når **Tale ud** ikke kan bruges. Fejl fra serveren kastes som `AiServerException`. |

## Sådan læses Markdown op (`ReadAloudText`)
- Overskrifter er en sætning for sig med en pause efter (700 ms).
- Afsnit og citater deles i sætninger som svarenes oplæsning (`SpeechSentenceSplitter`) og renses med `SpeechText.FromMarkdown` (links bliver deres tekst, adresser, kildehenvisninger, fremhævning og emojis forsvinder).
- Punkter i lister er sætninger med en kort pause efter (200 ms).
- En tabel læses række for række som "kolonne: værdi, kolonne: værdi". Tomme celler springes over.
- En kodeblok læses ikke. Der siges "Her er en kodeblok, som springes over."
- En vandret linje giver en pause.
- **Det, stemmen siger** (step 57): hver sætning har både teksten (`Text`, som den står uden Markdown) og det, stemmen siger (`Spoken`), lavet med `SpeechNormalizer` i `managers/Conversations/`: forkortelser skrives ud ("mvh" bliver "med venlig hilsen", "f.eks." "for eksempel"), tal bliver til ord ("2026" bliver "to tusind og seksogtyve", "1985" "nitten hundrede og femogfirs"), og tegn bliver til pauser eller ord (parenteser bliver til komma, "2020 - 2026" bliver "2020 til 2026", "§ 5" bliver "paragraf 5"). Beløb, procent, enheder, datoer, klokkeslæt og telefonnumre læses, som man siger dem. `Sentences(markdown, abbreviations)` tager forkortelserne (standard: de indbyggede, `SpeechAbbreviationMatcher.BuiltIn`). Manageren giver brugerens egne forkortelser først (`SpeechVocabulary.ForUserAsync`, step 58), hentet én gang pr. oplæsning.

## Faldgruber
- Stemmen får `Spoken`, og ekko-filteret (`AssistantSpeech`) får `Text`, fordi **Tale ind** skriver tal med cifre. Overskrifterne (`fromHeading`) findes også på `Text`. Skønnet over minutter regnes på `Spoken` ("1.250 kr." er fem ord).
- Selve oplæsningen (vinduet af sætninger foran browseren, pause, fortsæt, stop og hvor langt den er) styres af `ReadAloudSession` i `infrastructure/Realtime/`, én pr. realtidsforbindelse. Manageren ved intet om forbindelsen.
- `SynthesizeAsync` finder stemmen for hver sætning. Det er tre små opslag, og en ændring af stemmen eller hastigheden slår igennem i næste sætning.
- Manageren kalder ikke andre managers (`managers.md` regel 6). Stien findes med repositories direkte, som i `DocumentManager`.
