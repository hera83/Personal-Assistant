using System.ComponentModel.DataAnnotations;

namespace api.Dtos.ModelRoles;

/// <summary>En rolles valg. Roller, der ikke er med, fjernes.</summary>
public class RoleAssignmentDto
{
    [Required]
    [AllowedValues("Chat", "Memory", "Embeddings", "Documents", "SpeechIn", "SpeechOut", "Transcription",
        ErrorMessage = "Rollen skal være Chat, Memory, Embeddings, Documents, SpeechIn, SpeechOut eller Transcription.")]
    public string Role { get; set; } = string.Empty;

    public Guid AiServerModelId { get; set; }

    /// <summary>
    /// Kontekstvinduet i tokens. Manageren kræver mindst 512 for roller med kontekstvindue og gemmer 0 for Tale ud, som ikke har et.
    /// </summary>
    [Range(0, 10_000_000, ErrorMessage = "Kontekstvinduet skal være mellem {1} og {2} tokens.")]
    public int ContextLength { get; set; }

    /// <summary>Fx "30m", "2h", "-1" (altid) eller "0". Tom = serverens standard.</summary>
    [StringLength(20)]
    public string? KeepAlive { get; set; }
}
