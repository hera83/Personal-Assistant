# ReadAloud (manager)

**Formål:** Oplæsning af et Markdown-dokument i chatten (step 56): dokumentet findes ud fra stien og deles i sætninger, og hver sætning laves til tale med rollen **Tale ud** og brugerens stemme og hastighed. Fra step 58 også **Prøv oplæsningen** under **Indstillinger** → **Oplæsning**: en tekst, som den læses op, og som lyd. Fra step 60 spørger den, før oplæsningen starter, om indholdsfortegnelsen, tabellerne, kildelisten og bilagene skal springes over, og husker svaret i oplæsningsprofilen for dokumentet.
**Brug det når:** værktøjet **Læs dokument op** skal starte en oplæsning, realtidskanalen skal have lyden til næste sætning, eller `ReadAloudController` skal vise eller læse en prøvetekst op.
**Brug det ikke til:** at læse et svar op (det gør samtalemotoren, `managers/Conversations/`) eller at give modellen dokumentets tekst (det gør `read_file`).
**Repositories:** `IDocumentFolderRepository`, `IDocumentFileRepository`, `IModelRoleRepository`, `IUserSettingRepository`, `IAiServerModelRepository`, `ISpeechAbbreviationRepository` (brugerens egne forkortelser, step 58), `IReadAloudProfileRepository` (oplæsningsprofilen, step 60) og `TimeProvider` (hvornår brugeren svarede, og hvornår dokumentet sidst blev læst op). Stemmen findes med den fælles hjælper `SpeechTargets` og forkortelserne med `SpeechVocabulary` (begge i `managers/Conversations/`).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `PrepareAsync(Guid userId, ReadAloudRequestDto request)` | `request` har `Path`, `FromHeading`, `Skip` (brugerens svar), `AskAgain` og `RecentlyAsked` (step 60) og `PreferFolderIds` (step 69: mapperne, hvor et navn findes først, i en samtale i et projekt projektets mappe med undermapper, `DocumentLookup.Resolve` med foretrukne mapper). Finder filen (stien med roden uden forskel på store og små bogstaver, og fra step 62 også bare navnet: den samme sti eller det samme navn, eller et navn, der sikkert ligner, med `MatchedFrom`. Ligner flere lige meget, er udfaldet `NeedsChoice` med `Question` og `Suggestions`, og ligner intet, `NotFound` med en henvisning til `find_document`), tjekker, at den er Markdown, og at **Tale ud** kan bruges, og deler den i sætninger med `ReadAloudText`. Med `fromHeading` starter oplæsningen ved den overskrift, der passer (først præcis, ellers den første, der indeholder teksten). Udfald: `NotFound`, `NotMarkdown`, `NoSpeechOut`, `Empty` og `HeadingNotFound` (beskeden nævner overskrifterne). Giver også et skøn i minutter (150 ord i minuttet ved normal hastighed) og dokumentets dele (`Parts`, step 59) fra der, hvor oplæsningen starter (`ReadAloudText.From`). Fra step 60 også udfaldet `NeedsAnswer` med spørgsmålet i `Question`, og ved `Success` er det, der springes over, taget ud af sætningerne og nævnt i `Skipping` (`AnsweredBefore`, når valget er fra en tidligere gang). Se afsnittet om oplæsningsprofilen. |
| `PreviewAsync(Guid userId, string text)` | **Prøv oplæsningen** (step 58): teksten delt i sætninger som et dokument, med `Text` og `Spoken` og brugerens egne forkortelser. Controlleren afviser tekster over `MaxPreviewLength` (2000 tegn). |
| `SpeakAsync(Guid userId, string text)` | **Prøv oplæsningen** (step 58): hele teksten som én lyd (`ReadAloudSampleDto`, PCM16) med brugerens stemme, hastighed og forkortelser og pauserne fra dokumentet. Sætningerne samples om til den første sætnings rate. Udfald: `NoSpeechOut` og `Empty`. |
| `SynthesizeAsync(Guid userId, string text)` | Én sætning som PCM16 med brugerens stemme og hastighed. `null`, når **Tale ud** ikke kan bruges. Fejl fra serveren kastes som `AiServerException`. |

