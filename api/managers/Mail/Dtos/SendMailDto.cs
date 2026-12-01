namespace api.Managers.Mail.Dtos;

/// <summary>
/// En mail, brugeren eller assistenten vil sende. Vedhæftningerne er filer fra brugerens dokumenter. AllowSystemSender: en bruger uden egen
/// postkasse må sende fra Systemets afsender (Del fra web), med ReplyTo som brugerens egen adresse. Værktøjerne sender kun fra ejerens postkasse.
/// </summary>
public class SendMailDto
{
    public List<string> To { get; set; } = [];
    public List<string> Cc { get; set; } = [];
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public List<Guid> DocumentFileIds { get; set; } = [];

    /// <summary>Vedhæftninger som stier i dokumenterne, fx "Møder/2026-11-26 Ugemøde/Referat.md" (fra værktøjerne).</summary>
    public List<string> DocumentPaths { get; set; } = [];

    public bool AllowSystemSender { get; set; }
    public string? ReplyTo { get; set; }
}
