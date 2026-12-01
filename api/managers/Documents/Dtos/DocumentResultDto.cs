namespace api.Managers.Documents.Dtos;

/// <summary>Resultatet af en handling: Value ved Success, ellers Error med en dansk forklaring, som brugeren og modellen kan forstå.</summary>
public class DocumentResultDto<T>
{
    public DocumentOutcome Outcome { get; set; }
    public T? Value { get; set; }
    public string? Error { get; set; }

    /// <summary>Stien til mappen eller filen efter handlingen, fx "Dokumenthotel/Noter/Møde.md".</summary>
    public string? Path { get; set; }

    public bool IsSuccess => Outcome == DocumentOutcome.Success;

    public static DocumentResultDto<T> Success(T value, string? path = null) => new() { Outcome = DocumentOutcome.Success, Value = value, Path = path };

    public static DocumentResultDto<T> Fail(DocumentOutcome outcome, string error) => new() { Outcome = outcome, Error = error };
}
