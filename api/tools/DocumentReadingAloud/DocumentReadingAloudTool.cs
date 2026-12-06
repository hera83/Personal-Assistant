using System.ComponentModel;
using System.Text.Json;
using api.Infrastructure.Realtime;
using api.Managers.Projects.Interfaces;
using api.Managers.ReadAloud;
using api.Managers.ReadAloud.Dtos;
using api.Managers.ReadAloud.Interfaces;
using api.Tools.DocumentReadingAloud.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.DocumentReadingAloud;

/// <summary>
/// Læs dokument op (step 56): læser et Markdown-dokument op i chatten med rollen Tale ud og styrer oplæsningen (pause, fortsæt og stop).
/// Oplæsningen hører til brugerens realtidsforbindelse, som værktøjet når gennem RealtimeAnswerContext i svarets scope. Dokumentets tekst
/// går aldrig til modellen, så værktøjet giver ikke indhold udefra. Det ændrer intet, så det er Read. Værktøjet er altid med, så
/// systembeskeden er den samme, uanset om siden Assistent er åben. Uden forbindelse giver kaldet en fejl, modellen kan forklare. Step 60: har
/// dokumentet dele, brugeren ikke har svaret på (indholdsfortegnelse, tabeller, kildeliste og bilag), starter oplæsningen ikke, men giver
/// modellen et spørgsmål. Svaret kommer tilbage som skip og huskes i oplæsningsprofilen. Spørgsmålet huskes på forbindelsen, så modellen
/// ikke kan spørge i ring. Step 62: path kan være bare navnet, som brugeren sagde det. Et navn, der sikkert ligner, læses op, og beskeden siger
/// hvilket. Ligner flere, eller er det ikke sikkert, starter oplæsningen ikke, og resultatet har forslagene og et spørgsmål til brugeren. Step 69:
/// i en samtale i et projekt læser path uden en sti projektbeskrivelsen op, og et navn findes først blandt projektets filer.
/// </summary>
public class DocumentReadingAloudTool(IReadAloudManager readAloud, RealtimeAnswerContext answer, IProjectManager projects) : ITool
{
    public const string Title = "Læs dokument op";

    private const string NoConnection =
        "Oplæsning kræver, at siden Assistent er åben i browseren, fordi dokumentet læses op dér. Bed brugeren om at åbne siden Assistent og spørge igen.";

    private IReadOnlyList<AIFunction>? _functions;

    public const string ToolName = "documents_read_aloud";

