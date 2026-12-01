using Concentus;
using Concentus.Enums;
using Concentus.Oggfile;

namespace tale.Audio;

/// <summary>Opus i Ogg med Concentus (ren .NET). Bruges til at måle lydformatet til mødeoptagelser.</summary>
public static class OpusCodec
{
    public static byte[] EncodeOgg(PcmAudio audio, int bitrate)
    {
        var pcm = audio.To16k();
        var encoder = OpusCodecFactory.CreateEncoder(16000, 1, OpusApplication.OPUS_APPLICATION_VOIP);
        encoder.Bitrate = bitrate;
        using var output = new MemoryStream();
        var ogg = new OpusOggWriteStream(encoder, output, null, 16000);
        ogg.WriteSamples(pcm.Samples, 0, pcm.Samples.Length);
        ogg.Finish();
        return output.ToArray();
    }

    public static PcmAudio DecodeOgg(byte[] ogg)
    {
        var decoder = OpusCodecFactory.CreateDecoder(16000, 1);
        using var input = new MemoryStream(ogg);
        var reader = new OpusOggReadStream(decoder, input);
        var samples = new List<short>();
        while (reader.HasNextPacket)
        {
            var packet = reader.DecodeNextPacket();
            if (packet is not null)
            {
                samples.AddRange(packet);
            }
        }

        return new PcmAudio(samples.ToArray(), 16000);
    }
}
