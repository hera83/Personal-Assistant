namespace api.Infrastructure.AiAdapters;

/// <summary>Det, en adapter kan (aiservers.md regel 1-2). Brugerfladen viser kun det, serveren kan.</summary>
[Flags]
public enum AiServerCapabilities
{
    None = 0,
    ListModels = 1,
    ModelDetails = 2,
    LoadedModels = 4,
    Chat = 8,
    Embeddings = 16,
    PullModel = 32,
    UpdateModel = 64,
    DeleteModel = 128,
    UnloadModel = 256,
    /// <summary>Kontekstvinduet kan sættes pr. kald (fx num_ctx). Ellers er det fast på serveren.</summary>
    ContextInfo = 512,

    Version = 1024,

    /// <summary>Hold indlæst: hvor længe modellen bliver i VRAM efter et kald (fx keep_alive).</summary>
    KeepLoaded = 2048,

    /// <summary>Modellen kan indlæses i VRAM uden at generere noget (opvarmning, fx Ollamas /api/generate uden prompt).</summary>
    LoadModel = 4096,

    /// <summary>Værktøjskald: adapteren sender værktøjernes definitioner med og returnerer modellens kald. Den kører dem aldrig selv (tools.md regel 12).</summary>
    Tools = 8192,

    /// <summary>Tale til tekst: én ytring som WAV bliver til tekst (TranscribeAsync). Kræver en model med evnen audio.</summary>
    SpeechToText = 16384,

    /// <summary>Tekst til tale: én sætning bliver til lyd (SynthesizeAsync). Kræver en model med evnen speech.</summary>
    TextToSpeech = 32768
}
