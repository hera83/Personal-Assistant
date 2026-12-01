namespace api.Managers.Embeddings.Dtos;

/// <summary>Typerne af tekster med embeddings (EmbeddingTypeStatusDto.Type), i den rækkefølge de beregnes.</summary>
public static class EmbeddingTypes
{
    public const string Memory = "Memory";
    public const string Conversations = "Conversations";
    public const string Documents = "Documents";
    public const string Mails = "Mails";
}
