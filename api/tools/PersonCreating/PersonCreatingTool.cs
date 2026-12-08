using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using api.Data.Models;
using api.Managers.People;
using api.Managers.People.Dtos;
using api.Managers.People.Interfaces;
using api.Repositories.People.Dtos;
using api.Tools.PeopleFinding;
using api.Tools.PersonCreating.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.PersonCreating;

/// <summary>
/// Opret person (step 75): en ny person i personregistret med det, personen er for brugeren, køn, fødselsdato, kaldenavne og de første
/// oplysninger (kilden Assistant). Findes navnet, beder fejlen modellen bruge Tilføj oplysning om person. Uden en person med Det er mig oprettes
/// personen uden relationen, og beskeden siger det. Spørger som standard. Kun med Læring og hukommelse.
/// </summary>
public class PersonCreatingTool(IPersonManager people) : ITool
{
    public const string Title = "Opret person";
    public const string ToolName = "people_create";
    public const string FunctionName = "create_person";

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Opretter en ny person i dit personregister.";
    public ToolEffect Effect => ToolEffect.Change;
    public bool ReturnsExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(CreatePersonAsync, FunctionName,
            "Creates a new person in the user's person register, e.g. when the user tells you about their neighbour or a new colleague and wants " +
            "you to remember them. Only for people who are not in the register: add facts to existing people with add_person_fact.")
    ];

    public string? DescribeCall(string function, JsonElement arguments)
    {
        var name = PeopleToolTexts.Short(PeopleToolTexts.String(arguments, "name"));
        var relation = PersonRelationWords.Parse(PeopleToolTexts.String(arguments, "relation")) is { } parsed
            ? PersonTexts.WithYour(PersonTexts.RelationWord(parsed.Type, parsed.Gender, parsed.Label))
            : null;
        var facts = Facts(arguments);
        return $"Opret {name}" + (relation is null ? string.Empty : $" ({relation})") + " i personregistret" +
               (facts.Count switch { 0 => string.Empty, 1 => $" med oplysningen »{PeopleToolTexts.Short(facts[0])}«", _ => $" med {facts.Count} oplysninger" });
    }

    private async Task<PersonCreatedDto> CreatePersonAsync(
        AIFunctionArguments arguments,
        [Description("The person's full name, e.g. 'Jens Hansen'.")] string name,
        [Description("What the person is to the user in Danish, e.g. 'nabo', 'datter', 'kollega' or 'svigermor'. Empty if unknown.")]
        string? relation = null,
        [Description("'female', 'male' or empty if unknown.")] string? gender = null,
        [Description("Birth date as YYYY-MM-DD, or empty if unknown.")] string? birthDate = null,
        [Description("Nicknames separated by commas, or empty.")] string? aliases = null,
        [Description("Facts about the person in Danish, one short sentence each.")] string[]? facts = null,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var clean = PersonTexts.Clean(name);
        if (clean.Length == 0)
        {
            throw new ToolException("Skriv personens navn.");
        }

        var overview = await people.GetOverviewAsync(context.UserId, cancellationToken);
        if (overview.People.FirstOrDefault(x => string.Equals(x.Person.Name, clean, StringComparison.CurrentCultureIgnoreCase)) is { } existing)
        {
            throw new ToolException($"{existing.Person.Name} findes allerede i personregistret (id {existing.Person.Id}). " +
                                    "Tilføj nye oplysninger med add_person_fact i stedet.");
        }

        DateOnly? born = null;
        if (!string.IsNullOrWhiteSpace(birthDate))
        {
            if (!DateOnly.TryParseExact(birthDate.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            {
                throw new ToolException("Fødselsdatoen skal skrives som YYYY-MM-DD, fx 2014-05-03. Udelad den, hvis den ikke kendes.");
            }

            born = parsed;
        }

        var relationWord = PersonRelationWords.Parse(relation);
        var hasSelf = overview.People.Any(x => x.Person.IsSelf);
        var dto = new CreatePersonDto
        {
            Person = new SavePersonDto
            {
                Name = clean,
                Aliases = (aliases ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
                Gender = PeopleToolTexts.Gender(gender) ?? relationWord?.Gender ?? PersonGender.Unknown,
                BirthDate = born
            },
            Facts = (facts ?? []).ToList(),
            FactSource = PersonFactSource.Assistant,
            RelationToSelf = hasSelf ? relationWord?.Type : null,
            RelationToSelfLabel = hasSelf ? relationWord?.Label : null
        };

        var result = await people.CreateAsync(context.UserId, dto, cancellationToken);
        if (result.Outcome != PeopleOutcome.Success || result.Value is null)
        {
            throw new ToolException(result.Message ?? "Personen kunne ikke oprettes.");
        }

        var created = result.Value;
        var withoutRelation = relationWord is not null && !hasSelf;
        return new PersonCreatedDto
        {
            PersonId = created.Person.Id,
            Name = created.Person.Name,
            Relation = PeopleToolTexts.Relation(created.Person.IsSelf, created.RelationToSelf),
            Age = created.Age,
            FactCount = created.Facts.Count,
            Message = $"{created.Person.Name} er oprettet i personregistret, hvor brugeren kan se og rette personen under Hukommelse → Personregister." +
                      (withoutRelation
                          ? " Relationen til brugeren er ikke gemt, fordi brugeren ikke har markeret sig selv med Det er mig i personregistret. Sig det til brugeren."
                          : string.Empty)
        };
    }

    private static List<string> Facts(JsonElement arguments) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty("facts", out var value) && value.ValueKind == JsonValueKind.Array
            ? value.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString() ?? string.Empty)
                .Where(x => x.Trim().Length > 0).ToList()
            : [];
}
