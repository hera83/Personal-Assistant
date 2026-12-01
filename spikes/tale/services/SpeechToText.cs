using System.Text.Json.Nodes;
using tale.Audio;

namespace tale.Services;

/// <summary>
/// Tale-til-tekst gennem Ollama på to måder:
/// "chat": base64-WAV i feltet images på /api/chat (feltet audio ignoreres af Ollama 0.40.x, se ollama#19378).
/// "transcriptions": OpenAI-kompatibel /v1/audio/transcriptions (multipart).
/// Model angives som "model|motor", fx "gemma4:e4b-it-qat|chat".
/// </summary>
public sealed class SpeechToText(OllamaClient ollama)
{
    public const string Prompt = "Transskribér lyden ordret på dansk. Skriv tal med cifre. Svar kun med den transskriberede tekst.";

    public sealed record Result(bool Ok, string Text, double Seconds, double LoadSeconds, string? Error);

    public static (string Model, string Engine) Parse(string spec)
    {
        var parts = spec.Split('|');
        return (parts[0], parts.Length > 1 ? parts[1] : "chat");
    }

    public async Task<Result> TranscribeAsync(string spec, byte[] wav, CancellationToken ct = default)
    {
        var (model, engine) = Parse(spec);
        if (engine == "transcriptions")
        {
            var t = await ollama.TranscribeAsync(wav, "clip.wav", "audio/wav", model, ct);
            return new Result(t.Ok, t.Text.Trim(), t.Seconds, 0, t.Error);
        }

        var body = new JsonObject
        {
            ["model"] = model,
            ["options"] = new JsonObject { ["temperature"] = 0, ["num_predict"] = 400 },
            ["messages"] = model.StartsWith("lfm3")
                ? new JsonArray(
                    new JsonObject { ["role"] = "system", ["content"] = "Perform ASR in Danish." },
                    new JsonObject { ["role"] = "user", ["content"] = "<__media__>", ["images"] = new JsonArray(Convert.ToBase64String(wav)) })
                : new JsonArray(
                    new JsonObject { ["role"] = "user", ["content"] = Prompt, ["images"] = new JsonArray(Convert.ToBase64String(wav)) })
        };
        if (model.StartsWith("gemma4") || model.StartsWith("qwen3"))
        {
            body["think"] = false;
        }

        var r = await ollama.ChatAsync(body, ct);
        return new Result(r.Ok, r.Content.Trim(), r.WallSeconds, r.LoadSeconds, r.Error);
    }

    public Task<Result> TranscribeAsync(string spec, PcmAudio audio, CancellationToken ct = default) =>
        TranscribeAsync(spec, audio.To16k().ToWav(), ct);
}
