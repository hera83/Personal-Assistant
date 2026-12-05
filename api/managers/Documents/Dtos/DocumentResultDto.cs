namespace api.Managers.Documents.Dtos;

/// <summary>Resultatet af en handling: Value ved Success, ellers Error med en dansk forklaring, som brugeren og modellen kan forstå.</summary>
public class DocumentResultDto<T>
{
    public DocumentOutcome Outcome { get; set; }
    public T? Value { get; set; }
    public string? Error { get; set; }

    /// <summary>Stien til mappen eller filen efter handlingen, fx "Dokumenthotel/Noter/Møde.md".</summary>
    public string? Path { get; set; }

    /// <summary>Endelsen på originalen, når en upload eller vedhæftning er lavet om til Markdown (step 54), fx ".docx". null for en .md.</summary>
    public string? ConvertedFrom { get; set; }

    /// <summary>Advarslerne fra konverteringen til Markdown (step 54), fx "2 billeder kom ikke med.".</summary>
    public List<string> Warnings { get; set; } = [];

    /// <summary>
    /// Hvad der blev rettet i stien til en ny fil eller mappe (step 63), fx "Stien "Dokumenter/Noter/Indkøb" blev til "Dokumenthotel/Noter/Indkøb.md": …".
    /// null, når stien var rigtig.
    /// </summary>
    public string? PathNote { get; set; }

    public bool IsSuccess => Outcome == DocumentOutcome.Success;

    public static DocumentResultDto<T> Success(T value, string? path = null) => new() { Outcome = DocumentOutcome.Success, Value = value, Path = path };

    public static DocumentResultDto<T> Fail(DocumentOutcome outcome, string error) => new() { Outcome = outcome, Error = error };
}
