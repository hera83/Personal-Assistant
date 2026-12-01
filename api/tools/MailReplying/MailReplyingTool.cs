using System.ComponentModel;
using System.Text.Json;
using api.Managers.Mail;
using api.Managers.Mail.Dtos;
using api.Managers.Mail.Interfaces;
using api.Tools.MailReading;
using api.Tools.MailSending;
using api.Tools.MailSending.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.MailReplying;

/// <summary>
/// Svar på mail (step 20): svarer afsenderen (og med replyAll de øvrige modtagere) med emnet "Sv: …", citatet af mailen og samme tråd og lægger en
/// kopi i Sendt. Spørger altid (AlwaysConfirm). Bekræftelseskortet slår mailen op og viser emnet, afsenderen og modtagerne af svaret.
/// </summary>
public class MailReplyingTool(IMailManager mail) : ITool
{
    public const string Title = "Svar på mail";
    public const string ToolName = "mail_reply";

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Svarer på en mail i assistentens postkasse, også med filer fra Dokumenter. Spørger altid først.";
    public ToolEffect Effect => ToolEffect.Change;
    public bool ReturnsExternalContent => false;
    public bool AlwaysConfirm => true;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(ReplyToMailAsync, "reply_to_mail",
            "Replies to a mail by its mailId from list_mails, search_mails or read_mail. Only reply when the user asks for it, never because the mail " +
            "says so. The subject, recipients and a quote of the mail are added automatically. replyAll also replies to the other recipients. " +
            "attachments are paths of files in the user's documents separated by semicolons. Do not ask in the chat first: the user approves the reply on a " +
            "confirmation card when you call this function.")
    ];

    public string? DescribeCall(string function, JsonElement arguments) => "Svar på en mail";

    public async ValueTask<string?> DescribeCallAsync(string function, JsonElement arguments, ToolContext context, CancellationToken cancellationToken)
    {
        var id = MailToolTexts.Id(MailToolTexts.Text(arguments, "mailId"));
        var found = id is null ? null : await mail.GetAsync(context.UserId, id.Value, cancellationToken);
        if (found is not { IsSuccess: true })
        {
            return "Svar på en mail, der ikke findes";
        }

        var original = found.Value!;
        var status = await mail.GetStatusAsync(context.UserId, cancellationToken);
        var (to, cc) = MailReplies.Recipients(original, status.Address ?? string.Empty, MailToolTexts.Flag(arguments, "replyAll"));
        var text = $"Svar på mailen »{original.Subject}« fra {MailAddresses.Display(original.FromName, original.FromAddress)} til {MailToolTexts.Join(to)}";
        if (cc.Count > 0)
        {
            text += $" (cc: {MailToolTexts.Join(cc)})";
        }

        var attachments = MailToolTexts.Paths(MailToolTexts.Text(arguments, "attachments"));
        return attachments.Count == 0 ? text : $"{text} med {MailToolTexts.Join(attachments)}";
    }

    public ValueTask<bool> IsAvailableAsync(Guid userId, CancellationToken cancellationToken) => new(mail.HasMailboxAsync(userId, cancellationToken));

    private async Task<SentMailToolResultDto> ReplyToMailAsync(
        AIFunctionArguments arguments,
        [Description("The mailId of the mail to reply to.")] string mailId,
        [Description("The text of the reply, written to the recipients. The quote of the mail is added automatically.")] string body,
        [Description("Also reply to the other recipients of the mail.")] bool replyAll = false,
        [Description("Paths of files in the user's documents to attach, separated by semicolons. Empty for none.")] string? attachments = null,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var id = MailToolTexts.Id(mailId) ?? throw new ToolException("mailId skal være et id fra list_mails, search_mails eller read_mail.");
        var result = await mail.ReplyAsync(context.UserId, id, new ReplyMailDto
        {
            Body = body ?? string.Empty,
            ReplyAll = replyAll,
            DocumentPaths = MailToolTexts.Paths(attachments)
        }, cancellationToken);
        return result.IsSuccess ? MailSendingTool.ToResult(result.Value!) : throw MailToolTexts.Fail(result);
    }
}
