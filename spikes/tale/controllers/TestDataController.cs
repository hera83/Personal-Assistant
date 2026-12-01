using Microsoft.AspNetCore.Mvc;
using tale.Services;

namespace tale.Controllers;

/// <summary>Henter og laver testdata i .data/. Kør Fleurs, Helle og Piper én gang, før målingerne.</summary>
[ApiController]
[Route("[controller]/[action]")]
public class TestDataController(TestDataStore store, PiperTts piper) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Fleurs(int count = 60, CancellationToken cancellationToken = default)
    {
        var clips = await store.DownloadFleursAsync(count, cancellationToken);
        return Ok(new { clips = clips.Count, seconds = Math.Round(clips.Sum(x => x.Seconds), 1) });
    }

    [HttpPost]
    public async Task<IActionResult> Helle(CancellationToken cancellationToken)
    {
        var (sentences, meeting) = await store.SynthesizeHelleAsync(cancellationToken);
        return Ok(new { sentences = sentences.Count, meeting = meeting.Count, meetingSeconds = Math.Round(meeting.Sum(x => x.Seconds), 1) });
    }

    [HttpPost]
    public async Task<IActionResult> Piper(CancellationToken cancellationToken)
    {
        await piper.EnsureModelAsync(cancellationToken);
        return Ok(new { folder = piper.ModelFolder });
    }

    [HttpGet]
    public IActionResult Summary() => Ok(new[] { "fleurs", "helle", "meeting" }.ToDictionary(x => x, x =>
    {
        var clips = store.Load(x);
        return new { clips = clips.Count, seconds = Math.Round(clips.Sum(c => c.Seconds), 1) };
    }));
}
