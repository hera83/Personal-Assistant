using System.Diagnostics;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using tale.Audio;
using tale.Services;
using tale.Text;

namespace tale.Controllers;

public partial class MeasurementsController
{
    /// <summary>Punkt 2 og 3: dansk tale-til-tekst (WER, svartid, real time factor) pr. model og motor.</summary>
    [HttpPost]
    public async Task<JsonObject> Stt(string set = "fleurs", int count = 40, string? models = null, CancellationToken cancellationToken = default)
    {
        var specs = models?.Split(',') ?? SttModels;
        var clips = store.Load(set).Take(count).ToList();
        var run = results.Start($"stt-{set}");
        run.Note("psBefore", await PsNodeAsync(cancellationToken));
        var summary = new JsonObject();
        foreach (var spec in specs)
        {
            // Opvarmning: første kald måler den kolde indlæsning.
            var warmup = await speechToText.TranscribeAsync(spec, store.ReadClip(set, clips[0]), cancellationToken);
            int errors = 0, words = 0, failed = 0;
            var latencies = new List<double>();
            var rtf = new List<double>();
            foreach (var clip in clips)
            {
                var audio = store.ReadClip(set, clip);
                var r = await speechToText.TranscribeAsync(spec, audio, cancellationToken);
                var wer = WordErrorRate.Compute(clip.Reference, r.Text);
                if (r.Ok)
                {
                    errors += wer.Errors;
                    words += wer.ReferenceWords;
                    latencies.Add(r.Seconds);
                    rtf.Add(r.Seconds / clip.Seconds);
                }
                else
                {
                    failed++;
                }

                run.Row(new()
                {
                    ["model"] = spec,
                    ["clip"] = clip.Id,
                    ["seconds"] = clip.Seconds,
                    ["latencyS"] = r.Seconds,
                    ["wer"] = r.Ok ? wer.Wer : null,
                    ["reference"] = wer.ReferenceNormalized,
                    ["hypothesis"] = wer.HypothesisNormalized,
                    ["raw"] = r.Text,
                    ["error"] = r.Error
                });
            }

            summary[spec] = new JsonObject
            {
                ["coldLoadS"] = Math.Round(warmup.LoadSeconds, 2),
                ["coldWallS"] = Math.Round(warmup.Seconds, 2),
                ["wer"] = words == 0 ? null : Math.Round((double)errors / words, 3),
                ["medianLatencyS"] = Math.Round(Median(latencies), 2),
                ["p90LatencyS"] = Math.Round(Percentile(latencies, 0.9), 2),
                ["meanRtf"] = rtf.Count == 0 ? null : Math.Round(rtf.Average(), 3),
                ["failed"] = failed,
                ["clips"] = clips.Count
            };
            await ollama.UnloadAsync(SpeechToTextParse(spec), cancellationToken);
        }

        run.Note("summary", summary);
        run.Note("psAfter", await PsNodeAsync(cancellationToken));
        return run.Save();
    }

