using System.ComponentModel.DataAnnotations;

namespace api.Dtos.AiServers;

public class StartOperationAiServersRequestDto
{
    /// <summary>Download, Update eller Delete.</summary>
    [Required(ErrorMessage = "Vælg en handling.")]
    [AllowedValues("Download", "Update", "Delete", ErrorMessage = "Kind skal være Download, Update eller Delete.")]
    public string Kind { get; set; } = string.Empty;

    /// <summary>Modellens navn og tag, fx "smollm2:135m" eller "hf.co/bruger/model:Q4_K_M".</summary>
    [Required(ErrorMessage = "Skriv modellens navn.")]
    [StringLength(300, ErrorMessage = "Modelnavnet må højst være {1} tegn.")]
    public string ModelName { get; set; } = string.Empty;

    /// <summary>Modellens navn skrevet igen. Kræves ved sletning.</summary>
    [StringLength(300)]
    public string? ConfirmModelName { get; set; }
}
