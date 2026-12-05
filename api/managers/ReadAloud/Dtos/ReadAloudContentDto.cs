namespace api.Managers.ReadAloud.Dtos;

/// <summary>Et dokument som sætninger og dele (step 59). Hver sætning peger på den inderste del, den hører til (<see cref="ReadAloudSentenceDto.Part"/>).</summary>
public class ReadAloudContentDto
{
    public List<ReadAloudSentenceDto> Sentences { get; set; } = [];

    public List<ReadAloudPartDto> Parts { get; set; } = [];
}
