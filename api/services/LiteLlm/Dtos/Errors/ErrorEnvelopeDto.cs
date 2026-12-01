namespace api.Services.LiteLlm.Dtos.Errors;

/// <summary>LiteLLM's fejl: {"error": {"message": …, "type": …, "code": "400"}}. code er en tekst.</summary>
public class ErrorEnvelopeDto
{
    public ErrorDetailDto? Error { get; set; }
}
