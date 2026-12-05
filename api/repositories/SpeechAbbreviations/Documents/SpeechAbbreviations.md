# SpeechAbbreviations (repository)

**Formål:** Brugerens egne forkortelser til oplæsning (step 58), fx "pa" → "personaleafdelingen" eller "EU" → "E U". De går før den indbyggede liste (`managers/Conversations/SpeechAbbreviations.cs`), når dokumenter og svar læses op.
**Brug det når:** brugerens egne forkortelser skal listes, oprettes, rettes eller slettes, eller oplæsningen skal bruge dem (`SpeechVocabulary.ForUserAsync`).
**Brug det ikke til:** den indbyggede liste, som er faste data i koden.
**Tabeller/filer:** `SpeechAbbreviations` (modellen `SpeechAbbreviation`, unik på `UserId` og `Abbreviation` uden forskel på store og små bogstaver, collation `NOCASE`).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync(Guid userId)` | Brugerens forkortelser sorteret efter forkortelsen. |
| `GetByIdAsync(Guid userId, Guid id)` | Én forkortelse, eller `null`. |
| `CreateAsync(Guid userId, SaveSpeechAbbreviationDto dto)` | Opretter. `Conflict`, når brugeren allerede har forkortelsen. |
| `UpdateAsync(Guid userId, Guid id, SaveSpeechAbbreviationDto dto)` | Retter. `NotFound`, når den ikke findes, og `Conflict`, når den nye stavemåde er en anden af brugerens forkortelser. |
| `DeleteAsync(Guid userId, Guid id)` | `true`, hvis rækken fandtes. |
| `DeleteAllForUserAsync(Guid userId)` | Sletter alle brugerens forkortelser. Bruges af `managers/UserData/`. |

## Faldgruber
- Mellemrum i forkortelsen fjernes, før den gemmes og sammenlignes ("f. eks." bliver "f.eks."). Oplæsningen tillader alligevel et mellemrum efter hvert punktum.
- Om en forkortelse skelner mellem store og små bogstaver, gemmes ikke: det afgøres af stavemåden (kun store bogstaver, fx "EU", passer kun med store bogstaver). Se `SpeechVocabulary`.
