using System.Net;
using api.Infrastructure.AiAdapters.Dtos;
using api.Services.Ollama.Dtos.Chat;

namespace api.Services.Ollama;

public partial class OllamaService
{
    /// <summary>Et svar på en ytring på op til ca. 60 s er under 400 tokens (tale-spiket, step 02).</summary>
    private const int MaxTranscriptTokens = 400;

    /// <summary>
    /// Tale til tekst via POST /api/chat uden streaming, med ytringen som base64-WAV i images. Ollama 0.40 ignorerer feltet audio
    /// (ollama#19378), men tager lyden i images for modeller med evnen audio. Temperatur 0, så teksten er det, der blev sagt.
    /// </summary>
    public async Task<AiTranscriptionResultDto> TranscribeAsync(AiServerConnection connection, AiTranscriptionRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var body = new ChatRequestDto
        {
            Model = request.Model,
            Stream = false,
            Messages = [new ChatMessageDto { Role = "user", Content = request.Instructions, Images = [Convert.ToBase64String(request.Wav)] }],
            Options = new ChatOptionsDto { Temperature = 0, NumCtx = request.ContextLength, NumPredict = MaxTranscriptTokens },
            KeepAlive = request.KeepAlive,
            Think = request.Think
        };

        using var client = CreateClient(connection);
        using var response = await SendAsync(client, Request(HttpMethod.Post, "api/chat", body), cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        var result = await ReadJsonAsync<ChatResponseChunkDto>(response, cancellationToken);
        if (!string.IsNullOrEmpty(result.Error))
        {
            throw new OllamaException(HttpStatusCode.BadGateway, $"Ollama kunne ikke transskribere med {request.Model}: {result.Error}");
        }

        return new AiTranscriptionResultDto
        {
            Text = result.Message?.Content.Trim() ?? string.Empty,
            LoadSeconds = result.LoadDuration / 1e9
        };
    }
}
