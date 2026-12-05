namespace api.Dtos.ReadAloud;

/// <summary>Teksten, som den læses op. Tom liste, når der intet er at læse op (fx kun en kodeblok).</summary>
public class PreviewReadAloudResponseDto
{
    public List<ReadAloudSentenceItemDto> Sentences { get; set; } = [];
}