    /// <summary>
    /// Punkt 2 og 9: dansk tale ud. engine=ollama prøver /v1/audio/speech med lfm3-omni. engine=piper bruger Piper-stemmen på CPU.
    /// Forståeligheden måles som rundtur: tale ud -> tale-til-tekst -> WER mod teksten.
    /// </summary>
    [HttpPost]
    public async Task<JsonObject> Tts(string engine = "piper", string? stt = null, string? voice = null, int count = 10, CancellationToken cancellationToken = default)
    {
        stt ??= SttModels[0];
        var run = results.Start($"tts-{engine}");
        run.Note("psBefore", await PsNodeAsync(cancellationToken));
        var folder = paths.Tts(engine);
        int errors = 0, words = 0, failed = 0;
        var synthTimes = new List<double>();
        var rtfs = new List<double>();
        for (var i = 0; i < Math.Min(count, TestDataStore.Sentences.Length); i++)
        {
            var text = TestDataStore.Sentences[i];
            PcmAudio? audio = null;
            double seconds, firstByte;
            string? error = null;
            if (engine == "piper")
            {
                var r = await piper.SynthesizeAsync(text, cancellationToken);
                audio = r.Audio.Samples.Length > 0 ? r.Audio : null;
                seconds = r.Seconds;
                firstByte = r.Seconds;
                error = audio is null ? "Piper lavede ingen lyd (se loggen)." : null;
            }
            else
            {
                var r = await ollama.SpeechAsync(configuration["Models:Speech"]!, text, voice, cancellationToken);
                seconds = r.Seconds;
                firstByte = r.FirstByteSeconds;
                error = r.Error;
                if (r.Ok)
                {
                    audio = WavFile.Read(r.Audio);
                }
            }

            double? wer = null;
            string? heard = null;
            if (audio is not null)
            {
                await System.IO.File.WriteAllBytesAsync(Path.Combine(folder, $"saetning-{i + 1:00}.wav"), audio.ToWav(), cancellationToken);
                var back = await speechToText.TranscribeAsync(stt, audio, cancellationToken);
                var w = WordErrorRate.Compute(text, back.Text);
                wer = w.Wer;
                heard = back.Text;
                errors += w.Errors;
                words += w.ReferenceWords;
                synthTimes.Add(seconds);
                rtfs.Add(seconds / audio.DurationSeconds);
            }
            else
            {
                failed++;
            }

            run.Row(new()
            {
                ["engine"] = engine,
                ["sentence"] = i + 1,
                ["synthS"] = seconds,
                ["firstByteS"] = firstByte,
                ["audioS"] = audio?.DurationSeconds,
                ["sampleRate"] = audio?.SampleRate,
                ["rtf"] = audio is null ? null : seconds / audio.DurationSeconds,
                ["roundtripWer"] = wer,
                ["text"] = text,
                ["heard"] = heard,
                ["error"] = error
            });
        }

        run.Note("summary", new JsonObject
        {
            ["engine"] = engine,
            ["roundtripStt"] = stt,
            ["roundtripWer"] = words == 0 ? null : Math.Round((double)errors / words, 3),
            ["medianSynthS"] = Math.Round(Median(synthTimes), 3),
            ["maxSynthS"] = synthTimes.Count == 0 ? 0 : Math.Round(synthTimes.Max(), 3),
            ["meanRtf"] = rtfs.Count == 0 ? null : Math.Round(rtfs.Average(), 3),
            ["failed"] = failed
        });
        await ollama.UnloadAsync(SpeechToTextParse(stt), cancellationToken);
        if (engine != "piper") await ollama.UnloadAsync(configuration["Models:Speech"]!, cancellationToken);
        run.Note("psAfter", await PsNodeAsync(cancellationToken));
        return run.Save();
    }

