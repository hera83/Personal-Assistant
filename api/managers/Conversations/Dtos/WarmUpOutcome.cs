namespace api.Managers.Conversations.Dtos;

public enum WarmUpOutcome
{
    /// <summary>Modellen er indlæst og klar.</summary>
    Ready,

    /// <summary>Serveren kan ikke indlæse uden at generere (kapabiliteten LoadModel mangler), eller rollen fjerner modellen straks (Hold indlæst = 0).</summary>
    Skipped,

    NoModel,
    ServerInactive,

    /// <summary>Serveren svarede med en fejl (Error). Kun ved opvarmning af tale, hvor én rolle ikke må stoppe de andre.</summary>
    Failed
}
