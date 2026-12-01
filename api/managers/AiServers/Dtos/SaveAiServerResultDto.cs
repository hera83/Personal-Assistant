namespace api.Managers.AiServers.Dtos;

/// <summary>Resultatet af at tilføje eller rette en server. Server er sat, når Outcome er Success.</summary>
public class SaveAiServerResultDto
{
    public SaveAiServerOutcome Outcome { get; set; }
    public AiServerSummaryDto? Server { get; set; }
}
