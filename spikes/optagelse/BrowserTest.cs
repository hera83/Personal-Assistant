using System.Net;
using System.Text;
using System.Text.Json;
using api.Infrastructure.Meetings;
using Microsoft.Playwright;

namespace optagelse;

/// <summary>
/// Browser-målingen: en lang optagelse af FLEURS-klip (med pauser imellem) afspilles i et af tre rum gennem Edges falske mikrofon
/// (--use-file-for-fake-audio-capture), og browseren optager den med den rigtige AudioWorklet fra web (capture-worklet.js: lavpasfilter på 7 kHz og
/// nedsampling til 16 kHz), med støjdæmpning slået til og fra. Ekkodæmpning er til og automatisk lydstyrke fra, som i appen. Optagelsen
/// deles i ytringer (MeetingSegmenter), lydstyrken jævnes ud, og talegenkenderen skriver den ned, som under et møde. Til sammenligning
/// skrives den samme lyd ned uden browseren. Kør: browser [model] [--clips 20] [--rooms ren,stoej,staerk-stoej,langt-vaek] [--threads 2] [--reuse 1]
/// (--reuse 1 skriver optagelserne fra en tidligere kørsel ned med en anden model i stedet for at optage igen).
/// </summary>
public static class BrowserTest
{
    private const string Page = """
        <!doctype html><meta charset="utf-8"><title>capture</title>
        <script>
        window.capture = async (noiseSuppression, echoCancellation, seconds) => {
          const stream = await navigator.mediaDevices.getUserMedia({ audio: { echoCancellation, noiseSuppression, autoGainControl: false, channelCount: 1 } });
          const context = new AudioContext();
          await context.audioWorklet.addModule('/capture-worklet.js');
          const source = context.createMediaStreamSource(stream);
          const node = new AudioWorkletNode(context, 'capture-processor');
          const chunks = [];
          node.port.onmessage = (event) => chunks.push(new Uint8Array(event.data.pcm));
          source.connect(node);
          await new Promise((resolve) => setTimeout(resolve, seconds * 1000));
          const settings = stream.getAudioTracks()[0].getSettings();
          source.disconnect(); node.disconnect(); stream.getTracks().forEach((track) => track.stop());
          const rate = context.sampleRate;
          await context.close();
          let total = 0; for (const c of chunks) total += c.length;
          const all = new Uint8Array(total); let at = 0; for (const c of chunks) { all.set(c, at); at += c.length; }
          let binary = '';
          for (let i = 0; i < all.length; i += 0x8000) binary += String.fromCharCode.apply(null, all.subarray(i, i + 0x8000));
          return JSON.stringify({ sampleRate: rate, settings, b64: btoa(binary) });
        };
        </script>
        """;

    public sealed record Capture(string Room, string Condition, float[] Audio, string Settings, int ContextRate);

