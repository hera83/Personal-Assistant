namespace api.Services.Ollama.Dtos.Chat;

public class ChatOptionsDto
{
    public double? Temperature { get; set; }
    public int? NumCtx { get; set; }
    public int? NumPredict { get; set; }
}
