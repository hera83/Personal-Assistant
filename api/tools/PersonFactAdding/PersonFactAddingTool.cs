using System.ComponentModel;
using System.Text.Json;
using api.Data.Models;
using api.Managers.People;
using api.Managers.People.Dtos;
using api.Managers.People.Interfaces;
using api.Tools.PeopleFinding;
using api.Tools.PersonFactAdding.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.PersonFactAdding;

/// <summary>
/// Tilføj oplysning om person (step 75): en oplysning om en bestemt person i personregistret med kilden Assistant. Spørger som standard ligesom
/// Husk, fordi registret kan have helbredsoplysninger, og brugeren skal se, hvad der gemmes. Kun med Læring og hukommelse.
/// </summary>
public class PersonFactAddingTool(IPersonManager people) : ITool
{
    public const string Title = "Tilføj oplysning om person";
    public const string ToolName = "people_add_fact";
    public const string FunctionName = "add_person_fact";

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Skriver en oplysning om en person i dit personregister.";
    public ToolEffect Effect => ToolEffect.Change;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(AddPersonFactAsync, FunctionName,
            "Adds a fact about a specific person to the user's person register, e.g. 'Går til fodbold om tirsdagen.' or an id in another system. " +
            "Use it when the user tells you something about a person in the register or asks you to remember it. Facts about the user go on 'mig'. " +
            "Create a new person with create_person first.")
    ];

    public string? DescribeCall(string function, JsonElement arguments)
    {
        var person = PeopleToolTexts.String(arguments, "person");
        return $"Tilføj oplysningen »{PeopleToolTexts.Short(PeopleToolTexts.String(arguments, "text"))}« om " +
               (PeopleToolTexts.IsSelf(person) ? "dig" : PeopleToolTexts.Short(person));
    }

    // Kortet viser navnet på personen, også når modellen gav id'et eller et relationsord.
    public async ValueTask<string?> DescribeCallAsync(string function, JsonElement arguments, ToolContext context, CancellationToken cancellationToken)
    {
        var lookup = await people.LookUpAsync(context.UserId, PeopleToolTexts.String(arguments, "person"), cancellationToken);
        return lookup.Person is null
            ? DescribeCall(function, arguments)
            : $"Tilføj oplysningen »{PeopleToolTexts.Short(PeopleToolTexts.String(arguments, "text"))}« om " +
              (lookup.Person.IsSelf ? "dig" : lookup.Person.Name);
    }

    private async Task<PersonFactAddedDto> AddPersonFactAsync(
        AIFunctionArguments arguments,
        [Description("The person's name as the user said it, a relation such as 'min datter', the personId from find_people, or 'mig' for the user.")]
        string person,
        [Description("The fact in Danish as one short sentence, e.g. 'Går til fodbold om tirsdagen.'")] string text,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var lookup = await people.LookUpAsync(context.UserId, person, cancellationToken);
        if (lookup.Person is null)
        {
            throw new ToolException(lookup.Error ?? "Personen findes ikke i personregistret.");
        }

        var result = await people.AddFactAsync(context.UserId, lookup.Person.Id, text ?? string.Empty, PersonFactSource.Assistant,
            PersonFactKind.Fact, cancellationToken);
        var name = lookup.Person.IsSelf ? "brugeren" : lookup.Person.Name;
        return result.Outcome switch
        {
            PeopleOutcome.Success => new PersonFactAddedDto
            {
                PersonId = lookup.Person.Id,
                Person = lookup.Person.Name,
                Text = result.Value!.Text,
                Status = "added",
                Message = $"Oplysningen står nu om {name} i personregistret, hvor brugeren kan se og rette den under Hukommelse → Personregister."
            },
            PeopleOutcome.Conflict when result.Message == PersonManager.AlreadyThere(PersonFactKind.Fact) => new PersonFactAddedDto
            {
                PersonId = lookup.Person.Id,
                Person = lookup.Person.Name,
                Text = PeopleToolTexts.Short(text),
                Status = "already_known",
                Message = $"Oplysningen stod allerede om {name} i personregistret."
            },
            PeopleOutcome.NotFound => throw new ToolException("Personen findes ikke længere i personregistret."),
            _ => throw new ToolException(result.Message ?? "Oplysningen kunne ikke gemmes.")
        };
    }
}
