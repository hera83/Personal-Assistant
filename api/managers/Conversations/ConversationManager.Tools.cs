using System.Diagnostics;
using System.Text.Json;
using api.Data.Models;
using api.Infrastructure.AiAdapters.Dtos;
using api.Infrastructure.Logging;
using api.Managers.Conversations.Dtos;
using api.Repositories.Conversations.Dtos;
using api.Repositories.UserSettings.Dtos;
using api.Tools;
using api.Tools.PersonCreating;
using api.Tools.PersonFactAdding;
using api.Tools.TechnicalNotes;
using Microsoft.Extensions.AI;

namespace api.Managers.Conversations;

/// <summary>Værktøjskaldene i et svar (tools.md regel 8-15): tilladelser, bekræftelse, timeout, fejl og adgangslog.</summary>
public partial class ConversationManager
{
    /// <summary>Så meget af et resultat gemmes og vises i samtalen. Modellen får op til Tools:MaxResultChars.</summary>
    private const int DisplayResultChars = 2000;

    /// <summary>Et værktøjs funktion, som brugeren har adgang til, og tilladelsen, der gælder.</summary>
    private sealed record AvailableTool(ITool Tool, AIFunction Function, ToolPermissionMode Mode);

    /// <summary>Det, værktøjskaldene i ét svar deler. HasExternalContent kan blive sat undervejs.</summary>
    private sealed class ToolCallState(Guid userId, Guid conversationId, Guid messageId, bool hasExternalContent, List<AvailableTool> tools,
        Func<ToolConfirmationDto, CancellationToken, Task<bool>>? confirmAsync, ToolSettings settings, Guid? meetingId = null)
    {
        /// <summary>Mødet, når assistenten svarer i et møde (ConversationId er så Guid.Empty).</summary>
        public Guid? MeetingId { get; } = meetingId;

        public Guid UserId { get; } = userId;
        public Guid ConversationId { get; } = conversationId;
        public Guid MessageId { get; } = messageId;
        public bool HasExternalContent { get; set; } = hasExternalContent;
        public List<AvailableTool> Tools { get; } = tools;
        public Func<ToolConfirmationDto, CancellationToken, Task<bool>>? ConfirmAsync { get; } = confirmAsync;
        public ToolSettings Settings { get; } = settings;

        /// <summary>Den slags diagram, brugeren selv bad om (ChartRequest.RequestedKind, step 97), eller null.</summary>
        public string? ChartKind { get; set; }

        /// <summary>Så mange fulde resultater svaret husker (step 95). De ældste glemmes først.</summary>
        private const int MaxRememberedResults = 8;

        private readonly List<(string Function, string Result)> _results = [];

        /// <summary>Husker hele resultatet af et kald, der lykkedes, så et værktøj kan bruge det (ToolContext.EarlierResult).</summary>
        public void Remember(string function, string result)
        {
            _results.Add((function, result));
            if (_results.Count > MaxRememberedResults)
            {
                _results.RemoveAt(0);
            }
        }

        /// <summary>Det seneste hele resultat af funktionen i dette svar, eller null.</summary>
        public string? LastResult(string function) =>
            _results.LastOrDefault(x => string.Equals(x.Function, function, StringComparison.OrdinalIgnoreCase)).Result;
    }

    /// <summary>
    /// Funktionerne i de værktøjer, brugeren ikke har slået fra (og som ikke er slået fra for alle). Hukommelsens værktøjer følger
    /// brugerens indstillinger (ConversationManager.Memory.cs).
    /// </summary>
    private async Task<List<AvailableTool>> AvailableToolsAsync(Guid userId, UserSettingDto settings, CancellationToken cancellationToken)
    {
        var mine = (await toolPermissions.GetForUserAsync(userId, cancellationToken)).ToDictionary(x => x.ToolName, x => x.Mode);
        var disabled = (await toolPermissions.GetDisabledForAllAsync(cancellationToken)).ToHashSet();
        var hidden = HiddenTools(settings);
        var available = new List<AvailableTool>();
        foreach (var tool in await tools.GetAllAsync(cancellationToken))
        {
            var mode = ToolPermissionRules.Effective(tool.DefaultMode, mine.TryGetValue(tool.Name, out var userMode) ? userMode : null, disabled.Contains(tool.Name),
                tool.AlwaysConfirm);
            if (hidden.Contains(tool.Name) || mode == ToolPermissionMode.Off || !await tool.IsAvailableAsync(userId, cancellationToken))
            {
                continue;
            }

            available.AddRange(tool.Functions.Select(function => new AvailableTool(tool, function, mode)));
        }

        return available;
    }

