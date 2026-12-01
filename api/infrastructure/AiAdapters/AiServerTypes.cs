namespace api.Infrastructure.AiAdapters;

/// <summary>De servertyper, der findes adaptere til. Værdien gemmes på serveren (AiServer.ServerType).</summary>
public static class AiServerTypes
{
    public const string Ollama = "Ollama";
    public const string OpenAiCompatible = "OpenAiCompatible";
    public const string LlamaCpp = "LlamaCpp";
    public const string Vllm = "Vllm";
    public const string LmStudio = "LmStudio";
    public const string Sglang = "Sglang";
    public const string Tgi = "Tgi";
    public const string Tei = "Tei";
    public const string LocalAi = "LocalAi";
    public const string TabbyApi = "TabbyApi";
    public const string KoboldCpp = "KoboldCpp";
    public const string TextGen = "TextGen";
    public const string LlamaSwap = "LlamaSwap";
    public const string LiteLlm = "LiteLlm";
    public const string Xinference = "Xinference";

    /// <summary>Den indbyggede Piper til tale ud, som kører i api og ikke har nogen adresse (services/Piper/).</summary>
    public const string Piper = "Piper";

    /// <summary>Den indbyggede talegenkendelse til tale ind, der kører i api og ikke har nogen adresse (services/SherpaAsr/, step 28).</summary>
    public const string SherpaAsr = "SherpaAsr";
}
