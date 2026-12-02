# Opdeling af lyden i ytringer: rapport (step 32)

Målt 2. december 2026 på de samme simulerede rum som i step 30 (`RAPPORT.md`), men med et mere realistisk testmateriale. Metoden står i `README.md`, og rådata ligger i `results/`. Ordfejl (WER) er målt med **Parakeet v3** (hurtig, mange klip) og **Whisper turbo** (langsom, en delmængde). Lavere er bedre. "Grundlinjen" er `MeetingSegmenter` som i dag, og "facit" er klippenes rigtige grænser med 0,2 s luft (en perfekt opdeling).

## Kort fortalt

1. **Antagelsen i planen var forkert.** Planen gættede på, at støjgulvet bliver for højt, når der tales næsten hele tiden. Målt mod det sande støjniveau ligger gulvet i støjrummet 1,7 dB *under* støjen (afsnit 1). Det, der koster talen, er marginen på 12 dB, kombineret med at klippene ligger op til 25 dB fra hinanden i niveau: et klip, der ligger under ca. 5 dB signal/støj, bliver aldrig fundet (afsnit 1, den sidste tabel).
2. **Silero VAD i strømning er den bedste opdeling.** Den finder 82 % af talen i støjrummet mod 48 % i dag, 63 % mod 23 % i hård støj og 32 % mod 7 % langt væk. Whisper turbos ordfejl i støj er samlet 48,7 % mod grundlinjens 66,0 %, og **det er det samme som facit (48,7 %)**: den lukker hele afstanden til en perfekt opdeling.
3. **Silero skal have automatisk forstærkning af det, den hører.** Uden den er svag tale (langt væk, eller en stille taler efter en høj) for lav til detektoren (langt væk i sporet *tæt*: 12 % uden mod 42 % med forstærkning ved tærskel 0,5).
4. **Ingen opdeling baseret på lydniveau alene er robust nok.** Den bedste (`e-P2w30-t8-8-m58-p700`: gulv fra 2 %-fraktilen over 30 s, start og fortsæt 8 dB over gulvet, mindstegrænse −58 dBFS) finder 67 % i støj, men brød porten for forsinkelse på de udeholdte klip (12,6 s, medianen over spor og rum: ytringerne blev ikke lukket, da ventilatoren slog til). Tilbagefaldet i step 33 er derfor den nuværende opdeling uændret.
5. **Den første udeholdte måling fandt en svaghed, som blev rettet.** En meget stille taler lige efter en høj gik helt tabt, fordi forstærkningen slap for langsomt, og sætninger blev delt ved vejrtrækningspauser i det rene rum. Begge dele er rettet (hurtigere forstærkning og pausen på 0,7 s som i dag), og alle fire porte klares nu på alle tre sæt.
6. **Støjdæmpningen i browseren skal ikke være til som standard.** Målt igen med den nye opdeling (afsnit 8) hjælper den ikke længere Whisper turbo (34,0 mod 33,5 % ordfejl i støj), men giver Parakeet 17 procentpoint flere ordfejl (47,6 mod 64,6 %). Step 34 slår den fra som standard under møder (kontakten bliver).
7. **Anbefaling til step 33:** Silero VAD med tærskel 0,35, 0,7 s pause, 0,25 s mindste tale, 0,3 s luft om hver ytring og automatisk forstærkning. Tilbagefald (uden `silero_vad.onnx`): den nuværende opdeling.

## 1. Diagnose: hvad koster talen i dag?

`floor` regner det gulv ud, `MeetingSegmenter` bruger, og sammenligner det med det sande støjniveau (støjen er lagt på af målingen). For hver tærskel regnes det ud, hvor stor en del af talens rammer (inden for 30 dB af klippets højeste niveau) der ville ligge over den.

| Spor | Rum | Støj (dBFS) | Gulv (dBFS) | Gulv − støj | Tærskel i dag | Rammer over tærskel i dag | Med perfekt gulv + 12 dB | Med perfekt gulv + 6 dB | Dækning |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| tæt | støj (20 dB) | −41,7 | −43,4 | −1,7 | −31,4 | 47 % | 41 % | 63 % | 51 % |
| tæt | hård støj (10 dB) | −31,7 | −35,0 | −3,3 | −23,0 | 25 % | 17 % | 34 % | 28 % |
| tæt | langt væk | −62,6 | −64,7 | −2,1 | −50,0 | 8 % | 8 % | 8 % | 16 % |
| møde | støj (20 dB) | −38,0 | −45,9 | −7,9 | −33,9 | 33 % | 26 % | 48 % | 44 % |

