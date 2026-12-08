namespace api.Data.Models;

/// <summary>
/// Hvad en oplysning i personregistret er (step 78): en oplysning om personen, som brugeren (eller assistenten efter et ja) har skrevet, eller en teknisk
/// note, som assistenten skriver til sin egen hjælp, fx et id i en ekstern MCP-server, og hvilke funktioner der giver hvad.
/// </summary>
public enum PersonFactKind
{
    Fact,
    Technical
}
