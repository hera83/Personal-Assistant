using System.Globalization;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Services.OpenAiCompatible.Dtos.Chat;
using api.Services.OpenAiCompatible.Dtos.Embeddings;

namespace api.Services.OpenAiCompatible;

public partial class OpenAiCompatibleService
{
    /// <summary>POST chat/completions med streaming (server-sent events). Det sidste stykke har antal tokens (stream_options.include_usage).</summary>
    public virtual async IAsyncEnumerable<AiChatChunkDto> ChatStreamAsync(AiServerConnection connection, AiChatRequestDto request, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var body = new ChatCompletionRequestDto
        {
            Model = request.Model,
            Messages = request.Messages.Select(ToMessage).ToList(),
            StreamOptions = new StreamOptionsDto(),
            Temperature = request.Temperature,
            MaxTokens = request.MaxTokens,
            Tools = request.Tools.Count > 0
                ? request.Tools.Select(x => new ChatToolDto { Function = new ChatToolFunctionDto { Name = x.Name, Description = x.Description, Parameters = x.ParametersSchema } }).ToList()
                : null
        };
        PrepareChatRequest(body, request);

        using var client = CreateClient(connection);
        using var message = new HttpRequestMessage(HttpMethod.Post, OpenAiPath + "chat/completions") { Content = JsonContent(body) };
        using var response = await SendAsync(client, message, cancellationToken, HttpCompletionOption.ResponseHeadersRead);
        await EnsureSuccessAsync(response, cancellationToken);

        string? doneReason = null;
        UsageDto? usage = null;
        TimingsDto? timings = null;
        var toolCalls = new SortedDictionary<int, (string? Id, string? Name, StringBuilder Arguments)>();
        await foreach (var chunk in ReadEventsAsync<ChatCompletionChunkDto>(response, cancellationToken))
        {
            if (chunk.Error is { ValueKind: JsonValueKind.Object or JsonValueKind.String } error)
            {
                throw StreamError(error, response);
            }

            usage = chunk.Usage ?? usage;
            timings = chunk.Timings ?? timings;
            var choice = chunk.Choices.FirstOrDefault();
            doneReason = choice?.FinishReason ?? doneReason;
            if (!string.IsNullOrEmpty(choice?.Delta?.Content))
            {
                yield return new AiChatChunkDto { Content = choice.Delta.Content };
            }

            // Et værktøjskald kan komme i stykker: id og navn først, argumenterne bid for bid. De samles pr. index.
            foreach (var part in choice?.Delta?.ToolCalls ?? [])
            {
                var call = toolCalls.TryGetValue(part.Index, out var existing) ? existing : (null, null, new StringBuilder());
                toolCalls[part.Index] = (part.Id ?? call.Id, part.Function?.Name ?? call.Name, call.Arguments.Append(part.Function?.Arguments));
            }
        }

        yield return new AiChatChunkDto
        {
            Done = true,
            DoneReason = doneReason,
            PromptTokens = usage?.PromptTokens,
            CompletionTokens = usage?.CompletionTokens ?? timings?.PredictedN,
            // Tiderne findes kun hos servere, der sender dem (llama.cpp): svartiden giver tokens pr. sekund i Test modeller.
            EvalSeconds = timings?.PredictedMs is > 0 ? timings.PredictedMs / 1000 : null,
            TotalSeconds = timings?.PredictedMs is > 0 ? ((timings.PromptMs ?? 0) + timings.PredictedMs) / 1000 : null,
            ToolCalls = toolCalls.Count > 0
                ? toolCalls.Values.Where(x => !string.IsNullOrEmpty(x.Name)).Select(x => new AiToolCallDto
                {
                    Id = string.IsNullOrEmpty(x.Id) ? "call_" + Guid.NewGuid().ToString("N")[..8] : x.Id,
                    Name = x.Name!,
                    Arguments = ParseArguments(x.Arguments.ToString())
                }).ToList()
                : null
        };
    }

    public virtual async Task<AiEmbeddingResultDto> EmbedAsync(AiServerConnection connection, AiEmbeddingRequestDto request, CancellationToken cancellationToken = default)
    {
        var result = await PostJsonAsync<EmbeddingsResponseDto>(connection, OpenAiPath + "embeddings",
            new EmbeddingsRequestDto { Model = request.Model, Input = request.Inputs }, cancellationToken);
        return new AiEmbeddingResultDto { Vectors = result.Data.OrderBy(x => x.Index).Select(x => x.Embedding).ToList() };
    }

