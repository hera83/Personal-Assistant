namespace api.Managers.Conversations.Dtos;

public enum ConversationEventKind
{
    /// <summary>Brugerens besked er gemt, og svaret begynder.</summary>
    Started,

    /// <summary>Et stykke af svaret.</summary>
    Delta,

    /// <summary>Afsnittene fra dokumenterne, svaret fik med (Sources). Kommer lige efter Started, når der er nogen.</summary>
    Sources,

    /// <summary>Modellen kalder et værktøj (ToolCall). Kommer før en evt. bekræftelse.</summary>
    ToolCall,

    /// <summary>Værktøjet er færdigt, afvist eller fejlet (ToolCall har resultatet).</summary>
    ToolResult,

    /// <summary>Svaret er færdigt, stoppet eller fejlet og gemt.</summary>
    Done,

    /// <summary>Beskeden blev ikke sendt (et forventet udfald, fx ingen model). Se Rejection.</summary>
    Rejected,

    /// <summary>Oplæsningen begynder (SampleRate). Kun når svaret læses op.</summary>
    AudioStart,

    /// <summary>Et stykke lyd som PCM16 mono på ca. 100 ms (Audio).</summary>
    Audio,

    /// <summary>Oplæsningen er færdig eller stoppet.</summary>
    AudioEnd,

    /// <summary>Svaret kan ikke læses op (Text har grunden), men teksten kommer stadig.</summary>
    AudioError,

    /// <summary>Samtalens projekt er skiftet under svaret, fx efter et funktionskald (ProjectId og ProjectName, step 67).</summary>
    ProjectChanged,

    /// <summary>
    /// Sprogmodellens server fejlede, før noget af svaret var vist, og assistenten prøver igen (Attempt af MaxAttempts, step 87). Text har en kort
    /// grund uden interne detaljer.
    /// </summary>
    Retrying
}