    public static async Task RunAsync(Args args)
    {
        var model = args.Positional.FirstOrDefault() ?? "parakeet-tdt-0.6b-v3-int8";
        var clipCount = args.Int("clips", 20);
        var rooms = (args.Option("rooms") ?? string.Join(',', Rooms.Names)).Split(',', StringSplitOptions.RemoveEmptyEntries);
        var stamp = Log.Stamp();
        var dataDir = Path.Combine(Paths.Data, "browser");
        Directory.CreateDirectory(dataDir);

        var clips = Clips.Load(clipCount);
        var reference = string.Join(' ', clips.Select(x => x.Reference));
        var clean = Rooms.Concatenate(clips.Select(x => asr.Audio.Wav.Read(x.Path)).ToList(), gapSeconds: 1.0, leadSeconds: 1.5, tailSeconds: 1.0);
        Log.Line($"{clips.Count} klip, {clean.Length / 16000.0:0} s lyd, {reference.Split(' ').Length} ord.");

        var port = FreePort();
        using var listener = new HttpListener();
        listener.Prefixes.Add($"http://localhost:{port}/");
        listener.Start();
        _ = ServeAsync(listener);

        using var playwright = await Playwright.CreateAsync();
        using var engine = new Engine(model, args.Int("threads", 2));
        engine.Transcribe(clean[(16000 * 2)..(16000 * 10)]); // koldt kald

        var results = new List<Dictionary<string, object?>>();
        using var csv = new CsvFile(Path.Combine(Paths.Results, $"browser-{model}-{stamp}.csv"),
            "model", "room", "condition", "errors", "words", "wer", "activeDbfs", "floorDbfs", "seconds", "text");

        foreach (var room in rooms)
        {
            var heard = Rooms.Apply(room, clean);
            var wav48 = Path.Combine(dataDir, $"{room}-48k.wav");
            WriteWav(wav48, Rooms.Upsample3(heard), 48000);
            var seconds = heard.Length / 16000.0 + 0.3;

            var captures = new List<Capture> { new(room, "direkte (ingen browser)", heard, "", 16000) };
            if (args.Int("reuse", 0) == 1)
            {
                foreach (var condition in new[] { "browser, støjdæmpning fra", "browser, støjdæmpning til" })
                {
                    captures.Add(new(room, condition, asr.Audio.Wav.Read(CapturePath(dataDir, room, condition)), "(genbrugt optagelse)", 0));
                }
            }
            else
            {
                Log.Line($"{room}: optager {seconds:0} s i to browsere (støjdæmpning fra og til) ...");
                var off = CaptureAsync(playwright, wav48, port, noiseSuppression: false, seconds);
                var on = CaptureAsync(playwright, wav48, port, noiseSuppression: true, seconds);
                var offResult = await off;
                var onResult = await on;
                captures.Add(new(room, "browser, støjdæmpning fra", offResult.Audio, offResult.Settings, offResult.ContextRate));
                captures.Add(new(room, "browser, støjdæmpning til", onResult.Audio, onResult.Settings, onResult.ContextRate));
            }

            foreach (var capture in captures)
            {
                if (args.Int("reuse", 0) != 1) WriteWav(CapturePath(dataDir, room, capture.Condition), capture.Audio, 16000);
                var text = TranscribeLive(engine, capture.Audio);
                var wer = asr.Text.WordErrorRate.Compute(reference, text);
                var (active, floor) = Levels(capture.Audio);
                Log.Line($"{model} {room,-10} {capture.Condition,-28} WER {(double)wer.Errors / wer.ReferenceWords,6:P1} ({wer.Errors}/{wer.ReferenceWords})  tale {active:0.0} dBFS, gulv {floor:0.0} dBFS  {capture.Settings}");
                csv.Row(model, room, capture.Condition, wer.Errors, wer.ReferenceWords, (double)wer.Errors / wer.ReferenceWords, active, floor, capture.Audio.Length / 16000.0, text);
                results.Add(new()
                {
                    ["room"] = room, ["condition"] = capture.Condition, ["errors"] = wer.Errors, ["words"] = wer.ReferenceWords,
                    ["wer"] = Math.Round((double)wer.Errors / wer.ReferenceWords * 100, 2), ["speechDbfs"] = Math.Round(active, 1),
                    ["floorDbfs"] = Math.Round(floor, 1), ["trackSettings"] = capture.Settings, ["contextRate"] = capture.ContextRate
                });
            }
        }

        var path = Path.Combine(Paths.Results, $"browser-{model}-{stamp}.json");
        File.WriteAllText(path, JsonSerializer.Serialize(new { model, clips = clips.Count, results }, Log.Json));
        Log.Line($"Skrevet: {path}");
        listener.Stop();
    }

    private static string CapturePath(string dir, string room, string condition) =>
        Path.Combine(dir, $"{room}-{condition.Replace(", ", "-").Replace(' ', '-').Replace("(", "").Replace(")", "")}.wav");

