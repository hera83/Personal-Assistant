using System.Text.Json;
using web.Extensions;
using web.Services.AssistantApi.Dtos.McpServers;

namespace web.ViewModels.McpServers;

public static class McpServersViewModelMapper
{
    public static IndexMcpServersViewModel ToIndexMcpServersViewModel(this List<McpServerDto> servers, string? message, string? error) => new()
    {
        Servers = servers.Select(x => new McpServerListItemViewModel
        {
            Id = x.Id,
            Name = x.Name,
            BaseUrl = x.BaseUrl,
            Status = x.ToMcpServerStatusViewModel(),
            ToolsText = x.ToolCount == 0 ? "Ingen endnu" : $"{x.EnabledToolCount} af {x.ToolCount} aktiveret"
        }).ToList(),
        Message = message,
        Error = error
    };

    public static McpServerStatusViewModel ToMcpServerStatusViewModel(this McpServerDto server) => new()
    {
        Label = !server.IsActive ? "Slået fra" : server.LastStatus switch
        {
            "Ok" => "Svarer",
            "Error" => "Fejl",
            _ => "Ikke tjekket"
        },
        BadgeClass = !server.IsActive ? string.Empty : server.LastStatus switch
        {
            "Ok" => "badge-success",
            "Error" => "badge-danger",
            _ => string.Empty
        },
        Message = server.LastStatusMessage,
        CheckedText = server.LastCheckedAt?.ToLocalDisplay(),
        Version = server.Version
    };

    public static CreateMcpServerRequestDto ToCreateMcpServerRequestDto(this CreateMcpServersViewModel model) => new()
    {
        Name = model.Name.Trim(),
        BaseUrl = model.BaseUrl.Trim(),
        ApiKey = string.IsNullOrWhiteSpace(model.ApiKey) ? null : model.ApiKey.Trim(),
        RequestTimeoutSeconds = model.RequestTimeoutSeconds,
        IsActive = model.IsActive
    };

    public static EditMcpServersViewModel ToEditMcpServersViewModel(this McpServerDto server, string? message, string? error) => new()
    {
        Id = server.Id,
        Name = server.Name,
        BaseUrl = server.BaseUrl,
        HasApiKey = server.HasApiKey,
        RequestTimeoutSeconds = server.RequestTimeoutSeconds,
        IsActive = server.IsActive,
        Status = server.ToMcpServerStatusViewModel(),
        Message = message,
        Error = error
    };

    public static UpdateMcpServerRequestDto ToUpdateMcpServerRequestDto(this EditMcpServersViewModel model) => new()
    {
        Name = model.Name.Trim(),
        BaseUrl = model.BaseUrl.Trim(),
        ApiKeyChange = model.ClearApiKey ? "Clear" : string.IsNullOrWhiteSpace(model.NewApiKey) ? "Keep" : "Replace",
        NewApiKey = model.ClearApiKey || string.IsNullOrWhiteSpace(model.NewApiKey) ? null : model.NewApiKey.Trim(),
        RequestTimeoutSeconds = model.RequestTimeoutSeconds,
        IsActive = model.IsActive
    };

    public static DeleteMcpServersViewModel ToDeleteMcpServersViewModel(this McpServerDto server, string? error) => new()
    {
        Id = server.Id,
        Name = server.Name,
        BaseUrl = server.BaseUrl,
        Error = error
    };

    public static ToolsMcpServersViewModel ToToolsMcpServersViewModel(this McpServerDto server, List<McpToolDto> tools, string? message, string? error) => new()
    {
        Id = server.Id,
        Name = server.Name,
        Status = server.ToMcpServerStatusViewModel(),
        Tools = tools.Select(x => new McpToolItemViewModel
        {
            Id = x.Id,
            IsEnabled = x.IsEnabled,
            IsReadOnly = x.IsReadOnly,
            Name = x.Name,
            DisplayName = string.IsNullOrWhiteSpace(x.Title) ? x.Name : x.Title,
            Description = x.Description,
            ParametersText = Parameters(x.InputSchemaJson),
            ReadOnlyHint = x.ReadOnlyHint,
            IsAvailable = x.IsAvailable,
            ChangedByServer = x.ChangedByServer
        }).ToList(),
        Message = message,
        Error = error
    };

    /// <summary>Visningsfelterne fyldes igen, når formularen vises igen (controllers.md regel 33). Valgene bevares.</summary>
    public static void Refill(this ToolsMcpServersViewModel model, McpServerDto server, List<McpToolDto> tools)
    {
        var fresh = server.ToToolsMcpServersViewModel(tools, null, null);
        // Formularen kan komme med ugyldige eller gentagne id'er. Det sidste valg for et id gælder.
        var choices = model.Tools.GroupBy(x => x.Id).ToDictionary(x => x.Key, x => x.Last());
        model.Name = fresh.Name;
        model.Status = fresh.Status;
        model.Tools = fresh.Tools.Select(x =>
        {
            if (choices.TryGetValue(x.Id, out var choice))
            {
                x.IsEnabled = choice.IsEnabled;
                x.IsReadOnly = choice.IsReadOnly;
            }

            return x;
        }).ToList();
    }

    public static UpdateMcpToolsRequestDto ToUpdateMcpToolsRequestDto(this ToolsMcpServersViewModel model) => new()
    {
        Tools = model.Tools.Select(x => new McpToolChoiceDto { Id = x.Id, IsEnabled = x.IsEnabled, IsReadOnly = x.IsReadOnly }).ToList()
    };

    /// <summary>Argumenternes navne fra JSON-skemaet, fx "room (påkrævet), brightness". null uden argumenter.</summary>
    private static string? Parameters(string schemaJson)
    {
        try
        {
            using var schema = JsonDocument.Parse(schemaJson);
            if (!schema.RootElement.TryGetProperty("properties", out var properties) || properties.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var required = schema.RootElement.TryGetProperty("required", out var list) && list.ValueKind == JsonValueKind.Array
                ? list.EnumerateArray().Select(x => x.GetString()).OfType<string>().ToHashSet(StringComparer.Ordinal)
                : [];
            var names = properties.EnumerateObject().Select(x => required.Contains(x.Name) ? $"{x.Name} (påkrævet)" : x.Name).ToList();
            return names.Count == 0 ? null : string.Join(", ", names);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
