namespace web.ViewModels.Assistant;

/// <summary>En kilde under et svar: nummeret, svaret henviser til, filens sti og afsnittet, linket åbner.</summary>
public class MessageSourceViewModel
{
    public int Number { get; set; }
    public Guid FileId { get; set; }
    public string Path { get; set; } = string.Empty;
    public string? Heading { get; set; }
    public int Ordinal { get; set; }
    public string Excerpt { get; set; } = string.Empty;
}
