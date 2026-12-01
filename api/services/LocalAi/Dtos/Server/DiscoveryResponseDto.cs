namespace api.Services.LocalAi.Dtos.Server;

/// <summary>GET /.well-known/localai.json (LocalAI 4.2 og nyere, altid åben): versionen og endpointsene.</summary>
public class DiscoveryResponseDto
{
    /// <summary>"&lt;tag&gt; (&lt;commit&gt;)", fx "v5.0.1 (a1b2c3d4)".</summary>
    public string? Version { get; set; }

    public Dictionary<string, string>? Endpoints { get; set; }
}
