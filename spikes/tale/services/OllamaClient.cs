using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;

namespace tale.Services;

/// <summary>Resultatet af et kald til /api/chat med Ollamas egne tidsmålinger (ns) og vores egen vægurstid.</summary>
public sealed record ChatResult
{
    public bool Ok { get; init; }
    public int Status { get; init; }
    public string? Error { get; init; }
    public string Content { get; init; } = string.Empty;
    public JsonArray? ToolCalls { get; init; }
    public double WallSeconds { get; init; }
    public double? FirstTokenSeconds { get; init; }
    public double? FirstSentenceSeconds { get; init; }
    public double LoadSeconds { get; init; }
    public int PromptTokens { get; init; }
    public double PromptSeconds { get; init; }
    public int EvalTokens { get; init; }
    public double EvalSeconds { get; init; }
    public double TokensPerSecond => EvalSeconds > 0 ? EvalTokens / EvalSeconds : 0;

    public static ChatResult From(JsonNode j, double wall, double? firstToken = null, string? content = null) => new()
    {
        Ok = true,
        Status = 200,
        Content = content ?? j["message"]?["content"]?.GetValue<string>() ?? string.Empty,
        ToolCalls = j["message"]?["tool_calls"]?.DeepClone().AsArray(),
        WallSeconds = wall,
        FirstTokenSeconds = firstToken,
        LoadSeconds = Ns(j["load_duration"]),
        PromptTokens = j["prompt_eval_count"]?.GetValue<int>() ?? 0,
        PromptSeconds = Ns(j["prompt_eval_duration"]),
        EvalTokens = j["eval_count"]?.GetValue<int>() ?? 0,
        EvalSeconds = Ns(j["eval_duration"])
    };

    public static ChatResult Fail(int status, string error, double wall) => new() { Ok = false, Status = status, Error = error, WallSeconds = wall };

    private static double Ns(JsonNode? n) => n is null ? 0 : n.GetValue<long>() / 1e9;
}

public sealed record PsEntry(string Name, long Size, long SizeVram, int ContextLength, DateTime ExpiresAt)
{
    public bool FullyInVram => Size > 0 && SizeVram >= Size;
}

/// <summary>De Ollama-kald, spiket bruger. Formaterne er fundet ved forsøg mod Ollama 0.40.16.</summary>
public sealed partial class OllamaClient(HttpClient http, IConfiguration configuration)
{
    [System.Text.RegularExpressions.GeneratedRegex(@"[.!?:](\s|$)")]
    private static partial System.Text.RegularExpressions.Regex SentenceEnd();

    public string KeepAlive => configuration["Ollama:KeepAlive"] ?? "1m";

    public Uri? BaseAddress => http.BaseAddress;

    public async Task<JsonNode> GetJsonAsync(string path, CancellationToken ct = default)
    {
        using var response = await http.GetAsync(path, ct);
        var text = await response.Content.ReadAsStringAsync(ct);
        response.EnsureSuccessStatusCode();
        return JsonNode.Parse(text)!;
    }

    public async Task<List<PsEntry>> PsAsync(CancellationToken ct = default)
    {
        var j = await GetJsonAsync("api/ps", ct);
        return j["models"]!.AsArray().Select(m => new PsEntry(
            m!["name"]!.GetValue<string>(),
            m["size"]!.GetValue<long>(),
            m["size_vram"]!.GetValue<long>(),
            m["context_length"]?.GetValue<int>() ?? 0,
            m["expires_at"]!.GetValue<DateTime>())).ToList();
    }

    public async Task<string[]> CapabilitiesAsync(string model, CancellationToken ct = default)
    {
        using var response = await http.PostAsync("api/show", Json(new JsonObject { ["model"] = model }), ct);
        var j = JsonNode.Parse(await response.Content.ReadAsStringAsync(ct))!;
        return j["capabilities"]?.AsArray().Select(x => x!.GetValue<string>()).ToArray() ?? [];
    }

    public async Task<ChatResult> ChatAsync(JsonObject body, CancellationToken ct = default)
    {
        body["stream"] = false;
        body["keep_alive"] ??= KeepAlive;
        var sw = Stopwatch.StartNew();
        try
        {
            using var response = await http.PostAsync("api/chat", Json(body), ct);
            var text = await response.Content.ReadAsStringAsync(ct);
            sw.Stop();
            return response.IsSuccessStatusCode
                ? ChatResult.From(JsonNode.Parse(text)!, sw.Elapsed.TotalSeconds)
                : ChatResult.Fail((int)response.StatusCode, text, sw.Elapsed.TotalSeconds);
        }
        catch (HttpRequestException ex)
        {
            return ChatResult.Fail(0, ex.Message, sw.Elapsed.TotalSeconds);
        }
    }