    /// <summary>
    /// Punkt 7: aktiveringsnavnet i mødetilstand. Hver ytring transskriberes for sig (som efter VAD), og navnet søges i starten af hver sætning.
    /// FLEURS-klippene tæller med som tale uden navnet, så antallet af falske aktiveringer kan regnes pr. 30 minutter.
    /// </summary>
    [HttpPost]
    public async Task<JsonObject> WakeWord(string? stt = null, CancellationToken cancellationToken = default)
    {
        stt ??= SttModels[0];
        var run = results.Start("wakeword");
        run.Note("psBefore", await PsNodeAsync(cancellationToken));
        int called = 0, found = 0, falseStrict = 0, falseLoose = 0, missedLoose = 0;
        double otherSeconds = 0;
        var meeting = store.Load("meeting").Select(c => (Set: "meeting", Clip: c));
        var fleurs = store.Load("fleurs").Select(c => (Set: "fleurs", Clip: c with { Kind = "andet" }));
        foreach (var (set, clip) in meeting.Concat(fleurs))
        {
            var r = await speechToText.TranscribeAsync(stt, store.ReadClip(set, clip), cancellationToken);
            var strict = Activates(r.Text, loose: false);
            var loose = Activates(r.Text, loose: true);
            if (clip.Kind == "kald")
            {
                called++;
                if (strict) found++;
                if (!loose) missedLoose++;
            }
            else
            {
                otherSeconds += clip.Seconds;
                if (strict) falseStrict++;
                if (loose) falseLoose++;
            }

            run.Row(new() { ["set"] = set, ["clip"] = clip.Id, ["kind"] = clip.Kind, ["strict"] = strict, ["loose"] = loose, ["heard"] = r.Text, ["reference"] = clip.Reference });
        }

        run.Note("summary", new JsonObject
        {
            ["stt"] = stt,
            ["called"] = called,
            ["foundStrict"] = found,
            ["foundRateStrict"] = called == 0 ? null : Math.Round((double)found / called, 3),
            ["foundRateLoose"] = called == 0 ? null : Math.Round((double)(called - missedLoose) / called, 3),
            ["otherSpeechMinutes"] = Math.Round(otherSeconds / 60, 1),
            ["falseActivationsStrict"] = falseStrict,
            ["falseActivationsLoose"] = falseLoose,
            ["falsePer30MinStrict"] = otherSeconds == 0 ? null : Math.Round(falseStrict / (otherSeconds / 1800), 2),
            ["falsePer30MinLoose"] = otherSeconds == 0 ? null : Math.Round(falseLoose / (otherSeconds / 1800), 2)
        });
        await ollama.UnloadAsync(SpeechToTextParse(stt), cancellationToken);
        run.Note("psAfter", await PsNodeAsync(cancellationToken));
        return run.Save();
    }

    /// <summary>Navnet kalder assistenten, når det står i en sætnings første tre ord (fx "Mette, …", "Hej Mette …", "Okay Mette …").</summary>
    private static bool Activates(string transcript, bool loose)
    {
        var name = TestDataStore.AssistantName.ToLowerInvariant();
        foreach (var sentence in Regex.Split(transcript.ToLowerInvariant(), @"[.!?]+"))
        {
            var words = Regex.Split(sentence, @"[^\p{L}]+").Where(w => w.Length > 0).Take(3);
            foreach (var w in words)
            {
                if (w == name) return true;
                if (loose && (w == name + "s" || Levenshtein(w, name) == 1)) return true;
            }
        }

        return false;
    }

