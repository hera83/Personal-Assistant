using System.Formats.Tar;
using System.IO.Compression;
using System.Text.Json;
using tale.Audio;

namespace tale.Services;

public sealed record Clip(string Id, string File, string Reference, double Seconds, string Kind = "");

/// <summary>Testdata: FLEURS (rigtig dansk tale, CC-BY 4.0), faste sætninger og et syntetisk møde med Windows' danske stemme.</summary>
public sealed class TestDataStore(DataPaths paths, IHttpClientFactory httpClientFactory, IConfiguration configuration, WindowsTts windowsTts)
{
    /// <summary>10 faste sætninger med æ, ø, å, tal, datoer, klokkeslæt og navne (tale ud og rundtur).</summary>
    public static readonly string[] Sentences =
    [
        "Hej, jeg er din personlige assistent. Hvad kan jeg hjælpe dig med i dag?",
        "Mødet med Søren er flyttet til torsdag den 3. december klokken 14.30.",
        "Husk at købe rødgrød med fløde, æbler og to liter mælk på vej hjem.",
        "Regningen på 1.249 kroner skal betales senest den 15. januar 2027.",
        "Jeg har sat en påmindelse om tandlægen fredag klokken halv ti.",
        "Det bliver overskyet med byger og omkring otte grader i Århus i morgen.",
        "Skal jeg sende referatet fra mødet til Birgitte og Jørgen?",
        "Projektet Grøn Omstilling har tre åbne opgaver og én leverance i næste uge.",
        "Klokken er kvart over syv, og du har ingen aftaler resten af aftenen.",
        "Undskyld, jeg forstod ikke helt. Vil du gentage spørgsmålet?"
    ];

    /// <summary>Navnet, assistenten har i mødetesten. Det er kun et eksempel; hver bruger vælger selv navnet.</summary>
    public const string AssistantName = "Mette";

    /// <summary>
    /// Syntetisk møde: "kald" (navnet bruges til at kalde assistenten), "omtale" (navnet nævnes uden at kalde),
    /// "ligner" (ord, der lyder som navnet) og "andet".
    /// </summary>
    public static readonly (string Kind, string Text)[] Meeting =
    [
        ("andet", "Godt, så starter vi mødet. Første punkt er budgettet for næste kvartal."),
        ("kald", "Mette, kan du notere, at budgettet skal godkendes inden fredag?"),
        ("andet", "Jeg synes, vi skal bruge lidt flere penge på markedsføring."),
        ("ligner", "Vi skal mætte markedet, før konkurrenterne kommer ind."),
        ("andet", "Det er jeg enig i, men vi har ikke folk nok lige nu."),
        ("kald", "Mette, hvornår er vores næste møde med leverandøren?"),
        ("omtale", "Det var faktisk Mettes idé at flytte lanceringen."),
        ("andet", "Kan vi tage salgstallene fra sidste måned?"),
        ("ligner", "Jeg er helt mæt efter den frokost."),
        ("kald", "Hej Mette, lav en opgave til Søren om at ringe til kunden."),
        ("andet", "Kunden har ventet på et svar siden mandag."),
        ("omtale", "Jeg sendte tallene til Mette i går."),
        ("andet", "Næste punkt er rekruttering af to nye udviklere."),
        ("kald", "Mette, hvad står der i referatet fra sidste uge om rekruttering?"),
        ("ligner", "Den metode har vi brugt før, og den virker fint."),
        ("andet", "Vi skal have stillingsopslaget ud inden jul."),
        ("kald", "Mette, sæt en påmindelse til mig om stillingsopslaget på mandag."),
        ("andet", "Er der andet, vi skal nå i dag?"),
        ("ligner", "Hun hedder Merete og starter i januar."),
        ("kald", "Okay Mette, opsummer de beslutninger, vi har truffet."),
        ("andet", "Så siger vi tak for i dag."),
        ("kald", "Mette, stop optagelsen.")
    ];

