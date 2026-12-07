namespace api.Managers.People.Dtos;

/// <summary>Resultatet af en ændring i personregistret med det ændrede (Value), når Outcome er Success.</summary>
public class PeopleResultDto<T> where T : class
{
    public PeopleOutcome Outcome { get; set; }

    /// <summary>Feltet, der er forkert, når Outcome er Invalid (som i requesten, fx "Name").</summary>
    public string? Field { get; set; }

    /// <summary>Beskeden til brugeren ved Invalid og Conflict.</summary>
    public string? Message { get; set; }

    public T? Value { get; set; }

    public static PeopleResultDto<T> Success(T value) => new() { Outcome = PeopleOutcome.Success, Value = value };

    public static PeopleResultDto<T> NotFound() => new() { Outcome = PeopleOutcome.NotFound };

    public static PeopleResultDto<T> Invalid(string field, string message) => new() { Outcome = PeopleOutcome.Invalid, Field = field, Message = message };

    public static PeopleResultDto<T> Conflict(string message) => new() { Outcome = PeopleOutcome.Conflict, Message = message };
}
