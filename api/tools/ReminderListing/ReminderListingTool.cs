using System.Text.Json;
using api.Data.Models;
using api.Repositories.Reminders.Interfaces;
using api.Tools.ReminderCreating;
using api.Tools.ReminderListing.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.ReminderListing;

/// <summary>Vis påmindelser (step 19): brugerens aktive påmindelser med tidspunkt i dansk tid og gentagelse. Læser kun.</summary>
public class ReminderListingTool(IReminderRepository reminders, TimeProvider time) : ITool
{
    public const string Title = "Vis påmindelser";
    public const string ToolName = "reminders_list";

    /// <summary>Så mange påmindelser får modellen højst.</summary>
    public const int MaxReminders = 50;

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Viser dine aktive påmindelser med tidspunkt og gentagelse.";
    public ToolEffect Effect => ToolEffect.Read;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(ListRemindersAsync, "list_reminders",
            "Lists the user's active reminders, the next first, with id, text, Danish local due time (YYYY-MM-DDTHH:mm) and recurrence.")
    ];

    public string? DescribeCall(string function, JsonElement arguments) => null;

    private async Task<ReminderListDto> ListRemindersAsync(AIFunctionArguments arguments, CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var zone = time.LocalTimeZone;
        var active = (await reminders.GetForUserAsync(context.UserId, cancellationToken)).Where(x => x.Status == ReminderStatus.Active).ToList();
        return new ReminderListDto
        {
            Count = active.Count,
            Reminders = active.Take(MaxReminders).Select(x => new ReminderListItemDto
            {
                ReminderId = x.Id,
                Text = x.Text,
                DueAt = ReminderToolTexts.Local(x.DueAt, zone),
                Weekday = ReminderToolTexts.Weekday(x.DueAt, zone),
                Recurrence = ReminderToolTexts.Name(x.Recurrence)
            }).ToList()
        };
    }
}
