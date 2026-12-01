namespace api.Services.KoboldCpp.Dtos.Server;

/// <summary>GET /api/extra/true_max_context_length: {"value": 16384}, kontekstvinduet, modellen er indlæst med.</summary>
public class ValueResponseDto
{
    public int? Value { get; set; }
}
