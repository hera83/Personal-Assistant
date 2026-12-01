using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Keys;

public class UpdateKeysRequestDto
{
    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    /// <summary>Må nøglen sende x-user-id og x-user-role (kun til web)?</summary>
    public bool CanActOnBehalfOfUsers { get; set; }

    [StringLength(200)]
    public string? ContactName { get; set; }

    [StringLength(1000)]
    public string? ContactNote { get; set; }

    public DateTime? ExpiresAt { get; set; }
}