    private static async Task<Capture> CaptureAsync(IPlaywright playwright, string wav, int port, bool noiseSuppression, double seconds)
    {
        await using var browser = await playwright.Chromium.LaunchAsync(new()
        {
            Channel = "msedge",
            Headless = true,
            Args =
            [
                "--use-fake-ui-for-media-stream",
                "--use-fake-device-for-media-stream",
                $"--use-file-for-fake-audio-capture={wav}",
                "--autoplay-policy=no-user-gesture-required"
            ]
        });
        var page = await browser.NewPageAsync();
        await page.GotoAsync($"http://localhost:{port}/capture.html");
        var json = await page.EvaluateAsync<string>($"window.capture({(noiseSuppression ? "true" : "false")}, true, {seconds.ToString(System.Globalization.CultureInfo.InvariantCulture)})");
        using var doc = JsonDocument.Parse(json);
        var bytes = Convert.FromBase64String(doc.RootElement.GetProperty("b64").GetString()!);
        var audio = new float[bytes.Length / 2];
        for (var i = 0; i < audio.Length; i++) audio[i] = BitConverter.ToInt16(bytes, i * 2) / 32768f;
        return new Capture(string.Empty, string.Empty, audio, doc.RootElement.GetProperty("settings").GetRawText(), doc.RootElement.GetProperty("sampleRate").GetInt32());
    }

    /// <summary>Som under et møde: lyden deles i ytringer (MeetingSegmenter), lydstyrken jævnes ud, og hver ytring skrives ned.</summary>
    public static string TranscribeLive(Engine engine, float[] audio)
    {
        var pcm = Codec.ToPcm(audio);
        var bytes = new byte[pcm.Length * 2];
        Buffer.BlockCopy(pcm, 0, bytes, 0, bytes.Length);
        var segmenter = new MeetingSegmenter();
        var segments = new List<MeetingAudioSegment>();
        for (var offset = 0; offset < bytes.Length; offset += 640)
        {
            segments.AddRange(segmenter.Add(bytes.AsSpan(offset, Math.Min(640, bytes.Length - offset))));
        }

        if (segmenter.Flush() is { } last) segments.Add(last);
        var texts = new List<string>();
        foreach (var segment in segments)
        {
            var samples = new short[segment.Pcm16.Length / 2];
            Buffer.BlockCopy(segment.Pcm16, 0, samples, 0, samples.Length * 2);
            if (engine.Transcribe(Codec.Prepare(samples)).Text is { Length: > 0 } text) texts.Add(text);
        }

        return string.Join(' ', texts);
    }

    /// <summary>Talens niveau (RMS af 20 ms-rammer over -50 dBFS) og støjgulvet (10 %-percentilen af rammerne).</summary>
    private static (double Active, double Floor) Levels(float[] audio)
    {
        var levels = new List<double>();
        for (var offset = 0; offset + 320 <= audio.Length; offset += 320) levels.Add(Rooms.Dbfs(Rooms.Rms(audio, offset, 320)));
        levels.Sort();
        return (Rooms.Dbfs(Rooms.ActiveRms(audio)), levels[(int)(levels.Count * 0.10)]);
    }

    private static async Task ServeAsync(HttpListener listener)
    {
        while (listener.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = await listener.GetContextAsync();
            }
            catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException)
            {
                return;
            }

            var path = context.Request.Url?.AbsolutePath;
            byte[] body;
            string type;
            if (path == "/capture.html")
            {
                body = Encoding.UTF8.GetBytes(Page);
                type = "text/html; charset=utf-8";
            }
            else if (path == "/capture-worklet.js")
            {
                body = await File.ReadAllBytesAsync(Paths.CaptureWorklet);
                type = "text/javascript";
            }
            else
            {
                context.Response.StatusCode = 404;
                context.Response.Close();
                continue;
            }

            context.Response.ContentType = type;
            context.Response.ContentLength64 = body.Length;
            await context.Response.OutputStream.WriteAsync(body);
            context.Response.Close();
        }
    }

    private static int FreePort()
    {
        var listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private static void WriteWav(string path, float[] samples, int sampleRate)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var writer = new BinaryWriter(File.Create(path), Encoding.ASCII);
        var dataBytes = samples.Length * 2;
        writer.Write("RIFF".ToCharArray());
        writer.Write(36 + dataBytes);
        writer.Write("WAVE".ToCharArray());
        writer.Write("fmt ".ToCharArray());
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(sampleRate);
        writer.Write(sampleRate * 2);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write("data".ToCharArray());
        writer.Write(dataBytes);
        foreach (var sample in samples) writer.Write((short)Math.Clamp(Math.Round(sample * 32767.0), -32768, 32767));
    }
}
