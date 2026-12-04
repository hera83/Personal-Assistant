using api.Extensions;
using api.Managers.Documents.Dtos;
using api.Repositories.DocumentFiles.Dtos;

namespace api.Managers.Documents;

/// <summary>
/// Migrationen til Markdown (step 54): de filer, der blev gemt, før alt i dokumenterne blev Markdown (.pdf, .docx, .txt, .csv …), laves om
/// af DocumentMarkdownMigrationWorker. Originalen bliver en version, så intet går tabt, og indekset og embeddings laves igen af de
/// eksisterende jobs. En fil, der ikke kan laves om, bliver, som den er, og fejlen gemmes på filen, så den logges og prøves én gang.
/// Mødelyden (.ogg) er ikke et dokument og røres ikke. Idempotent: en fil, der er lavet om, er .md og findes ikke igen.
/// </summary>
public partial class DocumentManager
{
    public async Task<MarkdownMigrationResultDto> MigrateToMarkdownAsync(int take, CancellationToken cancellationToken = default)
    {
        var candidates = await files.GetMarkdownMigrationCandidatesAsync(Math.Clamp(take, 1, 100), cancellationToken);
        var result = new MarkdownMigrationResultDto { Found = candidates.Count };
        foreach (var file in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var convertedFrom = DocumentFileHelper.ExtensionOf(file.Name);
            MarkdownConversionResult converted;
            try
            {
                // Konverteringerne læser synkront (PdfPig og Open XML SDK), så de kører på en tråd fra puljen.
                converted = await Task.Run(() =>
                {
                    using var stream = new FileStream(file.AbsolutePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                    return DocumentFileHelper.ToMarkdown(stream, file.Name);
                }, cancellationToken);
            }
            catch (ConversionException ex)
            {
                await MarkFailedAsync(file, convertedFrom, ex.Message, ex, cancellationToken);
                result.Failed++;
                continue;
            }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
            {
                await MarkFailedAsync(file, convertedFrom, "Filen findes ikke på disken.", ex, cancellationToken);
                result.Failed++;
                continue;
            }

            // Det nye navn må ikke være taget af en mappe eller en anden fil i samme mappe: "Rapport.pdf" bliver "Rapport (fra pdf).md",
            // når "Rapport.md" findes. Repositoriet tjekker også filerne i papirkurven.
            var takenNames = (await folders.GetChildrenAsync(file.UserId, file.FolderId, cancellationToken)).Select(x => x.Name).ToList();
            await using var markdown = DocumentFileHelper.MarkdownStream(converted.Markdown);
            var updated = await files.ConvertToMarkdownAsync(new ConvertDocumentFileDto
            {
                UserId = file.UserId,
                Id = file.Id,
                ExpectedVersion = file.Version,
                ExpectedName = file.Name,
                Name = DocumentFileHelper.MarkdownName(file.Name),
                TakenNames = takenNames,
                NameLabel = convertedFrom.Length > 1 ? "fra " + convertedFrom[1..] : "konverteret",
                ConvertedFrom = convertedFrom,
                Warnings = converted.Warnings.ToList(),
                Content = markdown
            }, cancellationToken);
            if (updated is not null)
            {
                result.Converted++;
                logger.LogInformation("Document file {FileId} was converted from {Extension} to Markdown as version {Version}",
                    file.Id, convertedFrom, updated.Version);
            }
        }

        return result;
    }

    /// <summary>Gemmer fejlen på filen (vises på filsiden) og logger den én gang: versionen prøves ikke igen.</summary>
    private async Task MarkFailedAsync(MarkdownMigrationFileDto file, string convertedFrom, string error, Exception exception, CancellationToken cancellationToken)
    {
        await files.MarkConversionFailedAsync(file.UserId, file.Id, file.Version, convertedFrom, error, cancellationToken);
        logger.LogWarning(exception, "Document file {FileId} ({Extension}) could not be converted to Markdown and is kept as it is: {Reason}",
            file.Id, convertedFrom, error);
    }
}
