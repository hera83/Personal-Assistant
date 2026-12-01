using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace web.ViewModels.Projects;

/// <summary>Knyt et møde til projektet (fanen Møder).</summary>
public class LinkMeetingProjectsViewModel
{
    [Display(Name = "Knyt et møde til projektet")]
    public Guid? MeetingId { get; set; }

    /// <summary>Møderne uden for projektet (fyldes af controlleren).</summary>
    public List<SelectListItem> Options { get; set; } = [];
}
