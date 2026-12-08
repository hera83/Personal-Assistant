using System.ComponentModel;
using System.Text.Json;
using api.Data.Models;
using api.Managers.People;
using api.Managers.People.Dtos;
using api.Managers.People.Interfaces;
using api.Tools.PeopleFinding;
using api.Tools.TechnicalNotes.Dtos;
using Microsoft.Extensions.AI;

namespace api.Tools.TechnicalNotes;

/// <summary>
/// Tekniske noter (step 78): assistentens egne hjælpenoter på en person i personregistret, fx et id i en ekstern MCP-server, og hvilke funktioner der
/// giver hvad. Noter om en ekstern funktion, der ikke hører til en bestemt person, står på brugeren selv. Brugeren har bedt om, at assistenten gemmer
/// dem uden at spørge, så standarden er Tillad automatisk (DefaultMode), og værktøjet spørger heller ikke efter indhold udefra
/// (ConfirmAfterExternalContent), som Arbejdsmappe (step 52): noterne skrives typisk lige efter et kald til en MCP-server. Brugeren kan se, rette og
/// slette dem på personens side, og hvert kald står i adgangsloggen (Effect Change). Kun med Læring og hukommelse.
/// </summary>
public class TechnicalNotesTool(IPersonManager people) : ITool
{
    public const string Title = "Tekniske noter";
    public const string ToolName = "people_technical_notes";
    public const string SaveFunction = "save_technical_note";
    public const string DeleteFunction = "delete_technical_note";

    private IReadOnlyList<AIFunction>? _functions;

    public string Name => ToolName;
    public string DisplayName => Title;
    public string Description => "Assistentens egne tekniske noter på en person i dit personregister, fx et id i en MCP-server, og hvordan det bruges. " +
                                 "Assistenten skriver dem selv uden at spørge, og du kan se, rette og slette dem på personens side.";
    public ToolEffect Effect => ToolEffect.Change;
    public ToolPermissionMode DefaultMode => ToolPermissionMode.Allow;
    public bool ReturnsExternalContent => false;
    public bool ConfirmAfterExternalContent => false;

    public IReadOnlyList<AIFunction> Functions => _functions ??=
    [
        AIFunctionFactory.Create(SaveAsync, SaveFunction,
            "Saves a technical note for YOURSELF on a person in the user's person register: an id in another system and how to use the functions, e.g. " +
            "'Dexcom: member id 0f3c…; values with dexcom_family_get_values (id), statistics with dexcom_family_get_statistics.' Save it without asking " +
            "when you have found out how to do something for a person, so you can do it directly next time. Notes about an external service that " +
            "belong to no specific person go on 'mig'. Replace a wrong or outdated note with replaces instead of adding a new one."),
        AIFunctionFactory.Create(DeleteAsync, DeleteFunction,
            "Deletes one of your technical notes on a person, e.g. one that is wrong. The noteId of each note is in get_person.")
    ];

    public string? DescribeCall(string function, JsonElement arguments)
    {
        var person = PeopleToolTexts.String(arguments, "person");
        var who = PeopleToolTexts.IsSelf(person) ? "dig" : PeopleToolTexts.Short(person);
        return function == DeleteFunction
            ? $"Slet en teknisk note om {who}"
            : $"Gem den tekniske note »{PeopleToolTexts.Short(PeopleToolTexts.String(arguments, "text"))}« om {who}";
    }

