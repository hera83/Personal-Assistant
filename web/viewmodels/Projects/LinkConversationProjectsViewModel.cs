using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace web.ViewModels.Projects;

/// <summary>Knyt en samtale til projektet (fanen Samtaler).</summary>
public class LinkConversationProjectsViewModel
{
    [Display(Name = "Knyt en samtale til projektet")]
    public Guid? ConversationId { get; set; }

    /// <summary>De nyeste samtaler uden for projektet (fyldes af controlleren).</summary>
    public List<SelectListItem> Options { get; set; } = [];
}
