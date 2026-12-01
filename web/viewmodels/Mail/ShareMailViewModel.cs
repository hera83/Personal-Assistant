using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.Mail;

/// <summary>Del som mail (step 20): et referat eller en leverance sendt til mødets deltagere og andre modtagere med filen vedhæftet.</summary>
public class ShareMailViewModel
{
    /// <summary>Mødet, hvis referat deles, eller null.</summary>
    public Guid? MeetingId { get; set; }

    /// <summary>Leverancen, der deles, eller null.</summary>
    public Guid? DeliverableId { get; set; }

    public string Heading { get; set; } = string.Empty;
    public string AttachmentName { get; set; } = string.Empty;
    public bool CanSend { get; set; }
    public string FromText { get; set; } = string.Empty;

    /// <summary>Adressen tilbage til referatet eller leverancen.</summary>
    public string BackUrl { get; set; } = "/";

    public List<ShareRecipientViewModel> Recipients { get; set; } = [];

    [StringLength(2000, ErrorMessage = "Modtagerne må højst fylde {1} tegn.")]
    [Display(Name = "Andre modtagere")]
    public string? OtherRecipients { get; set; }

    [Required(ErrorMessage = "Skriv et emne.")]
    [StringLength(500, ErrorMessage = "Emnet må højst være {1} tegn.")]
    [Display(Name = "Emne")]
    public string Subject { get; set; } = string.Empty;

    [StringLength(20000, ErrorMessage = "Teksten må højst være {1} tegn.")]
    [Display(Name = "Besked")]
    public string? Body { get; set; }

    public string? Error { get; set; }
}
