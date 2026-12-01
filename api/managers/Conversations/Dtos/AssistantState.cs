namespace api.Managers.Conversations.Dtos;

/// <summary>Om assistenten kan svare: styrer statusfeltet og siden Assistent.</summary>
public enum AssistantState
{
    Ready,

    /// <summary>Rollen Samtale har ingen model.</summary>
    NoModel,

    /// <summary>Serveren bag rollen Samtale er slået fra.</summary>
    ServerInactive,

    /// <summary>Statusjobbet kunne ikke nå serveren bag rollen Samtale ved seneste tjek.</summary>
    ServerError
}
