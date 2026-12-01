using api.Data.Models;
using api.Extensions;
using api.Managers.Knowledge.Interfaces;
using api.Repositories.DocumentChunks.Interfaces;
using api.Repositories.DocumentFiles.Interfaces;

namespace api.Managers.Knowledge;

/// <summary>
/// Søgeindekset for dokumenterne: nye, rettede og gendannede filer deles op i afsnit (DocumentChunker) og erstatter filens gamle afsnit.
/// Teksten i PDF og DOCX læses af repositoriet (step 25) og deles som Markdown. En fil uden tekst (fx en scannet PDF) og andre typer
/// markeres NotSupported. En fil, der fejler eller ikke kan læses, markeres Failed og logges, så de andre filer stadig bliver behandlet.
/// Ændres filen imens, forbliver den Pending og behandles igen. Embeddings til afsnittene beregnes bagefter af managers/Embeddings/.
/// </summary>
public class KnowledgeManager(IDocumentFileRepository files, IDocumentChunkRepository chunks, ILogger<KnowledgeManager> logger) : IKnowledgeManager
{
    public const int BatchSize = 20;

    /// <summary>Så meget af en fil deles op (tegn). Resten kommer ikke i søgeindekset.</summary>
    public const int MaxIndexChars = 1_000_000;

    public async Task<int> IndexPendingAsync(CancellationToken cancellationToken = default)
    {
        var pending = await files.GetPendingIndexAsync(BatchSize, cancellationToken);
        foreach (var file in pending)
        {
            if (!DocumentFileHelper.CanReadText(file.ContentType))
            {
                await chunks.DeleteForFileAsync(file.UserId, file.Id, cancellationToken);
                await files.SetIndexStateAsync(file.Id, file.Version, DocumentIndexState.NotSupported, cancellationToken);
                continue;
            }

            try
            {
                var text = await files.ReadTextAsync(file.UserId, file.Id, MaxIndexChars, cancellationToken);
                if (text is null)
                {
                    // Er filen lagt i papirkurven imens, venter den, til den gendannes. Findes rækken, mangler filen på disken, og så
                    // bliver den Failed. Ellers ville den blive ved med at vente, og jobbet ville behandle den igen og igen.
                    if (await files.GetByIdAsync(file.UserId, file.Id, cancellationToken) is not null)
                    {
                        logger.LogWarning("Indexing document {FileId} failed: the file is missing in app_files", file.Id);
                        await files.SetIndexStateAsync(file.Id, file.Version, DocumentIndexState.Failed, cancellationToken);
                    }

                    continue;
                }

                if (text.Unreadable)
                {
                    await files.SetIndexStateAsync(file.Id, file.Version, DocumentIndexState.Failed, cancellationToken);
                    continue;
                }

                if (text.Extracted && string.IsNullOrWhiteSpace(text.Text))
                {
                    // En scannet PDF har ingen tekst. OCR er ikke med.
                    await chunks.DeleteForFileAsync(file.UserId, file.Id, cancellationToken);
                    await files.SetIndexStateAsync(file.Id, file.Version, DocumentIndexState.NotSupported, cancellationToken);
                    continue;
                }

                // Teksten fra PDF og DOCX er Markdown med overskrifter (DocumentTextExtractor).
                var extension = text.Extracted ? ".md"
                    : file.ContentType.StartsWith("text/csv", StringComparison.OrdinalIgnoreCase) ? ".csv"
                    : file.ContentType.StartsWith("text/markdown", StringComparison.OrdinalIgnoreCase) ? ".md"
                    : ".txt";
                await chunks.ReplaceForFileAsync(file.UserId, file.Id, DocumentChunker.Split(text.Text, extension), cancellationToken);
                await files.SetIndexStateAsync(file.Id, file.Version, DocumentIndexState.Indexed, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Indexing document {FileId} failed", file.Id);
                await files.SetIndexStateAsync(file.Id, file.Version, DocumentIndexState.Failed, cancellationToken);
            }
        }

        return pending.Count;
    }
}
