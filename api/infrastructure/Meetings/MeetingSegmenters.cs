using api.Services.SherpaAsr;

namespace api.Infrastructure.Meetings;

/// <summary>
/// Laver den opdeling i ytringer, et møde bruger (singleton, step 33): Silero VAD (SileroMeetingSegmenter), når modelfilen er hentet, ellers
/// den gamle opdeling efter lydniveau (MeetingSegmenter). Både optagelsen under mødet (MeetingRecordings) og Transskribér igen
/// (MeetingReportManager) henter opdeleren her, så de to veje altid bruger den samme. Filen silero_vad.onnx hentes sammen med den første
/// indbyggede tale til tekst-model (SherpaAsrModelStore.VadPath), så en server, der kun bruger en ekstern model til tale ind, bruger
/// den gamle opdeling. Meetings:Segmenter = Energy slår Silero fra (nødbremse i drift). Filen tjekkes hver gang, så en model, der hentes
/// mens api kører, bruges af de næste optagelser.
/// </summary>
public sealed class MeetingSegmenters(SherpaAsrModelStore models, IConfiguration configuration, ILogger<MeetingSegmenters> logger)
{
    public const string EnergyMode = "Energy";

    private int _warned;

    /// <summary>true, når næste opdeler bliver Silero (til log og tests).</summary>
    public bool UsesSilero => !string.Equals(configuration["Meetings:Segmenter"], EnergyMode, StringComparison.OrdinalIgnoreCase) && File.Exists(models.VadPath);

    public IMeetingSegmenter Create()
    {
        if (string.Equals(configuration["Meetings:Segmenter"], EnergyMode, StringComparison.OrdinalIgnoreCase))
        {
            return new MeetingSegmenter();
        }

        if (!File.Exists(models.VadPath))
        {
            Warn("silero_vad.onnx is not downloaded (it comes with the first built-in speech recognition model), so meetings are split into utterances by sound level, which finds less speech in noise");
            return new MeetingSegmenter();
        }

        try
        {
            return new SileroMeetingSegmenter(models.VadPath);
        }
        catch (Exception ex)
        {
            Warn($"silero_vad.onnx could not be loaded ({ex.Message}), so meetings are split into utterances by sound level, which finds less speech in noise");
            return new MeetingSegmenter();
        }
    }

    // Én advarsel pr. kørsel er nok: hver optagelse og hver Transskribér igen ville ellers give en ny.
    private void Warn(string message)
    {
        if (Interlocked.Exchange(ref _warned, 1) == 0)
        {
            logger.LogWarning("{Message}", message);
        }
    }
}
