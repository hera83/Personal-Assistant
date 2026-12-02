# Lydkvalitet i mødeoptagelsen: rapport (step 30)

Målt 1.-2. december 2026 på rigtig dansk tale (FLEURS, læst op tæt på en mikrofon) i fire **simulerede** rum. Metoden står i `README.md`, og rådata ligger i `results/`. Alle tal er ordfejlprocent (WER) hos den indbyggede talegenkender i `api`: **Parakeet v3** (alle klip) og **Whisper turbo** (en delmængde, fordi den er langsom på laptoppens processor). Lavere er bedre.

## Kort fortalt

1. **Kodekken var ikke hovedproblemet, men 24 kbit/s og derunder var for lidt i støj.** Brugerens optagelse fyldte 430 KB på 3 min 30 s, altså ca. 16 kbit/s. Parakeet fik med 16 kbit/s 3-14 procentpoint flere ordfejl end med ukomprimeret lyd, og med 24 kbit/s op til 3 procentpoint flere i et støjende rum. Med **48 kbit/s** var der ingen målbar forskel til ukomprimeret lyd (højst 0,4 procentpoint dårligere i det rene rum og ikke dårligere i de to andre). 48 kbit/s fylder ca. 20 MB i timen (ukomprimeret: 115 MB i timen).
2. **Højere end 48 kbit/s giver ikke noget.** 64 kbit/s var ikke bedre, og tilstanden `AUDIO` i stedet for `VOIP` heller ikke. Lyden er 16 kHz, og modellerne bruger kun 16 kHz.
3. **Browserens støjdæmpning virker forskelligt på de to modeller.** Whisper turbo skrev 16 procentpoint færre ord forkert med den i et støjende rum (34 % mod 50 %) og 20 procentpoint færre i hård støj. Parakeet skrev 9,6 procentpoint flere forkert (61 % mod 51 %). Ingen af dem blev bedre eller dårligere i det rene rum. Reglen sat før målingen (turbo afgør, når modellerne er uenige) giver: **støjdæmpning bliver slået til som standard og bliver en indstilling.**
4. **Det største fund er opdelingen i ytringer, ikke lyden.** `MeetingSegmenter` mister meget af talen i et støjende rum: 83 % af talen kom med i det rene rum, 51 % ved 20 dB signal/støj, 28 % ved 10 dB og 16 % langt fra mikrofonen. Med en perfekt opdeling (facit) faldt turbos ordfejl fra 56 % til 33 % i støj. Støjdæmpningen ser ud til at hjælpe turbo ved at sænke støjgulvet, så opdelingen finder talen (turbo med støjdæmpning, 34 %, ligger lige ved siden af turbo med perfekt opdeling, 33 %). En bedre opdeling er det, der vil hjælpe mest, men den er ikke med i step 31.
5. **Langt fra mikrofonen hjælper intet.** En deltager langt fra mikrofonen (−47 dBFS) giver 86-95 % ordfejl uanset kodek, støjdæmpning og opdeling (72 % med perfekt opdeling). Den lyd er der ikke noget at gøre ved efter optagelsen. Her hjælper kun en bedre mikrofon.

## 1. Kodek: Ogg/Opus mod ukomprimeret lyd (Parakeet, 40 klip, 875 ord)

Lyden sendes gennem PCM16 i 16 kHz, Ogg/Opus og afkodning (den vej, **Transskribér igen** bruger) før genkendelsen. Δ er forskellen til ukomprimeret lyd i procentpoint med 95 %-konfidensinterval (parvist over klippene). Størrelsen er MB i timen for tale i denne optagelse.

