using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using api.Data.Models;
using api.Extensions;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Managers.Conversations.Dtos;
using api.Managers.Documents;
using api.Repositories.Conversations.Dtos;
using api.Tools.Chart;
using api.Tools.Diagram;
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
    /// (MentionsDocuments), teksten til konteksten (tom uden en opgave), skubbet til opgaven (step 65, null uden en opgave) og dokumentets sti, når
    /// beskeden svarer på oplæsningens spørgsmål om, hvad der skal springes over (ReadAloudPath, step 65).
    /// </summary>
    private sealed record DocumentTaskContext(bool IsTask, bool ReadAloud, bool MentionsDocuments, string Text, string? Nudge, string? ReadAloudPath = null)
    {
        public static readonly DocumentTaskContext None = new(false, false, false, string.Empty, null);
    }

    /// <summary>
    /// Skubbet til en dokumentopgave, der ikke har kaldt en funktion (step 65): oplæsning, at gemme, eller at finde og læse, efter hvad beskeden beder om
    /// og hvilke værktøjer der er med. At gemme kun, når beskeden beder om det (DocumentTask.AsksToSave), og ikke når den spørger, hvor noget er gemt.
    /// Null, når ingen af dem passer, så det generelle skub bruges.
    /// </summary>
    public static string? DocumentTaskNudge(string text, bool readAloud, IReadOnlySet<string> tools, bool inProject = false) =>
        readAloud ? (inProject ? ToolRoundGuard.ReadAloudProjectTaskMessage : ToolRoundGuard.ReadAloudTaskMessage)
        : DocumentTask.AsksToSave(text) && tools.Contains(DocumentWritingTool.ToolName) ? ToolRoundGuard.SaveTaskMessage
        : tools.Contains(DocumentReadingTool.ToolName) ? ToolRoundGuard.DocumentTaskMessage
        : null;

    /// <summary>
    /// Brugerens svar på oplæsningens spørgsmål (step 65): Path er dokumentets sti, når assistenten spurgte, hvad der skal springes over, og null,
    /// når den spurgte, hvilket dokument der var ment.
    /// </summary>
    public sealed record ReadAloudAnswer(string? Path);

    /// <summary>
    /// Om beskeden svarer på oplæsningens spørgsmål (step 65): assistentens seneste svar kaldte read_document_aloud, og oplæsningen startede ikke
    /// ("started": false), og beskeden er et kort svar (SmallTalk.IsShortReply) eller siger »spring« eller »læs«, så et nyt spørgsmål ikke bliver til en
    /// oplæsning. Målingen viste, at »Ja.« til »Skal jeg springe tabellen over?« ikke var en dokumentopgave, og at modellen så skrev kaldet som tekst
    /// to gange og ikke svarede. Null, når beskeden ikke svarer på spørgsmålet.
    /// </summary>
    public static ReadAloudAnswer? ReadAloudAnswerTo(IReadOnlyList<ConversationMessageDto> history, Guid userMessageId, string text)
    {
        var index = history.ToList().FindIndex(x => x.Id == userMessageId);
        ConversationMessageDto? previous = null;
        for (var i = (index < 0 ? history.Count : index) - 1; i >= 0 && previous is null; i--)
        {
            if (history[i].Role == ConversationRoles.Assistant && history[i].Status != ConversationMessageStatus.Streaming)
            {
                previous = history[i];
            }
        }

        if (previous?.ToolCallsJson is not { Length: > 0 } json ||
            !(SmallTalk.IsShortReply(text, previous.Content) || ReadAloudReply().IsMatch(text)))
        {
            return null;
        }

        List<ToolCallRecordDto>? records;
        try
        {
            records = JsonSerializer.Deserialize<List<ToolCallRecordDto>>(json, ToolJson);
        }
        catch (JsonException)
        {
            return null;
        }

        // Resultatet er afkortet til visning, så felterne læses med mønstre og ikke som JSON. De står først i resultatet.
        var last = records?.LastOrDefault(x => x.Name == DocumentReadingAloudTool.FunctionName && x.Ok);
        if (last?.Result is not { Length: > 0 } result || !NotStarted().IsMatch(result))
        {
            return null;
        }

        var path = ResultPath().Match(result) is { Success: true } match ? JsonStringValue(match.Groups[1].Value) : null;
        return new ReadAloudAnswer(NoSuggestions().IsMatch(result) && !string.IsNullOrWhiteSpace(path) ? path : null);
    }

    private static string? JsonStringValue(string escaped)
    {
        try
        {
            return JsonSerializer.Deserialize<string>("\"" + escaped + "\"");
        }
        catch (JsonException)
        {
            return null;
        }
    }

    [GeneratedRegex(@"\b(?:spring|læs)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ReadAloudReply();

    [GeneratedRegex(@"""started""\s*:\s*false")]
    private static partial Regex NotStarted();

    [GeneratedRegex(@"""suggestions""\s*:\s*\[\s*\]")]
    private static partial Regex NoSuggestions();

    [GeneratedRegex(@"""path""\s*:\s*""((?:[^""\\]|\\.)*)""")]
    private static partial Regex ResultPath();

    private async Task<DocumentTaskContext> DocumentTaskContextAsync(Guid userId, string text, ReadAloudAnswer? readAloudAnswer,
        IReadOnlyList<AvailableTool> available, int contextLength, bool inProject, CancellationToken cancellationToken)
    {
        var tools = available.Select(x => x.Tool.Name).ToHashSet(StringComparer.Ordinal);
        if (!DocumentToolNames.Any(tools.Contains))
        {
            return DocumentTaskContext.None;
        }

        var kind = DocumentTask.Detect(text);
        var answersReadAloud = readAloudAnswer is not null && tools.Contains(DocumentReadingAloudTool.ToolName);
        if (answersReadAloud)
        {
            kind |= DocumentTaskKind.ReadAloud;
        }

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
        var answerPath = answersReadAloud && readAloudAnswer!.Path is { Length: > 0 } path ? path : null;
        logger.LogInformation("The message is a document task ({Kind}, answers the read-aloud question: {Answers}): {Folders} folders and {Files} documents " +
            "in the overview, {Mentioned} mentioned by name", kind, answersReadAloud, catalog.Folders.Count, catalog.Files.Count, mentioned.Count);
        return new DocumentTaskContext(true, readAloud, mentioned.Count > 0,
            ConversationPromptBuilder.BuildDocumentOverviewContext(overview, mentioned.Select(x => x.Path).ToList()),
            answerPath is not null ? ToolRoundGuard.ReadAloudAnswerMessage(answerPath) : DocumentTaskNudge(text, readAloud, tools, inProject),
            answerPath);
    }

    /// <summary>
    /// Den sidste udvej i en opgave om at gemme (step 65, DocumentDraft): modellen skriver dokumentet og stien som JSON, og det bliver et kald af
    /// create_file, som svaret kører med den samme bekræftelse, eller null.
    /// </summary>
    private Task<AiToolCallDto?> WriteDraftAsync(AnswerRun run, string roundText, List<AiToolDefinitionDto> definitions, CancellationToken cancellationToken) =>
        DraftCallAsync(run, roundText, definitions, DocumentDraft.Instruction, DocumentDraft.Schema, DocumentDraft.MaxTokens,
            DocumentWritingTool.CreateFileFunction, x => DocumentDraft.TryParse(x, DocumentWritingTool.CreateFileFunction), cancellationToken);

    /// <summary>
    /// Den sidste udvej i en oplæsningsopgave (step 65, ReadAloudDraft): modellen skriver stien som JSON (eller, når brugeren svarer på spørgsmålet
    /// om, hvad der skal springes over, det, der skal springes over), og det bliver et kald af read_document_aloud, eller null.
    /// </summary>
    private Task<AiToolCallDto?> WriteReadAloudCallAsync(AnswerRun run, string roundText, List<AiToolDefinitionDto> definitions, CancellationToken cancellationToken) =>
        run.ReadAloudPath is { } path
            ? DraftCallAsync(run, roundText, definitions, ReadAloudDraft.AnswerInstruction(path), ReadAloudDraft.AnswerSchema, ReadAloudDraft.MaxTokens,
                DocumentReadingAloudTool.FunctionName, x => ReadAloudDraft.TryParseAnswer(x, DocumentReadingAloudTool.FunctionName, path), cancellationToken)
            : DraftCallAsync(run, roundText, definitions, run.ProjectId is null ? ReadAloudDraft.Instruction : ReadAloudDraft.ProjectInstruction,
                ReadAloudDraft.Schema, ReadAloudDraft.MaxTokens,
                DocumentReadingAloudTool.FunctionName, x => ReadAloudDraft.TryParse(x, DocumentReadingAloudTool.FunctionName), cancellationToken);

    /// <summary>
    /// Den sidste udvej i en opgave om et diagram (step 97, ChartDraft): tallene tages fra den funktion, der gav en måleserie, og modellen skriver kun
    /// titlen og akserne. Er der ingen måleserie (fx en statistik med få tal), skriver modellen punkterne selv.
    /// </summary>
    private Task<AiToolCallDto?> WriteChartCallAsync(AnswerRun run, string roundText, List<AiToolDefinitionDto> definitions, CancellationToken cancellationToken)
    {
        var dataFunction = ChartDraft.DataFunction(run.Records.Where(x => x.Ok).Select(x => x.Name), run.Call.LastResult, ChartTool.FunctionName, run.Call.ChartKind);
        return dataFunction is not null
            ? DraftCallAsync(run, roundText, definitions, ChartDraft.FromInstruction(dataFunction), ChartDraft.FromSchema, ChartDraft.MaxTokens,
                ChartTool.FunctionName, x => ChartDraft.TryParseFrom(x, ChartTool.FunctionName, dataFunction), cancellationToken)
            : DraftCallAsync(run, roundText, definitions, ChartDraft.PointsInstruction, ChartDraft.PointsSchema, ChartDraft.MaxTokens,
                ChartTool.FunctionName, x => ChartDraft.TryParsePoints(x, ChartTool.FunctionName), cancellationToken);
    }

    /// <summary>
    /// Den sidste udvej i en opgave om et procesdiagram (step 98, DiagramDraft): modellen skriver titlen og Mermaid-koden i et skjult kald med et
    /// JSON-skema, og samtalen kalder show_diagram med dem.
    /// </summary>
    private Task<AiToolCallDto?> WriteDiagramCallAsync(AnswerRun run, string roundText, List<AiToolDefinitionDto> definitions, CancellationToken cancellationToken) =>
        DraftCallAsync(run, roundText, definitions, DiagramDraft.Instruction, DiagramDraft.Schema, DiagramDraft.MaxTokens,
            DiagramTool.FunctionName, x => DiagramDraft.TryParse(x, DiagramTool.FunctionName), cancellationToken);

    private Task<AiToolCallDto?> WriteReadCallAsync(AnswerRun run, string roundText, List<AiToolDefinitionDto> definitions, CancellationToken cancellationToken) =>
        DraftCallAsync(run, roundText, definitions, DocumentDraft.ReadInstruction, DocumentDraft.PathSchema, ReadAloudDraft.MaxTokens,
            DocumentReadingTool.ReadFileFunction, x => DocumentDraft.TryParsePath(x, DocumentReadingTool.ReadFileFunction), cancellationToken);

    /// <summary>
    /// Et skjult kald med et JSON-skema (step 65), som vurderingen (step 40): samtalen og de samme værktøjer som svaret (serveren genbruger begyndelsen
    /// af prompten), modellens tekst fra runden, hvis den skrev noget, og instruktionen i en kopi, så intet af det gemmes. Svaret laves til et kald af
    /// function med parse. Kalder modellen function i stedet for at svare med JSON, bruges det kald.
    /// </summary>
    private async Task<AiToolCallDto?> DraftCallAsync(AnswerRun run, string roundText, List<AiToolDefinitionDto> definitions, string instruction,
        JsonElement schema, int maxTokens, string function, Func<string, AiToolCallDto?> parse, CancellationToken cancellationToken)
    {
        var messages = run.Messages.Select(x => new AiChatMessageDto
        {
            Role = x.Role,
            Content = x.Content,
            Attachments = x.Attachments,
            ToolCalls = x.ToolCalls,
            ToolCallId = x.ToolCallId,
            ToolName = x.ToolName
        }).ToList();
        if (!string.IsNullOrWhiteSpace(roundText))
        {
            messages.Add(new AiChatMessageDto { Role = ConversationRoles.Assistant, Content = roundText.Trim() });
        }

        AddHiddenInstruction(messages, instruction);

        // Plads i kontekstvinduet (step 83): med funktionerne, hvis der er plads til dem og svaret, ellers uden (svaret er JSON efter skemaet), og
        // ellers ingen sidste udvej.
        if (!HiddenCallFits(run, messages, definitions, schema, maxTokens))
        {
            definitions = [];
            if (!HiddenCallFits(run, messages, definitions, schema, maxTokens))
            {
                logger.LogInformation("The hidden draft call for {Function} is skipped: it does not fit in the context window", function);
                return null;
            }
        }

        var request = new AiChatRequestDto
        {
            Model = run.Selection.ModelName,
            Messages = messages,
            ContextLength = ContextLength(run.Adapter, run.Selection),
            KeepAlive = KeepAlive(run.Adapter, run.Selection),
            Think = run.Thinking ? false : null,
            MaxTokens = maxTokens,
            ResponseSchema = schema,
            Tools = definitions
        };

        var text = new StringBuilder();
        AiToolCallDto? called = null;
        try
        {
            await foreach (var chunk in run.Adapter.ChatStreamAsync(Connection(run.Selection), request, cancellationToken))
            {
                if (!string.IsNullOrEmpty(chunk.Content))
                {
                    text.Append(chunk.Content);
                }

                called ??= chunk.ToolCalls?.FirstOrDefault(x => x.Name == function);
                if (chunk.Done)
                {
                    run.CompletionTokens += chunk.CompletionTokens ?? 0;
                }
            }
        }
        catch (AiServerException ex)
        {
            // Den sidste udvej må aldrig vælte svaret (step 87): fejler serveren, er der intet udkast, og svaret fortsætter, som når udkastet ikke kan læses.
            logger.LogWarning("The hidden draft call for {Function} failed on the AI server ({StatusCode}: {Error})", function, (int)ex.StatusCode, ex.Message);
            return null;
        }

        return called ?? parse(text.ToString());
    }
}
