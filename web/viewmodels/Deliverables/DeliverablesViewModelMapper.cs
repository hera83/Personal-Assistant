using Microsoft.AspNetCore.Mvc.Rendering;
using web.Extensions;
using web.Services.AssistantApi.Dtos.Deliverables;
using web.Services.AssistantApi.Dtos.Documents;

namespace web.ViewModels.Deliverables;

/// <summary>Leverancerne (step 16): listen, formularen Lav leverance og bestillingen til api.</summary>
public static class DeliverablesViewModelMapper
{
    public const string ProjectPlan = "ProjectPlan";
    public const string PocSpecification = "PocSpecification";

    public static DeliverableItemViewModel ToDeliverableItemViewModel(DeliverableDto deliverable)
    {
        var (label, working) = deliverable.Status switch
        {
            "Queued" => ("I kø", true),
            "Generating" => ("Skrives …", true),
            "Ready" => ("Klar", false),
            _ => ("Fejlede", false)
        };
        return new DeliverableItemViewModel
        {
            Id = deliverable.Id,
            KindName = deliverable.KindName,
            StatusKind = deliverable.Status.ToLowerInvariant(),
            StatusLabel = deliverable.FileInTrash ? "I papirkurven" : label,
            FileName = deliverable.FileName,
            FileId = deliverable.Status == "Ready" && !deliverable.FileInTrash ? deliverable.FileId : null,
            SizeText = deliverable.FileSizeBytes?.ToByteSizeDisplay(),
            Error = deliverable.Error,
            CreatedText = deliverable.CreatedAt.ToLocalDisplay(),
            SourceText = deliverable.MeetingTitle is not null ? $"Fra mødet {deliverable.MeetingTitle}"
                : deliverable.ConversationTitle is not null ? $"Fra samtalen {deliverable.ConversationTitle}"
                : null,
            MeetingId = deliverable.MeetingId,
            Instructions = deliverable.Instructions,
            CanRetry = deliverable.Status == "Failed",
            Working = working
        };
    }

    public static IndexDeliverablesViewModel ToIndexDeliverablesViewModel(this List<DeliverableDto> deliverables, string? message, string? error)
    {
        var items = deliverables.Select(ToDeliverableItemViewModel).ToList();
        return new IndexDeliverablesViewModel { Items = items, Working = items.Any(x => x.Working), Message = message, Error = error };
    }

    /// <summary>
    /// Formularen med standardmappen først og så mapperne i Dokumenthotel og Projekter. Standardmappen er projektets mappe, når mødet hører
    /// til et projekt (step 18), ellers mødets mappe. api vælger den samme, når der ikke er valgt en mappe.
    /// </summary>
    public static CreateDeliverablesViewModel NewCreateDeliverablesViewModel(Guid meetingId, string? meetingFolderPath, DocumentTreeDto? tree,
        string? projectFolderPath = null) =>
        new CreateDeliverablesViewModel { MeetingId = meetingId }.Refill(meetingFolderPath, tree, projectFolderPath);

    /// <summary>Valgmulighederne, også når formularen vises igen med en fejl (controllers.md regel 33).</summary>
    public static CreateDeliverablesViewModel Refill(this CreateDeliverablesViewModel model, string? meetingFolderPath, DocumentTreeDto? tree,
        string? projectFolderPath = null)
    {
        model.KindOptions =
        [
            new("Projektplan", ProjectPlan, model.Kind == ProjectPlan),
            new("POC-specifikation", PocSpecification, model.Kind == PocSpecification)
        ];
        var standard = projectFolderPath is not null ? $"Projektets mappe ({projectFolderPath})"
            : meetingFolderPath is null ? "Mødets mappe"
            : $"Mødets mappe ({meetingFolderPath})";
        model.FolderOptions = [new(standard, string.Empty, model.FolderId is null)];
        foreach (var root in tree?.Roots.Where(x => x.Root is "Hotel" or "Projects") ?? [])
        {
            AddFolders(model.FolderOptions, root, root.Name, model.FolderId);
        }

        return model;
    }

    public static CreateDeliverableRequestDto ToCreateDeliverableRequestDto(this CreateDeliverablesViewModel model) => new()
    {
        Kind = model.Kind,
        MeetingId = model.MeetingId,
        FolderId = model.FolderId,
        Instructions = string.IsNullOrWhiteSpace(model.Instructions) ? null : model.Instructions.Trim()
    };

    private static void AddFolders(List<SelectListItem> options, DocumentTreeItemDto folder, string path, Guid? selected)
    {
        options.Add(new SelectListItem(path, folder.Id.ToString(), folder.Id == selected));
        foreach (var child in folder.Children)
        {
            AddFolders(options, child, $"{path}/{child.Name}", selected);
        }
    }
}
