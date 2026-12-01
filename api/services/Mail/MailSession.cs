using api.Services.Mail.Dtos.Common;
using api.Services.Mail.Dtos.Imap;
using api.Services.Mail.Interfaces;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;

namespace api.Services.Mail;

/// <summary>
/// En åben IMAP-forbindelse (step 20), som overvågningen bruger i en runde. Én mappe er åben ad gangen og kun til læsning (EXAMINE), så
/// overvågningen aldrig ændrer noget på serveren. Alle metoder oversætter fejl med MailErrors.
/// </summary>
internal sealed class MailSession(ImapClient client, MailConnectionDto connection, long maxMessageBytes) : IMailSession
{
    private const string Protocol = "IMAP";
    private IMailFolder? _folder;

    public bool SupportsIdle => client.Capabilities.Contains(ImapCapability.Idle);

    /// <summary>Klienten til servicens egne kald i én forbindelse (papirkurv, Sendt og vedhæftninger).</summary>
    internal ImapClient Client => client;

    public Task<MailFolderInfoDto> OpenFolderAsync(string folder, CancellationToken cancellationToken = default) =>
        RunAsync(async () =>
        {
            if (_folder is { IsOpen: true })
            {
                await _folder.CloseAsync(expunge: false, cancellationToken);
            }

            _folder = folder.Equals("INBOX", StringComparison.OrdinalIgnoreCase) ? client.Inbox : await client.GetFolderAsync(folder, cancellationToken);
            await _folder.OpenAsync(FolderAccess.ReadOnly, cancellationToken);
            return new MailFolderInfoDto
            {
                Name = _folder.FullName,
                UidValidity = _folder.UidValidity,
                UidNext = _folder.UidNext?.Id ?? 0,
                Count = _folder.Count
            };
        }, cancellationToken);

    public Task<IReadOnlyList<long>> SearchSinceAsync(DateTime sinceUtc, CancellationToken cancellationToken = default) =>
        RunAsync(async () => ToLongs(await Folder.SearchAsync(SearchQuery.DeliveredAfter(sinceUtc.Date), cancellationToken)), cancellationToken);

    public Task<IReadOnlyList<long>> SearchAfterAsync(long lastUid, CancellationToken cancellationToken = default) =>
        RunAsync(async () =>
        {
            if (lastUid >= uint.MaxValue - 1)
            {
                return (IReadOnlyList<long>)[];
            }

            // "UID n:*" giver også det højeste UID, når det er under n (RFC 3501), så resultatet filtreres.
            var range = new UniqueIdRange(new UniqueId((uint)lastUid + 1), UniqueId.MaxValue);
            var uids = await Folder.SearchAsync(SearchQuery.Uids(range), cancellationToken);
            return (IReadOnlyList<long>)ToLongs(uids).Where(x => x > lastUid).ToList();
        }, cancellationToken);

    public Task<IReadOnlyList<long>> GetAllUidsAsync(CancellationToken cancellationToken = default) =>
        RunAsync(async () => ToLongs(await Folder.SearchAsync(SearchQuery.All, cancellationToken)), cancellationToken);

    public Task<IReadOnlyList<FetchedMailDto>> FetchAsync(IReadOnlyList<long> uids, CancellationToken cancellationToken = default) =>
        RunAsync(async () =>
        {
            var result = new List<FetchedMailDto>();
            if (uids.Count == 0)
            {
                return (IReadOnlyList<FetchedMailDto>)result;
            }

            var folder = Folder;
            var ids = uids.Select(x => new UniqueId((uint)x)).ToList();
            var summaries = await folder.FetchAsync(ids,
                MessageSummaryItems.UniqueId | MessageSummaryItems.Flags | MessageSummaryItems.InternalDate | MessageSummaryItems.Size, cancellationToken);
            foreach (var summary in summaries.OrderBy(x => x.UniqueId.Id))
            {
                var size = summary.Size ?? 0;
                var seen = summary.Flags?.HasFlag(MessageFlags.Seen) == true;
                if (size > maxMessageBytes)
                {
                    var headers = await folder.GetHeadersAsync(summary.UniqueId, cancellationToken);
                    result.Add(MailParser.FromHeaderList(summary.UniqueId.Id, headers, seen, size, summary.InternalDate));
                    continue;
                }

                using var message = await folder.GetMessageAsync(summary.UniqueId, cancellationToken);
                result.Add(MailParser.FromMessage(summary.UniqueId.Id, message, seen, size, summary.InternalDate));
            }

            return (IReadOnlyList<FetchedMailDto>)result;
        }, cancellationToken);

    public Task<bool> WaitForChangesAsync(TimeSpan timeout, CancellationToken cancellationToken = default) =>
        RunAsync(async () =>
        {
            if (!SupportsIdle || timeout <= TimeSpan.Zero)
            {
                return false;
            }

            var folder = Folder;
            var changed = false;
            using var done = new CancellationTokenSource(timeout);
            void OnChanged(object? sender, EventArgs e)
            {
                changed = true;
                done.Cancel();
            }

            folder.CountChanged += OnChanged;
            folder.MessageExpunged += OnChanged;
            try
            {
                await client.IdleAsync(done.Token, cancellationToken);
            }
            finally
            {
                folder.CountChanged -= OnChanged;
                folder.MessageExpunged -= OnChanged;
            }

            return changed;
        }, cancellationToken);

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (client.IsConnected)
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                await client.DisconnectAsync(quit: true, timeout.Token);
            }
        }
        catch (Exception ex) when (ex is IOException or OperationCanceledException or ProtocolException or CommandException or System.Net.Sockets.SocketException)
        {
            // At logge ud er en høflighed over for serveren. Er forbindelsen allerede væk, er der intet at gøre.
        }
        finally
        {
            client.Dispose();
        }
    }

    private IMailFolder Folder => _folder is { IsOpen: true } folder
        ? folder
        : throw new InvalidOperationException("Åbn en mappe med OpenFolderAsync først.");

    private Task<T> RunAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken) =>
        MailErrors.RunAsync(Protocol, connection.Imap, connection.TimeoutSeconds, action, cancellationToken);

    private static IReadOnlyList<long> ToLongs(IEnumerable<UniqueId> uids) => uids.Select(x => (long)x.Id).OrderBy(x => x).ToList();
}
