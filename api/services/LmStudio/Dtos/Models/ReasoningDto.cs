namespace api.Services.LmStudio.Dtos.Models;

public class ReasoningDto
{
    /// <summary>Fx ["off", "on"] eller ["on"].</summary>
    public List<string> AllowedOptions { get; set; } = [];

    public string? Default { get; set; }
}
