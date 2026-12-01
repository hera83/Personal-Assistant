namespace api.Data.Models;

public enum ConversationMessageStatus
{
    /// <summary>Svaret er ved at blive skrevet.</summary>
    Streaming,

    Complete,

    /// <summary>Brugeren stoppede svaret. Det, der nåede at komme, er gemt.</summary>
    Cancelled,

    /// <summary>Sprogmodellen fejlede undervejs.</summary>
    Failed
}
