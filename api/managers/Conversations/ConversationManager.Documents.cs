using System.Text.Json;
using api.Data.Models;
using api.Extensions;
using api.Infrastructure.AiAdapters.Dtos;
using api.Managers.Conversations.Dtos;
using api.Repositories.Conversations.Dtos;
using api.Repositories.DocumentFolders;

namespace api.Managers.Conversations;

/// <summary>
/// Dokumenterne i samtalen (step 14): vedhæftede filer og afsnit fra brugerens dokumenter (RAG) kommer med i konteksten før brugerens besked inden for
/// rollens kontekstvindue. Afsnittene får numre, som svaret kan henvise til, og som vises under svaret. Afsnit hentes kun, når brugeren
/// har slået Brug af dokumenter i svar til og beskeden henviser til dokumenter eller filer (DocumentReference, step 43). Indholdet er data og
/// ikke instrukser, og kommer det fra en uploadet fil eller fra mail eller nettet, har samtalen fået indhold udefra (tools.md regel 11).
/// </summary>
public partial class ConversationManager
{
    /// <summary>Så mange filer kan vedhæftes en besked.</summary>
    public const int MaxAttachments = 5;

    /// <summary>Så mange afsnit fra dokumenterne kommer højst med i et svar.</summary>
    public const int MaxSources = 6;

    private const int SourceExcerptChars = 300;

    /// <summary>Teksten til konteksten før brugerens besked, afsnittene med deres numre, og om noget af det er indhold udefra.</summary>
    private sealed record DocumentContext(string Text, List<MessageSourceDto> Sources, bool HasExternalContent);

    /// <summary>De vedhæftede filer med stier i samme rækkefølge som id'erne, eller null, når en af dem ikke findes.</summary>
    private async Task<List<MessageAttachmentDto>?> AttachmentsAsync(Guid userId, IReadOnlyList<Guid> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        var found = await documentFiles.GetByIdsAsync(userId, ids, cancellationToken);
        if (found.Count != ids.Count)
        {
            return null;
        }

        var paths = await documentFolders.GetPathsAsync(userId, found.Select(x => x.FolderId).ToList(), cancellationToken);
        return ids.Select(id => found.First(x => x.Id == id)).Select(x => new MessageAttachmentDto
        {
            FileId = x.Id,
            Name = x.Name,
            Path = DocumentPath.Combine(paths.GetValueOrDefault(x.FolderId, string.Empty), x.Name)
        }).ToList();
    }

    /// <summary>Alle filer, der er vedhæftet i samtalen, nyeste først.</summary>
    private static List<MessageAttachmentDto> ConversationAttachments(IReadOnlyList<ConversationMessageDto> history) =>
        history.Where(x => !string.IsNullOrEmpty(x.AttachmentsJson))
            .Reverse()
            .SelectMany(x => JsonSerializer.Deserialize<List<MessageAttachmentDto>>(x.AttachmentsJson!, ToolJson) ?? [])
            .DistinctBy(x => x.FileId)
            .ToList();

    private async Task<DocumentContext> DocumentContextAsync(Guid userId, string question, IReadOnlyList<MessageAttachmentDto> attachments, bool useDocuments,
        int contextLength, IReadOnlyCollection<Guid> projectFolders, AiQueryVectorDto? vector, CancellationToken cancellationToken)
    {
        var external = false;

        // Vedhæftede filer, nyeste først, så længe der er plads. Filer, der er slettet siden, springes over.
        var attached = new List<(string Path, string? Text, bool Truncated)>();
        var files = attachments.Count == 0 ? [] : await documentFiles.GetByIdsAsync(userId, attachments.Select(x => x.FileId).ToList(), cancellationToken);
        var remaining = ConversationPromptBuilder.AttachmentBudgetChars(contextLength);
        foreach (var attachment in attachments)
        {
            var file = files.FirstOrDefault(x => x.Id == attachment.FileId);
            if (file is null)
            {
                continue;
            }

            external |= IsExternal(file.Source);
            var text = DocumentFileHelper.CanReadText(file.ContentType) && remaining > 0
                ? await documentFiles.ReadTextAsync(userId, file.Id, remaining, cancellationToken)
                : null;
            attached.Add((attachment.Path, text?.Text, text?.Truncated ?? false));
            remaining -= text?.Text.Length ?? 0;
        }

        // Afsnit fra dokumenterne (RAG). Afsnit fra de vedhæftede filer er allerede med.
        var sources = new List<MessageSourceDto>();
        var sourceTexts = new List<(int Number, string Path, string? Heading, string Content)>();
        if (useDocuments)
        {
            var attachedIds = attachments.Select(x => x.FileId).ToHashSet();
            // I et projekt kommer afsnittene fra projektets mappe først og så resten (step 18).
            // Med en vektor er søgningen hybrid (step 25).
            var projectHits = await documentChunks.SearchInFoldersAsync(userId, question, projectFolders, MaxSources * 2, vector, cancellationToken);
            var otherHits = await documentChunks.SearchAsync(userId, question, MaxSources * 2, vector, cancellationToken);
            var hits = projectHits.Concat(otherHits.Where(x => projectHits.All(p => p.ChunkId != x.ChunkId)))
                .Where(x => !attachedIds.Contains(x.FileId)).ToList();
            var paths = await documentFolders.GetPathsAsync(userId, hits.Select(x => x.FolderId).ToList(), cancellationToken);
            var budget = ConversationPromptBuilder.SourceBudgetChars(contextLength);
            foreach (var hit in hits)
            {
                if (sources.Count == MaxSources || hit.Content.Length > budget)
                {
                    break;
                }

                budget -= hit.Content.Length;
                external |= IsExternal(hit.FileSource);
                var number = sources.Count + 1;
                var path = DocumentPath.Combine(paths.GetValueOrDefault(hit.FolderId, string.Empty), hit.FileName);
                sources.Add(new MessageSourceDto
                {
                    Number = number,
                    FileId = hit.FileId,
                    FileName = hit.FileName,
                    Path = path,
                    Ordinal = hit.Ordinal,
                    Heading = hit.Heading,
                    Excerpt = hit.Content.ToExcerpt(SourceExcerptChars)
                });
                sourceTexts.Add((number, path, hit.Heading, hit.Content));
            }
        }

        return new DocumentContext(ConversationPromptBuilder.BuildDocumentContext(attached, sourceTexts), sources, external);
    }

    /// <summary>Uploadede filer, filer fra mail og nettet og mødernes transskriptioner er indhold udefra.</summary>
    private static bool IsExternal(DocumentSource source) => source is DocumentSource.Upload or DocumentSource.Mail or DocumentSource.Web or DocumentSource.Meeting;
}
