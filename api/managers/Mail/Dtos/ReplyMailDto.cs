namespace api.Managers.Mail.Dtos;

/// <summary>Et svar på en mail. Modtagerne, emnet og citatet kommer fra mailen, der svares på. ReplyAll tager de andre modtagere med som Cc.</summary>
public class ReplyMailDto
{
    public string Body { get; set; } = string.Empty;
    public bool ReplyAll { get; set; }
    public List<Guid> DocumentFileIds { get; set; } = [];

    /// <summary>Vedhæftninger som stier i dokumenterne (fra værktøjerne).</summary>
    public List<string> DocumentPaths { get; set; } = [];
}