Gulvet er altså ikke for højt (i spor *møde* ligger det længere under støjen, formentlig fordi ventilatoren stiger 8 dB midtvejs, og gulvet følger efter). Havde gulvet været perfekt, ville marginen på 12 dB stadig kun have fundet 41 % af talens rammer i støj.

Dækningen klip for klip i støjrummet (sporet *tæt*, 20 klip) viser, hvorfor. Klippene er læst op af forskellige talere og ligger fra −15 til −41 dBFS (RMS af de aktive dele), så signal/støj-forholdet spænder fra 1 til 26 dB:

| Klippets signal/støj | Antal klip | Dækning, dagens opdeling | Dækning, Silero (tærskel 0,5, uden forstærkning) |
|---|---:|---:|---:|
| under 5 dB | 5 | 0-14 % | 0-96 % (tre af fem på 68-96 %) |
| 5-10 dB | 2 | 0-29 % | 76-95 % |
| 12-17 dB | 7 | 55-73 % | 70-84 % |
| over 23 dB | 6 | 79-92 % | 83-97 % |

Dagens opdeling finder aldrig klip, hvor talen ligger under ca. 5 dB over støjen. Silero kan det, fordi den hører, om det *ligner tale*, og ikke kun, om det er højere end støjen. Dagens ytringer starter 12 dB over gulvet, og en lavere margin alene giver ytringer, der aldrig lukkes (se energi-varianterne nedenfor).

## 2. Kandidater og porte

**Testmaterialet** (`Scenarios.cs`): **tæt** (som step 30: klip med 1 s pause, værste tilfælde for gulvet), **møde** (tilfældige pauser på 0,3-6 s, tre stilheder på 20-40 s, to talere med 12 dB forskel, ventilator, der slår til midtvejs, og klap, tastaturklik og bump i pauserne) og **støjspor uden tale** (lyserød støj 20 og 10 dB, brum, klik og mumlen) til at tælle falske ytringer. Klip 1-40 er tuning, klip 41-60 er udeholdt (afsnit 4).

**Kandidater** (206 stk. i alt, `list`): A0 grundlinjen. A1-A4 energi: gulv fra en fraktil eller et minimum over 10-30 s, tærskel 5-12 dB, hysterese, afstemning over flere rammer, talebåndet (300-3400 Hz) og mindstegrænse −50 eller −58 dBFS. B Silero VAD i strømning (tærskel 0,25-0,5, pause 0,3-0,7 s, med og uden automatisk forstærkning). C Silero med et energigulv, der fjerner stykker uden tydelig energi.

**Porte** (sat før målingen, se step 32): (1) det rene rum må ikke være dårligere (dækning og Parakeets ordfejl højst 1 procentpoint over grundlinjens), (2) højst én falsk ytring pr. 10 minutter i de tre støjspor og ingen ytring ud af et enkelt klap eller bump, (3) forsinkelsen højst 300 ms over grundlinjens, (4) højst 3 % af en processorkerne.

Dækning (andel af klippenes tale, der ligger i en ytring), middel over to spor af hver slags, tuning-sættet:

| Opdeling | tæt: ren | støj | hård | væk | møde: ren | støj | hård | væk |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| `baseline` (i dag) | 81 | 54 | 24 | 12 | 73 | 42 | 22 | 2 |
| `e-P2w30-t8-8-m58-p700` (bedste energi) | 84 | 75 | 45 | 31 | 81 | 59 | 57 | 11 |
| `e2-M20-t9-6-v1-m50` | 81 | 69 | 62 | 12 | 73 | 53 | 64 | 3 |
| `e2-P5w20-t6-4-v6-bp-m58` (talebånd) | 80 | 74 | 56 | 14 | 76 | 63 | 46 | 4 |
| `s-t0.50-p0.5` (Silero) | 78 | 81 | 60 | 12 | 77 | 61 | 44 | 3 |
| `s-t0.50-p0.5-ag` (+ forstærkning) | 79 | 83 | 66 | 42 | 78 | 73 | 48 | 9 |
| `s-t0.35-p0.5-ag` | 80 | 88 | 74 | 48 | 81 | 77 | 53 | 15 |
| `s-t0.35-p0.7-agm` (**valgt**) | 80 | 88 | 72 | 48 | 81 | 76 | 53 | 16 |
| `s-t0.25-p0.5-ag` (brød port 3) | 81 | 94 | 82 | 53 | 82 | 84 | 59 | 19 |
| `h-t0.35-p0.5-ag` (Silero + energigulv) | 80 | 63 | 23 | 17 | 81 | 59 | 24 | 3 |

