using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using api.Data.Models;
using api.Managers.People.Interfaces;
using api.Tools.PeopleFinding;
using api.Tools.PeopleReading.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.PeopleReading;

/// <summary>
/// Vis person (step 75): alt om én person i brugerens personregister ud fra navnet, id'et, et relationsord eller "mig". Et navn, der sikkert ligner,
/// bruges, og ellers foreslår fejlen de navne, der ligner. Kun med Læring og hukommelse. Registret er brugerens egne data og ikke indhold udefra.
/// </summary>
public class PeopleReadingTool(IPersonManager people) : ITool
{
    public const string Title = "Vis person";
    public const string ToolName = "people_get";
    public const string FunctionName = "get_person";

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Viser alt, der står om én person i dit personregister.";
    public ToolEffect Effect => ToolEffect.Read;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(GetPersonAsync, FunctionName,
            "Returns everything in the user's person register about one person: name, nicknames, age, birth date, what the person is to the user, " +
            "all facts (e.g. ids in other systems), your own technical notes with their noteId and the relations to other people. personId is the register's " +
            "own id and only works in the person functions. Use 'mig' for the user.")
    ];

    public string? DescribeCall(string function, JsonElement arguments) =>
        PeopleToolTexts.String(arguments, "person") is var person && PeopleToolTexts.IsSelf(person)
            ? "Vis dine oplysninger fra personregistret"
            : $"Vis {PeopleToolTexts.Short(person)} fra personregistret";

    private async Task<PersonShownDto> GetPersonAsync(
        AIFunctionArguments arguments,
        [Description("The person's name as the user said it, a relation such as 'min datter', the personId from find_people, or 'mig' for the user.")]
        string person,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var lookup = await people.LookUpAsync(context.UserId, person, cancellationToken);
        var details = lookup.Person is null ? null : await people.GetAsync(context.UserId, lookup.Person.Id, cancellationToken);
        if (details is null)
        {
            throw new ToolException(lookup.Error ?? "Personen findes ikke i personregistret.");
        }

        return new PersonShownDto
        {
            PersonId = details.Person.Id,
            Name = details.Person.Name,
            Aliases = details.Person.Aliases,
            Gender = PeopleToolTexts.GenderText(details.Person.Gender),
            BirthDate = details.Person.BirthDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            Age = details.Age,
            IsUser = details.Person.IsSelf,
            Relation = PeopleToolTexts.Relation(details.Person.IsSelf, details.RelationToSelf),
            Facts = details.Facts.Select(x => x.Text).ToList(),
            TechnicalNotes = details.TechnicalNotes.Select(x => new TechnicalNoteItemDto { NoteId = x.Id, Text = x.Text }).ToList(),
            Relations = details.Relations.Select(x => x.Sentence).ToList(),
            Message = (lookup.MatchedFrom is null ? string.Empty : $"»{lookup.MatchedFrom}« er {details.Person.Name}. ") +
                      PeopleToolTexts.IdMessage
        };
    }
}
