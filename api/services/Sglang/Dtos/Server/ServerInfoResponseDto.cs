namespace api.Services.Sglang.Dtos.Server;

/// <summary>GET /server_info (før 0.5.6: /get_server_info): serverens indstillinger, versionen og hukommelsen pr. DP-rank.</summary>
public class ServerInfoResponseDto
{
    public string? Version { get; set; }

    /// <summary>Kontekstvinduet, serveren er startet med (--context-length eller modellens config.json).</summary>
    public int? ContextLength { get; set; }

    public List<InternalStateDto> InternalStates { get; set; } = [];
}
