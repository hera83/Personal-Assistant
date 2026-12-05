using System.ComponentModel;
using System.Text.Json;
using api.Infrastructure.Realtime;
using api.Managers.ReadAloud.Dtos;
using api.Managers.ReadAloud.Interfaces;
using api.Tools.DocumentReadingAloud.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.DocumentReadingAloud;

/// <summary>
/// Læs dokument op (step 56): læser et Markdown-dokument op i chatten med rollen Tale ud og styrer oplæsningen (pause, fortsæt og stop).
/// Oplæsningen hører til brugerens realtidsforbindelse, som værktøjet når gennem RealtimeAnswerContext i svarets scope. Dokumentets tekst
/// går aldrig til modellen, så værktøjet giver ikke indhold udefra. Det ændrer intet, så det er Read. Værktøjet er altid med, så
/// systembeskeden er den samme, uanset om siden Assistent er åben. Uden forbindelse giver kaldet en fejl, modellen kan forklare.
/// </summary>
public class DocumentReadingAloudTool(IReadAloudManager readAloud, RealtimeAnswerContext answer) : ITool
{
    public const string Title = "Læs dokument op";

    private const string NoConnection =
        "Oplæsning kræver, at siden Assistent er åben i browseren, fordi dokumentet læses op dér. Bed brugeren om at åbne siden Assistent og spørge igen.";

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => "documents_read_aloud";
    public string DisplayName => Title;
    public string Description => "Læser et dokument op i chatten. Du kan holde pause, fortsætte og stoppe med knapperne eller ved at bede assistenten om det.";
    public ToolEffect Effect => ToolEffect.Read;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(ReadDocumentAloudAsync, "read_document_aloud",
            "Reads a Markdown document from the user's documents aloud in the chat, with the voice from the role Tale ud. The reading plays in " +
            "the browser sentence by sentence, and a card in the chat shows how far it is and has buttons to pause, resume and stop. Use it when " +
            "the user asks you to read a document aloud. Give fromHeading to start at a heading. Only one document is read at a time: a new " +
            "reading replaces the one in progress. The document's text is not returned to you: never read or repeat the document yourself. " +
            "A reading only exists when this function has answered: say that it has started only after that."),
        AIFunctionFactory.Create(ControlReadAloudAsync, "control_read_aloud",
            "Pauses, resumes or stops the reading of a document in progress (started with read_document_aloud). Use it when the user asks " +
            "you to pause, continue or stop the reading, also when the user just says pause, continue or stop while a document is read aloud.")
    ];

    public string? DescribeCall(string function, JsonElement arguments)
    {
        if (arguments.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (function == "control_read_aloud")
        {
            return arguments.TryGetProperty("action", out var value) && value.ValueKind == JsonValueKind.String
                ? Parse(value.GetString()) switch
                {
                    ReadAloudAction.Pause => "Hold pause i oplæsningen",
                    ReadAloudAction.Resume => "Fortsæt oplæsningen",
                    ReadAloudAction.Stop => "Stop oplæsningen",
                    _ => null
                }
                : null;
        }

        return arguments.TryGetProperty("path", out var path) && path.ValueKind == JsonValueKind.String ? $"Læs {path.GetString()} op" : null;
    }

    private async Task<ReadAloudStartedDto> ReadDocumentAloudAsync(
        AIFunctionArguments arguments,
        [Description("The path of the Markdown document, e.g. 'Dokumenthotel/Planer/Plan.md'.")] string path,
        [Description("Optional: a heading in the document to start at, e.g. 'Budget'. Leave it out to start from the beginning.")] string? fromHeading = null,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var session = Session(context);
        if (session.MeetingActive)
        {
            throw new ToolException("Der optages et møde på siden. Dokumenter kan ikke læses op, mens et møde optages.");
        }

        var document = await readAloud.PrepareAsync(context.UserId, path, fromHeading, cancellationToken);
        if (!document.IsSuccess)
        {
            throw new ToolException(document.Error ?? "Dokumentet kan ikke læses op.");
        }

        var status = await session.StartAsync(new ReadAloudDocument(document.FileId, document.Path, document.Name,
            [.. document.Sentences.Select(x => new ReadAloudSentence(x.Text, x.PauseAfterMs, x.Spoken, x.Part))],
            [.. document.Parts.Select(ToPart)]), answer.HoldFor)
            ?? throw new ToolException(NoConnection);

        var from = document.StartHeading is null ? string.Empty : $" fra overskriften \"{document.StartHeading}\"";
        return new ReadAloudStartedDto
        {
            Path = document.Path,
            Name = document.Name,
            StartHeading = document.StartHeading,
            Sentences = status.Sentences,
            EstimatedMinutes = document.EstimatedMinutes,
            Message = $"Oplæsningen af {document.Path}{from} er startet: {status.Sentences} sætninger, cirka {document.EstimatedMinutes} min. " +
                "Brugeren kan holde pause, fortsætte og stoppe med knapperne på kortet i chatten eller ved at bede dig om det (control_read_aloud). " +
                "Sig kort, at oplæsningen er startet. Læs ikke selv dokumentets tekst op, og gengiv den ikke."
        };
    }

    private async Task<ReadAloudControlledDto> ControlReadAloudAsync(
        AIFunctionArguments arguments,
        [Description("What to do: pause, resume or stop.")] string action,
        CancellationToken cancellationToken = default)
    {
        var session = Session(ToolContext.From(arguments));
        var parsed = Parse(action) ?? throw new ToolException("action skal være pause, resume eller stop.");
        var status = await session.ControlAsync(parsed, heldBy: answer.HoldFor)
            ?? throw new ToolException("Der er ingen oplæsning i gang. Start en med read_document_aloud.");

        var position = $"sætning {status.Index + 1} af {status.Sentences}";
        return new ReadAloudControlledDto
        {
            Path = status.Path,
            Action = parsed.ToString().ToLowerInvariant(),
            Sentence = status.Index + 1,
            Sentences = status.Sentences,
            Message = parsed switch
            {
                ReadAloudAction.Pause => $"Oplæsningen af {status.Path} holder pause ved {position}. Brugeren kan fortsætte med knappen Fortsæt eller ved at bede dig om det.",
                ReadAloudAction.Resume => $"Oplæsningen af {status.Path} fortsætter fra {position}.",
                _ => $"Oplæsningen af {status.Path} er stoppet ved {position}."
            }
        };
    }

    /// <summary>Forbindelsens oplæsning. Under et møde og uden realtidskanal kan der ikke læses op.</summary>
    private ReadAloudSession Session(ToolContext context)
    {
        if (context.MeetingId is not null)
        {
            throw new ToolException("Dokumenter kan ikke læses op under et møde.");
        }

        return answer.ReadAloud ?? throw new ToolException(NoConnection);
    }

    private static ReadAloudAction? Parse(string? action) => action?.Trim().ToLowerInvariant() switch
    {
        "pause" => ReadAloudAction.Pause,
        "resume" or "continue" => ReadAloudAction.Resume,
        "stop" => ReadAloudAction.Stop,
        _ => null
    };

    /// <summary>En del af dokumentet til oplæsningen (step 59) med slagsen som tekst.</summary>
    private static ReadAloudPart ToPart(ReadAloudPartDto part) => new(
        part.Kind switch
        {
            ReadAloudPartKind.TableOfContents => ReadAloudPart.TableOfContents,
            ReadAloudPartKind.Table => ReadAloudPart.Table,
            ReadAloudPartKind.References => ReadAloudPart.References,
            ReadAloudPartKind.Appendix => ReadAloudPart.Appendix,
            _ => ReadAloudPart.Section
        },
        part.Title, part.FirstSentence, part.LastSentence, part.Count, part.Parent);
}
