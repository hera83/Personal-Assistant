namespace api.Services.Ollama.Dtos.Models;

public class PullRequestDto
{
    public string Model { get; set; } = string.Empty;
    public bool Stream { get; set; } = true;
}
