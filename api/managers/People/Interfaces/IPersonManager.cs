using api.Data.Models;
using api.Managers.People.Dtos;
using api.Repositories.People.Dtos;

namespace api.Managers.People.Interfaces;

/// <summary>Personregistret (step 73): validering, grænserne og relationerne set fra hver person.</summary>
public interface IPersonManager
{
    /// <summary>Alle personer med alder og det, de er for brugeren, og om Læring og hukommelse er slået til.</summary>
    Task<PeopleOverviewDto> GetOverviewAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Én person med oplysningerne, de tekniske noter (step 78) og relationerne, eller null.</summary>
    Task<PersonDetailsDto?> GetAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Opretter en person med de første oplysninger og evt. relationen til brugeren selv.</summary>
    Task<PeopleResultDto<PersonDetailsDto>> CreateAsync(Guid userId, CreatePersonDto dto, CancellationToken cancellationToken = default);

    Task<PeopleResultDto<PersonDetailsDto>> UpdateAsync(Guid userId, Guid id, SavePersonDto dto, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tilføjer en oplysning eller en teknisk note (kind, step 78). Conflict, når den allerede står på personen (uden forskel på store og små bogstaver),
    /// eller personen har 200 oplysninger eller 50 tekniske noter.
    /// </summary>
    Task<PeopleResultDto<PersonFactDto>> AddFactAsync(Guid userId, Guid personId, string text, PersonFactSource source,
        PersonFactKind kind = PersonFactKind.Fact, CancellationToken cancellationToken = default);

    /// <summary>Retter teksten i en oplysning eller en teknisk note. Conflict, når den samme tekst står i en anden af samme slags.</summary>
    Task<PeopleResultDto<PersonFactDto>> UpdateFactAsync(Guid userId, Guid personId, Guid factId, string text, CancellationToken cancellationToken = default);

    Task<bool> DeleteFactAsync(Guid userId, Guid personId, Guid factId, CancellationToken cancellationToken = default);

    /// <summary>Tilføjer "otherPersonId er type for personId", fx at Jonas er Sofies far. Returneres set fra personId.</summary>
    Task<PeopleResultDto<PersonRelationViewDto>> AddRelationAsync(Guid userId, Guid personId, Guid otherPersonId, PersonRelationType type, string? label,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteRelationAsync(Guid userId, Guid personId, Guid relationId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Find person (step 75): personerne, query passer til (navne, også dem der ligner, relationsord som "datter", brugeren selv og ord i
    /// oplysningerne), med de oplysninger, der passer, først. En tom query giver alle personerne uden oplysninger. Højst maxResults (1-20).
    /// </summary>
    Task<List<PersonFoundDto>> FindAsync(Guid userId, string? query, int maxResults, CancellationToken cancellationToken = default);

    /// <summary>
    /// Én person til Vis person og Tilføj oplysning om person (step 75) ud fra id'et, "mig", navnet, fornavnet eller et kaldenavn, et relationsord
    /// ("min datter") eller et navn, der sikkert ligner. Ellers en fejl til modellen med de navne, der ligner, eller hvad den kan gøre.
    /// </summary>
    Task<PersonLookupDto> LookUpAsync(Guid userId, string? person, CancellationToken cancellationToken = default);

    /// <summary>Sletter hele registret (Privatliv og data) og returnerer antallet af personer.</summary>
    Task<int> DeleteAllAsync(Guid userId, CancellationToken cancellationToken = default);
}