    /// <summary>Streamer svaret og måler tiden til det første token med indhold.</summary>
    public async Task<ChatResult> ChatStreamAsync(JsonObject body, CancellationToken ct = default)
    {
        body["stream"] = true;
        body["keep_alive"] ??= KeepAlive;
        var sw = Stopwatch.StartNew();
        double? first = null;
        double? firstSentence = null;
        var content = new StringBuilder();
        JsonNode? last = null;
        JsonArray? tools = null;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "api/chat") { Content = Json(body) };
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!response.IsSuccessStatusCode)
            {
                return ChatResult.Fail((int)response.StatusCode, await response.Content.ReadAsStringAsync(ct), sw.Elapsed.TotalSeconds);
            }

            using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(ct));
            while (await reader.ReadLineAsync(ct) is { } line)
            {
                if (line.Length == 0) continue;
                var j = JsonNode.Parse(line)!;
                if (j["error"] is not null)
                {
                    return ChatResult.Fail(500, j["error"]!.ToJsonString(), sw.Elapsed.TotalSeconds);
                }

                var piece = j["message"]?["content"]?.GetValue<string>();
                if (!string.IsNullOrEmpty(piece))
                {
                    first ??= sw.Elapsed.TotalSeconds;
                    content.Append(piece);
                    if (firstSentence is null && content.Length > 15 && SentenceEnd().IsMatch(content.ToString()))
                    {
                        firstSentence = sw.Elapsed.TotalSeconds;
                    }
                }

                if (j["message"]?["tool_calls"] is JsonArray calls)
                {
                    first ??= sw.Elapsed.TotalSeconds;
                    tools ??= [];
                    foreach (var c in calls) tools.Add(c!.DeepClone());
                }

                if (j["done"]?.GetValue<bool>() == true) last = j;
            }
        }
        catch (HttpRequestException ex)
        {
            return ChatResult.Fail(0, ex.Message, sw.Elapsed.TotalSeconds);
        }

        sw.Stop();
        var result = ChatResult.From(last ?? new JsonObject(), sw.Elapsed.TotalSeconds, first, content.ToString());
        return result with { ToolCalls = tools, FirstSentenceSeconds = firstSentence ?? (content.Length > 0 ? sw.Elapsed.TotalSeconds : null) };
    }

    /// <summary>OpenAI-kompatibel tale-til-tekst (multipart). Virker med lfm3-omni.</summary>
    public async Task<(bool Ok, string Text, double Seconds, string? Error)> TranscribeAsync(byte[] audio, string fileName, string contentType, string model, CancellationToken ct = default)
    {
        using var form = new MultipartFormDataContent
        {
            { new StringContent(model), "model" },
            { new StringContent("da"), "language" }
        };
        var file = new ByteArrayContent(audio);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", fileName);
        var sw = Stopwatch.StartNew();
        try
        {
            using var response = await http.PostAsync("v1/audio/transcriptions", form, ct);
            var text = await response.Content.ReadAsStringAsync(ct);
            sw.Stop();
            if (!response.IsSuccessStatusCode) return (false, string.Empty, sw.Elapsed.TotalSeconds, $"{(int)response.StatusCode}: {text}");
            return (true, JsonNode.Parse(text)?["text"]?.GetValue<string>() ?? string.Empty, sw.Elapsed.TotalSeconds, null);
        }
        catch (HttpRequestException ex)
        {
            return (false, string.Empty, sw.Elapsed.TotalSeconds, ex.Message);
        }
    }

    /// <summary>OpenAI-kompatibel tekst-til-tale. Måler tiden til den første byte og den samlede tid.</summary>
    public async Task<(bool Ok, byte[] Audio, string? ContentType, double FirstByteSeconds, double Seconds, string? Error)> SpeechAsync(string model, string text, string? voice, CancellationToken ct = default)
    {
        var body = new JsonObject { ["model"] = model, ["input"] = text, ["response_format"] = "wav" };
        if (voice is not null) body["voice"] = voice;
        var sw = Stopwatch.StartNew();
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "v1/audio/speech") { Content = Json(body) };
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            var firstByte = sw.Elapsed.TotalSeconds;
            var bytes = await response.Content.ReadAsByteArrayAsync(ct);
            sw.Stop();
            if (!response.IsSuccessStatusCode) return (false, [], null, firstByte, sw.Elapsed.TotalSeconds, $"{(int)response.StatusCode}: {Encoding.UTF8.GetString(bytes)}");
            return (true, bytes, response.Content.Headers.ContentType?.MediaType, firstByte, sw.Elapsed.TotalSeconds, null);
        }
        catch (HttpRequestException ex)
        {
            return (false, [], null, sw.Elapsed.TotalSeconds, sw.Elapsed.TotalSeconds, ex.Message);
        }
    }

    public async Task<(bool Ok, double Seconds, double LoadSeconds, string? Error)> EmbedAsync(string model, string text, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        using var response = await http.PostAsync("api/embed", Json(new JsonObject { ["model"] = model, ["input"] = text, ["keep_alive"] = KeepAlive }), ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        sw.Stop();
        if (!response.IsSuccessStatusCode) return (false, sw.Elapsed.TotalSeconds, 0, body);
        var load = JsonNode.Parse(body)?["load_duration"]?.GetValue<long>() ?? 0;
        return (true, sw.Elapsed.TotalSeconds, load / 1e9, null);
    }

    /// <summary>Fjerner en model fra VRAM (keep_alive 0), så den delte GPU frigives efter en måling.</summary>
    public async Task UnloadAsync(string model, CancellationToken ct = default)
    {
        var path = model.Contains("embed") ? "api/embed" : "api/generate";
        using var response = await http.PostAsync(path, Json(new JsonObject { ["model"] = model, ["keep_alive"] = 0 }), ct);
    }

    public async Task UnloadAllAsync(CancellationToken ct = default)
    {
        foreach (var m in await PsAsync(ct))
        {
            await UnloadAsync(m.Name, ct);
        }
    }

    private static StringContent Json(JsonNode body) => new(body.ToJsonString(), Encoding.UTF8, "application/json");
}
