namespace api.Data.Models;

/// <summary>Hvor hukommelsen kom fra: brugeren på siden Hukommelse, en samtale (Husk eller et forslag) eller et møde (step 16).</summary>
public enum MemorySource
{
    User,
    Conversation,
    Meeting
}
