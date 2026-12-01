namespace api.Services.LlamaCpp.Dtos.Server;

/// <summary>
/// GET /props. Med én model: build_info, model_path og default_generation_settings.n_ctx (kontekstvinduet pr. slot).
/// I routertilstand: role = "router", max_instances og model_path = "none".
/// </summary>
public class PropsResponseDto
{
    /// <summary>"router" i routertilstand, ellers ikke sat.</summary>
    public string? Role { get; set; }

    /// <summary>Build-nummer og commit, fx "b12723-2d8a325". Samme tekst som system_fingerprint i samtalen.</summary>
    public string? BuildInfo { get; set; }

    public string? ModelPath { get; set; }
    public string? ModelAlias { get; set; }
    public int? TotalSlots { get; set; }
    public int? MaxInstances { get; set; }
    public DefaultGenerationSettingsDto? DefaultGenerationSettings { get; set; }
}