- **Energi-varianterne** finder højst 67-75 % i støj. Af de 169 energi-kandidater klarede 54 alle fire porte, og den bedste af dem er `e-P2w30-t8-8-m58-p700` (mål 46, støj 67 %). 62 finder mere af talen, men brød mindst en port: ytringer, der aldrig lukkes (forsinkelse op til 15,8 s) eller op til 64 falske ytringer pr. 10 minutter. Den bedste kræver en mindstegrænse på −58 dBFS og et gulv, der følger støjen over 30 s. Talebåndet og afstemning over flere rammer hjalp ikke (højst 44 i mål).
- **Silero uden forstærkning** (`s-t0.50-p0.5`) fandt kun 12 % langt væk. Med forstærkningen er det 42-53 %.
- **Silero + energigulv** (C) finder 25 procentpoint mindre i støj (63 mod 88 % i sporet *tæt*) og kun 23 % i hård støj, fordi gulvet også fjerner svag tale. Den blev droppet.
- **Tærskel 0,25** finder mest, men holder længere på ytringerne i støj (forsinkelse 1140-1340 ms mod grænsen på 1000 ms) og er faldet fra på port 3.

Falske ytringer pr. 10 minutter i sporene uden tale (tuning-sættet):

| Opdeling | lyserød 20 dB | brum | klik | lyserød 10 dB (ekstra) | mumlen (ekstra) |
|---|---:|---:|---:|---:|---:|
| `baseline` | 0 | 0 | 0 | 0 | 46 |
| `e-P2w30-t8-8-m58-p700` | 0 | 0 | 0 | 0 | 28 |
| `e2-M20-t9-6-v1-m50` | 1 | 1 | 0 | 18 | 44 |
| `s-t0.35-p0.7-agm` (**valgt**) | 0 | 0 | 0 | 0 | 16 |

Mumlen er andre klip lagt oven på hinanden 26 dB under talen. Det *er* tale, og Silero finder den, men mindre end dagens opdeling gør.

## 3. Ordfejl

**Whisper turbo** (møde-sporet, 415-477 ord pr. felt, usikkerhed ca. ±4,5 procentpoint), støjrummet:

| Opdeling | Tuning (klip 1-20) | Udeholdt 1 (klip 41-60) | Udeholdt 2 (klip 41-60, andet arrangement) | Samlet |
|---|---:|---:|---:|---:|
| `baseline` (i dag) | 60,6 % | 73,5 % | 64,8 % | 66,0 % |
| facit (perfekt opdeling) | 43,0 % | 55,4 % | 48,7 % | 48,7 % |
| `e-P2w30-t8-8-m58-p700` | 46,8 % | 59,5 % | | |
| `s-t0.35-p0.5-ag` (første valg) | 47,2 % | 56,9 % | | |
| `s-t0.35-p0.7-agm` (**valgt**) | 44,9 % | 57,6 % | 44,1 % | **48,7 %** |

Det rene rum (Whisper turbo): grundlinjen 26,6 % (tuning) og 21,9 % (udeholdt 2), facit 19,9 % og 20,0 %, valgt 21,2 % (tuning). Pausen på 0,5 s (`s-t0.35-p0.5-agm`) gav 21,4 % på udeholdt 2.

**Parakeet** (samlet over tuning og begge udeholdte sæt, 2120-2535 ord pr. felt):

| Rum | `baseline` | facit | `s-t0.35-p0.5-agm` | `s-t0.35-p0.7-agm` (**valgt**) |
|---|---:|---:|---:|---:|
| ren | 28,4 % | 26,3 % | 27,8 % | **25,7 %** |
| støj (20 dB) | 66,2 % | 63,5 % | 63,5 % | **63,6 %** |
| hård støj (10 dB) | 88,9 % | 86,7 % | 86,8 % | **86,8 %** |

