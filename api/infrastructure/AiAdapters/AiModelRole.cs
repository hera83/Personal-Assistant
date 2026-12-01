namespace api.Infrastructure.AiAdapters;

/// <summary>
/// En modelrolle: hvad assistenten bruger modellen til, hvilken evne modellen skal have, og hvad serveren skal kunne
/// (fx SpeechToText for Tale ind). Roller uden kontekstvindue (Tale ud) gemmes med 0 og indgår ikke i budgettet for prompten.
/// En rolle, der må skiftes ud i VRAM (Tale ind), skal kun kunne ligge i VRAM alene: kan den ikke være der sammen med de andre
/// roller, skifter serveren modellerne ud, og hvert skift tager tid (go/no-go i tale-spiket, step 02).
/// </summary>
public sealed record AiModelRole(
    string Role,
    string DisplayName,
    string RequiredCapability,
    string Description,
    AiServerCapabilities RequiredServerCapability = AiServerCapabilities.None,
    bool UsesContextWindow = true,
    bool CanSwapInVram = false);
