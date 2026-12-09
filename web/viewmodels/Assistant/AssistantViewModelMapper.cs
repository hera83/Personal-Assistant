using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using web.Extensions;
using web.Services.AssistantApi.Dtos.Assistant;
using web.Services.AssistantApi.Dtos.Common;
using web.Services.AssistantApi.Dtos.Conversations;
using web.Services.AssistantApi.Dtos.Documents;
using web.Services.AssistantApi.Dtos.Projects;
using web.ViewModels.Settings;

namespace web.ViewModels.Assistant;

public static class AssistantViewModelMapper
{
    /// <summary>Samme grænse som i api (ConversationManager.MaxMessageLength).</summary>
    public const int MaxMessageLength = 8000;

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>uploadTypes er de filtyper, api kan lave til Markdown (step 54). Uden dem kan alle filer vælges, og api afviser dem, det ikke kan.</summary>
    public static IndexAssistantViewModel ToIndexAssistantViewModel(this ApiStatusDto status, ConversationDto? conversation, bool isAdmin, string conversationCookie,
        bool saveHistory = true, DocumentUploadTypesDto? uploadTypes = null)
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
            SaveHistory = saveHistory,
            MaxMessageLength = MaxMessageLength,
            AttachAccept = Documents.DocumentsViewModelMapper.Accept(uploadTypes)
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
            Source = x.Source,
            Ok = x.Ok,
            StatusText = x.Ok ? "OK" : x.Approved == false ? "Afvist" : "Fejlede",
            ArgumentsText = Pretty(x.Arguments),
            ResultText = x.Result is null ? null : PrettyText(x.Result),
            Error = x.Error
        }).ToList(),
        Charts = message.ToolCalls.Select(ChartJson).OfType<string>().ToList(),
        Diagrams = message.ToolCalls.Select(DiagramJson).OfType<string>().ToList(),
        ToolSummary = ToolSummary(message.ToolCalls),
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

    /// <summary>Det, der står i linjen "Brugte …": de forskellige navne (MCP-serverens eller værktøjets) i den rækkefølge, de blev brugt, højst fem og så "og N til". Samme regel som i js/assistant.js.</summary>
    public const int SummaryMax = 5;

    public static string ToolSummary(IReadOnlyCollection<ConversationToolCallDto> calls)
    {
        var names = calls
            .Select(x => string.IsNullOrEmpty(x.Source) ? x.DisplayName : x.Source)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (names.Count == 0)
        {
            return string.Empty;
        }

        var shown = string.Join(", ", names.Take(SummaryMax));
        return names.Count > SummaryMax ? $"Brugte {shown} og {names.Count - SummaryMax} til" : $"Brugte {shown}";
    }

    /// <summary>Diagrammet, et kald viste (step 95 og 96): kun et kald, der lykkedes, og kun et objekt med <c>type</c> = <c>chart</c>. Alt andet er ingen diagram. Teksten er api's JSON, uændret, så js/chart.js selv tjekker den.</summary>
    public static string? ChartJson(ConversationToolCallDto call) => DisplayJson(call, "chart");

    /// <summary>Procesdiagrammet, et kald viste (step 98 og 99): kun et kald, der lykkedes, og kun et objekt med <c>type</c> = <c>diagram</c>. Teksten er api's JSON, uændret, så js/diagram.js selv tjekker den.</summary>
    public static string? DiagramJson(ConversationToolCallDto call) => DisplayJson(call, "diagram");

    private static string? DisplayJson(ConversationToolCallDto call, string displayType) =>
        call.Ok && call.Display.ValueKind == JsonValueKind.Object &&
        call.Display.TryGetProperty("type", out var type) && type.ValueKind == JsonValueKind.String && type.GetString() == displayType
            ? call.Display.GetRawText()
            : null;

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