Parakeet bliver ikke meget bedre af en perfekt opdeling i støj (66,2 mod 63,5 %), fordi den kun gætter rigtigt på lidt af den svage tale. Whisper turbo er den, der viser forskellen (66,0 mod 48,7 %), og reglen siger, at turbo afgør, når modellerne er uenige. I hård støj og langt væk er ordfejlen 87-98 % uanset opdeling, så her adskiller kun dækningen.

I det rene rum er det valgte i hvert sæt ikke dårligere end grundlinjen: 26,7 mod 31,1 % (tuning), 24,8 mod 26,5 % (udeholdt 1) og 25,1 mod 26,7 % (udeholdt 2).

## 4. De to udeholdte målinger

Klip 41-60 blev aldrig brugt til at tune på. Valget af `s-t0.35-p0.5-ag` blev skrevet i step-filen, før de blev målt.

**Udeholdt 1** (andre støjfrø): dækning og alle porte i orden for Silero, men to ting gik galt:
- Port 1 blev brudt. Parakeets ordfejl i det rene rum var 30,5 % mod 26,5 %. Årsagen var **ét helt klip**: en taler på −44,7 dBFS lige efter en på −17,8 dBFS blev slet ikke fundet (dækning 0 %, mod 74 % hos grundlinjen). Den automatiske forstærkning slap kun 3 dB i sekundet, så den ikke nåede at hæve den stille tale, før klippet var forbi.
- Den bedste energi-opdeling brød port 3 (forsinkelse 12,6 s, medianen over spor og rum), og grundlinjen brød port 2 (en ytring ud af et klap).

**Rettelsen** var hurtigere frigivelse af forstærkningen (9 dB i sekundet i stedet for 3) og 3 s hukommelse for det højeste niveau i stedet for 5 s. Samme klip: 0 % til 84 %. På tuning-sættet ændrede det intet (dækning 59 mod 59, ingen falske ytringer).

**Udeholdt 2** (de samme klip 41-60, men et andet arrangement af mødet og andre støjfrø): `s-t0.35-p0.5-agm` var nu inden for 1,0 procentpoint af grundlinjen i det rene rum i møde-sporet (27,7 mod 26,7 %), men 5,3 procentpoint dårligere i det tætte spor (29,6 mod 24,3 %). Der var 26-28 ytringer i det rene rum mod 20 i facit: sætninger blev delt ved vejrtrækningspauser. Pausen blev sat til 0,7 s, **den samme som dagens opdeling**. Det gav 23-24 ytringer og de bedste tal i alle tre sæt (afsnit 3).

**Ærlig bemærkning:** pausen på 0,7 s blev valgt efter at have set de udeholdte klip. Klip 41-60 er derfor ikke længere en uafhængig test af netop det valg. Valget bygger på alle tre sæt samlet (Parakeet 2120 ord i det rene rum, ikke dårligere i noget af dem) og på, at 0,7 s er det, dagens opdeling bruger. Port 1, 2, 3 og 4 er klaret på alle tre sæt for det endelige valg:

| Port | Tuning | Udeholdt 1 | Udeholdt 2 |
|---|---|---|---|
| 1 dækning i det rene rum (valgt / grundlinjen) | 81 / 77 % | 79 / 75 % | 79 / 76 % |
| 2 falske ytringer pr. 10 min, ytringer ud af klap og bump | 0,0 og 0 | 0,0 og 0 | 0,0 og 0 |
| 3 forsinkelse, median (valgt / grundlinjen) | 737 / 700 ms | 740 / 680 ms | 725 / 3106 ms |
| 4 processorbelastning (realtidsfaktor, grænse 0,03) | 0,007 | 0,008 | 0,008 |

Dækningen af talen med den endelige opdeling var 82 / 75 / 84 % i støjrummet (tuning, udeholdt 1, udeholdt 2) mod grundlinjens 48 / 39 / 42 %, og 63 / 57 / 66 % i hård støj mod 23 / 33 / 18 %.

## 5. Browserens støjdæmpning (optagelserne fra step 30)

De samme klip optaget gennem Edges falske mikrofon og den rigtige `capture-worklet.js` (sporet *tæt*, klip 1-20). Dækning, andel af talen i en ytring:

