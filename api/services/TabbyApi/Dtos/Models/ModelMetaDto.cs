using System.Text.Json.Serialization;

namespace api.Services.TabbyApi.Dtos.Models;

/// <summary>Fra modellens config.json. n_ctx og size kun for den indlæste model (size er 0 for de andre).</summary>
public class ModelMetaDto
{
    [JsonPropertyName("n_ctx_train")]
    public int? NCtxTrain { get; set; }

    [JsonPropertyName("n_ctx")]
    public int? NCtx { get; set; }

    /// <summary>Størrelsen af *.safetensors i bytes.</summary>
    public long? Size { get; set; }
}
