using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using api.Managers.ReadAloud.Dtos;

namespace api.Managers.ReadAloud;

/// <summary>
/// Oplæsningsprofilens faste skabelon (step 60) som JSON: camelCase, slagsene og valgene som tekst ("tableOfContents", "skip") og alle felter
/// med, også dem, der er null, så strukturen altid er den samme. Ren hjælper.
/// </summary>
public static class ReadAloudProfileTemplate
{
    /// <summary>Højst så mange dele i profilen. Titlerne afkortes til MaxTitleLength tegn.</summary>
    public const int MaxParts = 200;

    public const int MaxTitleLength = 200;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public static string Serialize(ReadAloudProfileData data) => JsonSerializer.Serialize(data, Json);

    /// <summary>Profilen fra JSON, eller null, når den ikke kan læses (så begynder den forfra).</summary>
    public static ReadAloudProfileData? Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            var data = JsonSerializer.Deserialize<ReadAloudProfileData>(json, Json);
            if (data is null)
            {
                return null;
            }

            data.Document ??= new ReadAloudProfileDocument();
            data.Document.Parts ??= [];
            data.Choices ??= new ReadAloudProfileChoices();
            return data;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>SHA-256 af dokumentets tekst som lowercase hex.</summary>
    public static string Hash(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    /// <summary>Dokumentets data i profilen: hele dokumentet med delene i rækkefølge (højst MaxParts).</summary>
    public static ReadAloudProfileDocument Describe(string name, string path, ReadAloudContentDto content, int estimatedMinutes) => new()
    {
        Name = name,
        Path = path,
        Words = Words(content.Sentences),
        Sentences = content.Sentences.Count,
        EstimatedMinutes = estimatedMinutes,
        Parts = [.. content.Parts.Take(MaxParts).Select(x => new ReadAloudProfilePart
        {
            Kind = x.Kind,
            Title = x.Title.Length > MaxTitleLength ? x.Title[..MaxTitleLength] : x.Title,
            Count = x.Count
        })]
    };

    /// <summary>Ord, som stemmen siger dem ("1.250 kr." er fem ord).</summary>
    public static int Words(IEnumerable<ReadAloudSentenceDto> sentences) =>
        sentences.Sum(x => x.Spoken.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length);
}