## Sådan læses Markdown op (`ReadAloudText`)
- Overskrifter er en sætning for sig med en pause efter (700 ms).
- Afsnit og citater deles i sætninger som svarenes oplæsning (`SpeechSentenceSplitter`) og renses med `SpeechText.FromMarkdown` (links bliver deres tekst, adresser, kildehenvisninger, fremhævning og emojis forsvinder).
- Punkter i lister er sætninger med en kort pause efter (200 ms).
- **En tabel** (step 59) læses med en fast teknik:
  1. "Der er en tabel vedrørende {titel} med {n} rækker." ("med én række", "uden rækker", og uden titel "Der er en tabel med …").
  2. "Kolonnerne er Post, Beløb og Note." ("Kolonnen er …", og udeladt, når kolonnerne ingen navne har).
  3. Én række ad gangen med kolonnernes navne: "Række 1: Post: Løn, Beløb: 100 kr.". Tomme celler og tomme rækker springes over, og rækkerne tælles uden dem.
  4. "Tabellen er slut." med en pause efter (700 ms).
  - **Titlen** findes i denne rækkefølge: en billedtekst lige før eller lige efter tabellen ("Tabel 1: Budget", "Tabel 2 – Udgifter", "Table 3. Costs", og uden kolon eller streg kun en titel på højst 12 ord, der ikke slutter som en sætning, så "Tabel 1 viser, at …" læses som tekst), en linje med kun fed tekst lige før (højst 12 ord), og ellers overskriften lige før. Står billedteksterne før den første tabel med en, bruges kun billedtekster før, og omvendt. En billedtekst og en fed linje, der er brugt som titel, læses ikke op. En overskrift læses stadig.
- En kodeblok læses ikke. Der siges "Her er en kodeblok, som springes over."
- En vandret linje giver en pause.
- **Fodnoter** (step 59): henvisningerne i teksten (`[^1]`) læses ikke, og selve fodnoterne (`[^1]: …`) læses som "Fodnote 1: …".
- **Indholdsfortegnelsen** (step 59): en linje læses uden prikker som "Indledning, side 3." eller bare "Indledning.".

## Dokumentets dele (step 59)
`ReadAloudText.Read(markdown, abbreviations)` giver sætningerne og delene (`ReadAloudContentDto`). Hver del (`ReadAloudPartDto`) har slagsen (`ReadAloudPartKind`), titlen, første og sidste sætning (begge med), antallet og den del, den ligger i (`Parent`). Hver sætning har `Part`: den inderste del, den hører til.

| Slags | Hvad | Hvor langt | Antal |
|---|---|---|---|
| `Section` | Fra en overskrift til næste overskrift. Teksten før den første overskrift er et afsnit uden titel. | Til næste overskrift | Sætninger |
| `TableOfContents` | En overskrift som "Indholdsfortegnelse", "Indhold", "Indholdsoversigt", "Contents" eller "Table of contents", eller mindst 3 linjer i træk, der ligner en indholdsfortegnelse (prikker, … eller tabulator og et sidetal til sidst, eller et link til et afsnit i dokumentet, `[Indledning](#indledning)`) | Til næste overskrift på samme eller et højere niveau, eller til linjerne holder op | Linjer |
| `Table` | En tabel med sin titel. Ligger altid i et afsnit eller en anden del. | Tabellen | Rækker |
| `References` | En overskrift, hvor alle ord (uden "og", "and" og "&") er kilder, kildeliste, kildefortegnelse, litteratur, litteraturliste, referencer, referenceliste, bibliografi, noter, fodnoter, slutnoter eller de engelske ord. Fodnoter uden for sådan en overskrift er delen "Fodnoter" i det afsnit, de står i. | Til næste overskrift på samme eller et højere niveau | Poster og fodnoter |
| `Appendix` | En overskrift, der begynder med ordet "Bilag", "Appendiks" eller "Appendix" | Til næste overskrift på samme eller et højere niveau | Sætninger |

Et nummer foran overskriften ("7. Referencer") og et kolon efter den tæller ikke med. Overskrifter inde i en indholdsfortegnelse, en kildeliste eller et bilag laver ingen nye dele. Dele uden sætninger kommer ikke med. `ReadAloudText.From(content, start)` giver delene fra sætningen `start` med pladserne regnet om. Delene bruges til at spørge om at springe dele over (step 60) og til at springe over undervejs (step 61).
- **Det, stemmen siger** (step 57): hver sætning har både teksten (`Text`, som den står uden Markdown) og det, stemmen siger (`Spoken`), lavet med `SpeechNormalizer` i `managers/Conversations/`: forkortelser skrives ud ("mvh" bliver "med venlig hilsen", "f.eks." "for eksempel"), tal bliver til ord ("2026" bliver "to tusind og seksogtyve", "1985" "nitten hundrede og femogfirs"), og tegn bliver til pauser eller ord (parenteser bliver til komma, "2020 - 2026" bliver "2020 til 2026", "§ 5" bliver "paragraf 5"). Beløb, procent, enheder, datoer, klokkeslæt og telefonnumre læses, som man siger dem. `Sentences(markdown, abbreviations)` tager forkortelserne (standard: de indbyggede, `SpeechAbbreviationMatcher.BuiltIn`). Manageren giver brugerens egne forkortelser først (`SpeechVocabulary.ForUserAsync`, step 58), hentet én gang pr. oplæsning.

## Spørgsmålet og oplæsningsprofilen (step 60)
Før oplæsningen starter, spørges der om det, der kan springes over, men kun om det, dokumentet har (`ReadAloudSkipping`): indholdsfortegnelsen (`TableOfContents`), tabellerne (`Table`), kildelisten med noter og fodnoter (`References`) og bilagene (`Appendix`). Afsnit spørges der aldrig om. Starter oplæsningen ved en overskrift, spørges der kun om delene derfra, og ikke om den del, oplæsningen starter i: den har brugeren selv valgt.