    private async Task<TechnicalNoteSavedDto> SaveAsync(
        AIFunctionArguments arguments,
        [Description("The person's name as the user said it, a relation such as 'min datter', the personId from find_people, or 'mig' for the user.")]
        string person,
        [Description("The note in Danish: the id or value, the system and which functions to use with which arguments. At most 1000 characters.")]
        string text,
        [Description("Optional: the noteId of a technical note on the same person (from get_person) that this note replaces.")]
        string? replaces = null,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var details = await FindAsync(context.UserId, person, cancellationToken);
        var name = details.Person.IsSelf ? "brugeren" : details.Person.Name;

        if (!string.IsNullOrWhiteSpace(replaces))
        {
            var old = Note(details, replaces);
            var updated = await people.UpdateFactAsync(context.UserId, details.Person.Id, old.Id, text ?? string.Empty, cancellationToken);
            return updated.Outcome switch
            {
                PeopleOutcome.Success => Result(details, updated.Value!.Id, updated.Value.Text, "replaced",
                    $"Den tekniske note om {name} er erstattet. Brugeren kan se den på personens side under Hukommelse → Personregister."),
                PeopleOutcome.NotFound => throw new ToolException("Noten findes ikke længere. Se id'erne med get_person."),
                _ => throw new ToolException(updated.Message ?? "Noten kunne ikke gemmes.")
            };
        }

        var result = await people.AddFactAsync(context.UserId, details.Person.Id, text ?? string.Empty, PersonFactSource.Assistant,
            PersonFactKind.Technical, cancellationToken);
        return result.Outcome switch
        {
            PeopleOutcome.Success => Result(details, result.Value!.Id, result.Value.Text, "saved",
                $"Den tekniske note står nu om {name}, og du får den næste gang, beskeden handler om {(details.Person.IsSelf ? "brugeren" : name)}."),
            PeopleOutcome.Conflict when result.Message == PersonManager.AlreadyThere(PersonFactKind.Technical) =>
                Result(details, details.TechnicalNotes.FirstOrDefault(x => string.Equals(x.Text, text?.Trim(), StringComparison.OrdinalIgnoreCase))?.Id ?? Guid.Empty,
                    PeopleToolTexts.Short(text), "already_known", $"Noten stod allerede om {name}."),
            PeopleOutcome.NotFound => throw new ToolException("Personen findes ikke længere i personregistret."),
            _ => throw new ToolException(result.Message ?? "Noten kunne ikke gemmes.")
        };
    }

    private async Task<TechnicalNoteSavedDto> DeleteAsync(
        AIFunctionArguments arguments,
        [Description("The person's name as the user said it, a relation such as 'min datter', the personId from find_people, or 'mig' for the user.")]
        string person,
        [Description("The noteId of the technical note (from get_person).")] string note,
        CancellationToken cancellationToken = default)
    {
        var context = ToolContext.From(arguments);
        var details = await FindAsync(context.UserId, person, cancellationToken);
        var old = Note(details, note);
        if (!await people.DeleteFactAsync(context.UserId, details.Person.Id, old.Id, cancellationToken))
        {
            throw new ToolException("Noten findes ikke længere. Se id'erne med get_person.");
        }

        return Result(details, old.Id, old.Text, "deleted", "Den tekniske note er slettet.");
    }

    private async Task<PersonDetailsDto> FindAsync(Guid userId, string? person, CancellationToken cancellationToken)
    {
        var lookup = await people.LookUpAsync(userId, person, cancellationToken);
        return (lookup.Person is null ? null : await people.GetAsync(userId, lookup.Person.Id, cancellationToken))
               ?? throw new ToolException(lookup.Error ?? "Personen findes ikke i personregistret.");
    }

    // Kun en af personens tekniske noter. Brugerens oplysninger kan værktøjet aldrig rette eller slette.
    private static Repositories.People.Dtos.PersonFactDto Note(PersonDetailsDto details, string? id) =>
        Guid.TryParse(id?.Trim(), out var noteId) && details.TechnicalNotes.FirstOrDefault(x => x.Id == noteId) is { } note
            ? note
            : throw new ToolException($"{details.Person.Name} har ingen teknisk note med id'et »{PeopleToolTexts.Short(id)}«. Se id'erne med get_person.");

    private static TechnicalNoteSavedDto Result(PersonDetailsDto details, Guid noteId, string text, string status, string message) => new()
    {
        PersonId = details.Person.Id,
        Person = details.Person.Name,
        NoteId = noteId,
        Text = text,
        Status = status,
        Message = message
    };
}
