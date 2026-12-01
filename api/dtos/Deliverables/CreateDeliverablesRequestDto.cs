using System.ComponentModel.DataAnnotations;

namespace api.Dtos.Deliverables;

/// <summary>En leverance fra et møde eller en samtale. Mappen som id (siden) eller sti (mapper, der mangler, oprettes). Uden: mødets mappe eller Dokumenthotel.</summary>
public class CreateDeliverablesRequestDto
{
    [AllowedValues("ProjectPlan", "PocSpecification", ErrorMessage = "Kind skal være ProjectPlan eller PocSpecification.")]
    public string Kind { get; set; } = string.Empty;

    public Guid? MeetingId { get; set; }
    public Guid? ConversationId { get; set; }
    public Guid? FolderId { get; set; }

    [StringLength(1000, ErrorMessage = "Stien må højst være {1} tegn.")]
    public string? FolderPath { get; set; }

    [StringLength(2000, ErrorMessage = "Ønskerne må højst være {1} tegn.")]
    public string? Instructions { get; set; }
}
