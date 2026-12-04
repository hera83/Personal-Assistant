# Knowledge (manager)

**Formål:** Gør brugernes dokumenter søgbare: nye, rettede og gendannede Markdown-filer (fra step 54 er alle dokumenter Markdown, og filer, der lige er lavet om til Markdown, indekseres igen) og PDF og DOCX fra før step 54, der endnu ikke er lavet om, deles op i afsnit, som erstatter filens gamle afsnit i søgeindekset. Afsnittenes embeddings beregnes bagefter af `managers/Embeddings/` (step 25).
**Brug det når:** baggrundsjobbet `DocumentIndexingWorker` skal behandle de filer, der venter (`IndexState = Pending`).
**Brug det ikke til:** søgning (det er `IDocumentChunkRepository.SearchAsync`) eller ændringer af filerne (det er `managers/Documents/`).
**Repositories og andet:** `IDocumentFileRepository`, `IDocumentChunkRepository` og den rene hjælper `DocumentChunker`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `IndexPendingAsync()` | Behandler op til `BatchSize` (20) filer, der venter, ældste ændring først, og returnerer antallet. Teksten læses (højst `MaxIndexChars`, 1.000.000 tegn) med `ReadTextAsync`, også teksten i PDF og DOCX (step 25, som Markdown), deles op og gemmes med `ReplaceForFileAsync`, og filen bliver `Indexed`. En PDF uden tekst (fx scannet) bliver `NotSupported` uden afsnit, og en fil, der ikke kan læses, bliver `Failed`. |

`DocumentChunker.Split(text, extension)` deler i afsnit på omkring 1.200 tegn (højst 2.000):
- **Markdown** deles ved overskrifter og tomme linjer, og hvert afsnit får overskrifterne over sig som sti (`Heading`, fx "Kundeportal POC › Arkitektur", højst 300 tegn). Så kan ord fra dokumentets titel findes i alle dets afsnit.
- **Tekst** deles ved tomme linjer og lange afsnit ved sætninger.
- **CSV** deles i rækker, og hvert afsnit starter med overskriftsrækken.

## Faldgruber
- En fil, der fejler, bliver `Failed` og logges som en advarsel ("Indexing document {FileId} failed"), så de andre filer stadig behandles. Gemmes filen igen, bliver den `Pending` igen.
- Status sættes kun, hvis filen stadig har den version, der blev læst. Er den rettet imens, forbliver den `Pending` og behandles i næste gennemløb.
- Filer i papirkurven behandles ikke, før de er gendannet.
- Mangler en fil på disken, bliver den `Failed` og logges ("the file is missing in app_files"). Ellers ville den vente for evigt, og jobbet ville behandle den igen og igen uden pause, fordi det fortsætter, så længe der kommer fulde portioner.
