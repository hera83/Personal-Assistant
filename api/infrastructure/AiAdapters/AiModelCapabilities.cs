namespace api.Infrastructure.AiAdapters;

/// <summary>Modellernes evner, som de gemmes og vises (små bogstaver).</summary>
public static class AiModelCapabilities
{
    public const string Completion = "completion";
    public const string Tools = "tools";
    public const string Vision = "vision";
    public const string Audio = "audio";
    public const string Speech = "speech";
    public const string Thinking = "thinking";
    public const string Embedding = "embedding";

    public static readonly string[] All = [Completion, Tools, Vision, Audio, Speech, Thinking, Embedding];
}
