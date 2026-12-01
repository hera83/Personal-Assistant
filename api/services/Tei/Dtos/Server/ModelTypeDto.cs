using System.Text.Json;

namespace api.Services.Tei.Dtos.Server;

/// <summary>Modellens type: {"embedding": {"pooling": "cls"}}, {"classifier": {…}} eller {"reranker": {…}}.</summary>
public class ModelTypeDto
{
    public JsonElement? Embedding { get; set; }
    public JsonElement? Classifier { get; set; }
    public JsonElement? Reranker { get; set; }
}
