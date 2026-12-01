namespace api.Infrastructure.AiAdapters.Dtos;

/// <summary>Opvarmning: indlæs modellen med samme kontekstvindue og Hold indlæst som samtalen, ellers indlæser serveren den igen ved første besked.</summary>
public class AiLoadModelRequestDto
{
    public string Model { get; set; } = string.Empty;

    /// <summary>Kontekstvinduet i tokens (Ollama: num_ctx).</summary>
    public int? ContextLength { get; set; }

    /// <summary>Hvor længe modellen bliver i VRAM (Ollama: keep_alive).</summary>
    public string? KeepAlive { get; set; }
}
