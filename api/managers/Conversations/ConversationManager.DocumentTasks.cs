using api.Extensions;
using api.Managers.Documents;
using api.Tools.DocumentReading;
using api.Tools.DocumentReadingAloud;
using api.Tools.DocumentWriting;

namespace api.Managers.Conversations;

/// <summary>
/// Dokumentopgaver (step 64): at læse et dokument op, at gemme noget, eller en besked, der henviser til dokumenter eller nævner et dokument ved navn.
/// Målingen 2026-12-05 viste, at modellen spurgte, hvor et dokument lå, og hvad det hed, i stedet for at bruge funktionerne, fordi den ikke vidste,
/// hvad der fandtes. En dokumentopgave går derfor direkte til arbejde (PlanAsync), og titeltræet og de dokumenter, beskeden nævner, står i konteksten
/// før brugerens besked. Kun når et af dokumentværktøjerne er med. Titeltræet har kun navne, aldrig indhold (DocumentLookup).
/// </summary>
public partial class ConversationManager
{
    /// <summary>Så mange dokumenter, beskeden nævner, står højst i konteksten.</summary>
    public const int MaxMentionedDocuments = 5;

    private static readonly string[] DocumentToolNames = [DocumentReadingTool.ToolName, DocumentWritingTool.ToolName, DocumentReadingAloudTool.ToolName];

    /// <summary>
    /// Dokumentopgaven: om beskeden er en (IsTask), om den beder om oplæsning med værktøjet med (ReadAloud), om den nævner dokumenter ved navn
    /// (MentionsDocuments) og teksten til konteksten (tom uden en opgave).
    /// </summary>
    private sealed record DocumentTaskContext(bool IsTask, bool ReadAloud, bool MentionsDocuments, string Text)
    {
        public static readonly DocumentTaskContext None = new(false, false, false, string.Empty);
    }

    private async Task<DocumentTaskContext> DocumentTaskContextAsync(Guid userId, string text, IReadOnlyList<AvailableTool> available, int contextLength,
        CancellationToken cancellationToken)
    {
        var tools = available.Select(x => x.Tool.Name).ToHashSet(StringComparer.Ordinal);
        if (!DocumentToolNames.Any(tools.Contains))
        {
            return DocumentTaskContext.None;
        }

        var kind = DocumentTask.Detect(text);
        if (kind == DocumentTaskKind.None)
        {
            // Uden ord om dokumenter er beskeden kun en opgave, når den tydeligt nævner et af brugerens dokumenter. Navnene hentes uden at oprette
            // rødderne, så en bruger uden dokumenter ikke får mapper af at sige hej.
            var names = await documentFiles.GetNamesAsync(userId, cancellationToken);
            if (!names.Any(x => DocumentFileHelper.IsMarkdown(DocumentFileHelper.ExtensionOf(x.Name)) &&
                                DocumentNameMatcher.Mentioned(text, x.Name, DocumentNameMatcher.MentionMinChars) > 0))
            {
                return DocumentTaskContext.None;
            }
        }

        var catalog = await DocumentLookup.LoadAsync(userId, documentFolders, documentFiles, cancellationToken);
        var mentioned = DocumentLookup.Mentioned(catalog, text, MaxMentionedDocuments,
            kind == DocumentTaskKind.None ? DocumentNameMatcher.MentionMinChars : DocumentNameMatcher.MentionTaskMinChars);
        if (kind == DocumentTaskKind.None && mentioned.Count == 0)
        {
            return DocumentTaskContext.None;
        }

        var overview = DocumentLookup.Overview(catalog, ConversationPromptBuilder.DocumentOverviewBudgetChars(contextLength));
        var readAloud = kind.HasFlag(DocumentTaskKind.ReadAloud) && tools.Contains(DocumentReadingAloudTool.ToolName);
        logger.LogInformation("The message is a document task ({Kind}): {Folders} folders and {Files} documents in the overview, {Mentioned} mentioned by name",
            kind, catalog.Folders.Count, catalog.Files.Count, mentioned.Count);
        return new DocumentTaskContext(true, readAloud, mentioned.Count > 0,
            ConversationPromptBuilder.BuildDocumentOverviewContext(overview, mentioned.Select(x => x.Path).ToList()));
    }
}
