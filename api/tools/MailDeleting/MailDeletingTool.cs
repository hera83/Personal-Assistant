using System.ComponentModel;
using System.Text.Json;
using api.Managers.Mail;
using api.Managers.Mail.Interfaces;
using api.Tools.MailDeleting.Dtos;
using api.Tools.MailReading;
using Microsoft.Extensions.AI;

namespace api.Tools.MailDeleting;

/// <summary>
/// Slet mail (step 20): flytter en mail til papirkurven på serveren, og den forsvinder i appen. Spørger altid (AlwaysConfirm), og
/// bekræftelseskortet slår mailen op og viser emnet og afsenderen.
/// </summary>
public class MailDeletingTool(IMailManager mail) : ITool
{
    public const string Title = "Slet mail";
    public const string ToolName = "mail_delete";

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Flytter en mail til papirkurven i assistentens postkasse. Spørger altid først.";
    public ToolEffect Effect => ToolEffect.Change;
    public bool ReturnsExternalContent => false;
    public bool AlwaysConfirm => true;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(DeleteMailAsync, "delete_mail",
            "Moves a mail to the trash on the mail server by its mailId from list_mails, search_mails or read_mail. Only delete when the user asks for it. " +
            "The user approves it on a confirmation card when you call this function.")
    ];

    public string? DescribeCall(string function, JsonElement arguments) => "Slet en mail";

    public async ValueTask<string?> DescribeCallAsync(string function, JsonElement arguments, ToolContext context, CancellationToken cancellationToken)
    {
        var id = MailToolTexts.Id(MailToolTexts.Text(arguments, "mailId"));
        var found = id is null ? null : await mail.GetAsync(context.UserId, id.Value, cancellationToken);
        return found is { IsSuccess: true }
            ? $"Slet mailen »{found.Value!.Subject}« fra {MailAddresses.Display(found.Value.FromName, found.Value.FromAddress)} (den flyttes til papirkurven)"
            : "Slet en mail, der ikke findes";
    }

    public ValueTask<bool> IsAvailableAsync(Guid userId, CancellationToken cancellationToken) => new(mail.HasMailboxAsync(userId, cancellationToken));

    private async Task<DeletedMailDto> DeleteMailAsync(
        AIFunctionArguments arguments,
        [Description("The mailId of the mail to delete.")] string mailId,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var id = MailToolTexts.Id(mailId) ?? throw new ToolException("mailId skal være et id fra list_mails, search_mails eller read_mail.");
        var deleted = await mail.DeleteAsync(context.UserId, id, cancellationToken);
        return deleted.IsSuccess ? new DeletedMailDto { Subject = deleted.Value!.Subject } : throw MailToolTexts.Fail(deleted);
    }
}
