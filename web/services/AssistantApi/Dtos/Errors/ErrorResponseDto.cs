namespace web.Services.AssistantApi.Dtos.Errors;

/// <summary>api's fejl-body (RFC 9110 ProblemDetails, med errors ved valideringsfejl).</summary>
public class ErrorResponseDto
{
    public string? Title { get; set; }
    public string? Detail { get; set; }
    public int? Status { get; set; }
    public Dictionary<string, string[]>? Errors { get; set; }
}
