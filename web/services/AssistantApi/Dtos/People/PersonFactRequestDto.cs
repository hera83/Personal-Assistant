namespace web.Services.AssistantApi.Dtos.People;

/// <summary>People/AddFact og People/UpdateFact: oplysningens tekst (højst 1000 tegn).</summary>
public class PersonFactRequestDto
{
    public string Text { get; set; } = string.Empty;
}
