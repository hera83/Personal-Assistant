namespace api.Dtos.Keys;

public class RolloverKeysResponseDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>Den nye rå nøgle. Vises kun her og kan ikke hentes igen. Den gamle nøgle virker ikke mere.</summary>
    public string Key { get; set; } = string.Empty;

    public string KeyPreview { get; set; } = string.Empty;
    public DateTime? RolledOverAt { get; set; }
}
