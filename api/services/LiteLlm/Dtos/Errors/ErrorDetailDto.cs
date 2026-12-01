namespace api.Services.LiteLlm.Dtos.Errors;

public class ErrorDetailDto
{
    public string? Message { get; set; }

    /// <summary>Fx "no_db_connection", når en anden nøgle end master-nøglen bruges på en LiteLLM uden database.</summary>
    public string? Type { get; set; }
}
