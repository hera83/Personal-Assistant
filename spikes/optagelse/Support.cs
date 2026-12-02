using System.Globalization;
using System.Text;
using System.Text.Json;

namespace optagelse;

/// <summary>Stier. Modellerne, Silero VAD og testklippene ligger i de to andre spikes og bruges derfra uden at blive ændret.</summary>
public static class Paths
{
    public static string Root { get; } = FindRoot();

    public static string Results => Path.Combine(Root, "results");

    /// <summary>Mellemresultater (lydfiler fra målingerne). Ignoreres af git (punktum-mappe).</summary>
    public static string Data => Path.Combine(Root, ".data");

    public static string Models => Path.GetFullPath(Path.Combine(Root, "..", "asr", ".data", "models"));

    public static string SileroVad => Path.GetFullPath(Path.Combine(Root, "..", "asr", ".data", "downloads", "silero_vad.onnx"));

    public static string Clips => Path.GetFullPath(Path.Combine(Root, "..", "tale", ".data", "clips"));

    /// <summary>Den rigtige AudioWorklet fra web, så browser-målingen bruger det samme filter og den samme nedsampling som appen.</summary>
    public static string CaptureWorklet => Path.GetFullPath(Path.Combine(Root, "..", "..", "web", "wwwroot", "js", "capture-worklet.js"));

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "optagelse.csproj"))) return dir.FullName;
            dir = dir.Parent;
        }

        return Directory.GetCurrentDirectory();
    }
}

public sealed class Args(string[] args)
{
    public string Command => args.Length > 0 ? args[0] : string.Empty;

    public List<string> Positional
    {
        get
        {
            var result = new List<string>();
            for (var i = 1; i < args.Length; i++)
            {
                if (args[i].StartsWith("--"))
                {
                    i++;
                    continue;
                }

                result.Add(args[i]);
            }

            return result;
        }
    }

    public string? Option(string name)
    {
        var index = Array.IndexOf(args, "--" + name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }

    public int Int(string name, int fallback) => int.TryParse(Option(name), out var v) ? v : fallback;
}

public sealed record Clip(string Id, string File, string Reference, double Seconds)
{
    public string Path => System.IO.Path.Combine(Paths.Clips, "fleurs", File);
}

public static class Clips
{
    /// <summary>De første klip fra FLEURS i manifest-rækkefølge (de samme som i tale- og asr-spiket).</summary>
    public static List<Clip> Load(int limit) => Range(0, limit);

    /// <summary>Klip fra FLEURS: <paramref name="skip"/> springes over, og så tages <paramref name="count"/> (klip 41-60 er aldrig brugt til at tune, step 32).</summary>
    public static List<Clip> Range(int skip, int count)
    {
        var path = System.IO.Path.Combine(Paths.Clips, "fleurs", "manifest.json");
        using var doc = JsonDocument.Parse(System.IO.File.ReadAllText(path, Encoding.UTF8));
        return doc.RootElement.EnumerateArray()
            .Select(x => new Clip(x.GetProperty("Id").GetString()!, x.GetProperty("File").GetString()!,
                x.GetProperty("Reference").GetString()!, x.GetProperty("Seconds").GetDouble()))
            .Skip(skip)
            .Take(count)
            .ToList();
    }
}

/// <summary>CSV med semikolon og punktum som decimaltegn, som de andre spikes.</summary>
public sealed class CsvFile : IDisposable
{
    private readonly StreamWriter writer;

    public CsvFile(string path, params string[] columns)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        writer = new StreamWriter(path, false, new UTF8Encoding(true));
        writer.WriteLine(string.Join(';', columns));
    }

    public void Row(params object?[] values)
    {
        writer.WriteLine(string.Join(';', values.Select(Format)));
        writer.Flush();
    }

    private static string Format(object? value) => value switch
    {
        null => string.Empty,
        double d => d.ToString("0.####", CultureInfo.InvariantCulture),
        float f => f.ToString("0.####", CultureInfo.InvariantCulture),
        string s => "\"" + s.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ") + "\"",
        _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty
    };

    public void Dispose() => writer.Dispose();
}

public static class Log
{
    public static void Line(string text) => Console.WriteLine($"{DateTime.Now:HH:mm:ss} {text}");

    public static string Stamp() => DateTime.Now.ToString("yyyyMMdd-HHmmss");

    public static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
}
