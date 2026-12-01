using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using web.Extensions;
using web.Services.AssistantApi.Dtos.Assistant;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.Conversations;
using web.Services.AssistantApi.Dtos.Projects;
using web.ViewModels.Settings;

namespace web.ViewModels.Assistant;

public static class AssistantViewModelMapper
{
    /// <summary>Samme grænse som i api (ConversationManager.MaxMessageLength).</summary>
    public const int MaxMessageLength = 8000;

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static IndexAssistantViewModel ToIndexAssistantViewModel(this ApiStatusDto status, ConversationDto? conversation, bool isAdmin, string conversationCookie)
    {
        var state = status.State != ApiConnectionState.Connected || status.Assistant is null ? "offline" : status.Assistant.State switch
        {
            AssistantStates.NoModel => "no_model",
            AssistantStates.ServerInactive => "server_inactive",
            AssistantStates.ServerError => "server_error",
            _ => "ready"
        };
        var now = DateTime.UtcNow;
        var avatarUrl = SettingsViewModelMapper.AvatarUrl(status.Assistant?.AvatarVersion);
        return new IndexAssistantViewModel
        {
            AssistantName = string.IsNullOrWhiteSpace(status.Assistant?.AssistantName) ? "Assistent" : status.Assistant.AssistantName,
            AvatarUrl = avatarUrl,
            State = state,
            StateText = StateText(state),
            ModelName = status.Assistant?.Model,
            IsAdmin = isAdmin,
            ConversationId = conversation?.Id,
            Messages = conversation?.Messages.Select(x => x.ToAssistantMessageViewModel(now, avatarUrl)).ToList() ?? [],
            ConversationCookie = conversationCookie,
            MaxMessageLength = MaxMessageLength,
            AttachAccept = Documents.DocumentsViewModelMapper.Accept
        };
    }

    /// <summary>Projektet øverst på siden. En ny samtale startes i projektet, når startsInProject er sat.</summary>
    public static IndexAssistantViewModel WithProject(this IndexAssistantViewModel model, ProjectDto project, bool startsInProject)
    {
        model.ProjectId = project.Id;
        model.ProjectName = project.Name;
        model.StartsInProject = startsInProject;
        return model;
    }

    private static AssistantMessageViewModel ToAssistantMessageViewModel(this ConversationMessageDto message, DateTime nowUtc, string? avatarUrl) => new()
    {
        Id = message.Id,
        IsUser = message.Role == "user",
        AvatarUrl = message.Role == "user" ? null : avatarUrl,
        Content = message.Content,
        StatusText = message.Status switch
        {
            "Cancelled" => "Stoppet",
            "Failed" => "Svaret fejlede",
            "Streaming" => "Ikke færdigt",
            _ => null
        },
        Failed = message.Status == "Failed",
        Time = message.CreatedAt.ToMessageTimeDisplay(nowUtc),
        TimeUtc = DateTime.SpecifyKind(message.CreatedAt, DateTimeKind.Utc).ToString("O", CultureInfo.InvariantCulture),
        ToolCalls = message.ToolCalls.Select(x => new ToolActivityViewModel
        {
            CallId = x.CallId,
            DisplayName = x.DisplayName,
            Ok = x.Ok,
            StatusText = x.Ok ? "OK" : x.Approved == false ? "Afvist" : "Fejlede",
            ArgumentsText = Pretty(x.Arguments),
            ResultText = x.Result is null ? null : PrettyText(x.Result),
            Error = x.Error
        }).ToList(),
        Sources = message.Sources.Select(x => new MessageSourceViewModel
        {
            Number = x.Number,
            FileId = x.FileId,
            Path = x.Path,
            Heading = x.Heading,
            Ordinal = x.Ordinal,
            Excerpt = x.Excerpt
        }).ToList(),
        Attachments = message.Attachments.Select(x => new MessageAttachmentViewModel { FileId = x.FileId, Name = x.Name, Path = x.Path }).ToList(),
        Spoken = message.Source == "voice"
    };

    private static string Pretty(JsonElement json) =>
        json.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null ? "{}" : JsonSerializer.Serialize(json, Indented);

    /// <summary>Et resultat er JSON, men kan være afkortet. Så vises teksten, som den er.</summary>
    private static string PrettyText(string text)
    {
        try
        {
            return JsonSerializer.Serialize(JsonDocument.Parse(text).RootElement, Indented);
        }
        catch (JsonException)
        {
            return text;
        }
    }

    /// <summary>Teksterne i statusmærket. js/assistant.js har de samme.</summary>
    private static string StateText(string state) => state switch
    {
        "no_model" => "Ingen sprogmodel",
        "server_inactive" => "Sprogmodellen er slået fra",
        "server_error" => "Sprogmodellen svarer ikke",
        "offline" => "Ingen forbindelse til serveren",
        _ => "Klar til samtale"
    };
}
