namespace api.Services.TextGen.Dtos.Load;

/// <summary>POST /v1/internal/model/load. Kontekstvinduet sendes som args.ctx_size (n_ctx og max_seq_len ignoreres).</summary>
public class LoadModelRequestDto
{
    public string ModelName { get; set; } = string.Empty;
    public LoadArgsDto Args { get; set; } = new();
}
