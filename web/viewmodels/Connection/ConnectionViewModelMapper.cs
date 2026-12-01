using web.Services.AssistantApi.Dtos.Assistant;
using web.Services.AssistantApi.Dtos.Common;
using web.ViewModels.Settings;

namespace web.ViewModels.Connection;

public static class ConnectionViewModelMapper
{
    private const string Connected = "Forbundet til server";

    public static StatusConnectionViewModel ToStatusConnectionViewModel(this ApiStatusDto status) => status.State switch
    {
        ApiConnectionState.Connected => ToConnected(status.Assistant),
        ApiConnectionState.NotConfigured => new() { State = "unconfigured", Text = "Forbindelsen er ikke sat op" },
        ApiConnectionState.KeyRejected => new() { State = "error", Text = "Serveren afviser appens nøgle" },
        ApiConnectionState.KeyLacksPermission => new() { State = "error", Text = "Appens nøgle mangler rettigheder" },
        ApiConnectionState.Unreachable => new() { State = "error", Text = "Ingen forbindelse til serveren" },
        _ => new() { State = "error", Text = "Fejl på serveren" }
    };

    /// <summary>Forbundet til api: assistentens tilstand afgør teksten (rollen Samtale og serveren bag den). Navn, billede og tema følger med.</summary>
    private static StatusConnectionViewModel ToConnected(AssistantStatusDto? assistant)
    {
        var status = ToConnectedState(assistant);
        if (assistant is not null)
        {
            status.AssistantName = string.IsNullOrWhiteSpace(assistant.AssistantName) ? null : assistant.AssistantName;
            status.AvatarUrl = SettingsViewModelMapper.AvatarUrl(assistant.AvatarVersion);
            status.Theme = string.IsNullOrWhiteSpace(assistant.Theme) ? null : assistant.Theme;
        }

        return status;
    }

    private static StatusConnectionViewModel ToConnectedState(AssistantStatusDto? assistant) => assistant?.State switch
    {
        AssistantStates.Ready => new() { Connected = true, State = "connected", Text = "Klar", Detail = WithServerType(assistant) },
        AssistantStates.NoModel => new() { Connected = true, State = "warning", Text = "Ingen sprogmodel", Detail = Connected },
        AssistantStates.ServerInactive => new() { Connected = true, State = "warning", Text = "Sprogmodellen er slået fra", Detail = Connected },
        AssistantStates.ServerError => new() { Connected = true, State = "error", Text = "Sprogmodellen svarer ikke", Detail = WithServerType(assistant) },
        _ => new() { Connected = true, State = "connected", Text = "Forbundet" }
    };

    private static string WithServerType(AssistantStatusDto assistant) =>
        string.IsNullOrWhiteSpace(assistant.ServerType) ? Connected : $"{Connected} · {assistant.ServerType}";
}
