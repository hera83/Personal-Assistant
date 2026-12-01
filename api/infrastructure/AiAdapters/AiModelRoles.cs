namespace api.Infrastructure.AiAdapters;

/// <summary>
/// Modelrollerne for hele systemet (aiservers.md, Modelroller). Hver rolle peger på en aktiveret model på en server.
/// Transskription er Transskribér igen af møder (step 16): en mere præcis model end Tale ind, der kun bruges efter mødet og derfor må skiftes ud.
/// </summary>
public static class AiModelRoles
{
    public const string Chat = "Chat";
    public const string Memory = "Memory";
    public const string Embeddings = "Embeddings";
    public const string Documents = "Documents";
    public const string SpeechIn = "SpeechIn";
    public const string SpeechOut = "SpeechOut";
    public const string Transcription = "Transcription";

    public static readonly AiModelRole[] All =
    [
        new(Chat, "Samtale", AiModelCapabilities.Completion, "Samtale, sparring og dialog. Skal kunne bruge værktøjer."),
        new(Memory, "Hukommelse", AiModelCapabilities.Completion, "Udtræk af viden og resuméer til langtidshukommelsen."),
        new(Embeddings, "Embeddings", AiModelCapabilities.Embedding, "Vektorer til søgning i hukommelse og dokumenter."),
        new(Documents, "Dokumentproduktion", AiModelCapabilities.Completion, "Referater, projektplaner og andre længere dokumenter."),
        new(SpeechIn, "Tale ind", AiModelCapabilities.Audio,
            "Tale til tekst: det, brugeren siger, bliver til tekst. Skal holdes indlæst sammen med Samtale, så svaret ikke venter på en model.",
            AiServerCapabilities.SpeechToText, CanSwapInVram: true),
        new(SpeechOut, "Tale ud", AiModelCapabilities.Speech, "Tekst til tale: svarene læses op med en stemme.",
            AiServerCapabilities.TextToSpeech, UsesContextWindow: false),
        new(Transcription, "Transskription", AiModelCapabilities.Audio,
            "Transskribér igen: mødets lyd skrives ned igen efter mødet med en mere præcis model end Tale ind, før referatet laves.",
            AiServerCapabilities.SpeechToText, CanSwapInVram: true)
    ];

    public static AiModelRole? Find(string role) => All.FirstOrDefault(x => x.Role == role);
}
