namespace api.Services.TabbyApi.Dtos.Load;

/// <summary>POST /v1/model/load. Kun model_name er påkrævet. Uden max_seq_len bruges modellens egen.</summary>
public class LoadModelRequestDto
{
    public string ModelName { get; set; } = string.Empty;
    public int? MaxSeqLen { get; set; }
}