    /// <summary>
    /// En fejl midt i strømmen: serverens egen statuskode (http_status_code eller code, som tal eller tekst som LiteLLM's "500"), når den er
    /// en fejlkode, ellers 502. Det, der nåede at komme, er allerede givet videre, og samtalen gemmer det med status Failed.
    /// </summary>
    private AiServerException StreamError(JsonElement error, HttpResponseMessage response)
    {
        var message = error.ValueKind == JsonValueKind.String ? error.GetString()
            : error.TryGetProperty("message", out var text) && text.ValueKind == JsonValueKind.String ? text.GetString() : null;
        int? code = null;
        foreach (var name in new[] { "http_status_code", "code" })
        {
            if (error.ValueKind == JsonValueKind.Object && error.TryGetProperty(name, out var value) && StatusNumber(value) is { } number)
            {
                code = number;
                break;
            }
        }

        var status = code is >= 400 and <= 599 ? (HttpStatusCode)code.Value : HttpStatusCode.BadGateway;
        return CreateException(status,
            $"Serveren meldte en fejl under svaret på {response.RequestMessage?.RequestUri?.AbsolutePath}: {message ?? error.GetRawText()}", status);
    }

    /// <summary>Et tal, eller en tekst med et tal (LiteLLM). Andre koder, fx llama-swap's "internal_error", er ikke en statuskode.</summary>
    private static int? StatusNumber(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Number when value.TryGetInt32(out var number) => number,
        JsonValueKind.String when int.TryParse(value.GetString(), NumberStyles.None, CultureInfo.InvariantCulture, out var number) => number,
        _ => null
    };

    /// <summary>
    /// Servertypens tilføjelser til forespørgslen, fx at slå tænkning fra med chat_template_kwargs. Standarden har ingen:
    /// kontekstvindue, Hold indlæst og tænkning findes ikke i det OpenAI-kompatible API.
    /// </summary>
    protected virtual void PrepareChatRequest(ChatCompletionRequestDto body, AiChatRequestDto request)
    {
    }

    /// <summary>
    /// Argumenterne er en JSON-tekst. Tom tekst er et kald uden argumenter. Tekst, der ikke er JSON, gives videre som en streng,
    /// så værktøjsløkken kan svare modellen, at argumenterne er ugyldige.
    /// </summary>
    protected static JsonElement ParseArguments(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return JsonDocument.Parse("{}").RootElement.Clone();
        }

        try
        {
            return JsonDocument.Parse(text).RootElement.Clone();
        }
        catch (JsonException)
        {
            return JsonSerializer.SerializeToElement(text);
        }
    }

    /// <summary>Tekst sendes som en streng. Med billeder sendes indholdet som dele med data-URL'er. Værktøjskald og -resultater har deres egne felter.</summary>
    protected static ChatCompletionMessageDto ToMessage(AiChatMessageDto message)
    {
        if (message.ToolCalls.Count > 0)
        {
            return new ChatCompletionMessageDto
            {
                Role = message.Role,
                Content = string.IsNullOrEmpty(message.Content) ? null : message.Content,
                ToolCalls = message.ToolCalls.Select(x => new ChatToolCallDto
                {
                    Id = x.Id,
                    Function = new ChatToolCallFunctionDto { Name = x.Name, Arguments = x.Arguments.GetRawText() }
                }).ToList()
            };
        }

        if (message.ToolCallId is not null)
        {
            return new ChatCompletionMessageDto { Role = message.Role, Content = message.Content, ToolCallId = message.ToolCallId };
        }

        if (message.Attachments.Count == 0)
        {
            return new ChatCompletionMessageDto { Role = message.Role, Content = message.Content };
        }

        var parts = new List<ContentPartDto> { new() { Type = "text", Text = message.Content } };
        parts.AddRange(message.Attachments.Select(x => new ContentPartDto
        {
            Type = "image_url",
            ImageUrl = new ImageUrlDto { Url = x.StartsWith("data:", StringComparison.Ordinal) ? x : "data:image/png;base64," + x }
        }));
        return new ChatCompletionMessageDto { Role = message.Role, Content = parts };
    }
}