| Rum | Variant | WER | Δ mod ukomprimeret | MB/time |
|---|---|---:|---:|---:|
| ren | ukomprimeret | 25,7 % | | 115 |
| ren | VOIP 16 | 28,7 % | +3,0 ± 3,6 | 6,8 |
| ren | VOIP 24 | 26,7 % | +1,0 ± 2,2 | 9,9 |
| ren | **VOIP 48** | 26,1 % | +0,3 ± 1,8 | 19,2 |
| ren | VOIP 64 | 27,9 % | +2,2 ± 2,1 | 28,8 |
| ren | AUDIO 24 | 25,6 % | −0,1 ± 2,0 | 11,1 |
| ren | AUDIO 48 | 28,2 % | +2,5 ± 2,6 | 21,7 |
| ren | AUDIO 64 | 27,0 % | +1,3 ± 2,0 | 28,8 |
| støj (20 dB) | ukomprimeret | 34,1 % | | 115 |
| støj | VOIP 16 | 41,0 % | **+7,0 ± 3,9** | 7,2 |
| støj | VOIP 24 | 37,3 % | **+3,2 ± 2,3** | 10,9 |
| støj | **VOIP 48** | 33,3 % | −0,8 ± 2,3 | 21,9 |
| støj | VOIP 64 | 34,1 % | 0,0 ± 2,1 | 29,3 |
| støj | AUDIO 24 | 36,9 % | +2,9 ± 3,1 | 11,3 |
| støj | AUDIO 48 | 36,5 % | +2,4 ± 2,2 | 22,1 |
| støj | AUDIO 64 | 34,5 % | +0,5 ± 2,3 | 29,3 |
| langt væk | ukomprimeret | 68,6 % | | 115 |
| langt væk | VOIP 16 | 83,0 % | **+14,4 ± 6,1** | 6,7 |
| langt væk | VOIP 24 | 70,4 % | +1,8 ± 4,1 | 10,4 |
| langt væk | **VOIP 48** | 61,6 % | −7,0 ± 3,3 | 21,6 |
| langt væk | VOIP 64 | 62,7 % | −5,8 ± 4,5 | 29,3 |
| langt væk | AUDIO 24 | 68,1 % | −0,5 ± 3,5 | 11,3 |
| langt væk | AUDIO 48 | 65,4 % | −3,2 ± 3,8 | 22,1 |
| langt væk | AUDIO 64 | 63,7 % | −4,9 ± 5,3 | 29,3 |

Fed Δ er forskelle, der er større end deres konfidensinterval. At kodede varianter ligger under den ukomprimerede i rummet langt væk (−7,0 ± 3,3) er ikke en fordel ved Opus. Det er mest sandsynligt, at genkenderen er uberegnelig på så svag tale, og tallene i det rum kan ikke bruges til at sige mere end "ikke dårligere".

**Whisper turbo** (20 klip, 477 ord) viste ingen forskel mellem 24 og 64 kbit/s: ren 18,4 % (ukomprimeret), 21,4 % (VOIP 24, +2,9 ± 3,7), 22,0 % (VOIP 64) og 19,1 % (AUDIO 64). Støj: 22,2 / 21,6 / 23,1 / 23,1 %. Langt væk: 32,9 / 32,7 / 30,6 / 30,8 %. Alle forskelle ligger inden for konfidensintervallet (±2,5-8,1).

**Beslutningsreglen** (sat før målingen): den laveste bitrate og tilstand, hvor WER højst er 1 procentpoint over ukomprimeret lyd i alle tre rum. Det er **VOIP 48 kbit/s** (+0,3, −0,8, −7,0). 24 kbit/s og derunder opfylder den ikke, og AUDIO er hverken bedre eller billigere end VOIP. Lyden gemmes ikke tabsfrit: 115 MB i timen ville give ca. fem gange så stor en fil uden målbar fordel.

## 2. Browserens støjdæmpning (20 klip, 477 ord)

Samme klip afspillet gennem Edges falske mikrofon og den rigtige `capture-worklet.js` (lavpasfilter på 7 kHz og nedsampling til 16 kHz), `echoCancellation: true` og `autoGainControl: false`, og så delt i ytringer og skrevet ned, som `api` gør under et møde. "Direkte" er den samme lyd uden browseren. Én kørsel pr. felt, så usikkerheden er ca. ±4,5 procentpoint (95 %, 477 ord ved en fejlprocent omkring 50).

| Rum | Model | Direkte | Støjdæmpning fra | Støjdæmpning til | Til − fra |
|---|---|---:|---:|---:|---:|
| ren | Parakeet | 24,7 % | 25,6 % | 25,6 % | 0,0 |
| ren | Whisper turbo | 21,0 % | 20,5 % | 21,2 % | +0,6 |
| støj (20 dB) | Parakeet | 60,0 % | 51,4 % | 61,0 % | **+9,6** |
| støj (20 dB) | Whisper turbo | 55,6 % | 49,9 % | 34,0 % | **−15,9** |
| hård støj (10 dB) | Parakeet | 85,3 % | 84,9 % | 88,5 % | +3,6 |
| hård støj (10 dB) | Whisper turbo | 77,8 % | 78,0 % | 58,3 % | **−19,7** |
| langt væk | Parakeet | 90,2 % | 89,1 % | 94,6 % | +5,5 |
| langt væk | Whisper turbo | 86,4 % | 85,7 % | 87,2 % | +1,5 |

**Beslutningsreglen** (sat før målingen): støjdæmpningen slås fra, hvis den ikke gør mere end 1 procentpoint dårligere i nogen af rummene, og den bliver slået til som standard og en indstilling, hvis den er mere end 2 procentpoint bedre i støjrummet. Parakeet siger "fra" (ingen forbedring nogen steder, +9,6 i støj), Whisper turbo siger "til" (−15,9 i støj). Er modellerne uenige, afgør turbo, fordi den er det, en server med mange kerner bruger til tale ind. **Støjdæmpningen er derfor til som standard og kan slås fra under Indstillinger → Enheder og tilladelser.** Hvordan lyden lyder for et menneske, er ikke målt.