    private async Task<ToolCallRecordDto> NewRecordAsync(AiToolCallDto toolCall, CancellationToken cancellationToken)
    {
        var found = await tools.FindFunctionAsync(toolCall.Name, cancellationToken);
        return new ToolCallRecordDto
        {
            CallId = toolCall.Id,
            Name = toolCall.Name,
            ToolName = found?.Tool.Name ?? string.Empty,
            DisplayName = found?.Tool.DisplayName ?? toolCall.Name,
            Source = found?.Tool.Source,
            Effect = found?.Tool.Effect,
            Arguments = toolCall.Arguments
        };
    }

    /// <summary>
    /// Kører ét kald og returnerer resultatet til modellen. Bevidst undtagelse (tools.md regel 14): fejl i værktøjet fanges, logges og
    /// gives til modellen som resultat, så svaret kan fortsætte. Kun Stop (annullering af svaret) går videre.
    /// </summary>
    private async Task<string> ExecuteToolCallAsync(ToolCallState state, AiToolCallDto toolCall, ToolCallRecordDto record, CancellationToken cancellationToken)
    {
        var available = state.Tools.FirstOrDefault(x => x.Function.Name == toolCall.Name);
        if (available is null)
        {
            return Refuse(record, await tools.FindFunctionAsync(toolCall.Name, cancellationToken) is null
                ? $"Funktionen {toolCall.Name} findes ikke."
                : "Værktøjet er slået fra.");
        }

        // Personregistrets id i en ekstern funktion eller en teknisk note (step 86): kaldet køres ikke, og modellen får at vide, hvad den skal gøre.
        if (await RegisterIdErrorAsync(state, available, toolCall, cancellationToken) is { } registerIdError)
        {
            logger.LogInformation("Refused {Function}: the arguments have an id from the person register", record.Name);
            return Refuse(record, registerIdError);
        }

        var tool = available.Tool;
        record.RequiresConfirmation =ToolPermissionRules.RequiresConfirmation(tool.Effect, available.Mode, state.HasExternalContent, tool.ConfirmAfterExternalContent);
        if (record.RequiresConfirmation)
        {
            var approved = state.ConfirmAsync is not null && await state.ConfirmAsync(new ToolConfirmationDto
            {
                MessageId = state.MessageId,
                CallId = record.CallId,
                Name = record.Name,
                DisplayName = record.DisplayName,
                Description = await tool.DescribeCallAsync(toolCall.Name, toolCall.Arguments,
                    new ToolContext(state.UserId, state.ConversationId, state.HasExternalContent, state.MeetingId), cancellationToken) ?? record.DisplayName,
                Arguments = toolCall.Arguments
            }, cancellationToken);
            record.Approved = approved;
            if (!approved)
            {
                return Refuse(record, "Brugeren afviste handlingen.");
            }
        }

        if (tool.Effect == ToolEffect.Change)
        {
            logger.LogAudit("ToolCall", $"Tool:{tool.Name}", state.UserId.ToString());
        }

        var stopwatch = Stopwatch.StartNew();
        try
        {
            var arguments = ToArguments(toolCall.Arguments);
            var context = new ToolContext(state.UserId, state.ConversationId, state.HasExternalContent, state.MeetingId)
            {
                EarlierResult = state.LastResult,
                ChartKind = state.ChartKind
            };
            arguments.Context = new Dictionary<object, object?> { [typeof(ToolContext)] = context };
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(state.Settings.Timeout);
            var result = ToJson(await available.Function.InvokeAsync(arguments, timeout.Token));
            record.Ok = true;
            record.Result = Truncate(result, DisplayResultChars);

            // Step 95: det, værktøjet vil have vist i chatten (et diagram), gemmes på kaldet og følger med resultatet. Modellen ser kun resultatet.
            record.Display = context.Display;
            state.Remember(record.Name, result);
            if (tool.ReturnsExternalContent && !state.HasExternalContent)
            {
                state.HasExternalContent = true;
                if (state.ConversationId != Guid.Empty)
                {
                    await conversations.MarkExternalContentAsync(state.UserId, state.ConversationId, CancellationToken.None);
                }
            }

            // Hele svaret: modelløkken afkorter det til den plads, der er tilbage i kontekstvinduet (ConversationManager.ResultForModel, step 83).
            return result;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            logger.LogWarning("Tool {Function} did not answer within {Seconds} seconds", record.Name, state.Settings.Timeout.TotalSeconds);
            return Refuse(record, $"Værktøjet svarede ikke inden for {state.Settings.Timeout.TotalSeconds:0} sekunder.");
        }
        catch (ToolException ex)
        {
            logger.LogWarning("Tool {Function} failed: {Message}", record.Name, ex.Message);
            return Refuse(record, ex.Message);
        }
        catch (Exception ex) when (ex is ArgumentException or JsonException)
        {
            logger.LogWarning("Tool {Function} got invalid arguments: {Message}", record.Name, ex.Message);
            return Refuse(record, $"Ugyldige argumenter: {ex.Message}");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Tool {Function} failed", record.Name);
            return Refuse(record, "Værktøjet fejlede.");
        }
        finally
        {
            record.DurationMs = (int)stopwatch.ElapsedMilliseconds;
        }
    }

