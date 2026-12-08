using api.Data.Models;
using api.Infrastructure.AiAdapters;
using api.Infrastructure.Realtime;
using api.Managers.People.Dtos;
using api.Managers.People.Interfaces;
using api.Repositories.ModelRoles.Interfaces;
using api.Repositories.People.Dtos;
using api.Repositories.People.Interfaces;
using api.Repositories.UserSettings.Interfaces;

namespace api.Managers.People;

/// <summary>
/// Personregistret (step 73). Brugeren fodrer det med personer, oplysninger og relationer, og assistenten slår op i det (step 75), når
/// Læring og hukommelse er slået til. Registret kan altid ses, rettes og slettes. Find person søger også efter betydning med rollen Embeddings
/// (step 76, EmbeddingQuery).
/// </summary>
public partial class PersonManager(
    IPersonRepository people,
    IUserSettingRepository userSettings,
    IModelRoleRepository modelRoles,
    AiAdapterFactory adapters,
    VoiceActivity voiceActivity,
    IConfiguration configuration,
    TimeProvider time,
    ILogger<PersonManager> logger) : IPersonManager
{
    /// <summary>Så mange personer kan en bruger have.</summary>
    public const int MaxPeople = 500;

    /// <summary>Så mange oplysninger kan en person have.</summary>
    public const int MaxFactsPerPerson = 200;

    /// <summary>Så mange tekniske noter kan en person have (step 78). Noterne er korte opskrifter, og en forkert note erstattes.</summary>
    public const int MaxTechnicalNotesPerPerson = 50;

    public const int MaxNameLength = 200;
    public const int MaxAliasesLength = 500;
    public const int MaxFactLength = 1000;
    public const int MaxLabelLength = 50;

    private static readonly DateOnly EarliestBirthDate = new(1900, 1, 1);

    public async Task<PeopleOverviewDto> GetOverviewAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var all = await people.GetAllAsync(userId, cancellationToken);
        var self = all.FirstOrDefault(x => x.IsSelf);
        var relationsToSelf = self is null ? [] : await people.GetRelationsAsync(userId, self.Id, cancellationToken);
        var byId = all.ToDictionary(x => x.Id);
        var today = Today();

        return new PeopleOverviewDto
        {
            LearningAndMemory = await LearningAndMemoryAsync(userId, cancellationToken),
            People = all.Select(person => new PersonSummaryDto
            {
                Person = person,
                Age = PersonTexts.Age(person.BirthDate, today),
                RelationToSelf = RelationToSelf(person, self, relationsToSelf, byId)
            }).ToList()
        };
    }

    public async Task<PersonDetailsDto?> GetAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var all = await people.GetAllAsync(userId, cancellationToken);
        var person = all.FirstOrDefault(x => x.Id == id);
        if (person is null)
        {
            return null;
        }

        var byId = all.ToDictionary(x => x.Id);
        var relations = await people.GetRelationsAsync(userId, id, cancellationToken);
        var self = all.FirstOrDefault(x => x.IsSelf);
        var facts = await people.GetFactsAsync(userId, id, cancellationToken);
        return new PersonDetailsDto
        {
            LearningAndMemory = await LearningAndMemoryAsync(userId, cancellationToken),
            Person = person,
            Age = PersonTexts.Age(person.BirthDate, Today()),
            RelationToSelf = RelationToSelf(person, self, relations, byId),
            Facts = facts.Where(x => x.Kind == PersonFactKind.Fact).ToList(),
            TechnicalNotes = facts.Where(x => x.Kind == PersonFactKind.Technical).ToList(),
            Relations = relations.Select(x => PersonTexts.View(x, id, byId)).ToList()
        };
    }

    public async Task<PeopleResultDto<PersonDetailsDto>> CreateAsync(Guid userId, CreatePersonDto dto, CancellationToken cancellationToken = default)
    {
        var invalid = Clean(dto.Person);
        if (invalid is not null)
        {
            return invalid;
        }

        var facts = new List<string>();
        foreach (var fact in dto.Facts.Select(PersonTexts.Clean).Where(x => x.Length > 0))
        {
            if (fact.Length > MaxFactLength)
            {
                return PeopleResultDto<PersonDetailsDto>.Invalid("Facts", $"En oplysning må højst være {MaxFactLength} tegn.");
            }

            if (!facts.Contains(fact, StringComparer.OrdinalIgnoreCase))
            {
                facts.Add(fact);
            }
        }

        if (facts.Count > MaxFactsPerPerson)
        {
            return PeopleResultDto<PersonDetailsDto>.Invalid("Facts", $"En person kan højst have {MaxFactsPerPerson} oplysninger.");
        }

        if (await people.CountAsync(userId, cancellationToken) >= MaxPeople)
        {
            return PeopleResultDto<PersonDetailsDto>.Conflict(
                $"Personregistret har allerede {MaxPeople} personer, som er det højeste. Slet nogle, før du opretter flere.");
        }

        if (dto.RelationToSelf is not null)
        {
            if (dto.Person.IsSelf)
            {
                return PeopleResultDto<PersonDetailsDto>.Invalid("RelationToSelf", "Du kan ikke have en relation til dig selv.");
            }

            var label = CleanLabel(dto.RelationToSelf.Value, dto.RelationToSelfLabel, out var labelError);
            if (labelError is not null)
            {
                return PeopleResultDto<PersonDetailsDto>.Invalid("RelationToSelfLabel", labelError);
            }

            if (await people.GetSelfAsync(userId, cancellationToken) is null)
            {
                return PeopleResultDto<PersonDetailsDto>.Conflict(
                    "Du har ikke markeret dig selv i personregistret endnu. Opret dig selv med Det er mig først, så kan andre knyttes til dig.");
            }

            dto.RelationToSelfLabel = label;
        }

        dto.Facts = facts;
        var created = await people.CreateAsync(userId, dto, cancellationToken);
        return PeopleResultDto<PersonDetailsDto>.Success((await GetAsync(userId, created.Id, cancellationToken))!);
    }

    public async Task<PeopleResultDto<PersonDetailsDto>> UpdateAsync(Guid userId, Guid id, SavePersonDto dto, CancellationToken cancellationToken = default)
    {
        var invalid = Clean(dto);
        if (invalid is not null)
        {
            return invalid;
        }

        var updated = await people.UpdateAsync(userId, id, dto, cancellationToken);
        return updated is null
            ? PeopleResultDto<PersonDetailsDto>.NotFound()
            : PeopleResultDto<PersonDetailsDto>.Success((await GetAsync(userId, id, cancellationToken))!);
    }

    public Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        people.DeleteAsync(userId, id, cancellationToken);

    public async Task<PeopleResultDto<PersonFactDto>> AddFactAsync(Guid userId, Guid personId, string text, PersonFactSource source,
        PersonFactKind kind = PersonFactKind.Fact, CancellationToken cancellationToken = default)
    {
        var fact = PersonTexts.Clean(text);
        if (ValidateFact(fact, kind) is { } invalid)
        {
            return invalid;
        }

        if (await people.GetByIdAsync(userId, personId, cancellationToken) is null)
        {
            return PeopleResultDto<PersonFactDto>.NotFound();
        }

        // Oplysningerne og de tekniske noter har hver deres dubletter og grænse (step 78).
        var existing = (await people.GetFactsAsync(userId, personId, cancellationToken)).Where(x => x.Kind == kind).ToList();
        if (existing.Any(x => string.Equals(x.Text, fact, StringComparison.OrdinalIgnoreCase)))
        {
            return PeopleResultDto<PersonFactDto>.Conflict(AlreadyThere(kind));
        }

        if (kind == PersonFactKind.Technical && existing.Count >= MaxTechnicalNotesPerPerson)
        {
            return PeopleResultDto<PersonFactDto>.Conflict(
                $"Personen har allerede {MaxTechnicalNotesPerPerson} tekniske noter, som er det højeste. Erstat eller slet nogle, før du tilføjer flere.");
        }

        if (kind == PersonFactKind.Fact && existing.Count >= MaxFactsPerPerson)
        {
            return PeopleResultDto<PersonFactDto>.Conflict(
                $"Personen har allerede {MaxFactsPerPerson} oplysninger, som er det højeste. Saml eller slet nogle, før du tilføjer flere.");
        }

        var created = await people.AddFactAsync(userId, personId, fact, source, kind, cancellationToken);
        return created is null ? PeopleResultDto<PersonFactDto>.NotFound() : PeopleResultDto<PersonFactDto>.Success(created);
    }

    /// <summary>Beskeden, når en oplysning eller en teknisk note allerede står på personen. Værktøjerne genkender den.</summary>
    public static string AlreadyThere(PersonFactKind kind) =>
        kind == PersonFactKind.Technical ? "Den tekniske note står allerede på personen." : "Oplysningen står allerede på personen.";

    public async Task<PeopleResultDto<PersonFactDto>> UpdateFactAsync(Guid userId, Guid personId, Guid factId, string text,
        CancellationToken cancellationToken = default)
    {
        var existing = await people.GetFactsAsync(userId, personId, cancellationToken);
        var current = existing.FirstOrDefault(x => x.Id == factId);
        if (current is null)
        {
            return PeopleResultDto<PersonFactDto>.NotFound();
        }

        var fact = PersonTexts.Clean(text);
        if (ValidateFact(fact, current.Kind) is { } invalid)
        {
            return invalid;
        }

        if (existing.Any(x => x.Id != factId && x.Kind == current.Kind && string.Equals(x.Text, fact, StringComparison.OrdinalIgnoreCase)))
        {
            return PeopleResultDto<PersonFactDto>.Conflict(AlreadyThere(current.Kind));
        }

        var updated = await people.UpdateFactAsync(userId, personId, factId, fact, cancellationToken);
        return updated is null ? PeopleResultDto<PersonFactDto>.NotFound() : PeopleResultDto<PersonFactDto>.Success(updated);
    }

    public Task<bool> DeleteFactAsync(Guid userId, Guid personId, Guid factId, CancellationToken cancellationToken = default) =>
        people.DeleteFactAsync(userId, personId, factId, cancellationToken);

    public async Task<PeopleResultDto<PersonRelationViewDto>> AddRelationAsync(Guid userId, Guid personId, Guid otherPersonId, PersonRelationType type,
        string? label, CancellationToken cancellationToken = default)
    {
        if (personId == otherPersonId)
        {
            return PeopleResultDto<PersonRelationViewDto>.Invalid("OtherPersonId", "En person kan ikke have en relation til sig selv.");
        }

        var cleanLabel = CleanLabel(type, label, out var labelError);
        if (labelError is not null)
        {
            return PeopleResultDto<PersonRelationViewDto>.Invalid("Label", labelError);
        }

        // Gemt som "den anden er type for personen", så ordet passer, når relationen vises på personens side.
        var result = await people.AddRelationAsync(userId, new CreatePersonRelationDto
        {
            PersonId = otherPersonId,
            RelatedPersonId = personId,
            Type = type,
            Label = cleanLabel
        }, cancellationToken);

        switch (result.Outcome)
        {
            case AddPersonRelationOutcome.NotFound:
                return PeopleResultDto<PersonRelationViewDto>.NotFound();
            case AddPersonRelationOutcome.Exists:
                return PeopleResultDto<PersonRelationViewDto>.Conflict("De to personer har allerede en relation. Slet den, før du laver en ny.");
        }

        var byId = (await people.GetAllAsync(userId, cancellationToken)).ToDictionary(x => x.Id);
        return PeopleResultDto<PersonRelationViewDto>.Success(PersonTexts.View(result.Relation!, personId, byId));
    }

    public Task<bool> DeleteRelationAsync(Guid userId, Guid personId, Guid relationId, CancellationToken cancellationToken = default) =>
        people.DeleteRelationAsync(userId, personId, relationId, cancellationToken);

    public Task<int> DeleteAllAsync(Guid userId, CancellationToken cancellationToken = default) =>
        people.DeleteAllForUserAsync(userId, cancellationToken);

    private DateOnly Today() => PersonTexts.Today(time.GetUtcNow().UtcDateTime, time.LocalTimeZone);

    private async Task<bool> LearningAndMemoryAsync(Guid userId, CancellationToken cancellationToken) =>
        (await userSettings.GetAsync(userId, cancellationToken)).LearningAndMemory;

    // Det, personen er for brugeren selv, fx "datter". Null for brugeren selv og uden en relation til brugeren.
    private static string? RelationToSelf(PersonDto person, PersonDto? self, List<PersonRelationDto> relations,
        IReadOnlyDictionary<Guid, PersonDto> byId)
    {
        if (self is null || person.Id == self.Id)
        {
            return null;
        }

        var relation = relations.FirstOrDefault(x =>
            (x.PersonId == person.Id && x.RelatedPersonId == self.Id) || (x.PersonId == self.Id && x.RelatedPersonId == person.Id));
        if (relation is null)
        {
            return null;
        }

        var view = PersonTexts.View(relation, self.Id, byId);
        return view.Word.Length > 0 ? view.Word : view.Sentence;
    }

    // Renser felterne i dto'en og returnerer en fejl, eller null, når de er gyldige.
    private PeopleResultDto<PersonDetailsDto>? Clean(SavePersonDto dto)
    {
        dto.Name = PersonTexts.Clean(dto.Name);
        if (dto.Name.Length == 0)
        {
            return PeopleResultDto<PersonDetailsDto>.Invalid("Name", "Skriv personens navn.");
        }

        if (dto.Name.Length > MaxNameLength)
        {
            return PeopleResultDto<PersonDetailsDto>.Invalid("Name", $"Navnet må højst være {MaxNameLength} tegn.");
        }

        var aliases = new List<string>();
        foreach (var alias in dto.Aliases.SelectMany(x => x.Split(',')).Select(PersonTexts.Clean).Where(x => x.Length > 0))
        {
            if (!string.Equals(alias, dto.Name, StringComparison.OrdinalIgnoreCase) && !aliases.Contains(alias, StringComparer.OrdinalIgnoreCase))
            {
                aliases.Add(alias);
            }
        }

        dto.Aliases = aliases;
        if (string.Join(", ", aliases).Length > MaxAliasesLength)
        {
            return PeopleResultDto<PersonDetailsDto>.Invalid("Aliases", $"Kaldenavnene må højst være {MaxAliasesLength} tegn tilsammen.");
        }

        if (dto.BirthDate is { } birthDate)
        {
            if (birthDate > Today())
            {
                return PeopleResultDto<PersonDetailsDto>.Invalid("BirthDate", "Fødselsdatoen kan ikke ligge i fremtiden.");
            }

            if (birthDate < EarliestBirthDate)
            {
                return PeopleResultDto<PersonDetailsDto>.Invalid("BirthDate", "Fødselsdatoen skal være 1. januar 1900 eller senere.");
            }
        }

        return null;
    }

    private static PeopleResultDto<PersonFactDto>? ValidateFact(string fact, PersonFactKind kind = PersonFactKind.Fact) =>
        fact.Length == 0 ? PeopleResultDto<PersonFactDto>.Invalid("Text", kind == PersonFactKind.Technical ? "Skriv noten." : "Skriv oplysningen.")
        : fact.Length > MaxFactLength ? PeopleResultDto<PersonFactDto>.Invalid("Text",
            kind == PersonFactKind.Technical ? $"En teknisk note må højst være {MaxFactLength} tegn." : $"En oplysning må højst være {MaxFactLength} tegn.")
        : null;

    // Betegnelsen gælder kun Other, og der skal den være der.
    private static string? CleanLabel(PersonRelationType type, string? label, out string? error)
    {
        error = null;
        if (type != PersonRelationType.Other)
        {
            return null;
        }

        var clean = PersonTexts.Clean(label);
        if (clean.Length == 0)
        {
            error = "Skriv, hvad personen er, fx nabo eller tandlæge.";
        }
        else if (clean.Length > MaxLabelLength)
        {
            error = $"Betegnelsen må højst være {MaxLabelLength} tegn.";
        }

        return clean;
    }
}
