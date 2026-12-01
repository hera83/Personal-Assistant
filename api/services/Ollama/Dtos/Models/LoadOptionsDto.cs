namespace api.Services.Ollama.Dtos.Models;

public class LoadOptionsDto
{
    /// <summary>Skal være det samme som i samtalen, ellers indlæser Ollama modellen igen.</summary>
    public int? NumCtx { get; set; }
}