    private static int Levenshtein(string a, string b)
    {
        var d = new int[a.Length + 1, b.Length + 1];
        for (var i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (var j = 0; j <= b.Length; j++) d[0, j] = j;
        for (var i = 1; i <= a.Length; i++)
        for (var j = 1; j <= b.Length; j++)
            d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
        return d[a.Length, b.Length];
    }

    /// <summary>Hvor lange klip kan tale-til-tekst tage? Sætter FLEURS-klip sammen til 10-60 sekunder og måler WER og svartid.</summary>
    [HttpPost]
    public async Task<JsonObject> ClipLength(string? stt = null, string lengths = "10,20,30,45,60", CancellationToken cancellationToken = default)
    {
        stt ??= SttModels[0];
        var run = results.Start("cliplength");
        run.Note("psBefore", await PsNodeAsync(cancellationToken));
        var clips = store.Load("fleurs");
        foreach (var target in lengths.Split(',').Select(double.Parse))
        {
            var parts = new List<PcmAudio>();
            var refs = new List<string>();
            var seconds = 0.0;
            foreach (var clip in clips)
            {
                if (seconds >= target - 2) break;
                parts.Add(store.ReadClip("fleurs", clip));
                parts.Add(PcmAudio.Silence(0.4));
                refs.Add(clip.Reference);
                seconds += clip.Seconds + 0.4;
            }

            var audio = PcmAudio.Concat(parts);
            var r = await speechToText.TranscribeAsync(stt, audio, cancellationToken);
            var wer = WordErrorRate.Compute(string.Join(' ', refs), r.Text);
            run.Row(new()
            {
                ["stt"] = stt,
                ["audioS"] = audio.DurationSeconds,
                ["latencyS"] = r.Seconds,
                ["wer"] = wer.Wer,
                ["referenceWords"] = wer.ReferenceWords,
                ["hypothesisWords"] = wer.HypothesisNormalized.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length,
                ["error"] = r.Error
            });
        }

        await ollama.UnloadAsync(SpeechToTextParse(stt), cancellationToken);
        run.Note("psAfter", await PsNodeAsync(cancellationToken));
        return run.Save();
    }

    /// <summary>
    /// Punkt 11: lydformat til mødeoptagelser. Opus i Ogg ved flere bitrater: størrelse pr. time og WER efter afkodning,
    /// og om tale-til-tekst kan tage Ogg/Opus eller WebM/Opus fra browseren direkte.
    /// </summary>
    [HttpPost]
    public async Task<JsonObject> AudioFormat(string? stt = null, int count = 12, CancellationToken cancellationToken = default)
    {
        stt ??= SttModels[0];
        var run = results.Start("audioformat");
        run.Note("psBefore", await PsNodeAsync(cancellationToken));
        var clips = store.Load("fleurs").Take(count).ToList();
        var totalSeconds = clips.Sum(c => c.Seconds);
        var summary = new JsonObject { ["wavMbPerHour"] = Math.Round(16000 * 2 * 3600 / 1e6, 1) };
        foreach (var bitrate in new[] { 0, 12000, 16000, 24000, 32000 })
        {
            long bytes = 0;
            int errors = 0, words = 0;
            foreach (var clip in clips)
            {
                var original = store.ReadClip("fleurs", clip);
                var audio = original;
                if (bitrate > 0)
                {
                    var ogg = OpusCodec.EncodeOgg(original, bitrate);
                    bytes += ogg.Length;
                    audio = OpusCodec.DecodeOgg(ogg);
                }
                else
                {
                    bytes += original.ToWav().Length;
                }

                var r = await speechToText.TranscribeAsync(stt, audio, cancellationToken);
                var w = WordErrorRate.Compute(clip.Reference, r.Text);
                errors += w.Errors;
                words += w.ReferenceWords;
            }

            var label = bitrate == 0 ? "wav" : $"opus{bitrate / 1000}k";
            summary[label] = new JsonObject
            {
                ["mbPerHour"] = Math.Round(bytes / totalSeconds * 3600 / 1e6, 1),
                ["wer"] = words == 0 ? null : Math.Round((double)errors / words, 3)
            };
            run.Row(new() { ["format"] = label, ["bytes"] = bytes, ["audioS"] = totalSeconds, ["mbPerHour"] = bytes / totalSeconds * 3600 / 1e6, ["wer"] = words == 0 ? null : (double)errors / words });
        }

        // Kan modellerne tage Ogg/Opus direkte?
        var first = store.ReadClip("fleurs", clips[0]);
        var oggBytes = OpusCodec.EncodeOgg(first, 24000);
        var (model, _) = SpeechToText.Parse(stt);
        var direct = new JsonObject();
        var viaChat = await speechToText.TranscribeAsync(model + "|chat", oggBytes, cancellationToken);
        direct["ogg-chat-" + model] = viaChat.Ok ? WordErrorRate.Compute(clips[0].Reference, viaChat.Text).Wer : viaChat.Error;
        var viaTranscriptions = await ollama.TranscribeAsync(oggBytes, "clip.ogg", "audio/ogg", "lfm3-omni:2b", cancellationToken);
        direct["ogg-transcriptions-lfm3-omni"] = viaTranscriptions.Ok ? WordErrorRate.Compute(clips[0].Reference, viaTranscriptions.Text).Wer : viaTranscriptions.Error;
        foreach (var webm in Directory.GetFiles(paths.Browser, "*.webm").Take(1))
        {
            var bytes = await System.IO.File.ReadAllBytesAsync(webm, cancellationToken);
            var w1 = await speechToText.TranscribeAsync(model + "|chat", bytes, cancellationToken);
            direct["webm-chat-" + model] = w1.Ok ? w1.Text : w1.Error;
            var w2 = await ollama.TranscribeAsync(bytes, "clip.webm", "audio/webm", "lfm3-omni:2b", cancellationToken);
            direct["webm-transcriptions-lfm3-omni"] = w2.Ok ? w2.Text : w2.Error;
            direct["webmMbPerHour"] = Math.Round(new FileInfo(webm).Length / 1e6 / 30 * 60, 1);
        }

        summary["direct"] = direct;
        run.Note("summary", summary);
        await ollama.UnloadAsync(model, cancellationToken);
        await ollama.UnloadAsync("lfm3-omni:2b", cancellationToken);
        run.Note("psAfter", await PsNodeAsync(cancellationToken));
        return run.Save();
    }

    /// <summary>
    /// Punkt 8 (lang optagelse): løbende transskription af ytringer i den angivne tid (FLEURS-klip efter hinanden, som efter VAD).
    /// Måler fejl, svartid i starten og slutningen og spikets hukommelsesforbrug.
    /// </summary>
    [HttpPost]
    public async Task<JsonObject> LongRecording(int minutes = 60, string? stt = null, CancellationToken cancellationToken = default)
    {
        stt ??= SttModels[0];
        var run = results.Start("longrecording");
        run.Note("psBefore", await PsNodeAsync(cancellationToken));
        var clips = store.Load("fleurs");
        var audioSeconds = 0.0;
        var failures = 0;
        var latencies = new List<double>();
        var process = Process.GetCurrentProcess();
        var startMemory = GC.GetTotalMemory(true);
        process.Refresh();
        var startWorkingSet = process.WorkingSet64;
        var sw = Stopwatch.StartNew();
        var i = 0;
        while (audioSeconds < minutes * 60)
        {
            var clip = clips[i % clips.Count];
            var r = await speechToText.TranscribeAsync(stt, store.ReadClip("fleurs", clip), cancellationToken);
            audioSeconds += clip.Seconds;
            if (r.Ok) latencies.Add(r.Seconds); else failures++;
            if (i % 20 == 0)
            {
                process.Refresh();
                run.Row(new()
                {
                    ["utterance"] = i,
                    ["audioMinutes"] = audioSeconds / 60,
                    ["latencyS"] = r.Seconds,
                    ["managedMb"] = GC.GetTotalMemory(false) / 1e6,
                    ["workingSetMb"] = process.WorkingSet64 / 1e6,
                    ["failures"] = failures,
                    ["error"] = r.Error
                });
            }

            i++;
        }

        sw.Stop();
        process.Refresh();
        run.Note("summary", new JsonObject
        {
            ["stt"] = stt,
            ["utterances"] = i,
            ["audioMinutes"] = Math.Round(audioSeconds / 60, 1),
            ["wallMinutes"] = Math.Round(sw.Elapsed.TotalMinutes, 1),
            ["failures"] = failures,
            ["medianLatencyFirst50S"] = Math.Round(Median(latencies.Take(50)), 2),
            ["medianLatencyLast50S"] = Math.Round(Median(latencies.TakeLast(50)), 2),
            ["managedMbStart"] = Math.Round(startMemory / 1e6, 1),
            ["managedMbEnd"] = Math.Round(GC.GetTotalMemory(true) / 1e6, 1),
            ["workingSetMbStart"] = Math.Round(startWorkingSet / 1e6, 1),
            ["workingSetMbEnd"] = Math.Round(process.WorkingSet64 / 1e6, 1)
        });
        await ollama.UnloadAsync(SpeechToTextParse(stt), cancellationToken);
        run.Note("psAfter", await PsNodeAsync(cancellationToken));
        return run.Save();
    }

    private static string SpeechToTextParse(string spec) => Services.SpeechToText.Parse(spec).Model;
}
