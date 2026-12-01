namespace web.ViewModels.ModelRoles;

/// <summary>Søgeindekset med embeddings under rollen Embeddings (step 25): en linje om modellen og hvor langt den er, og antallet pr. type.</summary>
public class EmbeddingStatusViewModel
{
    public string Text { get; set; } = string.Empty;
    public string? Detail { get; set; }

    /// <summary>Alle tekster har en embedding, eller rollen har ingen model.</summary>
    public bool Complete { get; set; }
}
