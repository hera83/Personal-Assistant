namespace api.Managers.AiServers.Dtos;

/// <summary>Hvor modellens VRAM uden kontekst kommer fra.</summary>
public enum VramSource
{
    /// <summary>Målt på serveren (fx Ollamas /api/ps) og trukket fra den beregnede KV-cache ved det målte kontekstvindue.</summary>
    Measured,

    /// <summary>Skrevet ind i hånden.</summary>
    Manual,

    /// <summary>Estimeret ud fra modellens filstørrelse.</summary>
    Estimated,

    /// <summary>Ikke beregnet: der mangler både størrelse og måling.</summary>
    Unknown
}
