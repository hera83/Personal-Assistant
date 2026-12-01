using System.Text;

namespace api.Managers.Documents;

/// <summary>
/// Læser en anden stream og tjekker undervejs, at indholdet er gyldig UTF-8 uden nul-tegn, så en tekstfil kan tjekkes, mens den
/// streames til disken, uden at blive læst ind i hukommelsen (files.md regel 7). Ugyldigt indhold giver <see cref="InvalidDataException"/>,
/// og repositoriet sletter så den halve fil igen.
/// </summary>
public sealed class Utf8ValidatingStream(Stream inner) : Stream
{
    private readonly Decoder _decoder = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true).GetDecoder();
    private char[] _chars = new char[4096];

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

    public override int Read(byte[] buffer, int offset, int count) => Check(buffer.AsSpan(offset, inner.Read(buffer, offset, count)));

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        var read = await inner.ReadAsync(buffer, cancellationToken);
        return Check(buffer.Span[..read]);
    }

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    private int Check(ReadOnlySpan<byte> bytes)
    {
        try
        {
            if (bytes.Contains((byte)0))
            {
                throw new InvalidDataException("Filen indeholder nul-tegn og er ikke en tekstfil.");
            }

            var needed = _decoder.GetCharCount(bytes, flush: bytes.Length == 0);
            if (needed > _chars.Length)
            {
                _chars = new char[needed];
            }

            _decoder.GetChars(bytes, _chars, flush: bytes.Length == 0);
            return bytes.Length;
        }
        catch (DecoderFallbackException ex)
        {
            throw new InvalidDataException("Filen er ikke gyldig UTF-8.", ex);
        }
    }

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            inner.Dispose();
        }

        base.Dispose(disposing);
    }
}
