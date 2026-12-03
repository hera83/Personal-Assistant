using api.Infrastructure.AiAdapters;

namespace api.Managers.Conversations.Dtos;

/// <summary>
/// Et trin i opvarmningen, som klienten kan vise (step 48): hvad der indlæses nu. Id'et er trinnets navn og ikke en tekst, for UI-teksten ejes af
/// web. Et trin meldes kun, når det faktisk gøres (modellen indlæses, eller systembeskeden sendes): Loading, når det begynder, og Done eller
/// Failed, når det er færdigt. Trin, der springes over, meldes ikke.
/// </summary>
public class WarmUpStepDto
{
    /// <summary>Et af WarmUpSteps.</summary>
    public string Step { get; set; } = string.Empty;

    /// <summary>Et af WarmUpStepStates.</summary>
    public string State { get; set; } = string.Empty;

    public string? Model { get; set; }
}

/// <summary>Trinene i opvarmningen.</summary>
public static class WarmUpSteps
{
    /// <summary>Modellen til rollen Samtale.</summary>
    public const string Chat = "chat";

    /// <summary>Modellen til rollen Embeddings: hukommelsen og søgningen.</summary>
    public const string Embeddings = "embeddings";

    /// <summary>Systembeskeden med værktøjerne sendes til serveren, så første svar er hurtigt (PrimeAsync).</summary>
    public const string Prompt = "prompt";

    /// <summary>Modellen til rollen Tale ind.</summary>
    public const string SpeechIn = "speech_in";

    /// <summary>Modellen til rollen Tale ud.</summary>
    public const string SpeechOut = "speech_out";

    /// <summary>Trinnet for en model-rolle, eller null for en rolle uden trin.</summary>
    public static string? ForRole(string role) => role switch
    {
        AiModelRoles.Chat => Chat,
        AiModelRoles.Embeddings => Embeddings,
        AiModelRoles.SpeechIn => SpeechIn,
        AiModelRoles.SpeechOut => SpeechOut,
        _ => null
    };
}

/// <summary>Et trins tilstand.</summary>
public static class WarmUpStepStates
{
    public const string Loading = "loading";
    public const string Done = "done";
    public const string Failed = "failed";
}

/// <summary>Modtager trinene, efterhånden som de begynder og slutter. Realtidskanalen sender dem videre til klienten.</summary>
public delegate Task WarmUpReport(WarmUpStepDto step);