Gangen i `PrepareAsync`:
1. Profilen hentes (eller laves) og får dokumentets data igen: navn, sti, ord, sætninger, skøn i minutter og delene (højst 200, titler højst 200 tegn), og hashen af teksten.
2. **Med svar** (`Skip` er sat, en tom liste = læs det hele): hver slags, dokumentet har, får `skip` eller `read`, og slagsene i svaret, som dokumentet ikke har, får også `skip`, så de huskes til næste version af dokumentet. `answeredAt` sættes.
3. **Uden svar**: har dokumentet en slags, brugeren ikke har svaret på, eller beder brugeren om at blive spurgt igen (`AskAgain`), så gemmes profilen, og udfaldet er `NeedsAnswer` med spørgsmålet. Fx "Dokumentet har en indholdsfortegnelse og 2 tabeller. Sidst sprang jeg tabellerne over. Skal jeg springe nogen af dem over?". Med én slags: "Skal jeg springe tabellen over?".
4. **Ingen løkke:** er brugeren lige spurgt om dokumentet på forbindelsen (`RecentlyAsked`, fra `ReadAloudSession`), spørges der ikke igen, heller ikke med `AskAgain`. Valgene fra profilen bruges, og det, brugeren ikke har svaret på, læses op uden at blive gemt som et valg.
5. Det, der springes over, tages ud med `ReadAloudText.Skip`, `lastReadAt` sættes, og profilen gemmes.

`ReadAloudText.Skip(content, skip, abbreviations)` gør hver del, der springes over, til én kort sætning, der siger det, så brugeren ved, hvor oplæsningen er: "Indholdsfortegnelsen springes over.", "En tabel vedrørende Budget springes over.", "Fodnoterne springes over.", "Afsnittet Kilder springes over." og "Bilag 1: Data springes over." (`SkipNotice`). Ligger en del, der springes over, i en anden, der også springes over (en tabel i et bilag), nævnes kun den yderste. Dele inde i en del, der springes over, forsvinder, og pladserne regnes om.

**Skabelonen** (`ReadAloudProfileData`, gemt som JSON med `ReadAloudProfileTemplate`): camelCase, slagsene og valgene som tekst og alle felter med, også dem, der er `null`.

```json
{
  "template": 1,
  "document": {
    "name": "Rapport.md",
    "path": "Dokumenthotel/Rapport.md",
    "words": 1250,
    "sentences": 96,
    "estimatedMinutes": 9,
    "parts": [
      { "kind": "section", "title": "Rapport", "count": 2 },
      { "kind": "tableOfContents", "title": "Indholdsfortegnelse", "count": 6 },
      { "kind": "table", "title": "Budget", "count": 12 },
      { "kind": "appendix", "title": "Bilag 1: Data", "count": 20 }
    ]
  },
  "choices": {
    "tableOfContents": "skip",
    "tables": "read",
    "references": null,
    "appendices": "skip",
    "answeredAt": "2026-12-05T09:30:00Z"
  },
  "lastReadAt": "2026-12-05T09:30:12Z"
}
```

`null` i `choices` betyder, at brugeren ikke er spurgt om den slags. En profil, der ikke kan læses, begynder forfra.

## Faldgruber
- `ReadAloudText` læser blokkene fra `MarkdownReader` én gang. Titlerne på tabellerne findes først, så en billedtekst efter en tabel ikke læses, før tabellen kommer.
- Stemmen får `Spoken`, og ekko-filteret (`AssistantSpeech`) får `Text`, fordi **Tale ind** skriver tal med cifre. Overskrifterne (`fromHeading`) findes også på `Text`. Skønnet over minutter regnes på `Spoken` ("1.250 kr." er fem ord).
- Selve oplæsningen (vinduet af sætninger foran browseren, pause, fortsæt, spring over (step 61), stop og hvor langt den er) styres af `ReadAloudSession` i `infrastructure/Realtime/`, én pr. realtidsforbindelse. Manageren ved intet om forbindelsen. Spring over bruger delene fra `PrepareAsync`: resten af den inderste del ved sætningen, der spilles, springes over, eller resten af afsnittet, når sætningen ikke ligger i en del.
- `SynthesizeAsync` finder stemmen for hver sætning. Det er tre små opslag, og en ændring af stemmen eller hastigheden slår igennem i næste sætning.
- Spørgsmålet går til modellen, ikke til brugeren direkte: værktøjet **Læs dokument op** svarer med `started: false` og spørgsmålet, modellen stiller det med sine egne ord og kalder igen med `skip`. Værktøjet husker på forbindelsen, at brugeren er spurgt (`ReadAloudSession.MarkAsked`, i 10 minutter, eller til en oplæsning af dokumentet starter).
- Manageren kalder ikke andre managers (`managers.md` regel 6). Stien findes med repositories direkte, som i `DocumentManager`.
