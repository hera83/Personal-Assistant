namespace api.Repositories.ApiKeys.Dtos;

/// <summary>En nøgle med den rå værdi. Returneres kun af CreateAsync og RolloverAsync, og den rå nøgle kan aldrig hentes igen.</summary>
public class IssuedApiKeyDto
{
    public ApiKeyDto ApiKey { get; set; } = new();
    public string RawKey { get; set; } = string.Empty;
}
