using api.Managers.ReadAloud.Dtos;

namespace api.Dtos.ReadAloud;

public static class ReadAloudMapper
{
    public static PreviewReadAloudResponseDto ToPreviewReadAloudResponseDto(this List<ReadAloudSentenceDto> sentences) => new()
    {
        Sentences = sentences.Select(x => new ReadAloudSentenceItemDto
        {
            Text = x.Text,
            Spoken = string.IsNullOrWhiteSpace(x.Spoken) ? x.Text : x.Spoken,
            IsHeading = x.IsHeading
        }).ToList()
    };
}
