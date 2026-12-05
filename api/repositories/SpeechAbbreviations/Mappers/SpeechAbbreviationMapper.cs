using System.Linq.Expressions;
using System.Text;
using api.Data.Models;
using api.Repositories.SpeechAbbreviations.Dtos;

namespace api.Repositories.SpeechAbbreviations.Mappers;

public static class SpeechAbbreviationMapper
{
    public static readonly Expression<Func<SpeechAbbreviation, SpeechAbbreviationDto>> ToDtoExpression = x => new SpeechAbbreviationDto
    {
        Id = x.Id,
        Abbreviation = x.Abbreviation,
        Expansion = x.Expansion,
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt
    };

    private static readonly Func<SpeechAbbreviation, SpeechAbbreviationDto> CompiledToDto = ToDtoExpression.Compile();

    public static SpeechAbbreviationDto ToDto(this SpeechAbbreviation entity) => CompiledToDto(entity);

    public static SpeechAbbreviation ToEntity(this SaveSpeechAbbreviationDto dto, Guid userId) => new()
    {
        UserId = userId,
        Abbreviation = Compact(dto.Abbreviation),
        Expansion = dto.Expansion.Trim()
    };

    public static void ApplyTo(this SaveSpeechAbbreviationDto dto, SpeechAbbreviation entity)
    {
        entity.Abbreviation = Compact(dto.Abbreviation);
        entity.Expansion = dto.Expansion.Trim();
    }

    /// <summary>Forkortelsen uden mellemrum: den stavemåde, der gemmes og sammenlignes.</summary>
    public static string Compact(string abbreviation)
    {
        var builder = new StringBuilder(abbreviation.Length);
        foreach (var c in abbreviation)
        {
            if (!char.IsWhiteSpace(c))
            {
                builder.Append(c);
            }
        }

        return builder.ToString();
    }
}