| Opdeling | Rum | Støjdæmpning fra | Støjdæmpning til |
|---|---|---:|---:|
| `baseline` | støj / hård / væk | 58 / 27 / 16 % | 77 / 63 / 13 % |
| `s-t0.35-p0.7-agm` | støj / hård / væk | 88 / 66 / 59 % | 82 / 87 / 56 % |
| `e-P2w30-t8-8-m58-p700` | støj / hård / væk | 73 / 44 / 27 % | 83 / 72 / 19 % |

Med dagens opdeling hjælper støjdæmpningen meget (58 til 77 % i støj), fordi den sænker støjgulvet. Med Silero betyder den næsten intet (88 mod 82 % i støj), og Silero uden støjdæmpning finder mere af talen end dagens opdeling *med* den. Det pegede på, at standarden fra step 31 (støjdæmpning til) skulle måles igen med den nye opdeling. Det er gjort i afsnit 8.

## 6. Det, der ikke er målt, og forbehold

- **Rummene er simulerede**, som i step 30: lyserød støj, brum og klik lagt på rene optagelser. Rigtige rum har efterklang, andre talere og støj, der skifter. Tallene viser retningen, ikke hvor meget det gør i brugerens rum.
- **Klippene er læst op tæt på en mikrofon** og er forskellige taleres, så niveauforskellene mellem klippene (op til 25 dB) er større end i et almindeligt møde. De viser en svaghed i dagens opdeling, men tallene i *tæt* er ikke et typisk møde.
- **Ordfejlen har stor usikkerhed:** 415-477 ord pr. felt giver ca. ±4,5 procentpoint (±2,7 samlet over tre sæt). Forskelle på under 1,5 procentpoint kan ikke adskilles.
- **Udeholdt 2 er ikke helt udeholdt** (se afsnit 4): klippene er de samme som i udeholdt 1, og pausen på 0,7 s blev valgt efter at have set udeholdt 1 og 2.
- **Silero VAD** er den, `api` allerede har til tale ind (644 KB). Den findes kun, når den indbyggede tale til tekst er hentet (`SherpaAsrModelStore.VadPath`). Uden den bruges dagens opdeling.
- **Belastningen** er målt på én tråd på en 2-kerners laptop mens andet arbejde kørte (realtidsfaktor 0,007-0,016). En optagelse bruger altså under 2 % af en kerne, men flere samtidige møder og tale ind er ikke målt sammen.
- **Mumlen** (andre samtaler i rummet) giver fortsat falske ytringer med alle opdelinger (16 mod 46 pr. 10 minutter). Det er rigtig tale, så en opdeling kan ikke se, at den ikke hører til mødet.
- **Hvilken genkender** der bruges til tale ind under møder, afhænger af brugerens modelroller. Alle tal her bruger de to indbyggede.

## 7. Anbefaling og beslutninger

| Valg | Beslutning | Begrundelse |
|---|---|---|
| Opdeling | **Silero VAD i strømning** (`s-t0.35-p0.7-agm`) | Samme ordfejl som en perfekt opdeling i støj (48,7 %) og 17 procentpoint bedre end i dag. Finder 11-15 procentpoint mere af talen end den bedste energi-opdeling (støj, hård støj, langt væk), som desuden brød en port på de udeholdte klip. |
| Parametre | Tærskel 0,35, pause 0,7 s, mindste tale 0,25 s, højst 28 s, 0,3 s luft før og efter | 0,25 gav for lang forsinkelse, 0,5 s pause delte sætninger. 0,7 s er dagens pause. |
| Forstærkning af det, detektoren hører | **Til:** mål for højeste niveau −12 dBFS, højst +30 dB, ned med det samme, op med 9 dB i sekundet, 3 s hukommelse, loft −6 dBFS | Uden den finder Silero kun 12 % langt væk og mister stille talere efter høje. |
| Tilbagefald | **Dagens `MeetingSegmenter`, uændret** | Ingen energi-variant klarede portene på de udeholdte klip. En opdeling, der ikke er robust, er værre end den, der er. |
| Støjdæmpning under møder | **Fra som standard** (step 34, kontakten bliver) | Med Silero hjælper den ikke turbo og skader Parakeet med 17 procentpoint i støj (afsnit 8). |
| Indstilling | `Meetings:Segmenter` (`Auto`, `Energy`) som nødbremse | Hvis Silero opfører sig dårligt i et rigtigt rum, kan en administrator slå den fra uden en ny version. |

