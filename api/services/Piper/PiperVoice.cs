using System.Net;
using api.Extensions;
using api.Infrastructure.AiAdapters.Dtos;
using SherpaOnnx;

namespace api.Services.Piper;

/// <summary>
/// En Piper-stemme, der er indlæst i hukommelsen (sherpa-onnx' OfflineTts). Den genererer én sætning ad gangen, fordi
/// OfflineTts ikke må bruges af flere tråde samtidig, og den fjernes først, når en sætning, der er i gang, er færdig.
/// </summary>
public sealed class PiperVoice(string name, OfflineTts tts) : IAsyncDisposable
{
    private readonly SemaphoreSlim _lock = new(1, 1);
    private bool _disposed;

    public string Name { get; } = name;

    public int SampleRate { get; } = tts.SampleRate;

    public int Speakers { get; } = Math.Max(1, tts.NumSpeakers);

    public async Task<AiSpeechResultDto> SynthesizeAsync(string text, int speaker, float speed, CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_disposed)
            {
                throw new PiperException(HttpStatusCode.ServiceUnavailable, $"Stemmen {Name} blev fjernet fra hukommelsen. Prøv igen.");
            }

            cancellationToken.ThrowIfCancellationRequested();

            // Generate er synkron (ca. 0,4 s pr. sætning på 4 CPU-tråde i spiket). Den kører på en tråd fra puljen,
            // og en annullering virker fra næste sætning.
            var audio = await Task.Run(() => tts.Generate(text, speed, speaker), CancellationToken.None);
            return new AiSpeechResultDto { SampleRate = audio.SampleRate, Pcm16 = PcmAudioHelper.ToPcm16(audio.Samples) };
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _lock.WaitAsync();
        try
        {
            if (!_disposed)
            {
                _disposed = true;
                tts.Dispose();
            }
        }
        finally
        {
            _lock.Release();
        }
    }
}
