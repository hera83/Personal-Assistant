namespace api.Services.TextGen.Dtos.Models;

/// <summary>GET /v1/internal/model/list (kræver admin-nøglen): alle modeller på disken.</summary>
public class ModelListResponseDto
{
    public List<string> ModelNames { get; set; } = [];
}
