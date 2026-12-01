namespace web.ViewModels.Assistant;

/// <summary>En fil, brugeren vedhæftede beskeden.</summary>
public class MessageAttachmentViewModel
{
    public Guid FileId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
}
