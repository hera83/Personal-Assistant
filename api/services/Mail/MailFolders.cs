using MailKit;
using MailKit.Net.Imap;

namespace api.Services.Mail;

/// <summary>
/// Finder papirkurven og Sendt på serveren: først ud fra SPECIAL-USE (\Trash og \Sent, RFC 6154), ellers ud fra de almindelige navne på
/// engelsk og dansk, også under INBOX (fx "INBOX.Trash").
/// </summary>
internal static class MailFolders
{
    private static readonly string[] TrashNames = ["Trash", "Deleted Items", "Deleted Messages", "Deleted", "Papirkurv", "Slettet post", "Slettede elementer", "Bin"];
    private static readonly string[] SentNames = ["Sent", "Sent Items", "Sent Messages", "Sent Mail", "Sendt", "Sendt post", "Sendte elementer"];

    public static async Task<IReadOnlyList<IMailFolder>> GetAllAsync(ImapClient client, CancellationToken cancellationToken)
    {
        var folders = new List<IMailFolder>();
        var namespaces = client.PersonalNamespaces.Count > 0 ? client.PersonalNamespaces : [new FolderNamespace(client.Inbox.DirectorySeparator, string.Empty)];
        foreach (var folderNamespace in namespaces)
        {
            folders.AddRange(await client.GetFoldersAsync(folderNamespace, subscribedOnly: false, cancellationToken: cancellationToken));
        }

        if (!folders.Any(x => x.FullName.Equals(client.Inbox.FullName, StringComparison.OrdinalIgnoreCase)))
        {
            folders.Insert(0, client.Inbox);
        }

        return folders.Where(x => !x.Attributes.HasFlag(FolderAttributes.NonExistent) && !x.Attributes.HasFlag(FolderAttributes.NoSelect)).ToList();
    }

    public static IMailFolder? Trash(IReadOnlyList<IMailFolder> folders) => Find(folders, FolderAttributes.Trash, TrashNames);

    public static IMailFolder? Sent(IReadOnlyList<IMailFolder> folders) => Find(folders, FolderAttributes.Sent, SentNames);

    private static IMailFolder? Find(IReadOnlyList<IMailFolder> folders, FolderAttributes attribute, string[] names) =>
        folders.FirstOrDefault(x => x.Attributes.HasFlag(attribute))
        ?? names.Select(name => folders.FirstOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase))).FirstOrDefault(x => x is not null);
}
