namespace api.Data.Models;

/// <summary>Grænserne for en hentet mail (step 20). Længere tekst og HTML afkortes, når mailen gemmes.</summary>
public static class MailMessageLimits
{
    public const int MaxTextChars = 500_000;
    public const int MaxHtmlChars = 2_000_000;
}
