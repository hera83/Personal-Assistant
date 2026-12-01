namespace api.Managers.Memories.Dtos;

public enum SaveMemoryOutcome
{
    Success,
    NotFound,
    Empty,
    TooLong,

    /// <summary>Teksten huskes allerede (Item er den, der findes).</summary>
    Duplicate
}
