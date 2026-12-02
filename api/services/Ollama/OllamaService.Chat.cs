using System.Net;
using System.Runtime.CompilerServices;
using api.Infrastructure.AiAdapters.Dtos;
using api.Services.Ollama.Dtos.Chat;
using api.Services.Ollama.Dtos.Embeddings;

namespace api.Services.Ollama;

public partial class OllamaService
{
    /// <summary>POST /api/chat med streaming. Svaret læses, mens det kommer, og annulleres med kalderens token.</summary>
    public async IAsyncEnumerable<AiChatChunkDto> ChatStreamAsync(AiServerConnection connection, AiChatRequestDto request, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var body = new ChatRequestDto
        {
            Model = request.Model,
            Messages = request.Messages.Select(x => new ChatMessageDto
            {
                Role = x.Role,
                Content = x.Content,
                Images = x.Attachments.Count > 0 ? x.Attachments : null,
                ToolCalls = x.ToolCalls.Count > 0
                    ? x.ToolCalls.Select(c => new ToolCallDto { Id = c.Id, Function = new ToolCallFunctionDto { Name = c.Name, Arguments = c.Arguments } }).ToList()
                    : null,
                ToolName = x.ToolName
            }).ToList(),
            Tools = request.Tools.Count > 0
                ? request.Tools.Select(x => new ToolDto { Function = new ToolFunctionDto { Name = x.Name, Description = x.Description, Parameters = x.ParametersSchema } }).ToList()
                : null,
            Options = request.Temperature is null && request.ContextLength is null && request.MaxTokens is null
                ? null
                : new ChatOptionsDto { Temperature = request.Temperature, NumCtx = request.ContextLength, NumPredict = request.MaxTokens },
            KeepAlive = request.KeepAlive,
            Think = request.Think,
            Format = request.ResponseSchema
        };

        using var client = CreateClient(connection);
        using var response = await SendAsync(client, Request(HttpMethod.Post, "api/chat", body), cancellationToken, HttpCompletionOption.ResponseHeadersRead);
        await EnsureSuccessAsync(response, cancellationToken);

        await foreach (var chunk in ReadLinesAsync<ChatResponseChunkDto>(response, cancellationToken))
        {
            if (!string.IsNullOrEmpty(chunk.Error))
            {
                throw new OllamaException(HttpStatusCode.BadGateway, $"Ollama stoppede svaret fra {request.Model}: {chunk.Error}");
            }

            yield return new AiChatChunkDto
            {
                Content = chunk.Message?.Content,
                ToolCalls = chunk.Message?.ToolCalls is { Count: > 0 } calls
                    ? calls.Select(c => new AiToolCallDto { Id = string.IsNullOrEmpty(c.Id) ? "call_" + Guid.NewGuid().ToString("N")[..8] : c.Id, Name = c.Function.Name, Arguments = c.Function.Arguments }).ToList()
                    : null,
                Done = chunk.Done,
                DoneReason = chunk.DoneReason,
                PromptTokens = chunk.PromptEvalCount,
                CompletionTokens = chunk.EvalCount,
                LoadSeconds = chunk.LoadDuration / 1e9,
                TotalSeconds = chunk.TotalDuration / 1e9,
                EvalSeconds = chunk.EvalDuration / 1e9
            };
        }
    }

    public async Task<AiEmbeddingResultDto> EmbedAsync(AiServerConnection connection, AiEmbeddingRequestDto request, CancellationToken cancellationToken = default)
    {
        using var client = CreateClient(connection);
        using var response = await SendAsync(client,
            Request(HttpMethod.Post, "api/embed", new EmbedRequestDto
            {
                Model = request.Model,
                Input = request.Inputs,
                KeepAlive = request.KeepAlive,
                Options = request.ContextLength is null ? null : new EmbedOptionsDto { NumCtx = request.ContextLength }
            }),
            cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        var result = await ReadJsonAsync<EmbedResponseDto>(response, cancellationToken);
        return new AiEmbeddingResultDto { Vectors = result.Embeddings };
    }
}
