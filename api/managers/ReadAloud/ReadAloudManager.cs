using api.Extensions;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Managers.Conversations;
using api.Managers.ReadAloud.Dtos;
using api.Managers.ReadAloud.Interfaces;
using api.Repositories.AiServerModels.Interfaces;
using api.Repositories.DocumentFiles.Interfaces;
using api.Repositories.DocumentFolders;
using api.Repositories.DocumentFolders.Interfaces;
using api.Repositories.ModelRoles.Interfaces;
using api.Repositories.UserSettings.Interfaces;

namespace api.Managers.ReadAloud;

/// <summary>
/// Oplæsning af dokumenter (step 56). Dokumentet findes ud fra stien som i filværktøjerne og deles i sætninger af ReadAloudText. Sætningerne
/// laves til tale én ad gangen med rollen Tale ud og brugerens stemme og hastighed (den fælles hjælper SpeechTargets), så en ændring af stemmen
/// slår igennem i næste sætning. Dokumentets tekst går aldrig til modellen.
/// </summary>
public class ReadAloudManager(
    IDocumentFolderRepository folders,
    IDocumentFileRepository files,
    IModelRoleRepository modelRoles,
    AiAdapterFactory adapters,
    IUserSettingRepository userSettings,
    IAiServerModelRepository aiServerModels) : IReadAloudManager
{
    /// <summary>Ord i minuttet med normal talehastighed. Bruges kun til skønnet over, hvor lang tid oplæsningen tager.</summary>
    public const int WordsPerMinute = 150;

    public async Task<ReadAloudPreparationDto> PrepareAsync(Guid userId, string path, string? fromHeading, CancellationToken cancellationToken = default)
    {
        var names = DocumentPath.Split(path);
        var folder = names.Count < 2 ? null : await folders.ResolvePathAsync(userId, DocumentPath.Combine(names.Take(names.Count - 1)), cancellationToken);
        var file = folder is null
            ? null
            : (await files.GetInFolderAsync(userId, folder.Id, cancellationToken)).FirstOrDefault(x => string.Equals(x.Name, names[^1], StringComparison.OrdinalIgnoreCase));
        if (file is null)
        {
            return ReadAloudPreparationDto.Fail(ReadAloudOutcome.NotFound,
                $"Filen {path} findes ikke. Find den rigtige sti med list_folder eller search_documents, og prøv igen.");
        }

        var filePath = DocumentPath.Combine((await folders.GetPathsAsync(userId, [folder!.Id], cancellationToken)).GetValueOrDefault(folder.Id, string.Empty), file.Name);
        if (!DocumentFileHelper.IsMarkdown(DocumentFileHelper.ExtensionOf(file.Name)))
        {
            return ReadAloudPreparationDto.Fail(ReadAloudOutcome.NotMarkdown, $"{filePath} er ikke et dokument, der kan læses op. Kun Markdown-dokumenter (.md) kan læses op.");
        }

        var target = await SpeechTargets.ResolveAsync(userId, modelRoles, adapters, userSettings, aiServerModels, cancellationToken);
        if (target is null)
        {
            return ReadAloudPreparationDto.Fail(ReadAloudOutcome.NoSpeechOut,
                "Dokumentet kan ikke læses op, fordi rollen Tale ud ikke er sat, eller dens server er slået fra. En administrator kan sætte den under Indstillinger.");
        }

        var text = await files.ReadTextAsync(userId, file.Id, DocumentFileHelper.MaxMarkdownChars, cancellationToken);
        var sentences = text is null ? [] : ReadAloudText.Sentences(text.Text);
        if (sentences.Count == 0)
        {
            return ReadAloudPreparationDto.Fail(ReadAloudOutcome.Empty, $"Der er ingen tekst at læse op i {filePath}.");
        }

        string? startHeading = null;
        if (!string.IsNullOrWhiteSpace(fromHeading))
        {
            var start = ReadAloudText.IndexOfHeading(sentences, fromHeading);
            if (start < 0)
            {
                var headings = ReadAloudText.Headings(sentences);
                return ReadAloudPreparationDto.Fail(ReadAloudOutcome.HeadingNotFound, headings.Count == 0
                    ? $"{filePath} har ingen overskrifter. Læs dokumentet op fra begyndelsen uden fromHeading."
                    : $"Ingen overskrift i {filePath} passer til \"{fromHeading.Trim()}\". Overskrifterne er: {string.Join("; ", headings.Take(30))}.");
            }

            startHeading = sentences[start].Text;
            sentences = sentences[start..];
        }

        // Skønnet regnes på det, stemmen siger: "1.250 kr." er fem ord.
        var words = sentences.Sum(x => x.Spoken.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length);
        return new ReadAloudPreparationDto
        {
            Outcome = ReadAloudOutcome.Success,
            FileId = file.Id,
            Path = filePath,
            Name = file.Name,
            StartHeading = startHeading,
            Sentences = sentences,
            EstimatedMinutes = Math.Max(1, (int)Math.Ceiling(words / (WordsPerMinute * target.Rate)))
        };
    }

    public async Task<ReadAloudAudioDto?> SynthesizeAsync(Guid userId, string text, CancellationToken cancellationToken = default)
    {
        var target = await SpeechTargets.ResolveAsync(userId, modelRoles, adapters, userSettings, aiServerModels, cancellationToken);
        if (target is null)
        {
            return null;
        }

        var audio = await target.Adapter.SynthesizeAsync(target.Connection,
            new AiSpeechRequestDto { Model = target.Voice, Text = text, Speed = target.Rate }, cancellationToken);
        return new ReadAloudAudioDto { SampleRate = audio.SampleRate, Pcm16 = audio.Pcm16 };
    }
}
