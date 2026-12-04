using System.Text;
using api.Managers.Workspace.Dtos;
using api.Managers.Workspace.Interfaces;
using api.Repositories.WorkFiles.Dtos;
using api.Repositories.WorkFiles.Interfaces;

namespace api.Managers.Workspace;

/// <summary>
/// Assistentens arbejdsmappe (step 52): kladder og mellemresultater i flade filer, som brugeren ikke ser. Grænserne pr. bruger er højst
/// <see cref="MaxFiles"/> filer, <see cref="MaxFileBytes"/> bytes pr. fil og <see cref="MaxTotalBytes"/> bytes i alt, så en model, der løber løbsk,
/// ikke fylder disken. Filer, der ikke er rettet i Workspace:RetentionHours timer, slettes af WorkspaceCleanupWorker.
/// </summary>
public class WorkspaceManager(IWorkFileRepository files, IConfiguration configuration, TimeProvider timeProvider, ILogger<WorkspaceManager> logger) : IWorkspaceManager
{
    public const int MaxFiles = 50;
    public const int MaxFileBytes = 1024 * 1024;
    public const long MaxTotalBytes = 20L * 1024 * 1024;
    public const int DefaultRetentionHours = 72;

    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    public async Task<WorkspaceListingDto> ListAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var all = await files.GetAllAsync(userId, cancellationToken);
        return new WorkspaceListingDto { Files = all, TotalBytes = all.Sum(x => x.SizeBytes) };
    }

    public async Task<WorkspaceResultDto<WorkFileDto>> SaveAsync(Guid userId, string name, string content, CancellationToken cancellationToken = default)
    {
        if (WorkFileNames.Validate(name) is { } nameError)
        {
            return WorkspaceResultDto<WorkFileDto>.Fail(WorkspaceOutcome.InvalidName, nameError);
        }

        if (string.IsNullOrEmpty(content))
        {
            return WorkspaceResultDto<WorkFileDto>.Fail(WorkspaceOutcome.InvalidContent, "Skriv teksten, der skal gemmes (content).");
        }

        if (content.Contains('\0'))
        {
            return WorkspaceResultDto<WorkFileDto>.Fail(WorkspaceOutcome.InvalidContent, "Teksten må ikke indeholde nul-tegn.");
        }

        byte[] bytes;
        try
        {
            bytes = StrictUtf8.GetBytes(content);
        }
        catch (EncoderFallbackException)
        {
            return WorkspaceResultDto<WorkFileDto>.Fail(WorkspaceOutcome.InvalidContent, "Teksten er ikke gyldig tekst (UTF-8).");
        }

        if (bytes.Length > MaxFileBytes)
        {
            return WorkspaceResultDto<WorkFileDto>.Fail(WorkspaceOutcome.TooLarge,
                $"Filen er for stor ({Megabytes(bytes.Length)} MB). Højst {MaxFileBytes / (1024 * 1024)} MB pr. fil: del teksten i flere filer.");
        }

        name = name.Trim();
        var existing = await files.GetByNameAsync(userId, name, cancellationToken);
        var usage = await files.GetUsageAsync(userId, cancellationToken);
        if (existing is null && usage.Count >= MaxFiles)
        {
            return WorkspaceResultDto<WorkFileDto>.Fail(WorkspaceOutcome.TooManyFiles,
                $"Arbejdsmappen har allerede {MaxFiles} filer, som er det højeste. Slet filer, du ikke skal bruge mere, med delete_work_file.");
        }

        if (usage.TotalBytes - (existing?.SizeBytes ?? 0) + bytes.Length > MaxTotalBytes)
        {
            return WorkspaceResultDto<WorkFileDto>.Fail(WorkspaceOutcome.StorageFull,
                $"Arbejdsmappen må højst fylde {MaxTotalBytes / (1024 * 1024)} MB i alt, og den fylder {Megabytes(usage.TotalBytes)} MB. Slet filer, du ikke skal bruge mere, med delete_work_file.");
        }

        await using var stream = new MemoryStream(bytes, writable: false);
        var saved = await files.SaveAsync(userId, new SaveWorkFileDto { Name = name, ContentType = WorkFileNames.ContentTypeOf(name), Content = stream }, cancellationToken);
        return WorkspaceResultDto<WorkFileDto>.Success(saved);
    }

    public async Task<WorkspaceResultDto<WorkspaceTextSegmentDto>> ReadAsync(Guid userId, string name, int offset, int length, CancellationToken cancellationToken = default)
    {
        var trimmed = name?.Trim() ?? string.Empty;
        var text = trimmed.Length == 0 ? null : await files.ReadTextAsync(userId, trimmed, cancellationToken);
        if (text is null)
        {
            return WorkspaceResultDto<WorkspaceTextSegmentDto>.Fail(WorkspaceOutcome.NotFound,
                $"Filen {trimmed} findes ikke i arbejdsmappen. Brug list_work_files for at se filerne (de slettes efter en tid).");
        }

        offset = Math.Clamp(offset, 0, text.Length);
        var count = Math.Clamp(length, 0, text.Length - offset);

        // Et stykke slutter aldrig midt i et surrogatpar (fx en emoji).
        if (count > 0 && offset + count < text.Length && char.IsHighSurrogate(text[offset + count - 1]))
        {
            count--;
        }

        return WorkspaceResultDto<WorkspaceTextSegmentDto>.Success(new WorkspaceTextSegmentDto
        {
            Name = trimmed,
            Text = text.Substring(offset, count),
            Offset = offset,
            TotalChars = text.Length
        });
    }

    public async Task<WorkspaceResultDto<bool>> DeleteAsync(Guid userId, string name, CancellationToken cancellationToken = default)
    {
        var trimmed = name?.Trim() ?? string.Empty;
        return trimmed.Length > 0 && await files.DeleteAsync(userId, trimmed, cancellationToken)
            ? WorkspaceResultDto<bool>.Success(true)
            : WorkspaceResultDto<bool>.Fail(WorkspaceOutcome.NotFound, $"Filen {trimmed} findes ikke i arbejdsmappen. Brug list_work_files for at se filerne.");
    }

    public async Task<int> PurgeExpiredAsync(CancellationToken cancellationToken = default)
    {
        var hours = configuration.GetValue("Workspace:RetentionHours", DefaultRetentionHours);
        if (hours == 0)
        {
            return 0;
        }

        if (hours < 0)
        {
            hours = DefaultRetentionHours;
        }

        var deleted = await files.DeleteNotChangedSinceAsync(timeProvider.GetUtcNow().UtcDateTime.AddHours(-hours), cancellationToken);
        if (deleted > 0)
        {
            logger.LogInformation("Deleted {Files} files from the workspace that had not been changed in {Hours} hours", deleted, hours);
        }

        return deleted;
    }

    private static string Megabytes(long bytes) => (bytes / 1024.0 / 1024.0).ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("da-DK"));
}
