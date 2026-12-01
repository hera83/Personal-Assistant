using System.ComponentModel;
using System.Text.Json;
using api.Data.Models;
using api.Managers.MeetingReports;
using api.Managers.MeetingReports.Dtos;
using api.Managers.MeetingReports.Interfaces;
using api.Tools.DeliverableCreating.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.DeliverableCreating;

/// <summary>
/// Lav leverance (step 16): bestiller en projektplan eller en POC-specifikation ud fra et møde eller den aktuelle samtale og gemmer den i en
/// mappe i dokumenterne. Den opretter en fil og spørger derfor som standard (Effect = Change, tools.md regel 8). Dokumentet skrives i
/// baggrunden, så værktøjet svarer med det samme med stien, filen får.
/// </summary>
public class DeliverableCreatingTool(IMeetingReportManager reports) : ITool
{
    public const string Title = "Lav leverance";
    public const string ToolName = "deliverables_create";

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Laver en projektplan eller en POC-specifikation ud fra et møde eller samtalen og gemmer den i dokumenterne.";
    public ToolEffect Effect => ToolEffect.Change;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(CreateDeliverableAsync, "create_deliverable",
            "Orders a project plan or a POC specification (proof of concept) written as a Markdown document from one of the user's meetings or " +
            "from this conversation, and saves it in a folder in the documents. Get the meeting id from find_meetings; leave meetingId empty to " +
            "use this conversation. The document is written in the background and is ready in a few minutes; tell the user where it will be saved.")
    ];

    public string? DescribeCall(string function, JsonElement arguments)
    {
        var kind = String(arguments, "kind") == "project_plan" ? "en projektplan" : "en POC-specifikation";
        var source = string.IsNullOrWhiteSpace(String(arguments, "meetingId")) ? "denne samtale" : "mødet";
        var folder = String(arguments, "folder");
        return $"Lav {kind} ud fra {source}, og gem den i {(string.IsNullOrWhiteSpace(folder) ? (source == "mødet" ? "mødets mappe" : "Dokumenthotel") : folder.Trim())}";
    }

    private async Task<DeliverableOrderDto> CreateDeliverableAsync(
        AIFunctionArguments arguments,
        [Description("\"project_plan\" or \"poc_specification\".")] string kind,
        [Description("The meeting id from find_meetings. Empty to use this conversation.")] string? meetingId = null,
        [Description("The folder path, e.g. \"Dokumenthotel/Projekter/Kundeportal\". Missing folders are created. Empty for the meeting's folder or Dokumenthotel.")]
        string? folder = null,
        [Description("The user's wishes for the document, e.g. \"focus on security\". Optional.")] string? instructions = null,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var deliverableKind = kind?.Trim().ToLowerInvariant() switch
        {
            "project_plan" or "projektplan" => DeliverableKind.ProjectPlan,
            "poc_specification" or "poc" or "poc-specifikation" => DeliverableKind.PocSpecification,
            _ => throw new ToolException("kind skal være project_plan eller poc_specification.")
        };

        Guid? meeting = null;
        if (!string.IsNullOrWhiteSpace(meetingId))
        {
            meeting = Guid.TryParse(meetingId.Trim(), out var id) ? id : throw new ToolException("meetingId er ikke et gyldigt id. Brug id'et fra find_meetings.");
        }

        var result = await reports.CreateDeliverableAsync(context.UserId, new NewDeliverableDto
        {
            Kind = deliverableKind,
            MeetingId = meeting,
            ConversationId = meeting is null ? context.ConversationId : null,
            FolderPath = string.IsNullOrWhiteSpace(folder) ? null : folder.Trim(),
            Instructions = instructions
        }, cancellationToken);
        if (result.Outcome != DeliverableOutcome.Success)
        {
            throw new ToolException(result.Error ?? "Leverancen kunne ikke bestilles.");
        }

        return new DeliverableOrderDto
        {
            DeliverableId = result.Deliverable!.Id,
            Kind = DeliverablePrompts.KindName(deliverableKind),
            Path = result.Path ?? result.Deliverable.FileName,
            Status = "queued",
            Message = "Dokumentet skrives nu i baggrunden og gemmes i dokumenterne om et par minutter. Brugeren kan se det under Leverancer."
        };
    }

    private static string? String(JsonElement arguments, string name) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