    /// <summary>De personfunktioner, der gemmer en tekst på en person, og argumentet med teksten (step 86).</summary>
    private static readonly Dictionary<string, string> SavedTextArguments = new(StringComparer.Ordinal)
    {
        [TechnicalNotesTool.SaveFunction] = "text",
        [PersonFactAddingTool.FunctionName] = "text",
        [PersonCreatingTool.FunctionName] = "facts"
    };

    /// <summary>
    /// Fejlen, når et kald af en ekstern funktion (et værktøj med Source) har personregistrets id i argumenterne, eller når en teknisk note eller
    /// en oplysning har det i teksten (RegisterIdGuard, step 86), ellers null. Registret slås kun op, når argumenterne har en GUID.
    /// </summary>
    private async Task<string?> RegisterIdErrorAsync(ToolCallState state, AvailableTool available, AiToolCallDto toolCall, CancellationToken cancellationToken)
    {
        var isNote = SavedTextArguments.TryGetValue(toolCall.Name, out var textArgument);
        if (available.Tool.Source is null && !isNote)
        {
            return null;
        }

        var guids = RegisterIdGuard.Guids(toolCall.Arguments, textArgument);
        if (guids.Count == 0)
        {
            return null;
        }

        var id = RegisterIdGuard.Find(guids, await people.GetRegisterAsync(state.UserId, cancellationToken));
        if (id is null)
        {
            return null;
        }

        if (isNote)
        {
            return RegisterIdGuard.SavedTextMessage(id);
        }

        var source = available.Tool.Source!;
        var lists = RegisterIdGuard.ListFunctions(
            state.Tools.Where(x => x.Tool.Source == source).Select(x => new RegisterIdGuard.FunctionInfo(x.Function.Name, x.Function.JsonSchema)),
            toolCall.Name);
        return RegisterIdGuard.ExternalMessage(id, source, toolCall.Name, lists);
    }

    /// <summary>Et kald, der ikke blev kørt eller fejlede: modellen får fejlen som resultat.</summary>
    private static string Refuse(ToolCallRecordDto record, string message)
    {
        record.Ok = false;
        record.Error = message;
        return JsonSerializer.Serialize(new { error = message }, ToolJson);
    }

    private static AIFunctionArguments ToArguments(JsonElement arguments)
    {
        if (arguments.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
        {
            return new AIFunctionArguments();
        }

        if (arguments.ValueKind != JsonValueKind.Object)
        {
            throw new ToolException("Ugyldige argumenter: forventede et JSON-objekt.");
        }

        return new AIFunctionArguments(arguments.EnumerateObject().ToDictionary(x => x.Name, x => (object?)x.Value.Clone()));
    }

    private static string ToJson(object? result) => result switch
    {
        null => "null",
        JsonElement element => element.GetRawText(),
        string text => text,
        _ => JsonSerializer.Serialize(result, ToolJson)
    };

    /// <summary>Så mange af de seneste værktøjskald fra tidligere svar kan komme med i konteksten (step 36).</summary>
    private const int MaxToolHistoryCalls = 6;

    /// <summary>
    /// De seneste værktøjskald i samtalens tidligere svar og deres afkortede resultater (step 36), til konteksten før brugerens nyeste besked.
    /// Modellen ser ellers kun teksten i svarene og ved ikke, hvad den har kaldt. Et svar, der stadig skrives, har ingen kald endnu.
    /// </summary>
    private static string ToolHistoryContext(IReadOnlyList<ConversationMessageDto> history, int contextLength)
    {
        var entries = new List<ConversationPromptBuilder.ToolHistoryEntry>();
        foreach (var message in history
                     .Where(x => x.Role == ConversationRoles.Assistant && x.Status != ConversationMessageStatus.Streaming && !string.IsNullOrEmpty(x.ToolCallsJson))
                     .OrderBy(x => x.CreatedAt))
        {
            List<ToolCallRecordDto>? records;
            try
            {
                records = JsonSerializer.Deserialize<List<ToolCallRecordDto>>(message.ToolCallsJson!, ToolJson);
            }
            catch (JsonException)
            {
                continue;
            }

            foreach (var record in records ?? [])
            {
                var arguments = record.Arguments.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null ? string.Empty : record.Arguments.GetRawText();
                entries.Add(new ConversationPromptBuilder.ToolHistoryEntry(record.Name, arguments, record.Ok, record.Ok ? record.Result ?? string.Empty : record.Error ?? "Værktøjet fejlede."));
            }
        }

        return ConversationPromptBuilder.BuildToolHistoryContext(entries.TakeLast(MaxToolHistoryCalls).ToList(), ConversationPromptBuilder.HistoryBudgetChars(contextLength));
    }

    private static string Truncate(string text, int length) => text.Length <= length ? text : text[..length] + " … (afkortet)";
}
