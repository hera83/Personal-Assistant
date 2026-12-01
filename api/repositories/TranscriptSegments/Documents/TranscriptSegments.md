# TranscriptSegments (repository)

**Formål:** mødernes transskription (step 15): ét afsnit pr. ytring med start og slut i optagelsen (millisekunder), teksten og hvem der talte (en deltager eller assistenten). Gemmes løbende under mødet.
**Brug det når:** opgaven handler om det, der blev sagt i et møde: den løbende transskription, svar i møder, Transskription.md og værktøjerne **Find møde** og **Hent transskription**.
**Brug det ikke til:** mødet selv, noter og markeringer (det er `repositories/Meetings/`).
**Tabeller/filer:** `TranscriptSegments` (slettes med mødet via cascade). Bruger-ejet.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `AddAsync(Guid userId, CreateTranscriptSegmentDto dto)` | Gemmer et afsnit (teksten afkortes til 4000 tegn), eller `null`, hvis mødet ikke tilhører brugeren. |
| `GetForMeetingAsync(Guid userId, Guid meetingId)` | Mødets afsnit i rækkefølge efter tidspunkt. Tom for en anden brugers møde. |
| `SearchAsync(Guid userId, IReadOnlyList<string> words, int take)` | Det afsnit pr. møde, der indeholder flest af ordene, flest først (højst 500 afsnit læses). |
| `ReplaceParticipantSegmentsAsync(Guid userId, Guid meetingId, IReadOnlyList<CreateTranscriptSegmentDto> segments)` | Transskribér igen (step 16): deltagernes afsnit erstattes af de nye i én `SaveChanges`, og assistentens svar bliver. `false`, hvis mødet ikke tilhører brugeren. |
| `DeleteAllForUserAsync(Guid userId)` | Sletter alle brugerens afsnit (`managers/UserData/`). |

## Faldgruber
- Søgningen bruger `LIKE`, som i SQLite kun er uden forskel på store og små bogstaver for a-z. Ord med æ, ø og å søges derfor også med stort forbogstav og med store bogstaver. Ordene kommer fra `DocumentSearchQuery.SearchWords`.
- Det, deltagerne sagde, er persondata og må aldrig logges (`logging.md` regel 5).
