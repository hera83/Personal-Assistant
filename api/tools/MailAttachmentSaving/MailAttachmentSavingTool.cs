using System.ComponentModel;
using System.Text.Json;
using api.Managers.Mail;
using api.Managers.Mail.Interfaces;
using api.Tools.MailAttachmentSaving.Dtos;
using api.Tools.MailReading;
using Microsoft.Extensions.AI;

namespace api.Tools.MailAttachmentSaving;

/// <summary>
/// Gem vedhæftning (step 20): gemmer en vedhæftning fra en mail i Dokumenter, som standard i Dokumenthotel/Mail. Fra step 54 laves den til
/// Markdown som en upload ("Tilbud.pdf" bliver "Tilbud.md"), og kun de typer, der kan laves om, og højst 25 MB kan gemmes. Filen har kilden
/// Mail og er indhold udefra. Vedhæftningen køres aldrig på serveren, den læses kun som data.
/// </summary>
public class MailAttachmentSavingTool(IMailManager mail) : ITool
{
    public const string Title = "Gem vedhæftning";
    public const string ToolName = "mail_save_attachment";

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Gemmer en vedhæftning fra en mail i Dokumenter som Markdown (fx Word, Excel, PowerPoint, PDF og tekst).";
    public ToolEffect Effect => ToolEffect.Change;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(SaveMailAttachmentAsync, "save_mail_attachment",
            "Saves an attachment from a mail in the user's documents. It is stored as Markdown, so 'Tilbud.pdf' becomes 'Tilbud.md': " +
            "tell the user the path from the result. Images and old Office formats (.doc, .xls, .ppt) cannot be saved. " +
            "Give the mailId and the attachment's attachmentId or name from read_mail. " +
            $"folder is a path in the documents, e.g. 'Dokumenthotel/Projekter/Kundeportal'. Empty saves it in {MailManager.DefaultAttachmentFolder}.")
    ];

    public string? DescribeCall(string function, JsonElement arguments)
    {
        var folder = MailToolTexts.Text(arguments, "folder");
        return $"Gem vedhæftningen {MailToolTexts.Text(arguments, "attachment")} i {(string.IsNullOrWhiteSpace(folder) ? MailManager.DefaultAttachmentFolder : folder)}";
    }

    public async ValueTask<string?> DescribeCallAsync(string function, JsonElement arguments, ToolContext context, CancellationToken cancellationToken)
    {
        var id = MailToolTexts.Id(MailToolTexts.Text(arguments, "mailId"));
        var found = id is null ? null : await mail.GetAsync(context.UserId, id.Value, cancellationToken);
        var attachment = found is { IsSuccess: true } ? Find(found.Value!.Attachments, MailToolTexts.Text(arguments, "attachment")) : null;
        var folder = MailToolTexts.Text(arguments, "folder");
        return attachment is null
            ? DescribeCall(function, arguments)
            : $"Gem vedhæftningen {attachment.FileName} fra mailen »{found!.Value!.Subject}« i {(string.IsNullOrWhiteSpace(folder) ? MailManager.DefaultAttachmentFolder : folder)}";
    }

    public ValueTask<bool> IsAvailableAsync(Guid userId, CancellationToken cancellationToken) => new(mail.HasMailboxAsync(userId, cancellationToken));

    private async Task<SavedMailAttachmentDto> SaveMailAttachmentAsync(
        AIFunctionArguments arguments,
        [Description("The mailId from read_mail.")] string mailId,
        [Description("The attachment's attachmentId or name from read_mail.")] string attachment,
        [Description("The folder path in the documents. Empty for the default folder.")] string? folder = null,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var id = MailToolTexts.Id(mailId) ?? throw new ToolException("mailId skal være et id fra read_mail.");
        var found = await mail.GetAsync(context.UserId, id, cancellationToken);
        if (!found.IsSuccess)
        {
            throw MailToolTexts.Fail(found);
        }

        var match = Find(found.Value!.Attachments, attachment) ?? throw new ToolException("Mailen har ingen vedhæftning med det id eller navn. Se read_mail.");
        var saved = await mail.SaveAttachmentAsync(context.UserId, id, match.Id, folder, cancellationToken);
        return saved.IsSuccess
            ? new SavedMailAttachmentDto
            {
                Path = saved.Value!.Path,
                ConvertedFrom = saved.Value.ConvertedFrom,
                Warnings = saved.Value.Warnings.Count == 0 ? null : saved.Value.Warnings
            }
            : throw MailToolTexts.Fail(saved);
    }

    private static Repositories.MailMessages.Dtos.MailAttachmentDto? Find(List<Repositories.MailMessages.Dtos.MailAttachmentDto> attachments, string? value) =>
        MailToolTexts.Id(value) is { } attachmentId
            ? attachments.FirstOrDefault(x => x.Id == attachmentId)
            : attachments.FirstOrDefault(x => string.Equals(x.FileName, value?.Trim(), StringComparison.OrdinalIgnoreCase));
}
