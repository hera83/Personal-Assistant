using System.Threading.Channels;

namespace web.Infrastructure.Authentication;

/// <summary>
/// Køen til Glemt adgangskode? (step 20, singleton). Formularen lægger kun e-mailen i køen og svarer med det samme, så svaret tager lige lang tid,
/// uanset om e-mailen hører til en bruger. PasswordResetMailWorker slår brugeren op og sender mailen. Er køen fuld, droppes anmodningen.
/// </summary>
public class PasswordResetQueue
{
    private readonly Channel<string> _channel = Channel.CreateBounded<string>(new BoundedChannelOptions(100)
    {
        FullMode = BoundedChannelFullMode.DropWrite,
        SingleReader = true
    });

    public bool Enqueue(string email) => _channel.Writer.TryWrite(email);

    public IAsyncEnumerable<string> ReadAllAsync(CancellationToken cancellationToken) => _channel.Reader.ReadAllAsync(cancellationToken);
}
