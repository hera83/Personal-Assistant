using api.Data.Models;
using api.Repositories.Mailboxes.Dtos;

namespace api.Repositories.Mailboxes.Interfaces;

/// <summary>Assistentens postkasse, højst én, med krypteret adgangskode, status og de mapper, der overvåges (Documents/Mailboxes.md).</summary>
public interface IMailboxRepository
{
    Task<MailboxDto?> GetAsync(CancellationToken cancellationToken = default);

    Task<MailboxAccessDto?> GetAccessAsync(CancellationToken cancellationToken = default);

    Task<SavedMailboxDto> SaveAsync(SaveMailboxDto dto, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(CancellationToken cancellationToken = default);

    Task<MailboxConnectionDto?> GetConnectionAsync(CancellationToken cancellationToken = default);

    Task<bool> UpdateImapStatusAsync(ConnectionStatus status, string? message, bool synced, CancellationToken cancellationToken = default);

    Task<bool> UpdateSmtpStatusAsync(ConnectionStatus status, string? message, CancellationToken cancellationToken = default);

    Task<bool> UpdateFolderAsync(Guid folderId, long uidValidity, long lastUid, CancellationToken cancellationToken = default);

    Task<int> ResetFoldersAsync(CancellationToken cancellationToken = default);

    Task<int> ClearOwnerAsync(Guid userId, CancellationToken cancellationToken = default);
}
