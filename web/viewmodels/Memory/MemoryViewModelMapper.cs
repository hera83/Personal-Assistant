using Microsoft.AspNetCore.Mvc.Rendering;
using web.Extensions;
using web.Services.AssistantApi.Dtos.Memory;

namespace web.ViewModels.Memory;

public static class MemoryViewModelMapper
{
    /// <summary>Kategorierne i den rækkefølge, de vises: api's navn, adressens navn, navnet på dansk og ikonet.</summary>
    private static readonly (string Category, string Slug, string Label, string Icon)[] Kinds =
    [
        (MemoryCategories.People, "personer", "Personer", "user"),
        (MemoryCategories.Projects, "projekter", "Projekter", "folder-kanban"),
        (MemoryCategories.Preferences, "praeferencer", "Præferencer", "heart"),
        (MemoryCategories.Other, "andet", "Andet", "layers")
    ];

    /// <summary>Kategorien til et filter i adressen, eller null for Alle (også ukendte).</summary>
    public static string? CategoryFromSlug(string? slug) => Kinds.FirstOrDefault(x => x.Slug == slug?.Trim().ToLowerInvariant()).Category;

    public static IndexMemoryViewModel ToIndexMemoryViewModel(this MemoryOverviewDto overview, string? category, string? message, string? error)
    {
        var approved = overview.Items.Where(x => x.Status == MemoryCategories.Approved).ToList();
        var chips = new List<MemoryChipViewModel> { new() { Slug = null, Label = "Alle", Count = approved.Count, Active = category is null } };
        chips.AddRange(Kinds.Select(x => new MemoryChipViewModel
        {
            Slug = x.Slug,
            Label = x.Label,
            Count = approved.Count(item => item.Category == x.Category),
            Active = category == x.Category
        }));

        return new IndexMemoryViewModel
        {
            LearningAndMemory = overview.LearningAndMemory,
            Chips = chips,
            Suggestions = overview.Items.Where(x => x.Status == MemoryCategories.Suggested).Select(ToItem).ToList(),
            Items = approved.Where(x => category is null || x.Category == category).Select(ToItem).ToList(),
            ApprovedCount = approved.Count,
            Message = message,
            Error = error
        };
    }

    public static CreateMemoryViewModel Refill(this CreateMemoryViewModel model)
    {
        model.Categories = CategoryList(model.Category);
        return model;
    }

    public static EditMemoryViewModel Refill(this EditMemoryViewModel model)
    {
        model.Categories = CategoryList(model.Category);
        return model;
    }

    public static EditMemoryViewModel ToEditMemoryViewModel(this MemoryEntryDto item) => new EditMemoryViewModel
    {
        Id = item.Id,
        Category = item.Category,
        Text = item.Text,
        IsSuggestion = item.Status == MemoryCategories.Suggested
    }.Refill();

    public static CreateMemoryRequestDto ToCreateMemoryRequestDto(this CreateMemoryViewModel model) => new()
    {
        Category = model.Category,
        Text = model.Text.Trim()
    };

    public static UpdateMemoryRequestDto ToUpdateMemoryRequestDto(this EditMemoryViewModel model) => new()
    {
        Category = model.Category,
        Text = model.Text.Trim()
    };

    private static MemoryItemViewModel ToItem(MemoryEntryDto item)
    {
        var kind = Kinds.FirstOrDefault(x => x.Category == item.Category);
        return new MemoryItemViewModel
        {
            Id = item.Id,
            Text = item.Text,
            CategoryLabel = kind.Label ?? "Andet",
            Icon = kind.Icon ?? "layers",
            UpdatedText = item.UpdatedAt.ToLocalDisplay(),
            SourceText = item.Source switch
            {
                "User" => "Tilføjet af dig",
                "Meeting" => "Fra et møde",
                _ => "Fra en samtale"
            },
            SourceConversationId = item.SourceConversationId
        };
    }

    private static List<SelectListItem> CategoryList(string selected) =>
        Kinds.Select(x => new SelectListItem(x.Label, x.Category, x.Category == selected)).ToList();
}
