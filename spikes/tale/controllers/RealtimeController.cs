using System.Diagnostics;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;
using tale.Audio;
using tale.Services;

namespace tale.Controllers;

/// <summary>
/// Punkt 6: transport over WebSocket. Browseren sender PCM16 16 kHz i rammer på 20 ms og beskeder som JSON-tekst
/// (speech_start, speech_end, interrupt). Ved speech_end transskriberes ytringen, og svaret læses op med Piper i bidder på 100 ms.
/// Ved interrupt annulleres talegenereringen, og serveren svarer "interrupted" med tiden, det tog.
/// </summary>
[ApiController]
[Route("[controller]/[action]")]
public class RealtimeController(SpeechToText speechToText, PiperTts piper, IConfiguration configuration, ILogger<RealtimeController> logger) : ControllerBase
{
    private const string Reply =
        "Det er noteret. Jeg har sat en påmindelse til fredag klokken halv ti, og jeg sender dig en besked, når det nærmer sig. Er der andet, jeg kan hjælpe med?";

    [HttpGet]
    public async Task Connect(string? stt = null, CancellationToken cancellationToken = default)
    {
        if (!HttpContext.WebSockets.IsWebSocketRequest)
        {
            HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        stt ??= configuration.GetSection("Models:SpeechToText").Get<string[]>()![0];
        using var socket = await HttpContext.WebSockets.AcceptWebSocketAsync();
        var buffer = new byte[64 * 1024];
        var utterance = new MemoryStream();
        var recording = false;
        CancellationTokenSource? speaking = null;
        Task? speakingTask = null;
        var send = new SemaphoreSlim(1, 1);

        async Task SendTextAsync(object message)
        {
            await send.WaitAsync(cancellationToken);
            try
            {
                await socket.SendAsync(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message)), WebSocketMessageType.Text, true, cancellationToken);
            }
            finally
            {
                send.Release();
            }
        }

        async Task SendBinaryAsync(ReadOnlyMemory<byte> data, CancellationToken ct)
        {
            await send.WaitAsync(ct);
            try
            {
                await socket.SendAsync(data, WebSocketMessageType.Binary, true, ct);
            }
            finally
            {
                send.Release();
            }
        }

        while (socket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
        {
            WebSocketReceiveResult received;
            using var message = new MemoryStream();
            do
            {
                received = await socket.ReceiveAsync(buffer, cancellationToken);
                message.Write(buffer, 0, received.Count);
            } while (!received.EndOfMessage);

            if (received.MessageType == WebSocketMessageType.Close)
            {
                break;
            }

            if (received.MessageType == WebSocketMessageType.Binary)
            {
                if (recording) utterance.Write(message.ToArray());
                continue;
            }

            var json = JsonNode.Parse(Encoding.UTF8.GetString(message.ToArray()))!;
            switch (json["type"]?.GetValue<string>())
            {
                case "speech_start":
                    recording = true;
                    utterance.SetLength(0);
                    break;

                case "speech_end":
                    recording = false;
                    var pcm = utterance.ToArray();
                    var samples = new short[pcm.Length / 2];
                    Buffer.BlockCopy(pcm, 0, samples, 0, samples.Length * 2);
                    speaking?.Cancel();
                    speaking = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                    var token = speaking.Token;
                    speakingTask = Task.Run(async () =>
                    {
                        try
                        {
                            var sw = Stopwatch.StartNew();
                            // stt=none: browsertesten måler kun VAD, transport, afspilning og afbrydelse (tale-til-tekst måles i /Measurements/Stt).
                            var text = stt == "none"
                                ? new SpeechToText.Result(true, "(tale-til-tekst slået fra)", 0, 0, null)
                                : await speechToText.TranscribeAsync(stt, new PcmAudio(samples, 16000), token);
                            var sttMs = sw.Elapsed.TotalMilliseconds;
                            await SendTextAsync(new { type = "transcript_final", text = text.Text, sttMs, audioMs = samples.Length / 16.0 });
                            // Svaret læses op sætning for sætning, så første lyd kommer efter første sætning.
                            var first = true;
                            foreach (var sentence in Reply.Split(". ", StringSplitOptions.RemoveEmptyEntries))
                            {
                                token.ThrowIfCancellationRequested();
                                var (audio, ttsS) = await piper.SynthesizeAsync(sentence.EndsWith('.') || sentence.EndsWith('?') ? sentence : sentence + ".", token);
                                if (first)
                                {
                                    await SendTextAsync(new { type = "audio_start", sampleRate = audio.SampleRate, ttsMs = ttsS * 1000, sinceSpeechEndMs = sw.Elapsed.TotalMilliseconds });
                                    first = false;
                                }

                                var bytes = new byte[audio.Samples.Length * 2];
                                Buffer.BlockCopy(audio.Samples, 0, bytes, 0, bytes.Length);
                                var chunk = audio.SampleRate / 10 * 2; // 100 ms
                                for (var offset = 0; offset < bytes.Length; offset += chunk)
                                {
                                    token.ThrowIfCancellationRequested();
                                    await SendBinaryAsync(bytes.AsMemory(offset, Math.Min(chunk, bytes.Length - offset)), token);
                                }
                            }

                            await SendTextAsync(new { type = "audio_end" });
                        }
                        catch (OperationCanceledException)
                        {
                        }
                        catch (Exception ex)
                        {
                            logger.LogError(ex, "Realtime-svar fejlede");
                            await SendTextAsync(new { type = "error", message = ex.Message });
                        }
                    }, CancellationToken.None);
                    break;

                case "ping":
                    await SendTextAsync(new { type = "pong", t = json["t"]?.GetValue<double>() });
                    break;

                case "interrupt":
                    var stop = Stopwatch.StartNew();
                    speaking?.Cancel();
                    if (speakingTask is not null)
                    {
                        await speakingTask;
                    }

                    await SendTextAsync(new { type = "interrupted", serverStopMs = stop.Elapsed.TotalMilliseconds });
                    break;
            }
        }

        speaking?.Cancel();
    }
}
