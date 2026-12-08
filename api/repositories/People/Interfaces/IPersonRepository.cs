using api.Data.Models;
using api.Infrastructure.AiAdapters.Dtos;
using api.Repositories.People.Dtos;

namespace api.Repositories.People.Interfaces;

/// <summary>Brugerens personregister (step 73): personerne, deres oplysninger og relationerne mellem dem. Alt er bruger-ejet.</summary>
public interface IPersonRepository
{
    /// <summary>Alle brugerens personer, brugeren selv først og så efter navn, med antallet af oplysninger.</summary>
    Task<List<PersonDto>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<PersonDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Den person, der er brugeren selv (IsSelf), eller null.</summary>
    Task<PersonDto?> GetSelfAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Personens oplysninger og tekniske noter (Kind), ældste først.</summary>
    Task<List<PersonFactDto>> GetFactsAsync(Guid userId, Guid personId, CancellationToken cancellationToken = default);

    /// <summary>Personens relationer i begge retninger.</summary>
    Task<List<PersonRelationDto>> GetRelationsAsync(Guid userId, Guid personId, CancellationToken cancellationToken = default);

    /// <summary>Hele registret: personerne, oplysningerne (også de tekniske noter, Kind) og relationerne. Til samtalen og siderne.</summary>
    Task<PersonRegisterDto> GetRegisterAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<int> CountAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Opretter personen med oplysningerne og evt. relationen til brugeren selv i én gemning. Er personen brugeren selv, fjernes IsSelf fra den,
    /// der var det før. Uden en person med IsSelf gemmes relationen til brugeren ikke (manageren tjekker det først).
    /// </summary>
    Task<PersonDto> CreateAsync(Guid userId, CreatePersonDto dto, CancellationToken cancellationToken = default);

    /// <summary>Retter personen, eller null, når den ikke findes. IsSelf fjernes fra den, der var brugeren før.</summary>
    Task<PersonDto?> UpdateAsync(Guid userId, Guid id, SavePersonDto dto, CancellationToken cancellationToken = default);

    /// <summary>Sletter personen med oplysningerne og relationerne.</summary>
    Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Tilføjer en oplysning eller en teknisk note (kind, step 78), eller null, når personen ikke findes.</summary>
    Task<PersonFactDto?> AddFactAsync(Guid userId, Guid personId, string text, PersonFactSource source,
        PersonFactKind kind = PersonFactKind.Fact, CancellationToken cancellationToken = default);

    /// <summary>Retter en oplysnings tekst, eller null, når den ikke findes hos personen.</summary>
    Task<PersonFactDto?> UpdateFactAsync(Guid userId, Guid personId, Guid factId, string text, CancellationToken cancellationToken = default);

    Task<bool> DeleteFactAsync(Guid userId, Guid personId, Guid factId, CancellationToken cancellationToken = default);

    /// <summary>NotFound, når en af personerne ikke er brugerens, og Exists, når parret allerede har en relation i en af retningerne.</summary>
    Task<AddPersonRelationResultDto> AddRelationAsync(Guid userId, CreatePersonRelationDto dto, CancellationToken cancellationToken = default);

    /// <summary>Sletter en af personens relationer (i begge retninger).</summary>
    Task<bool> DeleteRelationAsync(Guid userId, Guid personId, Guid relationId, CancellationToken cancellationToken = default);

    /// <summary>Sletter hele brugerens register og returnerer antallet af personer.</summary>
    Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Så meget mere end gennemsnittet af brugerens oplysninger en oplysning skal ligne beskeden (step 77, VectorMath.RankAboveAverage). Målt med
    /// embeddinggemma-2:440m på et opdigtet register med 17 oplysninger og 45 beskeder: støjen lå højst 0,066 over gennemsnittet og de rigtige fund
    /// 0,07-0,18. Med kun grænsen 0,72 kom der 124 forkerte oplysninger med til 23 beskeder uden personer.
    /// </summary>
    const double MinSimilarityMargin = 0.07;

    /// <summary>Med færre oplysninger end dette siger gennemsnittet for lidt, og personerne findes kun med ord.</summary>
    const int MinFactsForSimilarity = 4;

    /// <summary>
    /// Brugerens oplysninger, hvis embedding ligner vektoren mindst vector.MinSimilarity og mindst MinSimilarityMargin mere end gennemsnittet af
    /// brugerens oplysninger, bedste først og højst take (step 76 og 77). Kun embeddings fra vektorens model og kun med mindst MinFactsForSimilarity.
    /// </summary>
    Task<List<(Guid FactId, float Similarity)>> GetSimilarFactsAsync(Guid userId, AiQueryVectorDto vector, int take,
        CancellationToken cancellationToken = default);

    /// <summary>Oplysninger uden en embedding fra modellen, på tværs af brugere (EmbeddingWorker, step 76). Teksten er afkortet til maxChars.</summary>
    Task<List<(Guid Id, string Text)>> GetPendingEmbeddingsAsync(string model, int maxChars, int take, CancellationToken cancellationToken = default);

    /// <summary>Gemmer vektorerne for de oplysninger, der stadig findes med samme tekst, og returnerer antallet.</summary>
    Task<int> SaveEmbeddingsAsync(string model, int maxChars, IReadOnlyList<(Guid Id, string Text, float[] Vector)> vectors,
        CancellationToken cancellationToken = default);

    /// <summary>Antallet af oplysninger med en embedding fra modellen og i alt, på tværs af brugere (Modelroller).</summary>
    Task<(int Done, int Total)> CountEmbeddingsAsync(string model, CancellationToken cancellationToken = default);
}
