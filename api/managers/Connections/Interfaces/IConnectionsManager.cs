using api.Managers.Connections.Dtos;

namespace api.Managers.Connections.Interfaces;

public interface IConnectionsManager
{
    /// <summary>Test forbindelse for én AI-server. Gemmer resultatet som status. null, hvis serveren ikke findes.</summary>
    Task<ConnectionTestResultDto?> TestAiServerAsync(Guid aiServerId, CancellationToken cancellationToken = default);

    /// <summary>Test forbindelse for søgetjenesten til websøgning med en testsøgning. Gemmer resultatet som status. null, hvis der ingen er.</summary>
    Task<ConnectionTestResultDto?> TestWebSearchAsync(CancellationToken cancellationToken = default);

    /// <summary>Test forbindelse for én MCP-server: henter og gemmer værktøjslisten og status. null, hvis serveren ikke findes.</summary>
    Task<ConnectionTestResultDto?> TestMcpServerAsync(Guid mcpServerId, CancellationToken cancellationToken = default);

    /// <summary>Test forbindelse for postkassen: IMAP og SMTP hver for sig. Gemmer resultatet som status. null, hvis der ingen er.</summary>
    Task<MailboxTestResultDto?> TestMailboxAsync(CancellationToken cancellationToken = default);

    /// <summary>Statusjobbet: tjekker alle aktive forbindelser. Returnerer antallet.</summary>
    Task<int> CheckAllAsync(CancellationToken cancellationToken = default);
}
