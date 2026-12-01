using System.Globalization;
using System.Text;
using System.Text.Json;

namespace asr;

/// <summary>Stier og argumenter.</summary>
public static class Paths
{
    /// <summary>Spikets rod (mappen med asr.csproj). Findes ud fra programmets mappe, så det virker uanset arbejdsmappe.</summary>
    public static string Root { get; } = FindRoot();

    public static string Models => Path.Combine(Root, ".data", "models");
    public static string Downloads => Path.Combine(Root, ".data", "downloads");
    public static string NoiseDir => Path.Combine(Root, ".data", "noise");
    public static string Results => Path.Combine(Root, "results");

    /// <summary>Testklippene fra tale-spiket (gitignored dér).</summary>
    public static string Clips => Path.GetFullPath(Path.Combine(Root, "..", "tale", ".data", "clips"));

    public static string TaleResults => Path.GetFullPath(Path.Combine(Root, "..", "tale", "results"));

    public static string SileroVad => Path.Combine(Downloads, "silero_vad.onnx");

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "asr.csproj"))) return dir.FullName;
            dir = dir.Parent;
        }

        return Directory.GetCurrentDirectory();
    }
}

public sealed class Args(string[] args)
{
    public string Command => args.Length > 0 ? args[0] : string.Empty;

    /// <summary>Flag uden værdi. Alle andre valg (--threads 2) har en værdi, som ikke er et positionelt argument.</summary>
    private static readonly string[] Flags = ["--lid", "--persegment", "--skipnoise"];

    public List<string> Positional
    {
        get
        {
            var result = new List<string>();
            for (var i = 1; i < args.Length; i++)
            {
                if (args[i].StartsWith("--"))
                {
                    if (!Flags.Contains(args[i])) i++;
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

    public bool Flag(string name) => args.Contains("--" + name);
}

public sealed record Clip(string Id, string File, string Reference, double Seconds, string Set)
{
    public string Path => System.IO.Path.Combine(Paths.Clips, Set, File);
}

public static class Clips
{
    /// <summary>Henter klippene i manifest-rækkefølge. Til FLEURS er de første 40 de samme som i tale-spiket.</summary>
    public static List<Clip> Load(string set, int limit = int.MaxValue)
    {
        var path = System.IO.Path.Combine(Paths.Clips, set, "manifest.json");
        using var doc = JsonDocument.Parse(System.IO.File.ReadAllText(path, Encoding.UTF8));
        return doc.RootElement.EnumerateArray()
            .Select(x => new Clip(
                x.GetProperty("Id").GetString()!,
                x.GetProperty("File").GetString()!,
                x.GetProperty("Reference").GetString()!,
                x.GetProperty("Seconds").GetDouble(),
                set))
            .Take(limit)
            .ToList();
    }

    /// <summary>Samme antal klip som baseline: 40 fra FLEURS og alle 10 sætninger.</summary>
    public static int BaselineCount(string set) => set == "fleurs" ? 40 : int.MaxValue;
}

public static class Stats
{
    public static double Median(IReadOnlyList<double> values) => Percentile(values, 0.5);

    /// <summary>Percentil med lineær interpolation.</summary>
    public static double Percentile(IReadOnlyList<double> values, double p)
    {
        if (values.Count == 0) return double.NaN;
        var sorted = values.OrderBy(x => x).ToList();
        var position = p * (sorted.Count - 1);
        var lower = (int)Math.Floor(position);
        var upper = (int)Math.Ceiling(position);
        return sorted[lower] + (sorted[upper] - sorted[lower]) * (position - lower);
    }
}

/// <summary>CSV med semikolon og punktum som decimaltegn, som tale-spiket.</summary>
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
