namespace api.Dtos.Documents;

/// <summary>Antal mapper og filer, der blev slettet for altid.</summary>
public class EmptyTrashDocumentsResponseDto
{
    public int Folders { get; set; }
    public int Files { get; set; }
}
