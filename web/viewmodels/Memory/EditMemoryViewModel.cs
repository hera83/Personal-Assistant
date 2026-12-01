using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using web.Services.AssistantApi.Dtos.Memory;

namespace web.ViewModels.Memory;

/// <summary>Ret en hukommelse eller et forslag.</summary>
public class EditMemoryViewModel
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Vælg en kategori.")]
    [AllowedValues(MemoryCategories.People, MemoryCategories.Projects, MemoryCategories.Preferences, MemoryCategories.Other, ErrorMessage = "Vælg en kategori.")]
    [Display(Name = "Kategori")]
    public string Category { get; set; } = MemoryCategories.Other;

    [Required(ErrorMessage = "Skriv, hvad assistenten skal huske.")]
    [StringLength(500, ErrorMessage = "Teksten må højst være {1} tegn.")]
    [Display(Name = "Hukommelse")]
    public string Text { get; set; } = string.Empty;

    /// <summary>Et forslag, der endnu ikke er godkendt. Godkendes ikke af at blive rettet.</summary>
    public bool IsSuggestion { get; set; }

    /// <summary>Kategorierne til listen. Fyldes af controlleren.</summary>
    public List<SelectListItem> Categories { get; set; } = [];
}