    /// <summary>Funktionen, der starter en oplæsning (step 65: samtale-manageren genkender svaret på dens spørgsmål).</summary>
    public const string FunctionName = "read_document_aloud";

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Læser et dokument op i chatten. Du kan holde pause, fortsætte, springe en tabel eller et afsnit over og stoppe med knapperne eller ved at bede assistenten om det.";
    public ToolEffect Effect => ToolEffect.Read;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(ReadDocumentAloudAsync, FunctionName,
            "Reads a Markdown document from the user's documents aloud in the chat, with the voice from the role Tale ud. The reading plays in " +
            "the browser sentence by sentence, and a card in the chat shows how far it is and has buttons to pause, resume and stop. Use it at " +
            "once when the user asks you to read a document aloud (læs op, læs højt, oplæs): path can be the full path or just the document's " +
            "name as the user said it, also when it is misheard (e.g. 'rabarber tærte'). In a conversation in a project, leave path empty to read " +
            "the project brief aloud, and a name is found among the project's files first. If no document has that name but one clearly does, it " +
            "is read and the message says which: tell the user. If only similar documents exist, the reading does not start and the result " +
            "has suggestions and a question: ask the user, and call again with the path the user chooses. Give fromHeading to start at a heading. Only one document is read at a time: a new " +
            "reading replaces the one in progress. The document's text is not returned to you: never read or repeat the document yourself. " +
            "If the document has a table of contents, tables, a reference list or appendices the user has not decided about, the reading does " +
            "not start and the result has a question (started is false): ask the user that question briefly in your own words, and when the " +
            "user answers, call this function again with the same path and skip with what to skip (an empty list reads everything). The " +
            "answer is remembered for the document, so the next time the reading starts at once and the result says what is skipped. " +
            "A reading only exists when this function has answered with started true: say that it has started only after that."),
        AIFunctionFactory.Create(ControlReadAloudAsync, "control_read_aloud",
            "Pauses, resumes, skips or stops the reading of a document in progress (started with read_document_aloud). Use it when the user " +
            "asks you to pause, continue, skip or stop the reading, also when the user just says pause, continue or stop while a document is " +
            "read aloud. skip skips the rest of the part being read (a table, the table of contents, the reference list, an appendix, or else " +
            "the rest of the section up to the next heading) and the reading goes on after it: use it when the user says skip, spring over, " +
            "spring tabellen over, spring afsnittet over, næste or videre while the reading plays. The result says what was skipped.")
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
                    ReadAloudAction.Skip => "Spring over i oplæsningen",
                    _ => null
                }
                : null;
        }

        // Step 69: uden sti læses projektbeskrivelsen op.
        var path = arguments.TryGetProperty("path", out var pathValue) && pathValue.ValueKind == JsonValueKind.String ? pathValue.GetString()?.Trim() : null;
        var document = string.IsNullOrEmpty(path) ? "projektbeskrivelsen" : path;

        // Step 60: det, der springes over, med de ord, modellen brugte.
        var skip = arguments.TryGetProperty("skip", out var list) && list.ValueKind == JsonValueKind.Array
            ? list.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!.Trim()).Where(x => x.Length > 0).ToList()
            : [];
        return skip.Count == 0 ? $"Læs {document} op" : $"Læs {document} op uden {ReadAloudSkipping.Join(skip)}";
    }

    private async Task<ReadAloudStartedDto> ReadDocumentAloudAsync(
        AIFunctionArguments arguments,
        [Description("The path of the Markdown document, e.g. 'Dokumenthotel/Planer/Plan.md', or just its name as the user said it, e.g. 'budget 2027'. " +
            "In a conversation in a project, leave it empty to read the project brief aloud.")] string? path = null,
        [Description("Optional: a heading in the document to start at, e.g. 'Budget'. Leave it out to start from the beginning.")] string? fromHeading = null,
        [Description("Optional: the user's answer to the question about what to skip: any of 'indholdsfortegnelse', 'tabeller', 'kildeliste' " +
            "(also notes and footnotes) and 'bilag' (or table of contents, tables, references, appendices). An empty list reads everything. " +
            "Leave it out the first time: then the function asks, if the document has such parts.")] string[]? skip = null,
        [Description("Optional: true when the user wants to be asked again what to skip, also about parts answered before.")] bool askAgain = false,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var session = Session(context);
        if (session.MeetingActive)
        {
            throw new ToolException("Der optages et møde på siden. Dokumenter kan ikke læses op, mens et møde optages.");
        }

        List<string> unknown = [];
        var kinds = skip is null ? null : ReadAloudSkipping.Parse(skip, out unknown);
        if (unknown.Count > 0)
        {
            throw new ToolException($"skip kender ikke {ReadAloudSkipping.Join([.. unknown.Select(x => $"\"{x}\"")])}. " +
                $"Brug {ReadAloudSkipping.ValidNames}, eller en tom liste for at læse det hele op.");
        }

        // Step 69: i en samtale i et projekt findes et navn først blandt projektets filer, og uden sti læses projektbeskrivelsen op.
        var scope = context.ConversationId == Guid.Empty ? null : await projects.ReadingScopeAsync(context.UserId, context.ConversationId, cancellationToken);
        path = path?.Trim();
        if (string.IsNullOrEmpty(path))
        {
            path = scope?.Brief?.Path ?? throw new ToolException(scope is null
                ? "Skriv stien til dokumentet, eller navnet, som brugeren sagde det."
                : $"Projektet {scope.Project.Name} har ingen projektbeskrivelse, fordi projektets mappe er slettet. Skriv stien til dokumentet.");
        }

        var document = await readAloud.PrepareAsync(context.UserId, new ReadAloudRequestDto
        {
            Path = path,
            PreferFolderIds = scope?.FolderIds ?? [],
            FromHeading = fromHeading,
            Skip = kinds,
            AskAgain = askAgain,
            RecentlyAsked = session.RecentlyAsked()
        }, cancellationToken);
        if (document.Outcome == ReadAloudOutcome.NeedsChoice)
        {
            return new ReadAloudStartedDto
            {
                Path = path,
                Started = false,
                Question = document.Question,
                Suggestions = document.Suggestions,
                Message = $"Oplæsningen er ikke startet. {document.Error} Dokumenter, der ligner: {string.Join("; ", document.Suggestions)}. Spørg " +
                    $"brugeren kort: \"{document.Question}\" Når brugeren har svaret, så kald read_document_aloud igen med stien til det " +
                    "dokument, brugeren valgte. Sig ikke, at oplæsningen er startet."
            };
        }

        if (document.Outcome == ReadAloudOutcome.NeedsAnswer)
        {
            session.MarkAsked(document.FileId);
            var heading = fromHeading is null ? string.Empty : $" og fromHeading \"{fromHeading}\"";
            return new ReadAloudStartedDto
            {
                Path = document.Path,
                Name = document.Name,
                StartHeading = document.StartHeading,
                Started = false,
                Question = document.Question,
                // Step 65: gemma4:e4b-it-qat stillede spørgsmålet som en afvisning ("Jeg kan ikke læse dokumentet op, før du fortæller mig …"), også
                // med en besked om, at det er et almindeligt spørgsmål. Beskeden siger derfor kun, hvad modellen skal gøre: stille spørgsmålet, som det står.
                Message = Guessed(document) + $"Stil nu brugeren dette spørgsmål, som det står: \"{document.Question}\" " +
                    $"Når brugeren har svaret, så kald read_document_aloud igen med path \"{document.Path}\"{heading} og skip med det, der skal springes over " +
                    $"({ReadAloudSkipping.ValidNames}), eller en tom liste, hvis det hele skal læses op."
            };
        }

        if (!document.IsSuccess)
        {
            throw new ToolException(document.Error ?? "Dokumentet kan ikke læses op.");
        }

        var status = await session.StartAsync(new ReadAloudDocument(document.FileId, document.Path, document.Name,
            [.. document.Sentences.Select(x => new ReadAloudSentence(x.Text, x.PauseAfterMs, x.Spoken, x.Part))],
            [.. document.Parts.Select(ToPart)], document.Skipping), answer.HoldFor)
            ?? throw new ToolException(NoConnection);
        session.ClearAsked(document.FileId);

        var from = document.StartHeading is null ? string.Empty : $" fra overskriften \"{document.StartHeading}\"";
        var skipping = document.Skipping.Count == 0
            ? string.Empty
            : document.AnsweredBefore
                ? $"Efter brugerens valg fra sidst springes {ReadAloudSkipping.Join(document.Skipping)} over. Nævn det kort, og sig, at brugeren kan bede " +
                  "dig spørge igen (askAgain). "
                : $"{Capitalize(ReadAloudSkipping.Join(document.Skipping))} springes over, som brugeren bad om. ";
        return new ReadAloudStartedDto
        {
            Path = document.Path,
            Name = document.Name,
            StartHeading = document.StartHeading,
            Started = true,
            Skipping = document.Skipping,
            Sentences = status.Sentences,
            EstimatedMinutes = document.EstimatedMinutes,
            Message = Guessed(document) + $"Oplæsningen af {document.Path}{from} er startet: {status.Sentences} sætninger, cirka {document.EstimatedMinutes} min. " +
                skipping +
                "Brugeren kan holde pause, fortsætte, springe en tabel eller et afsnit over og stoppe med knapperne på kortet i chatten eller ved at bede dig om det (control_read_aloud). " +
                "Sig kort, at oplæsningen er startet. Læs ikke selv dokumentets tekst op, og gengiv den ikke."
        };
    }

    private async Task<ReadAloudControlledDto> ControlReadAloudAsync(
        AIFunctionArguments arguments,
        [Description("What to do: pause, resume, skip or stop.")] string action,
        CancellationToken cancellationToken = default)
    {
        var session = Session(ToolContext.From(arguments));
        var parsed = Parse(action) ?? throw new ToolException("action skal være pause, resume, skip eller stop.");
        var status = await session.ControlAsync(parsed, heldBy: answer.HoldFor)
            ?? throw new ToolException("Der er ingen oplæsning i gang. Start en med read_document_aloud.");

        var position = $"sætning {status.Index + 1} af {status.Sentences}";
        return new ReadAloudControlledDto
        {
            Path = status.Path,
            Action = parsed.ToString().ToLowerInvariant(),
            Sentence = status.Index + 1,
            Sentences = status.Sentences,
            Skipped = parsed == ReadAloudAction.Skip ? PartName(status.Skipped) : null,
            Finished = status.Finished,
            Message = parsed switch
            {
                ReadAloudAction.Pause => $"Oplæsningen af {status.Path} holder pause ved {position}. Brugeren kan fortsætte med knappen Fortsæt eller ved at bede dig om det.",
                ReadAloudAction.Resume => $"Oplæsningen af {status.Path} fortsætter fra {position}.",
                ReadAloudAction.Skip when status.Finished =>
                    $"Resten af {PartName(status.Skipped)} er sprunget over, og oplæsningen af {status.Path} er færdig, fordi der ikke er mere efter den. Sig det kort.",
                ReadAloudAction.Skip =>
                    $"Resten af {PartName(status.Skipped)} er sprunget over. Oplæsningen af {status.Path} fortsætter ved {position}" +
                    (status.Part is { } part ? $" i {PartName(part)}" : string.Empty) + ". Sig det kort.",
                _ => $"Oplæsningen af {status.Path} er stoppet ved {position}."
            }
        };
    }

    /// <summary>Delen i bestemt form til modellen (step 61): "tabellen vedrørende Budget", "afsnittet »Indledning«", "bilaget »Bilag 1: Data«".</summary>
    private static string PartName(ReadAloudPart? part)
    {
        var title = part?.Title.Trim() ?? string.Empty;
        return part?.Kind switch
        {
            ReadAloudPart.Table => title.Length > 0 ? $"tabellen vedrørende {title}" : "tabellen",
            ReadAloudPart.TableOfContents => "indholdsfortegnelsen",
            ReadAloudPart.References => title == ReadAloudText.FootnotesTitle ? "fodnoterne" : "kildelisten",
            ReadAloudPart.Appendix => title.Length > 0 ? $"bilaget »{title}«" : "bilaget",
            _ => title.Length > 0 ? $"afsnittet »{title}«" : "afsnittet"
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

    /// <summary>Step 62: dokumentet blev fundet, fordi navnet ligner. Modellen skal sige, hvilket dokument det er.</summary>
    private static string Guessed(ReadAloudPreparationDto document) =>
        document.MatchedFrom is null
            ? string.Empty
            : $"Der findes ikke et dokument, der hedder præcis \"{document.MatchedFrom}\", så {document.Path} bruges, fordi navnet ligner. " +
              $"Sig navnet på dokumentet ({System.IO.Path.GetFileNameWithoutExtension(document.Name)}) til brugeren. ";

    private static string Capitalize(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    private static ReadAloudAction? Parse(string? action) => action?.Trim().ToLowerInvariant() switch
    {
        "pause" => ReadAloudAction.Pause,
        "resume" or "continue" => ReadAloudAction.Resume,
        "stop" => ReadAloudAction.Stop,
        "skip" or "next" => ReadAloudAction.Skip,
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