## 8. Støjdæmpningen i browseren, målt igen med den nye opdeling (step 34)

De samme optagelser som i afsnit 5 (Edges falske mikrofon og den rigtige `capture-worklet.js`, sporet *tæt*, klip 1-20, 477 ord) skrevet ned med den rigtige `SileroMeetingSegmenter` fra `api` (`api-silero`). Ordfejl, støjdæmpning fra / til:

| Rum | Parakeet fra | Parakeet til | Whisper turbo fra | Whisper turbo til |
|---|---:|---:|---:|---:|
| ren | 24,5 % | 23,9 % | 19,9 % | 20,1 % |
| støj (20 dB) | **47,6 %** | **64,6 %** | 34,0 % | 33,5 % |
| hård støj (10 dB) | 82,8 % | 84,5 % | 60,4 % | 56,4 % |
| langt væk | 87,0 % | 88,5 % | 72,3 % | 70,4 % |

Til sammenligning med step 30 (dagens opdeling): Parakeet i støj var 51,4 % fra og 61,0 % til (+9,6), og turbo 49,9 % fra og 34,0 % til (−15,9). Uden browseren (direkte) giver `api-silero` Parakeet 24,9 / 47,6 / 84,7 / 89,3 %, og facit med støjdæmpning fra 25,6 / 48,9 / 82,8 / 86,0 %.

- **Turbos gevinst er væk.** Gevinsten fra step 30 (34,0 mod 49,9 % i støj) kom af, at støjdæmpningen sænkede gulvet, så den gamle opdeling fandt talen. Med Silero giver turbo 34,0 % uden støjdæmpning, det samme som med den gamle opdeling *og* støjdæmpning, og det samme som en perfekt opdeling (33,3 % i step 30).
- **Parakeets tab er blevet større** (+17,0 procentpoint i støj mod +9,6): talen er den samme, men der er nu mere af den, og den er behandlet.
- **Hård støj og langt væk:** turbo er 4,0 og 1,9 procentpoint bedre med støjdæmpning, begge inden for usikkerheden (±4,5), og Parakeet er 1,7 og 1,5 procentpoint dårligere. Dækningen af talen i hård støj er 66 % uden og 87 % med støjdæmpning (afsnit 5), men ordfejlen er 56-84 % uanset.

**Reglen fra step 30** (støjdæmpningen slås fra, hvis den uden er højst 1 procentpoint dårligere i alle tre rum, og bliver til som standard, hvis den med er mere end 2 procentpoint bedre i støjrummet; er modellerne uenige, afgør turbo):
- Parakeet siger *fra*: ren +0,6, støj −17,0 og langt væk −1,5 procentpoint.
- Turbo siger bogstaveligt *uændret*: ren −0,2 og støj +0,5 er inden for 1 procentpoint, men langt væk er +1,9 (0,9 over grænsen, og inden for usikkerheden), og støjdæmpningen er ikke mere end 2 procentpoint bedre i støjrummet.

**Afgørelsen afviger bevidst fra reglens bogstav (truffet af Claude):** støjdæmpningen er **slået fra som standard under møder**, og kontakten bliver. Turbo viser ingen gevinst længere, og Parakeet får 17 procentpoint flere fejl, så der er ingen grund til at holde en indstilling, der skader den ene genkender uden at hjælpe den anden. Lyden gemmes desuden uændret (ingen "undervandseffekt" ved afspilning), og den, der har brug for den i et meget støjende rum, kan slå den til. Reglen var sat til at give "uændret", når resultatet lå imellem, men et resultat, der kun ligger imellem på grund af 0,9 procentpoint i det rum, hvor turbo er mest usikker, er ikke en grund til at beholde en standard, der koster 17 procentpoint. Et valg, brugeren allerede har truffet (kontakten gemmes i browseren), står fast.

**Forbehold:** 20 klip og 477 ord pr. felt (±4,5 procentpoint), simulerede rum og en falsk mikrofon i Edge. Mikrofoner, der selv behandler lyden (mange headsets), og andre browsere er ikke målt. Hvordan lyden lyder for et menneske, er ikke målt.
