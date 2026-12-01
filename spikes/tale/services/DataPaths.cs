namespace tale.Services;

/// <summary>
/// .data/ (gitignored): lydklip, modeller og browserens optagelser. Indeholder datasæt med egne licenser og evt. brugerens stemme.
/// results/ (i git): målingerne som CSV og JSON, så de kan sammenlignes, når spiket køres igen.
/// </summary>
public sealed class DataPaths(IWebHostEnvironment environment)
{
    public string Data => Ensure(Path.Combine(environment.ContentRootPath, ".data"));
    public string Clips(string set) => Ensure(Path.Combine(Data, "clips", set));
    public string Models => Ensure(Path.Combine(Data, "models"));
    public string Tts(string engine) => Ensure(Path.Combine(Data, "tts", engine));
    public string Browser => Ensure(Path.Combine(Data, "browser"));
    public string Results => Ensure(Path.Combine(environment.ContentRootPath, "results"));

    private static string Ensure(string path)
    {
        Directory.CreateDirectory(path);
        return path;
    }
}
