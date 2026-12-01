namespace api.Managers.Mail.Dtos;

/// <summary>Resultatet af en handling: Value ved Success, ellers Error med en dansk forklaring og evt. feltet, fejlen gælder.</summary>
public class MailResultDto<T>
{
    public MailOutcome Outcome { get; set; }
    public T? Value { get; set; }
    public string? Error { get; set; }
    public string? Field { get; set; }

    public bool IsSuccess => Outcome == MailOutcome.Success;

    public static MailResultDto<T> Success(T value) => new() { Outcome = MailOutcome.Success, Value = value };

    public static MailResultDto<T> Fail(MailOutcome outcome, string error, string? field = null) => new() { Outcome = outcome, Error = error, Field = field };
}
