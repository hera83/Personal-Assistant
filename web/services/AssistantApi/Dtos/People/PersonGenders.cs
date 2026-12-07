namespace web.Services.AssistantApi.Dtos.People;

/// <summary>Køn og kilder, som api skriver dem.</summary>
public static class PersonGenders
{
    public const string Unknown = "Unknown";
    public const string Female = "Female";
    public const string Male = "Male";

    public const string FromUser = "User";
    public const string FromAssistant = "Assistant";

    public static readonly string[] All = [Female, Male, Unknown];
}