## 3. Opdelingen i ytringer

`MeetingSegmenter` deler lyden i ytringer ud fra lydniveauet: støjgulvet er niveauet, 10 % af lyden de seneste 10 sekunder ligger under, og en ytring starter 12 dB over det. Når der tales næsten hele tiden, som i testmaterialet (klip efter hinanden med 1 s pause), ligger 10 %-fraktilen oppe i selve talens svage dele, så gulvet bliver for højt, og hele sætninger bliver ikke fundet.

Andel af klippenes tale, der kommer med i en ytring (direkte lyd uden browser, og med Edges støjdæmpning fra og til):

| Rum | Direkte | Støjdæmpning fra | Støjdæmpning til |
|---|---:|---:|---:|
| ren | 83 % | 82 % | 81 % |
| støj (20 dB) | 51 % | 58 % | 77 % |
| hård støj (10 dB) | 28 % | 27 % | 63 % |
| langt væk | 16 % | 16 % | 13 % |

(I det rene rum mangler de 17 % talens egen stilhed i begyndelsen og slutningen af klippene, så 83 % er det, der er at sammenligne med.)

**Hvad en bedre opdeling kunne give** (Whisper turbo, 20 klip, direkte lyd uden browser):

| Rum | Som `api` gør i dag | Perfekt opdeling (facit) | Silero VAD på hele sporet |
|---|---:|---:|---:|
| ren | 21,0 % | 19,5 % | 29,4 % |
| støj (20 dB) | 55,6 % | **33,3 %** | 51,6 % |
| langt væk | 86,4 % | 72,3 % | 80,9 % |

En perfekt opdeling ville fjerne 22 procentpoint ordfejl i støj. At give hele sporet til genkenderen med Silero VAD hjælper kun lidt og er dårligere i det rene rum (29 % mod 21 %), så det er ikke løsningen. En ny opdeling skal laves og måles for sig, fx med et lavere gulv (en lavere fraktil eller et minimum over længere tid), og det er **ikke med i step 31**.

## 4. Det, der ikke er målt, og forbehold

- **Rummene er simulerede:** lyserød støj lagt på rene optagelser, og talen dæmpet i computeren. Rigtige rum har efterklang, flere talere og støj, der skifter. Tallene viser, hvilken vej det peger, ikke hvor meget det gør i brugerens rum.
- **Brugerens egen optagelse** (3 min 30 s, 430 KB) er ikke målt og kan ikke gøres om: den er gemt med 16 kbit/s, og originalen findes ikke længere.
- **Browser-målingen er én kørsel pr. felt** og er derfor usikker (ca. ±4,5 procentpoint). Det, der er klart, er turbos 16-20 procentpoint i støj og at ingen af modellerne bliver dårligere eller bedre i det rene rum.
- **Edges falske mikrofon** er ikke en rigtig mikrofon. Chromium lægger sin støjdæmpning på den, som den gør på en rigtig. Mikrofoner, der selv behandler lyden (mange headsets, Bluetooth), og andre browsere er ikke målt.
- **Whisper turbo** er målt på 20 klip (477 ord) og ikke på 40 som Parakeet, fordi den tager ca. 4 minutter pr. variant på laptoppens processor.
- **Tid** (hvor hurtigt genkenderne er på serveren) er ikke målt her. Se step 29.
- **48 kHz-optagelse** er ikke målt. Modellerne bruger 16 kHz, så det ville kun ændre afspilningen.
- **Gemma over Ollama** er ikke målt: testserveren er delt og skifter model.

## Anbefaling og beslutninger

| Valg | Beslutning | Begrundelse |
|---|---|---|
| Bitrate | **48 kbit/s** (før 24) | Laveste, der er inden for 1 procentpoint af ukomprimeret lyd i alle tre rum. 16 og 24 kbit/s gav op til 14 og 3 procentpoint flere fejl. |
| Kodektilstand | **VOIP** (uændret) | AUDIO var hverken bedre eller billigere. |
| Tabsfri lyd | **Nej** | Fem gange så stor fil uden målbar forskel. |
| Højeste bitrate | **64 kbit/s** (uændret loft) | Over 48 giver ikke noget for 16 kHz-lyd. |
| Støjdæmpning under møder | **Til som standard, en indstilling pr. enhed** | Turbo (tungen på vægtskålen) fik 16-20 procentpoint færre fejl i støj med den. Parakeet fik 9,6 flere. |
| Opdeling i ytringer | **Uændret i step 31, men anbefalet som næste step** | Det største enkelte fund: ca. 22 procentpoint ordfejl i støj. |
| 48 kHz-optagelse | **Nej** | Modellerne bruger 16 kHz. |
