using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc;
using tale.Services;

namespace tale.Controllers;

/// <summary>Modtager testsidens målinger og optagelser (punkt 6 og 11).</summary>
[ApiController]
[Route("[controller]/[action]")]
public class BrowserController(DataPaths paths, ResultWriter results, TestDataStore store) : ControllerBase
{
    /// <summary>
    /// Lydfilen til det automatiske forløb (falsk mikrofon i headless Edge): 1 s stilhed, ytring A, 6 s stilhed (svaret afspilles),
    /// ytring B (afbryder svaret) og 10 s stilhed (svaret på B afspilles færdigt).
    /// </summary>
    [HttpPost]
    public IActionResult Scenario()
    {
        var clips = store.Load("fleurs").Where(c => c.Seconds is > 5 and < 10).Take(2).ToList();
        var audio = Audio.PcmAudio.Concat([
            Audio.PcmAudio.Silence(1), store.ReadClip("fleurs", clips[0]), Audio.PcmAudio.Silence(6),
            store.ReadClip("fleurs", clips[1]), Audio.PcmAudio.Silence(10)]);
        var file = Path.Combine(paths.Browser, "scenario.wav");
        System.IO.File.WriteAllBytes(file, audio.ToWav());
        return Ok(new { file, seconds = audio.DurationSeconds, a = clips[0].Reference, b = clips[1].Reference });
    }

    [HttpPost]
    public IActionResult Result([FromBody] JsonObject body)
    {
        var run = results.Start("browser");
        foreach (var (key, value) in body)
        {
            run.Note(key, value);
        }

        return Ok(run.Save());
    }

    [HttpPost]
    [RequestSizeLimit(200_000_000)]
    public async Task<IActionResult> Recording(IFormFile file, CancellationToken cancellationToken)
    {
        var name = $"optagelse-{DateTime.Now:yyyyMMdd-HHmmss}.webm";
        await using var stream = System.IO.File.Create(Path.Combine(paths.Browser, name));
        await file.CopyToAsync(stream, cancellationToken);
        return Ok(new { name, bytes = file.Length });
    }
}
