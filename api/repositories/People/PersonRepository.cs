using api.Data;
using api.Data.Models;
using api.Extensions;
using api.Infrastructure.AiAdapters.Dtos;
using api.Repositories.People.Dtos;
using api.Repositories.People.Interfaces;
using api.Repositories.People.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.People;

public class PersonRepository(ApiDbContext dbContext) : IPersonRepository
{
    public async Task<List<PersonDto>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var people = await dbContext.People.AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.IsSelf).ThenBy(x => x.Name)
            .Select(PersonMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);
        await FillFactCountsAsync(userId, people, cancellationToken);
        return people;
    }

    public async Task<PersonDto?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken = default)
    {
        var person = await dbContext.People.AsNoTracking()
            .Where(x => x.UserId == userId && x.Id == id)
            .Select(PersonMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);
        if (person is not null)
        {
            await FillFactCountsAsync(userId, [person], cancellationToken);
        }

        return person;
    }

    public async Task<PersonDto?> GetSelfAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var id = await dbContext.People.AsNoTracking()
            .Where(x => x.UserId == userId && x.IsSelf)
            .Select(x => (Guid?)x.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return id is null ? null : await GetByIdAsync(userId, id.Value, cancellationToken);
    }

    public Task<List<PersonFactDto>> GetFactsAsync(Guid userId, Guid personId, CancellationToken cancellationToken = default) =>
        dbContext.PersonFacts.AsNoTracking()
            .Where(x => x.UserId == userId && x.PersonId == personId)
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
            .Select(PersonMapper.ToFactDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<List<PersonRelationDto>> GetRelationsAsync(Guid userId, Guid personId, CancellationToken cancellationToken = default) =>
        dbContext.PersonRelations.AsNoTracking()
            .Where(x => x.UserId == userId && (x.PersonId == personId || x.RelatedPersonId == personId))
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
            .Select(PersonMapper.ToRelationDtoExpression)
            .ToListAsync(cancellationToken);

    public async Task<PersonRegisterDto> GetRegisterAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var register = new PersonRegisterDto
        {
            People = await dbContext.People.AsNoTracking()
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.IsSelf).ThenBy(x => x.Name)
                .Select(PersonMapper.ToDtoExpression)
                .ToListAsync(cancellationToken),
            Facts = await dbContext.PersonFacts.AsNoTracking()
                .Where(x => x.UserId == userId)
                .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
                .Select(PersonMapper.ToFactDtoExpression)
                .ToListAsync(cancellationToken),
            Relations = await dbContext.PersonRelations.AsNoTracking()
                .Where(x => x.UserId == userId)
                .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
                .Select(PersonMapper.ToRelationDtoExpression)
                .ToListAsync(cancellationToken)
        };

        var counts = register.Facts.GroupBy(x => (x.PersonId, x.Kind)).ToDictionary(x => x.Key, x => x.Count());
        foreach (var person in register.People)
        {
            person.FactCount = counts.GetValueOrDefault((person.Id, PersonFactKind.Fact));
            person.TechnicalNoteCount = counts.GetValueOrDefault((person.Id, PersonFactKind.Technical));
        }

        return register;
    }

    public Task<int> CountAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.People.CountAsync(x => x.UserId == userId, cancellationToken);

    public async Task<PersonDto> CreateAsync(Guid userId, CreatePersonDto dto, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var self = await dbContext.People.FirstOrDefaultAsync(x => x.UserId == userId && x.IsSelf, cancellationToken);
        if (dto.Person.IsSelf && self is not null)
        {
            // Kun én er brugeren selv. Den gamle gemmes først, så det unikke indeks aldrig ser to.
            self.IsSelf = false;
            await dbContext.SaveChangesAsync(cancellationToken);
            self = null;
        }

        var entity = dto.Person.ToEntity(userId);
        dbContext.People.Add(entity);

        // Oplysningerne får samme CreatedAt. Sorterede id'er (UUIDv7) holder dem i den rækkefølge, de blev skrevet (CreatedAt og så Id).
        var factIds = dto.Facts.Select(_ => Guid.CreateVersion7()).Order().ToList();
        for (var i = 0; i < dto.Facts.Count; i++)
        {
            dbContext.PersonFacts.Add(new PersonFact { Id = factIds[i], UserId = userId, PersonId = entity.Id, Text = dto.Facts[i], Source = dto.FactSource });
        }

        if (dto.RelationToSelf is not null && self is not null)
        {
            dbContext.PersonRelations.Add(new CreatePersonRelationDto
            {
                PersonId = entity.Id,
                RelatedPersonId = self.Id,
                Type = dto.RelationToSelf.Value,
                Label = dto.RelationToSelfLabel
            }.ToEntity(userId));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var created = entity.ToDto();
        created.FactCount = dto.Facts.Count;
        return created;
    }

    public async Task<PersonDto?> UpdateAsync(Guid userId, Guid id, SavePersonDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.People.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        if (dto.IsSelf && !entity.IsSelf)
        {
            await dbContext.People.Where(x => x.UserId == userId && x.IsSelf)
                .ExecuteUpdateAsync(x => x.SetProperty(p => p.IsSelf, false), cancellationToken);
        }

        dto.ApplyTo(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var updated = entity.ToDto();
        await FillFactCountsAsync(userId, [updated], cancellationToken);
        return updated;
    }

    // Oplysningerne og relationerne slettes af databasen (cascade).
    public async Task<bool> DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.People.Where(x => x.UserId == userId && x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;

    public async Task<PersonFactDto?> AddFactAsync(Guid userId, Guid personId, string text, PersonFactSource source,
        PersonFactKind kind = PersonFactKind.Fact, CancellationToken cancellationToken = default)
    {
        if (!await dbContext.People.AnyAsync(x => x.UserId == userId && x.Id == personId, cancellationToken))
        {
            return null;
        }

        var entity = new PersonFact { UserId = userId, PersonId = personId, Text = text, Source = source, Kind = kind };
        dbContext.PersonFacts.Add(entity);
        await TouchAsync(userId, personId, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<PersonFactDto?> UpdateFactAsync(Guid userId, Guid personId, Guid factId, string text, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.PersonFacts.FirstOrDefaultAsync(x => x.UserId == userId && x.PersonId == personId && x.Id == factId, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        if (entity.Text != text)
        {
            // Embeddingen passer ikke længere til teksten. EmbeddingWorker beregner den igen (step 76).
            await dbContext.PersonFactEmbeddings.Where(x => x.PersonFactId == factId).ExecuteDeleteAsync(cancellationToken);
        }

        entity.Text = text;
        await TouchAsync(userId, personId, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<bool> DeleteFactAsync(Guid userId, Guid personId, Guid factId, CancellationToken cancellationToken = default)
    {
        var deleted = await dbContext.PersonFacts.Where(x => x.UserId == userId && x.PersonId == personId && x.Id == factId)
            .ExecuteDeleteAsync(cancellationToken) > 0;
        if (deleted)
        {
            await TouchAsync(userId, personId, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return deleted;
    }

    public async Task<AddPersonRelationResultDto> AddRelationAsync(Guid userId, CreatePersonRelationDto dto, CancellationToken cancellationToken = default)
    {
        var found = await dbContext.People.CountAsync(x => x.UserId == userId && (x.Id == dto.PersonId || x.Id == dto.RelatedPersonId), cancellationToken);
        if (found != 2)
        {
            return new AddPersonRelationResultDto { Outcome = AddPersonRelationOutcome.NotFound };
        }

        if (await dbContext.PersonRelations.AnyAsync(x => x.UserId == userId &&
                ((x.PersonId == dto.PersonId && x.RelatedPersonId == dto.RelatedPersonId) ||
                 (x.PersonId == dto.RelatedPersonId && x.RelatedPersonId == dto.PersonId)), cancellationToken))
        {
            return new AddPersonRelationResultDto { Outcome = AddPersonRelationOutcome.Exists };
        }

        var entity = dto.ToEntity(userId);
        dbContext.PersonRelations.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new AddPersonRelationResultDto { Outcome = AddPersonRelationOutcome.Success, Relation = entity.ToDto() };
    }

    public async Task<bool> DeleteRelationAsync(Guid userId, Guid personId, Guid relationId, CancellationToken cancellationToken = default) =>
        await dbContext.PersonRelations
            .Where(x => x.UserId == userId && x.Id == relationId && (x.PersonId == personId || x.RelatedPersonId == personId))
            .ExecuteDeleteAsync(cancellationToken) > 0;

    // Oplysningerne, deres embeddings og relationerne slettes af databasen (cascade). De har også UserId, så de slettes for en sikkerheds skyld først.
    public async Task<int> DeleteAllForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        await dbContext.PersonFactEmbeddings.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.PersonRelations.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.PersonFacts.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        return await dbContext.People.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<List<(Guid FactId, float Similarity)>> GetSimilarFactsAsync(Guid userId, AiQueryVectorDto vector, int take,
        CancellationToken cancellationToken = default)
    {
        if (take <= 0)
        {
            return [];
        }

        // Registret er lille (højst 500 personer), så cosinus regnes i hukommelsen som for hukommelsen (step 25).
        var stored = await dbContext.PersonFactEmbeddings.AsNoTracking()
            .Where(x => x.UserId == userId && x.Model == vector.Model)
            .Select(x => new { x.PersonFactId, x.Vector })
            .ToListAsync(cancellationToken);
        return VectorMath.RankAboveAverage(stored.Select(x => (x.PersonFactId, x.Vector)), vector.Values, vector.MinSimilarity,
            IPersonRepository.MinSimilarityMargin, IPersonRepository.MinFactsForSimilarity, take);
    }

    public async Task<List<(Guid Id, string Text)>> GetPendingEmbeddingsAsync(string model, int maxChars, int take,
        CancellationToken cancellationToken = default)
    {
        var rows = await dbContext.PersonFacts.AsNoTracking()
            .Where(x => !dbContext.PersonFactEmbeddings.Any(e => e.PersonFactId == x.Id && e.Model == model))
            .OrderByDescending(x => x.Id)
            .Take(take)
            .Select(x => new { x.Id, x.Text })
            .ToListAsync(cancellationToken);
        return rows.Select(x => (x.Id, PersonMapper.EmbeddingText(x.Text, maxChars))).ToList();
    }

    public async Task<int> SaveEmbeddingsAsync(string model, int maxChars, IReadOnlyList<(Guid Id, string Text, float[] Vector)> vectors,
        CancellationToken cancellationToken = default)
    {
        if (vectors.Count == 0)
        {
            return 0;
        }

        // Kun oplysninger, der stadig findes og har samme tekst som den, vektoren er beregnet ud fra.
        var ids = vectors.Select(x => x.Id).ToList();
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var current = await dbContext.PersonFacts.AsNoTracking()
            .Where(x => ids.Contains(x.Id))
            .Select(x => new { x.Id, x.UserId, x.Text })
            .ToDictionaryAsync(x => x.Id, cancellationToken);
        var saved = vectors.Where(x => current.TryGetValue(x.Id, out var row) && PersonMapper.EmbeddingText(row.Text, maxChars) == x.Text).ToList();
        var savedIds = saved.Select(x => x.Id).ToList();
        await dbContext.PersonFactEmbeddings.Where(x => savedIds.Contains(x.PersonFactId)).ExecuteDeleteAsync(cancellationToken);
        dbContext.PersonFactEmbeddings.AddRange(saved.Select(x => new PersonFactEmbedding
        {
            PersonFactId = x.Id,
            UserId = current[x.Id].UserId,
            Model = model,
            Vector = VectorMath.ToBytes(x.Vector)
        }));
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return saved.Count;
    }

    public async Task<(int Done, int Total)> CountEmbeddingsAsync(string model, CancellationToken cancellationToken = default) =>
        (await dbContext.PersonFacts.CountAsync(x => dbContext.PersonFactEmbeddings.Any(e => e.PersonFactId == x.Id && e.Model == model), cancellationToken),
            await dbContext.PersonFacts.CountAsync(cancellationToken));

    // Oplysningerne og de tekniske noter tælles hver for sig (step 78).
    private async Task FillFactCountsAsync(Guid userId, List<PersonDto> people, CancellationToken cancellationToken)
    {
        var ids = people.Select(x => x.Id).ToList();
        var counts = (await dbContext.PersonFacts.AsNoTracking()
                .Where(x => x.UserId == userId && ids.Contains(x.PersonId))
                .GroupBy(x => new { x.PersonId, x.Kind })
                .Select(x => new { x.Key.PersonId, x.Key.Kind, Count = x.Count() })
                .ToListAsync(cancellationToken))
            .ToDictionary(x => (x.PersonId, x.Kind), x => x.Count);
        foreach (var person in people)
        {
            person.FactCount = counts.GetValueOrDefault((person.Id, PersonFactKind.Fact));
            person.TechnicalNoteCount = counts.GetValueOrDefault((person.Id, PersonFactKind.Technical));
        }
    }

    // En ændret oplysning gør personen "senest rettet", så listen og samtalen kan se, hvad der er nyt.
    private async Task TouchAsync(Guid userId, Guid personId, CancellationToken cancellationToken)
    {
        var person = await dbContext.People.FirstOrDefaultAsync(x => x.UserId == userId && x.Id == personId, cancellationToken);
        if (person is not null)
        {
            dbContext.Entry(person).State = EntityState.Modified;
        }
    }
}
