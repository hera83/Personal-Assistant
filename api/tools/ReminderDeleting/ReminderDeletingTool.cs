using System.ComponentModel;
using System.Text.Json;
using api.Repositories.Reminders.Interfaces;
using api.Tools.ReminderDeleting.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.ReminderDeleting;

/// <summary>
/// Slet påmindelse (step 19): sletter en af brugerens påmindelser. Modellen giver id'et og teksten fra list_reminders, og teksten skal passe til
/// påmindelsen, så bekræftelseskortet viser det, der faktisk slettes. Spørger som standard (Effect = Change, tools.md regel 8).
/// </summary>
public class ReminderDeletingTool(IReminderRepository reminders) : ITool
{
    public const string Title = "Slet påmindelse";
    public const string ToolName = "reminders_delete";

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Sletter en af dine påmindelser.";
    public ToolEffect Effect => ToolEffect.Change;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(DeleteReminderAsync, "delete_reminder",
            "Deletes one of the user's reminders. Give the reminderId and the text exactly as list_reminders returns them.")
    ];

    public string? DescribeCall(string function, JsonElement arguments) =>
        $"Slet påmindelsen »{(arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String ? text.GetString()?.Trim() : null)}«";

    private async Task<DeletedReminderDto> DeleteReminderAsync(
        AIFunctionArguments arguments,
        [Description("The reminderId from list_reminders.")] string reminderId,
        [Description("The reminder's text exactly as list_reminders returns it.")] string text,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var reminder = Guid.TryParse(reminderId?.Trim(), out var id) ? await reminders.GetByIdAsync(context.UserId, id, cancellationToken) : null;
        if (reminder is null)
        {
            throw new ToolException("Påmindelsen findes ikke. Find den med list_reminders.");
        }

        if (!string.Equals(Normalize(text), Normalize(reminder.Text), StringComparison.OrdinalIgnoreCase))
        {
            throw new ToolException("Teksten passer ikke til påmindelsen. Brug teksten fra list_reminders.");
        }

        await reminders.DeleteAsync(context.UserId, id, cancellationToken);
        return new DeletedReminderDto { Deleted = true, Text = reminder.Text };
    }

    private static string Normalize(string? value) => string.Join(' ', (value ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