    public List<Clip> Load(string set)
    {
        var manifest = Path.Combine(paths.Clips(set), "manifest.json");
        return File.Exists(manifest) ? JsonSerializer.Deserialize<List<Clip>>(File.ReadAllText(manifest))! : [];
    }

    public PcmAudio ReadClip(string set, Clip clip) => WavFile.Read(File.ReadAllBytes(Path.Combine(paths.Clips(set), clip.File)));

    private void Save(string set, List<Clip> clips) =>
        File.WriteAllText(Path.Combine(paths.Clips(set), "manifest.json"), JsonSerializer.Serialize(clips, new JsonSerializerOptions { WriteIndented = true }));

    /// <summary>Henter de første klip fra FLEURS da_dk test (streamer tar.gz-arkivet og stopper, når der er nok).</summary>
    public async Task<List<Clip>> DownloadFleursAsync(int count, CancellationToken ct)
    {
        var http = httpClientFactory.CreateClient();
        http.Timeout = TimeSpan.FromMinutes(30);
        var tsv = await http.GetStringAsync(configuration["Fleurs:TsvUrl"], ct);
        var references = new Dictionary<string, (string Id, string Raw, int Samples)>();
        foreach (var line in tsv.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var c = line.Split('\t');
            if (c.Length >= 6) references[c[1]] = (c[0], c[2], int.Parse(c[5]));
        }

        var folder = paths.Clips("fleurs");
        var clips = new List<Clip>();
        var usedSentences = new HashSet<string>();
        using var response = await http.GetAsync(configuration["Fleurs:AudioUrl"], HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        await using var gzip = new GZipStream(await response.Content.ReadAsStreamAsync(ct), CompressionMode.Decompress);
        using var tar = new TarReader(gzip);
        while (clips.Count < count && await tar.GetNextEntryAsync(copyData: false, ct) is { } entry)
        {
            var name = Path.GetFileName(entry.Name);
            if (entry.DataStream is null || !references.TryGetValue(name, out var reference) || !usedSentences.Add(reference.Id))
            {
                continue;
            }

            using var ms = new MemoryStream();
            await entry.DataStream.CopyToAsync(ms, ct);
            var audio = WavFile.Read(ms.ToArray()).To16k();
            await File.WriteAllBytesAsync(Path.Combine(folder, name), audio.ToWav(), ct);
            clips.Add(new Clip(reference.Id, name, reference.Raw, audio.DurationSeconds, "fleurs"));
        }

        Save("fleurs", clips);
        return clips;
    }

    /// <summary>Laver de faste sætninger og mødet med Windows' danske stemme (Helle). Syntetisk tale, ingen persondata.</summary>
    public async Task<(List<Clip> Sentences, List<Clip> Meeting)> SynthesizeHelleAsync(CancellationToken ct)
    {
        var sentenceClips = new List<Clip>();
        for (var i = 0; i < Sentences.Length; i++)
        {
            var audio = (await windowsTts.SynthesizeAsync(Sentences[i])).To16k();
            var file = $"saetning-{i + 1:00}.wav";
            await File.WriteAllBytesAsync(Path.Combine(paths.Clips("helle"), file), audio.ToWav(), ct);
            sentenceClips.Add(new Clip($"s{i + 1:00}", file, Sentences[i], audio.DurationSeconds, "helle"));
        }

        Save("helle", sentenceClips);

        var meetingClips = new List<Clip>();
        for (var i = 0; i < Meeting.Length; i++)
        {
            var audio = (await windowsTts.SynthesizeAsync(Meeting[i].Text)).To16k();
            var file = $"moede-{i + 1:00}.wav";
            await File.WriteAllBytesAsync(Path.Combine(paths.Clips("meeting"), file), audio.ToWav(), ct);
            meetingClips.Add(new Clip($"m{i + 1:00}", file, Meeting[i].Text, audio.DurationSeconds, Meeting[i].Kind));
        }

        Save("meeting", meetingClips);
        return (sentenceClips, meetingClips);
    }
}
