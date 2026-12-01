using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;
using tale.Services;

namespace tale.Controllers;

/// <summary>
/// Målingerne fra step 02. Hver action skriver results/&lt;måling&gt;-&lt;tid&gt;.csv/.json og returnerer opsummeringen.
/// Alle målinger noterer /api/ps før og efter (GPU'en er delt) og fjerner kun de modeller, spiket selv har indlæst.
/// </summary>
[ApiController]
[Route("[controller]/[action]")]
public partial class MeasurementsController(
    OllamaClient ollama,
    SpeechToText speechToText,
    TestDataStore store,
    PiperTts piper,
    DataPaths paths,
    ResultWriter results,
    IConfiguration configuration) : ControllerBase
{
    private string[] ChatModels => configuration.GetSection("Models:Chat").Get<string[]>()!;
    private string[] SttModels => configuration.GetSection("Models:SpeechToText").Get<string[]>()!;
    private string EmbeddingModel => configuration["Models:Embedding"]!;

    /// <summary>Punkt 1: version, indlæsningstid, tokens/s, og om modellerne ligger helt i VRAM.</summary>
    [HttpPost]
    public async Task<JsonObject> Server(CancellationToken cancellationToken)
    {
        var run = results.Start("server");
        run.Note("version", (await ollama.GetJsonAsync("api/version", cancellationToken))["version"]);
        run.Note("psBefore", await PsNodeAsync(cancellationToken));
        var models = ChatModels.Concat(SttModels.Select(x => SpeechToText.Parse(x).Model)).Distinct();
        foreach (var model in models)
        {
            var caps = await ollama.CapabilitiesAsync(model, cancellationToken);
            var psBefore = await PsNodeAsync(cancellationToken);
            var cold = await ollama.ChatAsync(ChatBody(model, caps, "Svar med ét ord: Hvad hedder Danmarks hovedstad?", 16), cancellationToken);
            var warm = await ollama.ChatStreamAsync(ChatBody(model, caps, "Skriv tre korte sætninger om efteråret i Danmark.", 200), cancellationToken);
            var ps = (await ollama.PsAsync(cancellationToken)).FirstOrDefault(p => p.Name == model);
            run.Row(new()
            {
                ["model"] = model,
                ["capabilities"] = string.Join(' ', caps),
                ["coldWallS"] = cold.WallSeconds,
                ["loadS"] = cold.LoadSeconds,
                ["warmFirstTokenS"] = warm.FirstTokenSeconds,
                ["promptTokensPerS"] = warm.PromptSeconds > 0 ? warm.PromptTokens / warm.PromptSeconds : 0,
                ["tokensPerS"] = warm.TokensPerSecond,
                ["sizeGb"] = ps is null ? null : ps.Size / 1e9,
                ["vramGb"] = ps is null ? null : ps.SizeVram / 1e9,
                ["fullyInVram"] = ps?.FullyInVram,
                ["contextLength"] = ps?.ContextLength,
                ["psBefore"] = psBefore.ToJsonString(),
                ["error"] = cold.Error ?? warm.Error
            });
            await ollama.UnloadAsync(model, cancellationToken);
        }

        run.Note("psAfter", await PsNodeAsync(cancellationToken));
        return run.Save();
    }

    /// <summary>Punkt 5: kan tale-model, samtalemodel og embedding-model ligge i VRAM samtidig, og hvad koster et skift?</summary>
    [HttpPost]
    public async Task<JsonObject> Concurrency(string? stt = null, string? chat = null, CancellationToken cancellationToken = default)
    {
        stt ??= SttModels[0];
        chat ??= ChatModels[0];
        var (sttModel, _) = SpeechToText.Parse(stt);
        var run = results.Start("concurrency");
        run.Note("psBefore", await PsNodeAsync(cancellationToken));
        var clip = store.Load("fleurs").First();
        var wav = store.ReadClip("fleurs", clip);
        var chatCaps = await ollama.CapabilitiesAsync(chat, cancellationToken);

        async Task Step(string name, Func<Task<(double Wall, double Load, string? Error)>> action)
        {
            var r = await action();
            var ps = await ollama.PsAsync(cancellationToken);
            run.Row(new()
            {
                ["step"] = name,
                ["wallS"] = r.Wall,
                ["loadS"] = r.Load,
                ["loaded"] = string.Join(' ', ps.Select(p => $"{p.Name}({p.SizeVram / 1e9:0.0}GB)")),
                ["vramTotalGb"] = ps.Sum(p => p.SizeVram) / 1e9,
                ["error"] = r.Error
            });
        }

        async Task<(double, double, string?)> Stt()
        {
            var r = await speechToText.TranscribeAsync(stt, wav, cancellationToken);
            return (r.Seconds, r.LoadSeconds, r.Error);
        }

        async Task<(double, double, string?)> Chat()
        {
            var r = await ollama.ChatAsync(ChatBody(chat, chatCaps, "Hvad er klokken halv tre om eftermiddagen i 24-timers format?", 40, "10m"), cancellationToken);
            return (r.WallSeconds, r.LoadSeconds, r.Error);
        }

        async Task<(double, double, string?)> Embed()
        {
            var r = await ollama.EmbedAsync(EmbeddingModel, "Mødet med leverandøren er flyttet til torsdag.", cancellationToken);
            return (r.Seconds, r.LoadSeconds, r.Error);
        }

        await Step("1 tale ind (kold)", Stt);
        await Step("2 samtale (kold)", Chat);
        await Step("3 embedding (kold)", Embed);
        await Step("4 tale ind igen", Stt);
        await Step("5 samtale igen", Chat);
        await Step("6 tale ind igen", Stt);
        await Step("7 samtale igen", Chat);

        foreach (var model in new[] { sttModel, chat, EmbeddingModel })
        {
            await ollama.UnloadAsync(model, cancellationToken);
        }

        run.Note("psAfter", await PsNodeAsync(cancellationToken));
        return run.Save();
    }

    /// <summary>Punkt 10: VRAM ved forskellige kontekstvinduer (testvektorer til kontekstberegningen i step 06).</summary>
    [HttpPost]
    public async Task<JsonObject> Context(string models = "qwen3.5:9b,gemma4:12b-it-qat,gemma4:e4b-it-qat", string contexts = "4096,16384,32768", CancellationToken cancellationToken = default)
    {
        var run = results.Start("context");
        run.Note("psBefore", await PsNodeAsync(cancellationToken));
        foreach (var model in models.Split(','))
        {
            var caps = await ollama.CapabilitiesAsync(model, cancellationToken);
            foreach (var ctx in contexts.Split(',').Select(int.Parse))
            {
                var body = ChatBody(model, caps, "Svar med ét ord: ja.", 4);
                body["options"]!["num_ctx"] = ctx;
                var r = await ollama.ChatAsync(body, cancellationToken);
                var ps = (await ollama.PsAsync(cancellationToken)).FirstOrDefault(p => p.Name == model);
                run.Row(new()
                {
                    ["model"] = model,
                    ["numCtx"] = ctx,
                    ["contextLength"] = ps?.ContextLength,
                    ["sizeBytes"] = ps?.Size,
                    ["vramBytes"] = ps?.SizeVram,
                    ["fullyInVram"] = ps?.FullyInVram,
                    ["loadS"] = r.LoadSeconds,
                    ["error"] = r.Error
                });
            }

            await ollama.UnloadAsync(model, cancellationToken);
        }

        run.Note("psAfter", await PsNodeAsync(cancellationToken));
        return run.Save();
    }

    private static JsonObject ChatBody(string model, string[] caps, string prompt, int numPredict, string? keepAlive = null, string? system = null)
    {
        var messages = new JsonArray();
        if (system is not null) messages.Add(new JsonObject { ["role"] = "system", ["content"] = system });
        messages.Add(new JsonObject { ["role"] = "user", ["content"] = prompt });
        var body = new JsonObject
        {
            ["model"] = model,
            ["messages"] = messages,
            ["options"] = new JsonObject { ["temperature"] = 0.2, ["num_predict"] = numPredict }
        };
        if (caps.Contains("thinking")) body["think"] = false;
        if (keepAlive is not null) body["keep_alive"] = keepAlive;
        return body;
    }

    private async Task<JsonArray> PsNodeAsync(CancellationToken ct) =>
        new((await ollama.PsAsync(ct)).Select(p => (JsonNode)new JsonObject
        {
            ["name"] = p.Name,
            ["sizeGb"] = Math.Round(p.Size / 1e9, 2),
            ["vramGb"] = Math.Round(p.SizeVram / 1e9, 2),
            ["ctx"] = p.ContextLength
        }).ToArray());

    private static double Median(IEnumerable<double> values) => Percentile(values, 0.5);

    private static double Percentile(IEnumerable<double> values, double p)
    {
        var sorted = values.OrderBy(x => x).ToArray();
        if (sorted.Length == 0) return 0;
        var index = (int)Math.Ceiling(p * sorted.Length) - 1;
        return sorted[Math.Clamp(index, 0, sorted.Length - 1)];
    }
}
