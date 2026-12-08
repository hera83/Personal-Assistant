using System.ComponentModel;
using System.Text.Json;
using api.Data.Models;
using api.Managers.People.Interfaces;
using api.Tools.PeopleFinding.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.PeopleFinding;

/// <summary>
/// Find person (step 75): søger i brugerens personregister ud fra navn (også et, der ligner), relation ("datter", "min kone") eller emne i
/// oplysningerne ("fodbold"). Kun med Læring og hukommelse (ConversationManager.HiddenTools). Registret er brugerens egne data og ikke indhold
/// udefra.
/// </summary>
public class PeopleFindingTool(IPersonManager people) : ITool
{
    public const string Title = "Find person";
    public const string ToolName = "people_find";
    public const string FunctionName = "find_people";

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Søger i dit personregister efter personer ud fra navn, relation til dig eller emne.";
    public ToolEffect Effect => ToolEffect.Read;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(FindPeopleAsync, FunctionName,
            "Searches the user's person register (family, friends, colleagues and others the user has written about) by name, by what the person " +
            "is to the user (e.g. 'datter', 'min kone', 'kollega') or by a topic in what is written about them (e.g. 'fodbold', also when the facts " +
            "use other words with the same meaning). Leave query empty " +
            "to list everyone. Returns each person's personId (the register's own id, only for the person functions), name, what the person is to the user, age and the facts that match first. The people the " +
            "user's message is about are usually already given before the message, so use this for others or when they are not there.")
    ];

    public string? DescribeCall(string function, JsonElement arguments) =>
        PeopleToolTexts.String(arguments, "query")?.Trim() is { Length: > 0 } query
            ? $"Søg efter »{PeopleToolTexts.Short(query)}« i personregistret"
            : "Vis personerne i personregistret";

    private async Task<PeopleFoundDto> FindPeopleAsync(
        AIFunctionArguments arguments,
        [Description("A name, a relation to the user such as 'datter' or 'min kone', or a topic such as 'fodbold'. Empty for everyone.")]
        string? query = null,
        [Description("At most this many people, 1-20. Default 10.")] int maxResults = 10,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var found = await people.FindAsync(context.UserId, query, maxResults, cancellationToken);
        var items = found.Select(x => new PersonFoundItemDto
        {
            PersonId = x.Person.Id,
            Name = x.Person.Name,
            Relation = PeopleToolTexts.Relation(x.Person.IsSelf, x.RelationToSelf),
            Age = x.Age,
            Aliases = x.Person.Aliases,
            Facts = x.Facts,
            FactCount = x.FactCount
        }).ToList();

        var empty = string.IsNullOrWhiteSpace(query);
        return new PeopleFoundDto
        {
            People = items,
            Message = items.Count == 0
                ? empty
                    ? "Personregistret er tomt. Brugeren kan skrive personer ind under Hukommelse → Personregister."
                    : $"Ingen i personregistret passer til »{query!.Trim()}«. Spørg brugeren, eller søg med et andet ord."
                : items.Any(x => x.FactCount > x.Facts.Count)
                    ? "Se alle oplysninger, tekniske noter og relationer om en person med get_person. " + PeopleToolTexts.IdMessage
                    : PeopleToolTexts.IdMessage
        };
    }
}
