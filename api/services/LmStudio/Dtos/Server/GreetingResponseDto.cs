namespace api.Services.LmStudio.Dtos.Server;

/// <summary>GET /lmstudio-greeting: {"lmstudio": true}. LM Studio's CLI og SDK'er genkender serveren på det. Ikke dokumenteret.</summary>
public class GreetingResponseDto
{
    public bool? Lmstudio { get; set; }
}
