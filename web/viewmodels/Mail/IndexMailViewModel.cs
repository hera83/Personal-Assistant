namespace web.ViewModels.Mail;

/// <summary>Siden Mail (step 20): ejerens mails, de nyeste først, eller søgningen, og postkassens status.</summary>
public class IndexMailViewModel
{
    /// <summary>Ejer brugeren assistentens postkasse? Ellers forklarer siden, hvorfor der ingen mails er.</summary>
    public bool HasMailbox { get; set; }

    public bool IsAdmin { get; set; }
    public string? Address { get; set; }
    public string? StatusError { get; set; }
    public string? LastSyncedText { get; set; }
    public string? Query { get; set; }
    public int Page { get; set; } = 1;
    public bool HasNext { get; set; }
    public int TotalCount { get; set; }
    public int UnreadCount { get; set; }
    public List<MailRowViewModel> Items { get; set; } = [];
    public string? Message { get; set; }
    public string? Error { get; set; }
}
