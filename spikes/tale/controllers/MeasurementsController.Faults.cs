using System.Diagnostics;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;

namespace tale.Controllers;

public partial class MeasurementsController
{
    /// <summary>
    /// Punkt 8: model fjernet fra VRAM, server utilgængelig (lukket port og adresse, der ikke svarer) og afbrudt kald midt i et svar.
    /// En genstart af Ollama kan ikke laves uden SSH. Den opfører sig som "lukket port", mens serveren starter.
    /// </summary>
    [HttpPost]
    public async Task<JsonObject> Faults(string? stt = null, string? chat = null, CancellationToken cancellationToken = default)
    {
        stt ??= SttModels[0];
        chat ??= ChatModels[0];
        var run = results.Start("faults");
        run.Note("psBefore", await PsNodeAsync(cancellationToken));
        var clip = store.Load("fleurs").First();
        var wav = store.ReadClip("fleurs", clip);

        // 1. Model fjernet fra VRAM: første kald efter en fjernelse betaler indlæsningen.
        var warm1 = await speechToText.TranscribeAsync(stt, wav, cancellationToken);
        var warm2 = await speechToText.TranscribeAsync(stt, wav, cancellationToken);
        await ollama.UnloadAsync(SpeechToTextParse(stt), cancellationToken);
        var afterUnload = await speechToText.TranscribeAsync(stt, wav, cancellationToken);
        run.Row(new() { ["scenario"] = "tale ind varm", ["seconds"] = warm2.Seconds, ["error"] = warm2.Error });
        run.Row(new() { ["scenario"] = "tale ind efter fjernelse fra VRAM", ["seconds"] = afterUnload.Seconds, ["loadS"] = afterUnload.LoadSeconds, ["error"] = afterUnload.Error });
        _ = warm1;

        // 2. Lukket port (som en server, der genstarter): forbindelsen afvises.
        var host = ollama.BaseAddress!.Host;
        run.Row(await ProbeAsync("lukket port", $"http://{host}:11435/api/version", connectTimeout: null, cancellationToken));

        // 3. Adresse, der ikke svarer (tabt netværk): uden og med en kort connect-timeout.
        run.Row(await ProbeAsync("adresse svarer ikke, standard-timeout", "http://10.255.255.1:11434/api/version", connectTimeout: null, cancellationToken));
        run.Row(await ProbeAsync("adresse svarer ikke, ConnectTimeout 3 s", "http://10.255.255.1:11434/api/version", connectTimeout: TimeSpan.FromSeconds(3), cancellationToken));

        // 4. Afbrudt svar: stopper serveren genereringen, når klienten afbryder? Et kort kald lige efter skal ikke vente på det afbrudte.
        var caps = await ollama.CapabilitiesAsync(chat, cancellationToken);
        await ollama.ChatAsync(ChatBody(chat, caps, "Sig hej.", 4, "5m"), cancellationToken);
        var baseline = await ollama.ChatStreamAsync(ChatBody(chat, caps, "Sig ét ord.", 8, "5m"), cancellationToken);
        using (var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
        {
            cts.CancelAfter(TimeSpan.FromSeconds(1.5));
            var sw = Stopwatch.StartNew();
            try
            {
                await ollama.ChatStreamAsync(ChatBody(chat, caps, "Skriv en lang historie om en rejse gennem Danmark.", 1500, "5m"), cts.Token);
            }
            catch (OperationCanceledException)
            {
            }

            var cancelS = sw.Elapsed.TotalSeconds;
            var after = await ollama.ChatStreamAsync(ChatBody(chat, caps, "Sig ét ord.", 8, "5m"), cancellationToken);
            run.Row(new()
            {
                ["scenario"] = "afbrudt svar, derefter kort kald",
                ["seconds"] = after.FirstTokenSeconds,
                ["baselineFirstTokenS"] = baseline.FirstTokenSeconds,
                ["cancelledAfterS"] = cancelS,
                ["error"] = after.Error
            });
        }

        await ollama.UnloadAsync(chat, cancellationToken);
        await ollama.UnloadAsync(SpeechToTextParse(stt), cancellationToken);
        run.Note("psAfter", await PsNodeAsync(cancellationToken));
        return run.Save();
    }

    private static async Task<Dictionary<string, object?>> ProbeAsync(string scenario, string url, TimeSpan? connectTimeout, CancellationToken ct)
    {
        var handler = new SocketsHttpHandler();
        if (connectTimeout is not null) handler.ConnectTimeout = connectTimeout.Value;
        using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(100) };
        var sw = Stopwatch.StartNew();
        string? error = null;
        try
        {
            using var response = await http.GetAsync(url, ct);
            error = $"HTTP {(int)response.StatusCode}";
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            error = $"{ex.GetType().Name}: {ex.Message}";
        }

        return new() { ["scenario"] = scenario, ["seconds"] = sw.Elapsed.TotalSeconds, ["error"] = error };
    }
}
