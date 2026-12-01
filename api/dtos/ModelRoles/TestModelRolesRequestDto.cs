using System.ComponentModel.DataAnnotations;

namespace api.Dtos.ModelRoles;

public class TestModelRolesRequestDto
{
    /// <summary>Kun denne rolle (Chat, Memory, Embeddings, Documents, SpeechIn eller SpeechOut). Tom = alle roller, der er sat.</summary>
    [AllowedValues(null, "Chat", "Memory", "Embeddings", "Documents", "SpeechIn", "SpeechOut", "Transcription",
        ErrorMessage = "Rollen skal være Chat, Memory, Embeddings, Documents, SpeechIn, SpeechOut eller Transcription.")]
    public string? Role { get; set; }
}
