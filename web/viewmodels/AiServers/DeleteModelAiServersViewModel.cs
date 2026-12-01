using System.ComponentModel.DataAnnotations;

namespace web.ViewModels.AiServers;

public class DeleteModelAiServersViewModel
{
    public Guid ServerId { get; set; }
    public string ServerName { get; set; } = string.Empty;
    public string ModelName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Skriv modellens navn for at bekræfte.")]
    [Display(Name = "Skriv modellens navn for at bekræfte")]
    public string ConfirmModelName { get; set; } = string.Empty;
}
