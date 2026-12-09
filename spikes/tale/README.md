# Tale-spike (step 02)

En lille ASP.NET Core-app med controllers, der måler, hvordan Personlig assistent kan høre og tale dansk. Den ligger uden for `PersonalAssistant.slnx`, og `api` og `web` refererer aldrig til den. Rapporten med resultaterne står under **Udført** i `.project/steps/done/step-02-tale-spike.md`.

## Krav

- Windows (testklippene laves med Windows' danske stemme, Microsoft Helle) og .NET 10 SDK.
- Adgang til en Ollama-server. Adressen står i `Ollama:BaseUrl` i `appsettings.json`.
- Spiket ændrer ikke serveren: det henter ingen modeller og ændrer ingen konfiguration. Hver måling noterer `/api/ps` før og efter og fjerner bagefter kun de modeller, den selv har indlæst.

## Kør

```bash
cd spikes/tale
dotnet run --launch-profile http          # http://localhost:5301
```

Testdata (én gang, gemmes i `.data/`, som er gitignored):

```bash
curl -X POST http://localhost:5301/TestData/Helle            # 10 faste sætninger og et syntetisk møde (Windows' danske stemme)
curl -X POST http://localhost:5301/TestData/Piper            # Piper-stemmen da_DK-talesyntese-medium (ca. 67 MB)
curl -X POST "http://localhost:5301/TestData/Fleurs?count=60" # 60 klip fra FLEURS da_dk test (CC-BY 4.0), streamet fra Hugging Face
```

Målinger (hver skriver `results/<måling>-<tid>.csv` og `.json`):

| Kald | Måler |
|---|---|
| `POST /Measurements/Server` | Version, indlæsningstid, tokens/s, og om modellerne ligger helt i VRAM |
| `POST /Measurements/Stt?set=fleurs&count=40` | Dansk tale-til-tekst: WER, svartid og real time factor pr. model og motor (`set=helle` for de syntetiske sætninger) |
| `POST /Measurements/Tts?engine=piper` | Dansk tale ud med Piper på CPU og forståelighed som rundtur (tale ud → tale-til-tekst → WER). `engine=ollama` prøver `/v1/audio/speech` med `lfm3-omni` |
| `POST /Measurements/Chat` | Samtalemodellerne på 10 danske opgaver: tid til første token og første hele sætning, tokens/s og svarene |
| `POST /Measurements/Tools?rounds=2` | Værktøjskald (tid og lommeregner): rigtigt værktøj og rigtigt svar |
| `POST /Measurements/Concurrency` | Tale-model, samtalemodel og embedding-model på samme tid |
| `POST /Measurements/Context` | VRAM ved 4k, 16k og 32k kontekst |
| `POST /Measurements/WakeWord` | Aktiveringsnavnet i møder: fundet og falske aktiveringer pr. 30 minutter |
| `POST /Measurements/ClipLength` | Hvor lange klip tale-til-tekst kan tage |
| `POST /Measurements/AudioFormat` | Opus i Ogg ved 12-32 kbit/s: størrelse pr. time og WER, og om modellerne tager Ogg eller WebM direkte |
| `POST /Measurements/LongRecording?minutes=60` | 60 minutters løbende transskription: fejl, svartid og hukommelse |
| `POST /Measurements/Faults` | Model fjernet fra VRAM, lukket port, adresse, der ikke svarer, og afbrudt svar |

Modellerne kan vælges med `models=`, `stt=` og `chat=` (fx `stt=gemma4:e4b-it-qat|chat` eller `stt=lfm3-omni:2b|transcriptions`).

## Browseren

Åbn `http://localhost:5301/`, klik **Start samtale**, og tal. Testsiden måler VAD, tiden fra du holder op med at tale til første lyd, afbrydelse (tal, mens svaret afspilles) og en optagelse i Opus. Brug højttaler, ikke headset, når ekko-dæmpningen skal testes. **Send resultat** gemmer målingerne i `results/browser-<tid>.json`.

Automatisk forløb uden mikrofon (headless Edge med en lydfil som falsk mikrofon):

```bash
curl -X POST http://localhost:5301/Browser/Scenario   # laver .data/browser/scenario.wav
msedge --headless=new --mute-audio --autoplay-policy=no-user-gesture-required \
  --use-fake-ui-for-media-stream --use-fake-device-for-media-stream \
  --use-file-for-fake-audio-capture="<sti>/.data/browser/scenario.wav%noloop" \
  "http://localhost:5301/?auto=1&seconds=40"
```

## Fundne API-formater (Ollama 0.40.16)

- **Tale ind:** `POST /api/chat` med lyden som base64-WAV (16 kHz mono PCM16) i `messages[].images`. Feltet `audio` ignoreres stille ([ollama#19378](https://github.com/ollama/ollama/issues/19378)). `lfm3-omni` virker også med `POST /v1/audio/transcriptions` (multipart, feltet `file`).
- **Tale ud:** `POST /v1/audio/speech` findes, men model-runneren går ned med "CUDA error: unspecified launch failure" på V100 (Volta). Tale ud i `/api/chat` er kun et forslag ([ollama#19396](https://github.com/ollama/ollama/issues/19396)).
