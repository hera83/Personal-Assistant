using api.Data.Models;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.AiAdapters.Dtos;
using api.Infrastructure.Connections;
using api.Managers.Connections.Dtos;
using api.Managers.Connections.Interfaces;
using api.Managers.Mail;
using api.Managers.Notifications;
using api.Repositories.AiServers.Interfaces;
using api.Repositories.Mailboxes.Interfaces;
using api.Repositories.McpServers.Dtos;
using api.Repositories.McpServers.Interfaces;
using api.Repositories.Notifications.Interfaces;
using api.Repositories.WebSearchProviders.Interfaces;
using api.Services.SearXng;
using api.Services.SearXng.Dtos.Common;
using api.Services.SearXng.Dtos.Search;
using api.Services.Mcp;
using api.Services.Mcp.Dtos.Common;
using api.Services.Mail;
using api.Services.Mail.Interfaces;
using api.Services.Mcp.Interfaces;
using api.Services.SearXng.Interfaces;

namespace api.Managers.Connections;

/// <summary>
/// Test forbindelse og statusjobbet for alle forbindelser, der sættes op i brugerfladen (connections.md regel 9-10):
/// AI-serverne, søgetjenesten til websøgning, MCP-serverne og postkassen (step 20).
/// </summary>
public class ConnectionsManager(
    IAiServerRepository aiServers,
    AiAdapterFactory adapters,
    IWebSearchProviderRepository webSearchProviders,
    ISearXngService searXng,
    IMcpServerRepository mcpServers,
    IMcpService mcp,
    IMailboxRepository mailboxes,
    IMailService mail,
    INotificationRepository notifications) : IConnectionsManager
{
    public async Task<ConnectionTestResultDto?> TestAiServerAsync(Guid aiServerId, CancellationToken cancellationToken = default)
    {
        var result = await CheckAiServerAsync(aiServerId, cancellationToken);
        if (result is null)
        {
            return null;
        }

        await aiServers.UpdateStatusAsync(aiServerId, result.Ok ? ConnectionStatus.Ok : ConnectionStatus.Error, result.Message, result.Version,
            result.Capabilities, cancellationToken);
        return result;
    }

    public async Task<int> CheckAllAsync(CancellationToken cancellationToken = default)
    {
        // En forbindelse, der svarede sidst og nu fejler, giver en notifikation til alle administratorer (step 19).
        var ids = await aiServers.GetActiveIdsAsync(cancellationToken);
        foreach (var id in ids)
        {
            var before = await aiServers.GetByIdAsync(id, cancellationToken);
            var result = await TestAiServerAsync(id, cancellationToken);
            await NotifyIfDownAsync(before?.LastStatus, result, id, before?.Name, "AI-servere", "/AiServers", cancellationToken);
        }

        // Søgetjenesten tjekkes kun med /config, så statusjobbet ikke sender søgninger videre til søgemaskinerne hvert andet minut.
        var webSearch = await webSearchProviders.GetAsync(cancellationToken);
        if (webSearch is { IsActive: true })
        {
            var result = await CheckWebSearchAsync(testSearch: false, cancellationToken);
            await NotifyIfDownAsync(webSearch.LastStatus, result, webSearch.Id, "Websøgningen", "Websøgning", "/WebSearch", cancellationToken);
        }

        // MCP-serverne: statusjobbet henter også værktøjslisten, så ændringer på serveren opdages (connections.md regel 10).
        var mcpIds = await mcpServers.GetActiveIdsAsync(cancellationToken);
        foreach (var id in mcpIds)
        {
            var before = await mcpServers.GetByIdAsync(id, cancellationToken);
            var result = await TestMcpServerAsync(id, cancellationToken);
            await NotifyIfDownAsync(before?.LastStatus, result, id, before?.Name, "MCP-servere", "/McpServers", cancellationToken);
        }

        // Postkassen: IMAP og SMTP logger ind uden at hente eller sende noget. Svarede begge sidst, og fejler en af dem nu, får administratorerne
        // en notifikation.
        var mailbox = await mailboxes.GetAsync(cancellationToken);
        if (mailbox is { IsActive: true })
        {
            var test = await TestMailboxAsync(cancellationToken);
            var before = mailbox is { ImapStatus: ConnectionStatus.Ok, SmtpStatus: ConnectionStatus.Ok } ? ConnectionStatus.Ok : ConnectionStatus.Error;
            await NotifyIfDownAsync(before, test is null ? null : new ConnectionTestResultDto
            {
                Ok = test.ImapOk && test.SmtpOk,
                Message = test.ImapOk ? test.SmtpMessage : test.ImapMessage,
                CheckedAt = test.CheckedAt
            }, mailbox.Id, "Postkassen", "Postkasse", "/Mailbox", cancellationToken);
        }

        return ids.Count + (webSearch is { IsActive: true } ? 1 : 0) + mcpIds.Count + (mailbox is { IsActive: true } ? 1 : 0);
    }

    /// <summary>
    /// Test forbindelse for postkassen (step 20): IMAP (login og mapperne) og SMTP (login uden at sende) hver for sig. Resultatet gemmes som status
    /// for hver (connections.md regel 9). null, hvis der ingen postkasse er.
    /// </summary>
    public async Task<MailboxTestResultDto?> TestMailboxAsync(CancellationToken cancellationToken = default)
    {
        var result = new MailboxTestResultDto { CheckedAt = DateTime.UtcNow };
        Services.Mail.Dtos.Common.MailConnectionDto? connection = null;
        try
        {
            var stored = await mailboxes.GetConnectionAsync(cancellationToken);
            if (stored is null)
            {
                return null;
            }

            connection = MailConnections.ToConnection(stored);
        }
        catch (ConnectionSecretException ex)
        {
            result.ImapMessage = result.SmtpMessage = ex.Message;
        }

        if (connection is not null)
        {
            try
            {
                var imap = await mail.TestImapAsync(connection, cancellationToken);
                result.ImapOk = true;
                result.Folders = imap.Folders;
                result.TrashFolder = imap.TrashFolder;
                result.SentFolder = imap.SentFolder;
                result.SupportsIdle = imap.SupportsIdle;
                result.ImapMessage = DescribeImap(imap);
            }
            catch (MailException ex)
            {
                result.ImapMessage = ex.Message;
            }

            try
            {
                await mail.TestSmtpAsync(connection, cancellationToken);
                result.SmtpOk = true;
                result.SmtpMessage = "SMTP-serveren svarer, og login virker.";
            }
            catch (MailException ex)
            {
                result.SmtpMessage = ex.Message;
            }
        }

        await mailboxes.UpdateImapStatusAsync(result.ImapOk ? ConnectionStatus.Ok : ConnectionStatus.Error, result.ImapMessage, synced: false, cancellationToken);
        await mailboxes.UpdateSmtpStatusAsync(result.SmtpOk ? ConnectionStatus.Ok : ConnectionStatus.Error, result.SmtpMessage, cancellationToken);
        return result;
    }

    private static string DescribeImap(Services.Mail.Dtos.Imap.ImapTestResultDto imap)
    {
        var parts = new List<string>
        {
            imap.Folders.Count == 1 ? "IMAP-serveren svarer, og login virker. Der er 1 mappe." : $"IMAP-serveren svarer, og login virker. Der er {imap.Folders.Count} mapper."
        };
        parts.Add(imap.TrashFolder is null ? "Der er ingen papirkurv, så mails kan ikke slettes fra appen." : $"Papirkurv: {imap.TrashFolder}.");
        parts.Add(imap.SentFolder is null ? "Der er ingen Sendt-mappe, så sendte mails får ingen kopi." : $"Sendt: {imap.SentFolder}.");
        parts.Add(imap.SupportsIdle ? "Nye mails kommer med det samme (IDLE)." : "Serveren kan ikke IDLE, så nye mails hentes ved hver runde.");
        return string.Join(" ", parts);
    }

    /// <summary>
    /// Test forbindelse for en MCP-server: forbinder, henter værktøjslisten og gemmer den (nye værktøjer er ikke aktiveret, og aktiverede
    /// værktøjer, som serveren har ændret, slås fra) og resultatet som status (connections.md regel 9).
    /// </summary>
    public async Task<ConnectionTestResultDto?> TestMcpServerAsync(Guid mcpServerId, CancellationToken cancellationToken = default)
    {
        ConnectionTestResultDto result;
        string? serverName = null;
        try
        {
            var connection = await mcpServers.GetConnectionAsync(mcpServerId, cancellationToken);
            if (connection is null)
            {
                return null;
            }

            var list = await mcp.ListToolsAsync(new McpConnectionDto
            {
                BaseUrl = connection.BaseUrl,
                ApiKey = connection.ApiKey,
                RequestTimeoutSeconds = connection.RequestTimeoutSeconds
            }, cancellationToken);
            var sync = await mcpServers.SyncToolsAsync(mcpServerId, list.Tools.Select(x => new McpToolDefinitionDto
            {
                Name = x.Name,
                Title = x.Title,
                Description = x.Description,
                InputSchemaJson = x.InputSchemaJson,
                ReadOnlyHint = x.ReadOnlyHint
            }).ToList(), cancellationToken);
            if (sync is null)
            {
                return null;
            }

            serverName = list.ServerName;
            result = new ConnectionTestResultDto { Ok = true, Message = DescribeSync(sync), Version = list.Version, CheckedAt = DateTime.UtcNow };
        }
        catch (McpException ex)
        {
            result = new ConnectionTestResultDto { Ok = false, Message = ex.Message, CheckedAt = DateTime.UtcNow };
        }
        catch (ConnectionSecretException ex)
        {
            result = new ConnectionTestResultDto { Ok = false, Message = ex.Message, CheckedAt = DateTime.UtcNow };
        }

        await mcpServers.UpdateStatusAsync(mcpServerId, result.Ok ? ConnectionStatus.Ok : ConnectionStatus.Error, result.Message, serverName, result.Version,
            cancellationToken);
        return result;
    }

    /// <summary>Kun når forbindelsen svarede sidst (Ok) og nu fejler. En forbindelse, der aldrig har svaret, giver ingen.</summary>
    private async Task NotifyIfDownAsync(ConnectionStatus? before, ConnectionTestResultDto? result, Guid id, string? name, string page, string url,
        CancellationToken cancellationToken)
    {
        if (before == ConnectionStatus.Ok && result is { Ok: false } && name is not null)
        {
            await notifications.CreateAsync(NotificationTexts.ConnectionDown(id, name, page, url, result.CheckedAt), cancellationToken);
        }
    }

    private static string DescribeSync(SyncMcpToolsResultDto sync)
    {
        var parts = new List<string> { sync.Total == 1 ? "MCP-serveren svarer med 1 værktøj." : $"MCP-serveren svarer med {sync.Total} værktøjer." };
        if (sync.Added > 0)
        {
            parts.Add(sync.Added == 1 ? "1 nyt værktøj er ikke aktiveret endnu." : $"{sync.Added} nye værktøjer er ikke aktiveret endnu.");
        }

        if (sync.Disabled > 0)
        {
            parts.Add(sync.Disabled == 1
                ? "1 aktiveret værktøj er ændret af serveren og slået fra, til det aktiveres igen."
                : $"{sync.Disabled} aktiverede værktøjer er ændret af serveren og slået fra, til de aktiveres igen.");
        }

        if (sync.Removed > 0)
        {
            parts.Add(sync.Removed == 1 ? "1 værktøj findes ikke længere på serveren." : $"{sync.Removed} værktøjer findes ikke længere på serveren.");
        }

        if (sync.Truncated)
        {
            parts.Add($"Serveren har flere end {sync.Limit} værktøjer. Kun de første er gemt.");
        }

        return string.Join(" ", parts);
    }

    public Task<ConnectionTestResultDto?> TestWebSearchAsync(CancellationToken cancellationToken = default) =>
        CheckWebSearchAsync(testSearch: true, cancellationToken);

    /// <summary>
    /// Søgetjenesten: /config viser, at SearXNG svarer, og hvor mange søgemaskiner der er slået til. Test forbindelse laver også en
    /// testsøgning, fordi kun den viser, om JSON-formatet er slået til. Resultatet gemmes som status (connections.md regel 9).
    /// </summary>
    private async Task<ConnectionTestResultDto?> CheckWebSearchAsync(bool testSearch, CancellationToken cancellationToken)
    {
        ConnectionTestResultDto result;
        try
        {
            var connection = await webSearchProviders.GetConnectionAsync(cancellationToken);
            if (connection is null)
            {
                return null;
            }

            var searXngConnection = new SearXngConnectionDto
            {
                BaseUrl = connection.BaseUrl,
                ApiKey = connection.ApiKey,
                RequestTimeoutSeconds = connection.RequestTimeoutSeconds
            };
            var config = await searXng.GetConfigAsync(searXngConnection, cancellationToken);
            var engines = config.Engines.Count(x => x.Enabled);
            var message = $"SearXNG svarer med {engines} søgemaskiner slået til.";
            if (testSearch)
            {
                var search = await searXng.SearchAsync(searXngConnection,
                    new SearchRequestDto { Query = "test", Language = connection.Language, SafeSearch = (int)connection.SafeSearch }, cancellationToken);
                message += $" En testsøgning gav {search.Results.Count} resultater.";
                if (search.UnresponsiveEngines.Count > 0)
                {
                    message += $" Søgemaskiner, der ikke svarede: {string.Join(", ", search.UnresponsiveEngines.Select(x => x.FirstOrDefault()).OfType<string>())}.";
                }
            }

            result = new ConnectionTestResultDto { Ok = true, Message = message, Version = config.Version, CheckedAt = DateTime.UtcNow };
        }
        catch (SearXngException ex)
        {
            result = new ConnectionTestResultDto { Ok = false, Message = ex.Message, CheckedAt = DateTime.UtcNow };
        }
        catch (ConnectionSecretException ex)
        {
            result = new ConnectionTestResultDto { Ok = false, Message = ex.Message, CheckedAt = DateTime.UtcNow };
        }

        await webSearchProviders.UpdateStatusAsync(result.Ok ? ConnectionStatus.Ok : ConnectionStatus.Error, result.Message, result.Version, cancellationToken);
        return result;
    }

    private async Task<ConnectionTestResultDto?> CheckAiServerAsync(Guid aiServerId, CancellationToken cancellationToken)
    {
        // Bevidst undtagelse fra services.md regel 14 (connections.md regel 9): en forbindelse, der ikke svarer,
        // er et forventet udfald for en test. Fejlen gemmes som status, så én server, der er nede, ikke stopper de andre.
        try
        {
            var connection = await aiServers.GetConnectionAsync(aiServerId, cancellationToken);
            if (connection is null)
            {
                return null;
            }

            var adapter = adapters.Get(connection.ServerType);
            var info = await adapter.GetInfoAsync(new AiServerConnection(connection.BaseUrl, connection.ApiKey, connection.RequestTimeoutSeconds), cancellationToken);
            var message = info.ModelCount is null ? "Serveren svarer." : $"Serveren svarer og har {info.ModelCount} modeller.";
            return new ConnectionTestResultDto
            {
                Ok = true,
                Message = info.Note is null ? message : $"{message} {info.Note}",
                Version = info.Version,
                ModelCount = info.ModelCount,
                Capabilities = info.Capabilities,
                CheckedAt = DateTime.UtcNow
            };
        }
        catch (AiServerException ex)
        {
            return new ConnectionTestResultDto { Ok = false, Message = ex.Message, CheckedAt = DateTime.UtcNow };
        }
        catch (ConnectionSecretException ex)
        {
            // Serverens nøgle kan ikke dekrypteres (Connections:EncryptionKey mangler, er ændret eller mistet).
            return new ConnectionTestResultDto { Ok = false, Message = ex.Message, CheckedAt = DateTime.UtcNow };
        }
    }
}
