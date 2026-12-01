using tale.Audio;
using Windows.Media.SpeechSynthesis;

namespace tale.Services;

/// <summary>Windows' danske OneCore-stemme (Microsoft Helle). Bruges kun til at lave syntetiske testklip med kendt tekst.</summary>
public sealed class WindowsTts
{
    public async Task<PcmAudio> SynthesizeAsync(string text)
    {
        using var synthesizer = new SpeechSynthesizer();
        synthesizer.Voice = SpeechSynthesizer.AllVoices.FirstOrDefault(v => v.Language == "da-DK")
            ?? throw new InvalidOperationException("Windows har ingen dansk stemme (da-DK).");
        using var stream = await synthesizer.SynthesizeTextToStreamAsync(text);
        await using var input = stream.AsStreamForRead();
        using var buffer = new MemoryStream();
        await input.CopyToAsync(buffer);
        return WavFile.Read(buffer.ToArray());
    }
}
